using System;

namespace PlushToys;

// How much dark outline a toy has to be given so that every toy carries the same one.
//
// The model: the outline seen on a toy is the outline its art already has plus the width the
// toy shader (PLT_ToyInk.glsl, via ToyGraphics) adds, and the shader is handed just enough to
// bring the sum to Target. All widths are shares of the typical toy's length
// (ToyGraphics.GroundSize), so they compare across toys whatever size each is drawn.
//
// The art's own outline is measured, not worked out from the def's draw size. One texture is
// used at several draw sizes (a pig's stages share art and differ in draw size), and from one
// texture to the next the outline runs from under a hundredth of the texture to a twentieth:
// the artist draws the line at a width that suits the texture, and draw size predicts nothing
// of it. ToyFit reads each texture back once and hands the pixels to Measure.
//
// Art with no outline Measure can tell from its fill (a dark animal, a texture read back
// blank) is assumed to carry Target at its authored size, which is the weight the art of an
// animal authored at about toy size has, and to lose it with the shrink.
//
// Pure arithmetic with no engine calls and no static state, so the unit tests run it.
public static class ToyOutline
{
    // The alpha the Cutout shaders clip at: a pixel at or above it is part of the silhouette.
    public const byte Opaque = 128;

    // The outline every toy is brought up to, as a share of the typical toy's length.
    public const float Target = 0.034f;

    // The share of the added width the shader draws outside the silhouette. It mirrors
    // PLT_RIM_OUT in 1.7/Shaders/PLT_ToyInk.glsl; a unit test holds the two together.
    public const float RimOut = 0.7f;

    // Below this share of Target of added width the ink fades out (Strength), so that a toy
    // which needs none is drawn exactly as its animal is.
    private const float FadeBelow = 0.25f;

    // The deepest ring of the silhouette that is looked at, in pixels from its edge. An outline
    // of the game's art is at most a few pixels wide at the sample's size.
    private const int MaxDepth = 12;

    // How much lighter the fill must be than the outline for the two to be told apart, on the
    // 0 to 255 luma scale.
    private const int MinContrast = 60;

    // A ring of the silhouette counts as outline while at least this share of it is dark.
    private const double WholeRing = 0.5;

    // The last, partly dark ring counts for its share of a pixel unless it is only this much:
    // a trace is shading or a stray pixel, not outline.
    private const double Trace = 0.15;

    // The width of the art's dark outline as a share of the sample's longer side, or 0 when it
    // has none that can be told from its fill. luma and alpha hold one byte per pixel, row by
    // row. The silhouette is the pixels the Cutout shaders keep, and the sample's border counts
    // as outside it. The outline is the rings of silhouette pixels, counted in from the edge
    // (a pixel's ring is its distance to the nearest pixel outside), that are mostly dark: darker
    // than halfway between the outline's own luma (the median of the two outermost rings) and
    // the fill's (the 75th percentile of the silhouette).
    public static float Measure(byte[] luma, byte[] alpha, int width, int height)
    {
        if (width <= 0 || height <= 0 || luma.Length < width * height || alpha.Length < width * height)
            return 0f;
        int[] depth = Depths(alpha, width, height);

        // Row 0 of the histograms is every silhouette pixel, row d the pixels of ring d.
        var hist = new int[(MaxDepth + 1) * 256];
        var count = new int[MaxDepth + 1];
        for (int i = 0; i < depth.Length; i++)
        {
            int d = depth[i];
            if (d == 0)
                continue;
            int l = luma[i];
            hist[l]++;
            count[0]++;
            if (d <= MaxDepth)
            {
                hist[d * 256 + l]++;
                count[d]++;
            }
        }
        if (count[0] == 0)
            return 0f;

        int ink = 255;
        for (int d = 1; d <= 2; d++)
        {
            if (count[d] > 0)
                ink = Math.Min(ink, Quantile(hist, d, count[d], 0.5));
        }
        int fill = Quantile(hist, 0, count[0], 0.75);
        if (fill - ink < MinContrast)
            return 0f;

        int threshold = (ink + fill) / 2;
        double total = 0.0;
        for (int d = 1; d <= MaxDepth; d++)
        {
            if (count[d] == 0)
                break;
            int dark = 0;
            for (int l = 0; l <= threshold; l++)
                dark += hist[d * 256 + l];
            double share = dark / (double)count[d];
            if (share < WholeRing)
            {
                if (share > Trace)
                    total += share;
                break;
            }
            total += share;
        }
        return (float)(total / Math.Max(width, height));
    }

    // The outline the art's own is on a toy drawn drawnLength long, as a share of GroundSize.
    // A measured outline scales with the drawing; one that could not be measured is assumed to
    // be Target at the art's authored size (authoredLength, in the same unit as drawnLength)
    // and to shrink with the art, but not to grow past Target when the art is enlarged.
    public static float OwnOnToy(float outline, float drawnLength, float authoredLength, float groundSize)
    {
        if (outline > 0f)
            return outline * drawnLength / groundSize;
        if (authoredLength <= 0f)
            return Target;
        return Target * Math.Min(1f, drawnLength / authoredLength);
    }

    // The width to hand the shader, in shares of GroundSize, for art whose own outline comes out
    // as `own` on the toy. The shader draws RimOut of it outside the silhouette and the rest
    // inward over the art's own outline, so what is seen is RimOut * w + max(own, (1 - RimOut) * w),
    // and this is the w that makes that Target. Art whose own outline is already Target or more
    // gets nothing: the shader cannot thin it. Where own is under (1 - RimOut) * Target the
    // inward share is lost in it and the whole width is Target.
    public static float InkWidth(float own) =>
        Math.Clamp(Math.Min(Target, (Target - own) / RimOut), 0f, Target);

    // The _PLT_Ink strength for a width: full for any rim wide enough to see, fading to nothing
    // with the width, so a toy that needs no ink is drawn exactly as its animal is.
    public static float Strength(float width) =>
        Math.Clamp(width / (Target * FadeBelow), 0f, 1f);

    // Each silhouette pixel's Chebyshev distance to the nearest pixel outside the silhouette
    // (1 for a pixel next to one, or on the sample's border), 0 for a pixel outside. Two passes
    // over the 8 neighbours already visited: forward from the top left, then backward.
    private static int[] Depths(byte[] alpha, int w, int h)
    {
        var depth = new int[w * h];
        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                int i = y * w + x;
                if (alpha[i] < Opaque)
                    continue;
                int d = 0;
                if (x != 0 && y != 0 && x != w - 1)
                    d = Math.Min(Math.Min(depth[i - 1], depth[i - w]), Math.Min(depth[i - w - 1], depth[i - w + 1]));
                depth[i] = d + 1;
            }
        }
        for (int y = h - 1; y >= 0; y--)
        {
            for (int x = w - 1; x >= 0; x--)
            {
                int i = y * w + x;
                if (depth[i] == 0)
                    continue;
                int d = 0;
                if (x != w - 1 && y != h - 1 && x != 0)
                {
                    d = depth[i] - 1;
                    d = Math.Min(Math.Min(d, depth[i + 1]), Math.Min(Math.Min(depth[i + w], depth[i + w + 1]), depth[i + w - 1]));
                }
                depth[i] = d + 1;
            }
        }
        return depth;
    }

    // The lowest luma at or below which the share p of the n pixels in histogram row `row` lie.
    private static int Quantile(int[] hist, int row, int n, double p)
    {
        int seen = 0;
        for (int l = 0; l < 256; l++)
        {
            seen += hist[row * 256 + l];
            if (seen >= n * p)
                return l;
        }
        return 255;
    }
}

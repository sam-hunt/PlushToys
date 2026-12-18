using System;
using System.Collections.Generic;
using UnityEngine;
using Verse;

namespace PlushToys;

// How far a look's texture quad is scaled so that toys of different animals come out about one
// size, and which point of the texture is drawn at the quad's middle so that their bodies sit
// in one place (Design.md section 4.7).
//
// An animal's body fills anything from under half to all of its texture's width, and from a
// tenth to two thirds of its area: the artist makes up for a padded texture with a larger draw
// size, and a toy drops the draw size. Nothing in the defs says how padded a texture is (draw
// size and body size do not predict it), so the art itself is measured: the bounds and the
// count of the pixels the Cutout shaders keep.
//
// The factor brings the geometric mean of two sizes of the body to the same value for every
// look: its longer side, and the side of a square of its filled area. Either alone misleads.
// By length a rat and a centipede mechanoid are one size, though the one is a sliver and the
// other a block; by area the rat comes out half as long again as anything else. The value they
// are brought to is TypicalFill, so the typical animal's quad stays at ToyGraphics.GroundSize.
//
// The centre. A body is not always in the middle of its texture (a thrumbo's sits a sixth of
// the texture high, a revenant's as far low), and the factor enlarges the shift with the art.
// So each look names the point of its texture that belongs in the middle (Centre): midway
// between the centre of the body's bounds and its centre of mass, the same pixels counted.
// Either alone misleads here too. By bounds a gazelle's horns count for as much as its trunk,
// and the trunk is pushed down to make room for them; by mass a sea lion slides tail-first
// towards the edge. The point is held where the bounds stay inside the texture's frame, so
// moving it to the middle never pushes art off the quad. ToyGraphics hands it to the toy
// shaders, which shift the art inside the quad; the quad itself stays where it is drawn.
//
// Measuring (1.7.5041 rev1065). Game textures are not CPU-readable, so the texture is drawn
// into a small render texture and read back from there, with the calls of vanilla's
// TextureAtlasHelper.MakeReadableTextureInstance but at SampleSize and without keeping the
// copy. That is a synchronous GPU readback, on the main thread only (ToyGraphics.Build), done
// once per texture: the measurements are kept until play data reloads (Startup.Run), not
// dropped with the graphics on a settings change. The animal picker builds the looks of the
// rows in view, so it measures while it draws: a screenful when it first opens and a row at
// a time as it scrolls.
//
// The one readback measures two things: the body, for the fit above, and the width of the
// art's dark outline (ToyOutline.Measure), which ToyGraphics reads through OutlineOf to work
// out how much ink a toy needs.
//
// A texture that cannot be measured (the readback failed, or the art has no opaque pixel, as
// under a blended shader) gets a factor of 1: its quad is drawn at ToyGraphics.GroundSize. It
// has no measured outline either, and its centre is the texture's own.
public static class ToyFit
{
    // The geometric mean of the two sizes for the median body among the 192 side views of
    // the game and its DLCs, as a share of the texture's longer side. A factor of 1 is a
    // body of this fill.
    public const float TypicalFill = 0.69f;

    // The longest a body may be drawn, in units of ToyGraphics.GroundSize: the mean lets a
    // sliver of a body run long, and this is where it stops. The game's longest (the rat and
    // the monitor lizard) come to just this, and an icon is scaled by its inverse so that no
    // body leaves the icon's rect.
    public const float MaxLength = 1.1f;

    // The most a quad is ever enlarged, for a speck of art on a large texture. The game's
    // most padded art (the wild boar) takes 1.8.
    public const float MaxFactor = 2.5f;

    // The longer side of the copy that is read back. A body's bounds are then good to under
    // a hundredth of the texture, and an outline, which is one to four texels wide, survives
    // the shrink: every texture of the game but its two 512 pixel ones is read at full size.
    // Reading stays cheap for a mod's 2048 pixel art.
    private const int SampleSize = 256;

    // What was measured of a texture, in shares of it (the outline of its longer side; the
    // centre in UV, v up). All zero when it could not be measured.
    private readonly struct Body
    {
        public readonly float width;
        public readonly float height;
        public readonly float filled;
        public readonly float outline;
        public readonly Vector2 centre;

        public Body(float width, float height, float filled, float outline, Vector2 centre)
        {
            this.width = width;
            this.height = height;
            this.filled = filled;
            this.outline = outline;
            this.centre = centre;
        }
    }

    // The middle of a texture: the centre of art that was not measured.
    private static readonly Vector2 Middle = new Vector2(0.5f, 0.5f);

    private static readonly Dictionary<Texture, Body> bodies = new Dictionary<Texture, Body>();

    private static bool warned;

    // How many textures have been measured since the last Clear.
    public static int Measured => bodies.Count;

    public static void Clear() => bodies.Clear();

    // The factor for a texture drawn on a quad of the given proportions. Main thread only.
    public static float For(Texture texture, Vector2 quad)
    {
        if (texture == null)
            return 1f;
        Body body = BodyOf(texture);
        return Factor(body.width, body.height, body.filled, quad.x, quad.y);
    }

    // The width of a texture's dark outline as a share of its longer side (ToyOutline.Measure),
    // or 0 when it has none that can be told from its fill or could not be measured. Main
    // thread only.
    public static float OutlineOf(Texture texture) => texture == null ? 0f : BodyOf(texture).outline;

    // The point of a texture to draw at the middle of its quad, in UV (Centre on each axis),
    // or the texture's own middle when it could not be measured. Main thread only.
    public static Vector2 CentreOf(Texture texture)
    {
        if (texture == null)
            return Middle;
        Body body = BodyOf(texture);
        return body.filled > 0f ? body.centre : Middle;
    }

    private static Body BodyOf(Texture texture)
    {
        if (!bodies.TryGetValue(texture, out Body body))
        {
            body = Measure(texture);
            bodies[texture] = body;
        }
        return body;
    }

    // The factor for a body whose bounds are width by height of its texture and which fills
    // the share `filled` of it, on a quad of the given proportions (any unit). No engine
    // calls: the unit tests run it.
    public static float Factor(float width, float height, float filled, float quadWidth, float quadHeight)
    {
        float longest = Math.Max(quadWidth, quadHeight);
        if (!(longest > 0f) || !(width > 0f) || !(height > 0f) || !(filled > 0f))
            return 1f;
        float length = Math.Max(width * quadWidth, height * quadHeight) / longest;
        float areaSide = MathF.Sqrt(filled * quadWidth * quadHeight) / longest;
        float fill = MathF.Sqrt(length * areaSide);
        return Math.Min(Math.Min(TypicalFill / fill, MaxLength / length), MaxFactor);
    }

    // The point to draw at the middle of the quad along one axis, as a share of the texture:
    // midway between the centre of the body's bounds (min to max) and its centre of mass, held
    // where the bounds stay inside the texture once that point is in the middle. No engine
    // calls: the unit tests run it.
    public static float Centre(float min, float max, float mass)
    {
        if (!(max > min))
            return 0.5f;
        return Math.Clamp(((min + max) / 2f + mass) / 2f, max - 0.5f, min + 0.5f);
    }

    private static Body Measure(Texture texture)
    {
        float shrink = Mathf.Min(1f, SampleSize / (float)Mathf.Max(texture.width, texture.height));
        int width = Mathf.Max(1, Mathf.RoundToInt(texture.width * shrink));
        int height = Mathf.Max(1, Mathf.RoundToInt(texture.height * shrink));
        RenderTexture previous = RenderTexture.active;
        RenderTexture target = RenderTexture.GetTemporary(width, height, 0, RenderTextureFormat.Default, RenderTextureReadWrite.Linear);
        Texture2D copy = null;
        try
        {
            Graphics.Blit(texture, target);
            RenderTexture.active = target;
            copy = new Texture2D(width, height);
            copy.ReadPixels(new Rect(0f, 0f, width, height), 0, 0);
            copy.Apply();
            return BodyIn(copy.GetPixels32(), width, height);
        }
        catch (Exception ex)
        {
            if (!warned)
            {
                warned = true;
                Log.Warning($"[Plush Toys] Could not measure the art of {texture.name}; toys whose art cannot be measured are drawn at their texture's size. {ex.Message}");
            }
            return default;
        }
        finally
        {
            RenderTexture.active = previous;
            RenderTexture.ReleaseTemporary(target);
            if (copy != null)
                UnityEngine.Object.Destroy(copy);
        }
    }

    private static Body BodyIn(Color32[] pixels, int width, int height)
    {
        int minX = width, maxX = -1, minY = height, maxY = -1, count = 0;
        long sumX = 0, sumY = 0;
        var luma = new byte[width * height];
        var alpha = new byte[width * height];
        for (int y = 0; y < height; y++)
        {
            int row = y * width;
            for (int x = 0; x < width; x++)
            {
                Color32 pixel = pixels[row + x];
                luma[row + x] = (byte)((2126 * pixel.r + 7152 * pixel.g + 722 * pixel.b) / 10000);
                alpha[row + x] = pixel.a;
                if (pixel.a < ToyOutline.Opaque)
                    continue;
                count++;
                sumX += x;
                sumY += y;
                if (x < minX)
                    minX = x;
                if (x > maxX)
                    maxX = x;
                if (y < minY)
                    minY = y;
                if (y > maxY)
                    maxY = y;
            }
        }
        if (count == 0)
            return default;
        // A pixel's own middle is half a pixel in, and row 0 is the bottom of the texture.
        var centre = new Vector2(
            Centre(minX / (float)width, (maxX + 1) / (float)width, (sumX / (float)count + 0.5f) / width),
            Centre(minY / (float)height, (maxY + 1) / (float)height, (sumY / (float)count + 0.5f) / height));
        return new Body((maxX - minX + 1) / (float)width, (maxY - minY + 1) / (float)height, count / (float)(width * height),
            ToyOutline.Measure(luma, alpha, width, height), centre);
    }
}

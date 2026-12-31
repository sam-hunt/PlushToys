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
// the texture high, a goat's a tenth low), and the factor enlarges the shift with the art.
// So each look names the point of its texture that belongs in the middle (Centre): midway
// between the centre of the body's bounds and its centre of mass, the same pixels counted.
// Either alone misleads here too. By bounds a gazelle's horns count for as much as its trunk,
// and the trunk is pushed down to make room for them; by mass a sea lion slides tail-first
// towards the edge. The point is held where the bounds stay inside the texture's frame, so
// moving it to the middle never pushes art off the quad. ToyGraphics hands it to the toy
// shaders, which shift the art inside the quad; the quad itself stays where it is drawn.
//
// Leaning art. A fish's picture is drawn on a diagonal (ToyGraphics.FishLean), and its toy is
// drawn level: the toy shaders turn the art inside the quad, about the centre. Such art is
// measured as it will be drawn. Each pixel is put where the turn takes it (Level) before it is
// counted, so the bounds, the fit and the centre are those of the levelled body, and the
// centre is then put back into the texture's own UV (Unlevel), which is what the shader
// takes. A turned square reaches past its own sides, so the quad of a turned face is Room
// times the art's size, with the art drawn that much smaller in it: no corner of the texture
// can leave the quad, whatever the art. The centre is held inside that larger frame. The
// turn is a turn of the quad, not of the UV, so an oblong quad's proportions go into the
// measuring, and a measurement is kept per texture, turn and proportions.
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
    // centre in UV, v up). The bounds are the levelled body's, so those of leaning art can
    // pass 1. All zero when it could not be measured.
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

    // By texture, turn in degrees and the quad's width over its height. An unturned
    // measurement does not depend on the quad and is kept under proportions of 1.
    private static readonly Dictionary<(Texture texture, float turn, float aspect), Body> bodies =
        new Dictionary<(Texture texture, float turn, float aspect), Body>();

    private static bool warned;

    // How many textures have been measured since the last Clear.
    public static int Measured => bodies.Count;

    public static void Clear() => bodies.Clear();

    // The factor for a texture drawn on a quad of the given proportions, its art levelled
    // from a lean of `turn` degrees: the scale of the art, to which a turned face's quad
    // adds its Room. Main thread only.
    public static float For(Texture texture, Vector2 quad, float turn = 0f)
    {
        if (texture == null)
            return 1f;
        Body body = BodyOf(texture, quad, turn);
        return Factor(body.width, body.height, body.filled, quad.x, quad.y);
    }

    // The width of a texture's dark outline as a share of its longer side (ToyOutline.Measure),
    // or 0 when it has none that can be told from its fill or could not be measured. A turn
    // does not change it; quad and turn name the measurement to read it from, so that turned
    // art is not measured a second time. Main thread only.
    public static float OutlineOf(Texture texture, Vector2 quad = default, float turn = 0f) =>
        texture == null ? 0f : BodyOf(texture, quad, turn).outline;

    // The point of a texture to draw at the middle of its quad, in UV (Centre on each axis,
    // of the body levelled from a lean of `turn` degrees on a quad of the given proportions),
    // or the texture's own middle when it could not be measured. Main thread only.
    public static Vector2 CentreOf(Texture texture, Vector2 quad = default, float turn = 0f)
    {
        if (texture == null)
            return Middle;
        Body body = BodyOf(texture, quad, turn);
        return body.filled > 0f ? body.centre : Middle;
    }

    private static Body BodyOf(Texture texture, Vector2 quad, float turn)
    {
        // Rounded, so that one quad at two scales is one measurement.
        float aspect = turn != 0f && quad.x > 0f && quad.y > 0f ? MathF.Round(quad.x / quad.y * 1024f) / 1024f : 1f;
        if (!(aspect > 0f))
            aspect = 1f;
        if (!bodies.TryGetValue((texture, turn, aspect), out Body body))
        {
            body = Measure(texture, turn, aspect);
            bodies[(texture, turn, aspect)] = body;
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
    // where the bounds stay inside the quad once that point is in the middle. The quad is
    // `room` times the texture, 1 but for turned art. No engine calls: the unit tests run it.
    public static float Centre(float min, float max, float mass, float room = 1f)
    {
        if (!(max > min))
            return 0.5f;
        float low = max - room / 2f, high = min + room / 2f;
        return low > high ? (min + max) / 2f : Math.Clamp(((min + max) / 2f + mass) / 2f, low, high);
    }

    // How many times the art's own size the quad of a face turned by `turn` degrees is, for
    // art drawn quadWidth by quadHeight (any unit): the least that holds the turned art
    // whole on a quad of the same proportions. 1 for no turn. No engine calls: the unit
    // tests run it.
    public static float Room(float quadWidth, float quadHeight, float turn)
    {
        if (turn == 0f || !(quadWidth > 0f) || !(quadHeight > 0f))
            return 1f;
        float cos = MathF.Abs(MathF.Cos(turn * MathF.PI / 180f)), sin = MathF.Abs(MathF.Sin(turn * MathF.PI / 180f));
        return Math.Max((quadWidth * cos + quadHeight * sin) / quadWidth, (quadWidth * sin + quadHeight * cos) / quadHeight);
    }

    // Where a point of a texture (UV, v up) is once art that leans `turn` degrees is drawn
    // level: turned clockwise by that much about the texture's middle, on a quad `aspect`
    // times as wide as it is high. In shares of the texture, so a point near a corner comes
    // out past 0 or 1. No engine calls: the unit tests run it.
    public static (float u, float v) Level(float u, float v, float turn, float aspect) =>
        Turned(u, v, MathF.Cos(turn * MathF.PI / 180f), MathF.Sin(turn * MathF.PI / 180f), aspect);

    // The point of the texture that Level puts at (u, v).
    public static (float u, float v) Unlevel(float u, float v, float turn, float aspect) => Level(u, v, -turn, aspect);

    private static (float u, float v) Turned(float u, float v, float cos, float sin, float aspect)
    {
        float x = (u - 0.5f) * aspect, y = v - 0.5f;
        return ((x * cos + y * sin) / aspect + 0.5f, y * cos - x * sin + 0.5f);
    }

    private static Body Measure(Texture texture, float turn, float aspect)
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
            return BodyIn(copy.GetPixels32(), width, height, turn, aspect);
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

    // The body is measured where its pixels are once levelled (Level): each pixel by its
    // middle, the bounds then let out by the half pixel either side of that.
    private static Body BodyIn(Color32[] pixels, int width, int height, float turn, float aspect)
    {
        float cos = MathF.Cos(turn * MathF.PI / 180f), sin = MathF.Sin(turn * MathF.PI / 180f);
        float minX = float.MaxValue, maxX = float.MinValue, minY = float.MaxValue, maxY = float.MinValue;
        double sumX = 0d, sumY = 0d;
        int count = 0;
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
                // Row 0 is the bottom of the texture.
                (float u, float v) = Turned((x + 0.5f) / width, (y + 0.5f) / height, cos, sin, aspect);
                count++;
                sumX += u;
                sumY += v;
                if (u < minX)
                    minX = u;
                if (u > maxX)
                    maxX = u;
                if (v < minY)
                    minY = v;
                if (v > maxY)
                    maxY = v;
            }
        }
        if (count == 0)
            return default;
        minX -= 0.5f / width;
        maxX += 0.5f / width;
        minY -= 0.5f / height;
        maxY += 0.5f / height;
        // The centre of the levelled body, held inside the quad, as a point of the texture.
        float room = Room(aspect, 1f, turn);
        (float centreU, float centreV) = Turned(
            Centre(minX, maxX, (float)(sumX / count), room), Centre(minY, maxY, (float)(sumY / count), room), cos, -sin, aspect);
        return new Body(maxX - minX, maxY - minY, count / (float)(width * height),
            ToyOutline.Measure(luma, alpha, width, height), new Vector2(centreU, centreV));
    }
}

using System;
using UnityEngine;
using Xunit;

namespace PlushToys.Tests;

// ToyFit.Factor is the arithmetic that evens out toy sizes and ToyFit.Centre the arithmetic
// that picks the point of a texture drawn at the middle of its quad, both with no engine
// calls. The bodies below are the measured shares of real textures (bounds width, bounds
// height, filled area; or, along one axis, the bounds' edges and the centre of mass).
// Loading ToyFit loads the game's assemblies, hence the trait (see the Tests csproj).
[Trait("Needs", "GameAssemblies")]
public class ToyFitTests
{
    private const float Close = 0.005f;

    // The body's size as the fit evens it out: the geometric mean of its longer side and the
    // side of a square of its area, on a square quad.
    private static float SizeAfter(float width, float height, float filled)
    {
        float factor = ToyFit.Factor(width, height, filled, 1f, 1f);
        return factor * MathF.Sqrt(Math.Max(width, height) * MathF.Sqrt(filled));
    }

    [Theory]
    [InlineData(0.562f, 0.656f, 0.1908f)] // thrumbo: small in its texture
    [InlineData(0.906f, 0.625f, 0.4189f)] // guinea pig: fills it
    [InlineData(0.609f, 0.375f, 0.1404f)] // hare
    [InlineData(0.953f, 0.953f, 0.6575f)] // centurion: a block
    public void DifferentBodies_ComeOutOneSize(float width, float height, float filled)
    {
        Assert.InRange(SizeAfter(width, height, filled), ToyFit.TypicalFill - Close, ToyFit.TypicalFill + Close);
    }

    [Fact]
    public void PaddedArt_IsEnlarged_AndFullArt_IsShrunk()
    {
        Assert.InRange(ToyFit.Factor(0.562f, 0.656f, 0.1908f, 1f, 1f), 1.25f, 1.33f);
        Assert.InRange(ToyFit.Factor(0.906f, 0.625f, 0.4189f, 1f, 1f), 0.87f, 0.93f);
    }

    // A sliver of a body would run long if only the mean were held; its length is capped.
    [Fact]
    public void ASliver_IsHeldToTheLongestLength()
    {
        float factor = ToyFit.Factor(1f, 0.05f, 0.04f, 1f, 1f);
        Assert.InRange(factor * 1f, ToyFit.MaxLength - Close, ToyFit.MaxLength + Close);
    }

    [Fact]
    public void ASpeck_IsNotEnlargedWithoutLimit()
    {
        Assert.Equal(ToyFit.MaxFactor, ToyFit.Factor(0.02f, 0.02f, 0.0003f, 1f, 1f));
    }

    // The fit is the same whatever unit the quad's proportions are given in, and a body
    // that spans the short side of an oblong quad is measured against the long one.
    [Fact]
    public void TheQuadsProportionsCount_NotItsScale()
    {
        float small = ToyFit.Factor(0.8f, 0.9f, 0.5f, 2f, 1f);
        float large = ToyFit.Factor(0.8f, 0.9f, 0.5f, 6f, 3f);
        Assert.Equal(small, large, 4);
        // Length 0.8 of the long side; area 0.5 of a quad half as tall as it is long.
        float expected = ToyFit.TypicalFill / MathF.Sqrt(0.8f * MathF.Sqrt(0.5f * 0.5f));
        Assert.Equal(expected, small, 4);
    }

    [Theory]
    [InlineData(0f, 0f, 0f, 1f, 1f)]     // nothing opaque, or the readback failed
    [InlineData(0.5f, 0.5f, 0.2f, 0f, 0f)] // no draw size
    public void ArtThatCannotBeMeasured_IsLeftAtItsTexturesSize(float width, float height, float filled, float quadWidth, float quadHeight)
    {
        Assert.Equal(1f, ToyFit.Factor(width, height, filled, quadWidth, quadHeight));
    }

    // A body that is centred in its texture, with its mass in the middle too, is already where
    // the quad's middle is.
    [Fact]
    public void ACentredBody_StaysAtTheMiddle()
    {
        Assert.Equal(0.5f, ToyFit.Centre(0.2f, 0.8f, 0.5f), 4);
    }

    // The point drawn at the middle is midway between the bounds' centre and the mass, for
    // real art (UV, v up; measured at full size outside the game).
    [Theory]
    [InlineData(0.332f, 0.988f, 0.598f, 0.629f)] // thrumbo, vertical: sits high
    [InlineData(0.301f, 0.918f, 0.543f, 0.576f)] // alpaca, vertical
    [InlineData(0.005f, 0.708f, 0.389f, 0.373f)] // revenant's body art, vertical: sits low
    [InlineData(0.211f, 0.945f, 0.446f, 0.512f)] // gazelle, vertical: its horns pull the bounds up, the mass is low
    public void RealArt_ComesToTheMeasuredCentre(float min, float max, float mass, float expected)
    {
        Assert.InRange(ToyFit.Centre(min, max, mass), expected - 0.002f, expected + 0.002f);
    }

    // A body that fills its texture's width can move only as far as the margin it has: the
    // unclamped midpoint of the sea lion would be 0.577.
    [Fact]
    public void ABodyThatFillsTheFrame_IsHeldWhereItsBoundsStayInside()
    {
        Assert.InRange(ToyFit.Centre(0.008f, 0.992f, 0.654f), 0.508f - 0.002f, 0.508f + 0.002f);
    }

    // Whatever the mass, moving the returned point to the middle keeps the bounds inside the
    // texture's frame.
    [Theory]
    [InlineData(0.008f, 0.992f, 0.654f)]
    [InlineData(0.008f, 0.992f, 0.1f)]
    [InlineData(0f, 1f, 0.9f)]
    [InlineData(0.05f, 0.95f, 0.3f)]
    [InlineData(0.6f, 1f, 0.5f)]
    [InlineData(0f, 0.4f, 0.9f)]
    [InlineData(0.3f, 0.5f, 0.0f)]
    [InlineData(0.332f, 0.988f, 0.998f)]
    public void TheBoundsStayInsideTheFrame_OnceTheCentreIsAtTheMiddle(float min, float max, float mass)
    {
        float shift = ToyFit.Centre(min, max, mass) - 0.5f;
        Assert.InRange(min - shift, -0.0001f, 1.0001f);
        Assert.InRange(max - shift, -0.0001f, 1.0001f);
    }

    // Where nothing holds it back, the point lies between the bounds' centre and the mass.
    [Theory]
    [InlineData(0.4f, 0.6f, 0.55f)]
    [InlineData(0.4f, 0.6f, 0.45f)]
    [InlineData(0.3f, 0.7f, 0.65f)]
    [InlineData(0.3f, 0.7f, 0.35f)]
    [InlineData(0.35f, 0.65f, 0.5f)]
    public void TheCentre_LiesBetweenTheBoundsCentreAndTheMass(float min, float max, float mass)
    {
        float boundsCentre = (min + max) / 2f;
        float centre = ToyFit.Centre(min, max, mass);
        Assert.InRange(centre, Math.Min(boundsCentre, mass) - 0.0001f, Math.Max(boundsCentre, mass) + 0.0001f);
    }

    // Art with no body to place (nothing opaque, or a bound with no extent) is left at the
    // middle of its texture.
    [Theory]
    [InlineData(0f, 0f, 0f)]
    [InlineData(0.5f, 0.5f, 0.5f)]
    [InlineData(0.7f, 0.3f, 0.9f)]
    public void ArtWithNoExtent_IsLeftAtTheMiddle(float min, float max, float mass)
    {
        Assert.Equal(0.5f, ToyFit.Centre(min, max, mass));
    }

    // A face that is not turned needs no room, and neither does a quad with no size to take
    // proportions from.
    [Theory]
    [InlineData(1f, 1f, 0f)]
    [InlineData(2f, 1f, 0f)]
    [InlineData(1f, 3f, 0f)]
    [InlineData(0f, 0f, 25f)]
    [InlineData(1f, 0f, 25f)]
    public void NoTurnOrNoQuad_NeedsNoRoom(float width, float height, float turn)
    {
        Assert.Equal(1f, ToyFit.Room(width, height, turn));
    }

    // A square turned either way reaches past its sides by the sum of the cosine and sine.
    [Theory]
    [InlineData(25f)]
    [InlineData(-25f)]
    public void ASquareQuad_NeedsTheCosinePlusTheSine(float turn)
    {
        float expected = MathF.Cos(25f * MathF.PI / 180f) + MathF.Sin(25f * MathF.PI / 180f);
        Assert.Equal(expected, ToyFit.Room(1f, 1f, turn), 5);
        Assert.InRange(ToyFit.Room(1f, 1f, turn), 1.328f, 1.330f);
    }

    // On an oblong quad the two axes need different room, and the quad takes the larger.
    [Fact]
    public void AnOblongQuad_TakesTheLargerOfItsTwoRatios()
    {
        float cos = MathF.Cos(25f * MathF.PI / 180f), sin = MathF.Sin(25f * MathF.PI / 180f);
        float across = (2f * cos + 1f * sin) / 2f, up = (2f * sin + 1f * cos) / 1f;
        Assert.Equal(Math.Max(across, up), ToyFit.Room(2f, 1f, 25f), 5);
        Assert.Equal(Math.Max(across, up), ToyFit.Room(1f, 2f, 25f), 5);
    }

    // The room holds the turned art whole: no corner leaves the enlarged quad.
    [Theory]
    [InlineData(1f, 1f, 25f)]
    [InlineData(2f, 1f, 25f)]
    [InlineData(1f, 2f, 25f)]
    [InlineData(1.5f, 1f, -40f)]
    [InlineData(1f, 1f, 90f)]
    [InlineData(3f, 1f, 60f)]
    public void EveryTurnedCorner_StaysOnTheQuad(float width, float height, float turn)
    {
        float room = ToyFit.Room(width, height, turn);
        float cos = MathF.Cos(turn * MathF.PI / 180f), sin = MathF.Sin(turn * MathF.PI / 180f);
        foreach (float x in new[] { -width / 2f, width / 2f })
        {
            foreach (float y in new[] { -height / 2f, height / 2f })
            {
                Assert.InRange(MathF.Abs(x * cos - y * sin), 0f, room * width / 2f + 0.0001f);
                Assert.InRange(MathF.Abs(x * sin + y * cos), 0f, room * height / 2f + 0.0001f);
            }
        }
    }

    // Art that leans 25 degrees has its head towards the lower left; levelled, that point is
    // due west of the middle.
    [Fact]
    public void Level_TurnsALeaningHeadDueWest()
    {
        const float r = 0.4f;
        float direction = (180f + 25f) * MathF.PI / 180f;
        (float u, float v) = ToyFit.Level(0.5f + r * MathF.Cos(direction), 0.5f + r * MathF.Sin(direction), 25f, 1f);
        Assert.Equal(0.5f - r, u, 5);
        Assert.Equal(0.5f, v, 5);
    }

    [Fact]
    public void Level_WithNoTurn_MovesNothing()
    {
        (float u, float v) = ToyFit.Level(0.1f, 0.8f, 0f, 2f);
        Assert.Equal(0.1f, u, 5);
        Assert.Equal(0.8f, v, 5);
    }

    // The centre is measured on the levelled body and handed back in the texture's own UV.
    [Theory]
    [InlineData(1f)]
    [InlineData(2f)]
    [InlineData(0.5f)]
    public void Unlevel_UndoesLevel(float aspect)
    {
        foreach ((float u, float v) in new[] { (0.1f, 0.2f), (0.9f, 0.3f), (0.5f, 0.5f), (0f, 1f) })
        {
            (float levelU, float levelV) = ToyFit.Level(u, v, 25f, aspect);
            (float backU, float backV) = ToyFit.Unlevel(levelU, levelV, 25f, aspect);
            Assert.InRange(backU, u - 0.00001f, u + 0.00001f);
            Assert.InRange(backV, v - 0.00001f, v + 0.00001f);
        }
    }

    // The turn is of the quad, not of the UV: distances from the middle are kept as measured
    // on the quad, where an oblong one stretches u.
    [Theory]
    [InlineData(1f)]
    [InlineData(2f)]
    [InlineData(0.5f)]
    public void Level_KeepsDistancesOnTheQuad(float aspect)
    {
        (float u, float v) = ToyFit.Level(0.8f, 0.7f, 25f, aspect);
        float before = MathF.Sqrt(MathF.Pow(0.3f * aspect, 2f) + MathF.Pow(0.2f, 2f));
        float after = MathF.Sqrt(MathF.Pow((u - 0.5f) * aspect, 2f) + MathF.Pow(v - 0.5f, 2f));
        Assert.Equal(before, after, 5);
    }

    // A levelled body can be wider than its texture; on a quad with room for it, the centre
    // is still held where the bounds stay inside.
    [Theory]
    [InlineData(-0.01f, 1.01f, 0.5f)]
    [InlineData(-0.01f, 1.01f, 0f)]
    [InlineData(-0.01f, 1.01f, 1f)]
    public void ABodyWiderThanItsTexture_IsHeldInsideTheRoom(float min, float max, float mass)
    {
        const float room = 1.329f;
        float centre = ToyFit.Centre(min, max, mass, room);
        Assert.InRange(max - centre, 0f, room / 2f + 0.0001f);
        Assert.InRange(centre - min, 0f, room / 2f + 0.0001f);
    }

    // Bounds too long for the room cannot be held inside it, so they are centred.
    [Fact]
    public void ABodyLongerThanTheRoom_IsCentredOnItsBounds()
    {
        Assert.Equal(0.25f, ToyFit.Centre(-0.5f, 1f, 0.9f, 1.329f), 5);
    }

    // Mirrors PLT_ToyUv in 1.7/Shaders/PLT_ToyInk.glsl with no ink: the quad's UV in, the
    // art's UV out, v running down in both.
    private static (float u, float v) ShaderUv(float u, float v, Vector4 centre, Vector4 turn)
    {
        float x = (u - 0.5f) * turn.w, y = v - 0.5f;
        float turnedX = (x * turn.x + y * turn.y) * turn.z;
        float turnedY = (y * turn.x - x * turn.y) * turn.z;
        return (turnedX * (1f / turn.w) + centre.x, turnedY + centre.y);
    }

    // What the shader samples at a point of the quad is what ToyFit says is drawn there. The
    // quad is room times the art, so a point of the quad is that much further out on the art.
    [Theory]
    [InlineData(1f, 1f)]
    [InlineData(2f, 1f)]
    [InlineData(1f, 2f)]
    public void TheShadersTurn_SamplesWhereToyFitPutsTheArt(float width, float height)
    {
        var artSize = new Vector2(width, height);
        Vector4 turn = ToyGraphics.ShaderTurn(artSize, 25f);
        float room = ToyFit.Room(width, height, 25f);
        var centre = new Vector4(0.5f, 0.5f, 0f, 0f);
        foreach ((float qx, float qy) in new[] { (0.5f, 0.5f), (0.2f, 0.5f), (0.8f, 0.5f), (0.5f, 0.9f), (0.3f, 0.2f), (0.9f, 0.7f) })
        {
            (float u, float vDown) = ShaderUv(qx, 1f - qy, centre, turn);
            (float wantU, float wantV) = ToyFit.Unlevel(
                0.5f + (qx - 0.5f) * room, 0.5f + (qy - 0.5f) * room, 25f, width / height);
            Assert.InRange(u, wantU - 0.0001f, wantU + 0.0001f);
            Assert.InRange(1f - vDown, wantV - 0.0001f, wantV + 0.0001f);
        }
    }
}

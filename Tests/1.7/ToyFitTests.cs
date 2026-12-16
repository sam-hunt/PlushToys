using System;
using Xunit;

namespace PlushToys.Tests;

// ToyFit.Factor is the arithmetic that evens out toy sizes, with no engine calls. The bodies
// below are the measured shares of real textures (bounds width, bounds height, filled area).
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
}

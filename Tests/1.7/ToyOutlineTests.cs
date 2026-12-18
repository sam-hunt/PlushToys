using System;
using Xunit;

namespace PlushToys.Tests;

// ToyOutline is the measurement of an art's dark outline and the arithmetic that tops it up to
// the one every toy carries, with no engine calls. The samples below are synthetic: a light
// rectangle inside a dark border, on a transparent ground.
public class ToyOutlineTests
{
    private const float Close = 0.001f;
    private const byte Light = 230;
    private const byte Dark = 10;

    // A width by height sample with an opaque rectangle from (x0, y0) up to but not including
    // (x1, y1), whose fill is `fill` and whose border is `ink` luma, kx pixels thick on its
    // left and right and ky on its top and bottom.
    private static (byte[] luma, byte[] alpha) Sample(int width, int height, int x0, int y0, int x1, int y1,
        int kx, int ky, byte fill = Light, byte ink = Dark)
    {
        var luma = new byte[width * height];
        var alpha = new byte[width * height];
        Array.Fill(luma, (byte)255);
        for (int y = y0; y < y1; y++)
        {
            for (int x = x0; x < x1; x++)
            {
                bool border = x - x0 < kx || x1 - 1 - x < kx || y - y0 < ky || y1 - 1 - y < ky;
                luma[y * width + x] = border ? ink : fill;
                alpha[y * width + x] = 255;
            }
        }
        return (luma, alpha);
    }

    private static float Measure((byte[] luma, byte[] alpha) sample, int width, int height) =>
        ToyOutline.Measure(sample.luma, sample.alpha, width, height);

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(4)]
    public void AnOutline_IsMeasuredInPixelsOverTheSampleSize(int k)
    {
        var sample = Sample(64, 64, 8, 10, 56, 54, k, k);
        Assert.InRange(Measure(sample, 64, 64), k / 64f - Close, k / 64f + Close);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(3)]
    public void ABodyOnTheBorder_IsMeasuredTheSame(int k)
    {
        var sample = Sample(64, 64, 0, 0, 64, 64, k, k);
        Assert.InRange(Measure(sample, 64, 64), k / 64f - Close, k / 64f + Close);
    }

    [Fact]
    public void AnOblongSample_IsDividedByItsLongerSide()
    {
        var sample = Sample(96, 48, 6, 6, 90, 42, 2, 2);
        Assert.InRange(Measure(sample, 96, 48), 2 / 96f - Close, 2 / 96f + Close);
    }

    [Fact]
    public void ADarkBody_HasNoOutlineToTellFromItsFill()
    {
        var sample = Sample(64, 64, 8, 8, 56, 56, 2, 2, fill: 40, ink: Dark);
        Assert.Equal(0f, Measure(sample, 64, 64));
    }

    [Fact]
    public void AnEmptySample_HasNoOutline()
    {
        var sample = Sample(32, 32, 0, 0, 0, 0, 1, 1);
        Assert.Equal(0f, Measure(sample, 32, 32));
    }

    [Fact]
    public void AnOutlineTwoPixelsOnTwoSidesAndOneOnTheOthers_ComesOutBetween()
    {
        var sample = Sample(64, 64, 8, 20, 56, 44, 2, 1);
        float measured = Measure(sample, 64, 64);
        Assert.InRange(measured, 1 / 64f + 0.0001f, 2 / 64f - 0.0001f);
    }

    [Fact]
    public void InkWidth_IsNothing_WhereTheArtsOwnOutlineIsEnough()
    {
        Assert.Equal(0f, ToyOutline.InkWidth(ToyOutline.Target));
        Assert.Equal(0f, ToyOutline.InkWidth(ToyOutline.Target * 2f));
    }

    [Fact]
    public void InkWidth_IsTheWholeTarget_ForArtWithNoOutline()
    {
        Assert.Equal(ToyOutline.Target, ToyOutline.InkWidth(0f));
    }

    // What is seen is the rim outside plus the larger of the art's own outline and the part of
    // the width drawn inward over it.
    [Fact]
    public void InkWidth_BringsTheOutlineSeenToTheTarget()
    {
        for (int i = 1; i < 100; i++)
        {
            float own = ToyOutline.Target * i / 100f;
            float width = ToyOutline.InkWidth(own);
            float seen = ToyOutline.RimOut * width + Math.Max(own, (1f - ToyOutline.RimOut) * width);
            Assert.Equal(ToyOutline.Target, seen, 5);
        }
    }

    [Fact]
    public void OwnOnToy_ScalesAMeasuredOutlineWithTheDrawing()
    {
        Assert.Equal(0.02f, ToyOutline.OwnOnToy(0.02f, 0.6f, 4f, 0.6f), 5);
        Assert.Equal(0.01f, ToyOutline.OwnOnToy(0.02f, 0.3f, 4f, 0.6f), 5);
        Assert.Equal(0.03f, ToyOutline.OwnOnToy(0.02f, 0.9f, 0.1f, 0.6f), 5);
    }

    // Art with no measured outline is taken to carry the target at its authored size, so it
    // loses the share it is shrunk by and gains nothing when it is enlarged.
    [Fact]
    public void OwnOnToy_AssumesTheTargetAtTheAuthoredSize_ForArtThatWasNotMeasured()
    {
        Assert.Equal(ToyOutline.Target, ToyOutline.OwnOnToy(0f, 0.6f, 0.6f, 0.6f), 6);
        Assert.Equal(ToyOutline.Target, ToyOutline.OwnOnToy(0f, 0.9f, 0.6f, 0.6f), 6);
        Assert.Equal(ToyOutline.Target * 0.25f, ToyOutline.OwnOnToy(0f, 0.6f, 2.4f, 0.6f), 6);
    }

    [Fact]
    public void OwnOnToy_AssumesTheTarget_ForArtWithNoAuthoredSize()
    {
        Assert.Equal(ToyOutline.Target, ToyOutline.OwnOnToy(0f, 0.6f, 0f, 0.6f));
    }

    [Fact]
    public void Strength_IsFullAtTheTargetAndFadesWithTheWidth()
    {
        Assert.Equal(0f, ToyOutline.Strength(0f));
        Assert.Equal(1f, ToyOutline.Strength(ToyOutline.Target));
        float last = 0f;
        for (int i = 0; i <= 100; i++)
        {
            float strength = ToyOutline.Strength(ToyOutline.Target * i / 100f);
            Assert.InRange(strength, last, 1f);
            last = strength;
        }
    }
}

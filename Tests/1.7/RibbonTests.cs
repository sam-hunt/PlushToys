using System;
using System.Buffers.Binary;
using System.IO;
using Xunit;

namespace PlushToys.Tests;

// The ribbon's texture is named by a path in code (ToyRibbon.TexPath), which only fails in
// the running game, and is swapped for commissioned art by replacing the file. These hold
// what the code assumes of whatever file is there.
public class RibbonTests
{
    private static string FindRepoRoot()
    {
        for (var dir = new DirectoryInfo(AppDomain.CurrentDomain.BaseDirectory); dir != null; dir = dir.Parent)
        {
            if (File.Exists(Path.Combine(dir.FullName, "PlushToys.sln")))
                return dir.FullName;
        }
        throw new InvalidOperationException("PlushToys.sln not found above the test output folder");
    }

    private static string TexturePath() =>
        Path.Combine(FindRepoRoot(), "Textures", Path.Combine(ToyRibbon.TexPath.Split('/')) + ".png");

    [Fact]
    public void TheTexture_IsWhereTheCodeLooks()
    {
        Assert.True(File.Exists(TexturePath()), TexturePath() + " is missing");
    }

    // The ribbon is drawn on a square quad (ToyRibbon.Share on both sides) and multiplied by
    // its colour, so the art must be square and carry its own alpha: PNG colour type 6.
    [Fact]
    public void TheTexture_IsSquareWithAlpha()
    {
        byte[] png = File.ReadAllBytes(TexturePath());
        // The IHDR chunk follows the 8 byte signature: length, "IHDR", width, height, bit
        // depth, colour type.
        Assert.True(png.Length > 26, "not a PNG");
        uint width = BinaryPrimitives.ReadUInt32BigEndian(png.AsSpan(16, 4));
        uint height = BinaryPrimitives.ReadUInt32BigEndian(png.AsSpan(20, 4));
        Assert.Equal(width, height);
        Assert.Equal(6, png[25]);
    }
}

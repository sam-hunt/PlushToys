using System.Collections.Generic;
using Xunit;

namespace PlushToys.Tests;

// How many times a toy's name is rolled (ToyNames.FirstUnused): until one is free, and no more
// than ToyNames.Rolls times, so a namer whose every name a pawn already has still names the
// toy and never reaches vanilla's error. Pure logic over strings; loading ToyNames loads the
// game's assemblies, hence the trait (see the Tests csproj).
[Trait("Needs", "GameAssemblies")]
public class ToyNamesTests
{
    private static System.Func<string> Rolling(IReadOnlyList<string> names, List<string> rolled) =>
        () =>
        {
            string name = names[rolled.Count % names.Count];
            rolled.Add(name);
            return name;
        };

    [Fact]
    public void FirstUnused_TakesTheFirstRollWithNoTestOfUse()
    {
        var rolled = new List<string>();
        Assert.Equal("Bella", ToyNames.FirstUnused(Rolling(new[] { "Bella", "Rex" }, rolled), null));
        Assert.Single(rolled);
    }

    [Fact]
    public void FirstUnused_RollsPastNamesInUse()
    {
        var rolled = new List<string>();
        string name = ToyNames.FirstUnused(Rolling(new[] { "Bella", "Rex", "Pip" }, rolled), n => n != "Pip");
        Assert.Equal("Pip", name);
        Assert.Equal(3, rolled.Count);
    }

    // The namer of one name, which a pawn has: the name is kept after the last roll.
    [Fact]
    public void FirstUnused_KeepsANameInUseOnceTheRollsRunOut()
    {
        var rolled = new List<string>();
        Assert.Equal("Fenrir", ToyNames.FirstUnused(Rolling(new[] { "Fenrir" }, rolled), n => true));
        Assert.Equal(ToyNames.Rolls, rolled.Count);
    }
}

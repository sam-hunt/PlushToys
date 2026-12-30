using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using Xunit;

namespace PlushToys.Tests;

// What the settings window needs of the defs and of the Keyed file, neither of which a build
// or a boot fails on. The settings find the def fields they override at startup
// (PlushToysSettings.Effects.cs and PlushToysSettings.Crafting.cs): a missing field makes its
// row vanish with only a log warning. A Tunable builds its label and tooltip keys from the name it is made with, and a
// missing key shows as the raw key in the window.
public class SettingsTargetTests
{
    private static readonly string RepoRoot = FindRepoRoot();

    private static string FindRepoRoot()
    {
        for (var dir = new DirectoryInfo(AppDomain.CurrentDomain.BaseDirectory); dir != null; dir = dir.Parent)
        {
            if (File.Exists(Path.Combine(dir.FullName, "PlushToys.sln")))
                return dir.FullName;
        }
        throw new InvalidOperationException("PlushToys.sln not found above the test output folder");
    }

    private static string RepoPath(params string[] parts) => Path.Combine(parts.Prepend(RepoRoot).ToArray());

    private static XElement Def(string folder, string file, string type, string defName) =>
        XDocument.Load(RepoPath("1.7", "Defs", folder, file)).Root!.Elements(type)
            .Single(d => (string)d.Element("defName") == defName);

    private static XElement ToyDef() => Def("ThingDefs", "PlushToy.xml", "ThingDef", "PLT_PlushToy");

    [Theory]
    [InlineData("RestRateMultiplier")]
    public void Toy_HasTheStatOffsetItsRowWrites(string stat)
    {
        Assert.NotNull(ToyDef().Element("equippedStatOffsets")?.Element(stat));
    }

    // The work row shows a sixtieth of the stat in steps of five, so the shipped default
    // sits on a step when it is a multiple of 300 inside the row's range.
    [Fact]
    public void Toy_HasTheWorkItsRowWrites_OnAStepOfTheRow()
    {
        int work = (int)ToyDef().Element("statBases")!.Element("WorkToMake")!;
        Assert.InRange(work, 600, 12000);
        Assert.Equal(0, work % 300);
    }

    // The textiles row writes the one Cloth entry of the cost list, in steps of five.
    [Fact]
    public void Toy_HasTheClothCostItsRowWrites_OnAStepOfTheRow()
    {
        int cloth = (int)ToyDef().Element("costList")!.Element("Cloth")!;
        Assert.InRange(cloth, 5, 150);
        Assert.Equal(0, cloth % 5);
    }

    // The cost list is Cloth alone: the generated recipe is built from it, ToyRecipe finds
    // the recipe's ingredient by the cloth it takes, and the toy's market value is its sum.
    [Fact]
    public void Toy_CostListIsClothAlone()
    {
        XElement entry = Assert.Single(ToyDef().Element("costList")!.Elements());
        Assert.Equal("Cloth", entry.Name.LocalName);
    }

    // A new bill takes cloth alone, though the recipe takes any textile (ToyRecipe.cs): the
    // recipeMaker's default filter is what a new bill allows, and what Bill_PlushToy gives a
    // loaded bill whose filter is empty.
    [Fact]
    public void Toy_NewBillsTakeClothAlone()
    {
        XElement filter = ToyDef().Element("recipeMaker")!.Element("defaultIngredientFilter")!;
        XElement thingDefs = Assert.Single(filter.Elements());
        Assert.Equal("thingDefs", thingDefs.Name.LocalName);
        Assert.Equal("Cloth", (string)Assert.Single(thingDefs.Elements("li")));
    }

    [Fact]
    public void BiotechPatch_AddsTheLearningOffsetItsRowWrites()
    {
        const string Target = "/Defs/ThingDef[defName=\"PLT_PlushToy\"]/equippedStatOffsets";
        XElement add = XDocument.Load(RepoPath("1.7", "Mods", "Biotech", "Patches", "PlushToy.xml")).Root!
            .Elements("Operation")
            .Single(o => (string)o.Attribute("Class") == "PatchOperationAdd" && (string)o.Element("xpath") == Target);
        Assert.NotNull(add.Element("value")!.Element("LearningRateFactor"));
    }

    [Fact]
    public void HoldingHediff_HasTheManipulationFactorItsRowWrites()
    {
        XElement hediff = Def("HediffDefs", "HoldingToy.xml", "HediffDef", "PLT_HoldingToy");
        Assert.Contains(
            hediff.Element("stages")!.Elements("li").SelectMany(s => s.Element("capMods")?.Elements("li") ?? []),
            m => (string)m.Element("capacity") == "Manipulation" && m.Element("postFactor") != null);
    }

    // The three mood rows write the first three stages: a baby's, a child's and an adult's.
    [Fact]
    public void HoldingThought_HasTheThreeStagesTheMoodRowsWrite()
    {
        XElement thought = Def("ThoughtDefs", "HoldingToyMood.xml", "ThoughtDef", "PLT_HoldingToyMood");
        List<XElement> stages = thought.Element("stages")!.Elements("li").ToList();
        Assert.True(stages.Count >= 3, $"{stages.Count} stages");
        Assert.All(stages, stage => Assert.NotNull(stage.Element("baseMoodEffect")));
    }

    [Fact]
    public void EverySettingsRow_HasItsEnglishKeys()
    {
        HashSet<string> keyed = XDocument.Load(RepoPath("1.7", "Languages", "English", "Keyed", "PlushToys.xml"))
            .Root!.Elements().Select(e => e.Name.LocalName).ToHashSet();

        var rows = new List<string>();
        foreach (string file in Directory.EnumerateFiles(RepoPath("Source", "1.7", "Settings"), "*.cs"))
        {
            string code = string.Join("\n", File.ReadLines(file).Where(line => !line.TrimStart().StartsWith("//")));
            rows.AddRange(Regex.Matches(code, @"Tunable\s+\w+\s*=\s*new\(""(\w+)""").Select(m => m.Groups[1].Value));
        }
        Assert.True(rows.Count >= 15, $"found {rows.Count} Tunable rows");

        IEnumerable<string> wanted = rows.Append("SectionHolding").Append("SectionCrafting")
            .SelectMany(key => new[] { "PLT_" + key, "PLT_" + key + "Desc" });
        Assert.DoesNotContain(wanted, key => !keyed.Contains(key));
    }
}

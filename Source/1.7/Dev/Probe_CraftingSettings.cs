#if PLT_VISUAL_PROBE
using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;

namespace PlushToys;

// Probe check for the settings rows for what a toy takes to make
// (Settings/PlushToysSettings.Crafting.cs). Compiled only with -p:VisualProbe=true; VisualProbe
// calls it and logs the verdict. It makes one loose toy, never spawned, and destroys it.
//
// What Check proves:
//   - With both rows unset the toy's recipe takes the def's WorkToMake and as many textiles,
//     counted as cloth, as its cost list has cloth.
//   - With values below the defaults and Apply run, the recipe's work and cloth and the def's
//     cost list follow, and the def's market value is the cloth's plus the work's share.
//   - A toy made before the rows changed, and asked for both stats before, loses market
//     value with them and takes the new work.
//   - Putting the rows back leaves the three fields bit for bit as an unset row does.
//
// Engine facts relied on (1.7.5041 rev1065, decompile-verified):
//   - RecipeDef.WorkAmountForStuff, for a recipe with no work amount of its own, asks the
//     product def for its WorkToMake on every call.
//   - StatWorker_MarketValue.CalculatedBaseMarketValue, for a def with a cost list, adds each
//     count at the ingredient's BaseMarketValue and 0.0036 of each point of work.
//   - StatWorker.GetValue without cacheStaleAfterTicks reads no cached value of a thing,
//     unless the stat is immutable. MarketValue has stat parts and so is not. WorkToMake is,
//     so a thing's work is kept from the first read until the stat's cache is cleared.
//
// The settings are changed in memory only and put back, never saved. A Tunable keeps its
// value private, so the check writes the field: float.MinValue is the Tunable's "unset",
// which reads as the default.
public static class Probe_CraftingSettings
{
    private const float Unset = float.MinValue;
    private const float Close = 0.01f;
    private const float SetWork = 3000f;
    private const int SetCloth = 20;

    private static readonly AccessTools.FieldRef<Tunable, float> Value =
        AccessTools.FieldRefAccess<Tunable, float>("value");

    public static string Check(Map map)
    {
        var problems = new List<string>();
        var notes = new List<string>();
        PlushToysSettings settings = PlushToysMod.Settings;
        if (!settings.WorkTunable || !settings.ClothTunable)
            return "FAIL a crafting row has no def field to write";

        ThingDef toyDef = PLT_DefOf.PLT_PlushToy;
        RecipeDef recipe = DefDatabase<RecipeDef>.GetNamedSilentFail("Make_PLT_PlushToy")
            ?? DefDatabase<RecipeDef>.AllDefsListForReading.FirstOrDefault(r => r.ProducedThingDef == toyDef);
        if (recipe == null)
            return "FAIL no recipe makes the toy";
        IngredientCount ingredient = recipe.ingredients.Find(i => i.filter.Allows(ThingDefOf.Cloth));
        if (ingredient == null)
            return "FAIL the toy's recipe has no ingredient that cloth can be";
        StatModifier work = toyDef.statBases.Find(m => m.stat == StatDefOf.WorkToMake);
        ThingDefCountClass cloth = toyDef.costList.Find(c => c.thingDef == ThingDefOf.Cloth);

        Tunable[] rows = { settings.toyWork, settings.toyCloth };
        float[] was = rows.Select(row => Value(row)).ToArray();
        bool allWereUnset = was.All(v => v == Unset);
        float[] unsetFields = null;
        Thing toy = null;
        try
        {
            foreach (Tunable row in rows)
                Value(row) = Unset;
            settings.Apply();
            unsetFields = DefFields(work, cloth, ingredient);

            toy = ThingMaker.MakeThing(toyDef);
            CompQuality quality = toy.TryGetComp<CompQuality>();
            if (quality == null)
                return "FAIL the toy has no CompQuality";
            quality.SetQuality(QualityCategory.Normal, null);

            // Unset rows.
            float workTotal = recipe.WorkAmountTotal(null);
            int count = ingredient.CountRequiredOfFor(ThingDefOf.Cloth, recipe);
            float value = toy.GetStatValue(StatDefOf.MarketValue);
            float toyWork = toy.GetStatValue(StatDefOf.WorkToMake);
            notes.Add($"unset: work {workTotal:0.####}, cloth {count}, "
                + $"base value {toyDef.BaseMarketValue:0.####}, toy value {value:0.####}, toy work {toyWork:0.####}, "
                + $"WorkToMake immutable {StatDefOf.WorkToMake.immutable}");
            if (Mathf.Abs(toyWork - workTotal) >= Close)
                problems.Add("unset: the toy's work is not the recipe's");
            if (Mathf.Abs(workTotal - toyDef.GetStatValueAbstract(StatDefOf.WorkToMake)) >= Close)
                problems.Add("unset: the recipe's work is not the def's WorkToMake");
            if (count != cloth.count)
                problems.Add("unset: the recipe's cloth is not the cost list's");

            // Both rows below their defaults.
            Value(settings.toyWork) = SetWork;
            Value(settings.toyCloth) = SetCloth;
            settings.Apply();

            float workSet = recipe.WorkAmountTotal(null);
            string shown = SetWork.ToStringWorkAmount();
            int countSet = ingredient.CountRequiredOfFor(ThingDefOf.Cloth, recipe);
            float baseSet = toyDef.BaseMarketValue;
            float valueSet = toy.GetStatValue(StatDefOf.MarketValue);
            float toyWorkSet = toy.GetStatValue(StatDefOf.WorkToMake);
            float expected = SetCloth * ThingDefOf.Cloth.BaseMarketValue + SetWork * 0.0036f;
            notes.Add($"set: work {workSet:0.####} shown as {shown}, cloth {countSet}, cost list {cloth.count}, "
                + $"base value {baseSet:0.####}, toy value {valueSet:0.####}, toy work {toyWorkSet:0.####}");
            if (Mathf.Abs(workSet - SetWork) >= Close)
                problems.Add($"the recipe's work is not {SetWork}");
            if (shown != "50")
                problems.Add("the work is not shown as 50");
            if (countSet != SetCloth)
                problems.Add($"the recipe's cloth is not {SetCloth}");
            if (cloth.count != SetCloth)
                problems.Add($"the cost list's cloth is not {SetCloth}");
            if (Mathf.Abs(baseSet - expected) > Close)
                problems.Add($"the base market value is not {expected:0.####}");
            if (valueSet >= value)
                problems.Add("the toy already made did not lose market value");
            if (Mathf.Abs(toyWorkSet - SetWork) >= Close)
                problems.Add($"the work of the toy already made is not {SetWork}");
        }
        finally
        {
            for (int i = 0; i < rows.Length; i++)
                Value(rows[i]) = was[i];
            settings.Apply();
            toy?.Destroy();
        }

        if (!allWereUnset)
            notes.Add("rows were set before the check, so the def fields are not compared as loaded");
        else
        {
            float[] restored = DefFields(work, cloth, ingredient);
            bool same = restored.Select(BitConverter.SingleToInt32Bits)
                .SequenceEqual(unsetFields.Select(BitConverter.SingleToInt32Bits));
            notes.Add($"def fields restored {same} ({string.Join(", ", restored)})");
            if (!same)
                problems.Add($"the def fields were ({string.Join(", ", unsetFields)}) before the check");
        }
        return (problems.Count == 0 ? "PASS " : "FAIL ") + string.Join("; ", notes)
            + (problems.Count > 0 ? "; problems: " + string.Join("; ", problems) : "");
    }

    // The def fields the rows write: the toy's WorkToMake, its cost list's cloth, then the
    // recipe ingredient's base count.
    private static float[] DefFields(StatModifier work, ThingDefCountClass cloth, IngredientCount ingredient) =>
        new[] { work.value, cloth.count, ingredient.GetBaseCount() };
}
#endif

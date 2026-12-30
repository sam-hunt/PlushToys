using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;

namespace PlushToys;

// What a toy takes to make, as the player tunes it (Design.md sections 10 and 12): the work
// and the textiles, one slider each, in the units the game shows the player. The textiles
// row is counted in cloth, the one entry of the def's cost list, and the recipe takes that
// many of any textiles (ToyRecipe.cs). The rows override
// def fields, as the rows for what a held toy does do, and share their lifecycle
// (PlushToysSettings.Effects.cs, whose LoadDefaultsFromDefs and ApplyToDefs call in here).
//
//   row        def field                                        stored as    shown as
//   toyWork    PLT_PlushToy statBases WorkToMake                work         work / 60, rounded up
//   toyCloth   PLT_PlushToy costList Cloth count, and the       the count    the count
//              base count of the toy recipe's textile ingredient
//
// The work is shown as the game writes a work amount (GenText.ToStringWorkAmount): the toy's
// info card and its bill both show a sixtieth of the stat, rounded up.
//
// What a write reaches (1.7.5041 rev1065, decompile-verified):
//   - The toy's recipe is generated with no work amount of its own, so
//     RecipeDef.WorkAmountForStuff asks the toy def for its WorkToMake on every call, and a
//     def's stat is worked out anew each time (StatWorker.GetValueAbstract). StatWorker
//     rounds a work over 300 to a multiple of five, which every step of the row already is.
//   - A stat asked of a thing is another matter. WorkToMake is a plain stat that nothing
//     modifies, which the game counts as immutable (StatDef.IsImmutable), so StatWorker.GetValue
//     keeps each thing's value for good once it is asked for. A toy's info card asks
//     (StatsReportUtility.StatsToDraw), so a toy that has been looked at would show the old
//     work. A changed work therefore clears the stat's cache (StatWorker.TryClearCache).
//   - RecipeDefGenerator.SetIngredients copied the cost list's count into the recipe's
//     ingredient when the recipe was generated, and nothing copies it again, so the count is
//     written in both places. WorkGiver_DoBill reads the ingredient on every search, so a
//     bill already on a bench follows.
//   - The toy has no market value of its own: StatWorker_MarketValue adds up the cost list at
//     each entry's own value and a share of the work on every call, so a toy's value, toys
//     already made included, follows both rows and is the cloth's whatever textiles went in. The cost list must never be empty, or
//     the value would be worked out from the recipe's ingredients another way, so the cloth
//     row stops above zero.
//   - CostListCalculator caches a def's cost list, which for a thing with no stuff is the
//     def's own entries, so a count written in place needs nothing cleared.
//   - An unfinished toy keeps the work left it was started with and the textiles that went
//     into it (UnfinishedThing), so the rows change the toys started after them.
//
// A field another mod's patch has removed leaves its row out of the window, with the warning
// the other def-backed rows share.
public partial class PlushToysSettings
{
    // Work per unit of the work row, by GenText.ToStringWorkAmount.
    private const float WorkPerShownUnit = 60f;

    // The work a toy takes, stored as the stat and shown in steps of five.
    public readonly Tunable toyWork = new("ToyWork", 10f * WorkPerShownUnit, 200f * WorkPerShownUnit, 5f * WorkPerShownUnit, Work)
    {
        DisplayScale = WorkPerShownUnit,
    };

    // The textiles a toy takes, in steps of five. Never zero (the header says why).
    public readonly Tunable toyCloth = new("ToyCloth", 5f, 150f, 5f, Count);

    // The fields found on the toy def and on its recipe, with each one's value as loaded.
    private StatModifier workStat;
    private ThingDefCountClass clothCost;
    private IngredientCount textileIngredient;
    private float workAsLoaded;
    private int clothCostAsLoaded;
    private float textileIngredientAsLoaded;

    // Whether each row has a field to write, which is whether the window draws it.
    public bool WorkTunable => workStat != null;
    public bool ClothTunable => clothCost != null;

    // Reads the two rows' defaults off the toy def and finds the recipe's ingredient, adding
    // what was not found to missing. Called from LoadDefaultsFromDefs, once for each toy def.
    private void LoadCraftingDefaults(ThingDef toyDef, List<string> missing)
    {
        workStat = toyDef.statBases?.Find(m => m.stat == StatDefOf.WorkToMake);
        if (workStat != null)
            toyWork.DefaultValue = workAsLoaded = workStat.value;
        else
            missing.Add("the toy's WorkToMake");

        // The row needs both fields: a recipe that took one count and a market value that
        // took another would be a toy worth more or less than its count of cloth.
        clothCost = toyDef.costList?.Find(c => c.thingDef == ThingDefOf.Cloth);
        textileIngredient = clothCost == null ? null : ToyRecipe.Material(toyDef, out _);
        if (textileIngredient != null)
        {
            toyCloth.DefaultValue = clothCostAsLoaded = clothCost.count;
            textileIngredientAsLoaded = textileIngredient.GetBaseCount();
        }
        else
        {
            clothCost = null;
            missing.Add("the toy's cloth cost");
        }
    }

    // Writes the two rows onto the toy def and its recipe. Called from ApplyToDefs.
    private void ApplyCraftingToDefs()
    {
        if (workStat != null)
        {
            float work = toyWork.Value == toyWork.DefaultValue ? workAsLoaded : toyWork.Value;
            if (workStat.value != work)
            {
                workStat.value = work;
                StatDefOf.WorkToMake.Worker.TryClearCache();
            }
        }
        if (clothCost != null)
        {
            bool unset = toyCloth.Value == toyCloth.DefaultValue;
            clothCost.count = unset ? clothCostAsLoaded : toyCloth.IntValue;
            textileIngredient.SetBaseCount(unset ? textileIngredientAsLoaded : toyCloth.IntValue);
        }
    }

    private void ExposeCrafting()
    {
        toyWork.ExposeData();
        toyCloth.ExposeData();
    }

    private void ResetCrafting()
    {
        toyWork.Reset();
        toyCloth.Reset();
    }

    // A work row's value as the game writes a work amount: "100".
    private static string Work(float v) => Mathf.CeilToInt(v).ToString();

    // A count: "50".
    private static string Count(float v) => Mathf.RoundToInt(v).ToString();
}

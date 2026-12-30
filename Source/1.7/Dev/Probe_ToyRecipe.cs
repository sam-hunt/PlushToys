#if PLT_VISUAL_PROBE
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;

namespace PlushToys;

// Probe check for what the toy can be made of (Core/ToyRecipe.cs). Compiled only with
// -p:VisualProbe=true; VisualProbe calls it and logs the verdict. It crafts and places
// nothing, and the bills it makes are on no bill stack. That the crafter mixes textiles at a
// bench is proved by Probe_UnfinishedToy.cs ("toy from mixed textiles").
//
// What Check proves:
//   - The toy's recipe has an ingredient that cloth can be, and it is not a fixed one.
//   - That ingredient and the recipe's fixedIngredientFilter allow every textile but human
//     leather, among them cloth, plainleather and sheep wool.
//   - The recipe mixes ingredients and the ingredient is summarised as the Textiles
//     category's label.
//   - A new bill is a Bill_PlushToy that takes cloth alone, takes another leather once its
//     filter allows it, and never takes human leather.
//   - FillEmptyFilter gives an empty bill filter cloth and leaves a filter that allows
//     something as it is.
//   - The toy is not made from stuff.
//
// Engine facts relied on (1.7.5041 rev1065, decompile-verified):
//   - Bill.IsFixedOrAllowedIngredient(ThingDef) takes a def that a fixed ingredient allows,
//     and otherwise one that both the recipe's fixedIngredientFilter and the bill's filter
//     allow, so a bill's filter cannot let in what the recipe leaves out.
//   - ThingFilter.Summary is the customSummary when one is set.
public static class Probe_ToyRecipe
{
    public static string Check()
    {
        var problems = new List<string>();
        var notes = new List<string>();
        ThingDef toyDef = PLT_DefOf.PLT_PlushToy;
        IngredientCount material = ToyRecipe.Material(toyDef, out RecipeDef recipe);
        if (material == null)
            return "FAIL no recipe for the toy has an ingredient that cloth can be";
        ThingDef cloth = ThingDefOf.Cloth;
        ThingDef leather = DefDatabase<ThingDef>.GetNamedSilentFail("Leather_Plain");
        ThingDef wool = DefDatabase<ThingDef>.GetNamedSilentFail("WoolSheep");
        ThingDef humanLeather = ThingDefOf.Human.race.leatherDef;
        if (leather == null || wool == null || humanLeather == null)
            return $"FAIL a def is missing: Leather_Plain {leather != null}, WoolSheep {wool != null}, human leather {humanLeather != null}";

        notes.Add($"{recipe.defName}, ingredient fixed {material.IsFixedIngredient}");
        if (material.IsFixedIngredient)
            problems.Add("the ingredient is a fixed one");

        List<ThingDef> textiles = ThingCategoryDefOf.Textiles.DescendantThingDefs.Where(d => d != humanLeather).Distinct().ToList();
        List<ThingDef> notInIngredient = textiles.Where(d => !material.filter.Allows(d)).ToList();
        List<ThingDef> notInRecipe = textiles.Where(d => !recipe.fixedIngredientFilter.Allows(d)).ToList();
        notes.Add($"{textiles.Count} textiles besides human leather, ingredient allows {textiles.Count - notInIngredient.Count}, "
            + $"the recipe's filter {textiles.Count - notInRecipe.Count}");
        if (notInIngredient.Count > 0)
            problems.Add("the ingredient does not allow " + string.Join(", ", notInIngredient.Select(d => d.defName)));
        if (notInRecipe.Count > 0)
            problems.Add("the recipe's filter does not allow " + string.Join(", ", notInRecipe.Select(d => d.defName)));
        foreach (ThingDef named in new[] { cloth, leather, wool })
        {
            if (!material.filter.Allows(named) || !recipe.fixedIngredientFilter.Allows(named))
                problems.Add($"{named.defName} is not allowed by both filters");
        }
        bool humanInIngredient = material.filter.Allows(humanLeather);
        bool humanInRecipe = recipe.fixedIngredientFilter.Allows(humanLeather);
        notes.Add($"{humanLeather.defName} allowed by the ingredient {humanInIngredient}, by the recipe's filter {humanInRecipe}");
        if (humanInIngredient || humanInRecipe)
            problems.Add("human leather is allowed");

        string summary = material.filter.Summary;
        string label = ThingCategoryDefOf.Textiles.label;
        notes.Add($"mixes {recipe.allowMixingIngredients}, summary '{summary}' (category label '{label}')");
        if (!recipe.allowMixingIngredients)
            problems.Add("the recipe does not mix ingredients");
        if (summary != label)
            problems.Add("the ingredient's summary is not the category's label");

        if (recipe.MakeNewBill() is not Bill_PlushToy bill)
            problems.Add("a new bill is not a Bill_PlushToy");
        else
        {
            string fresh = Allowed(bill);
            bool freshClothOnly = ClothAlone(bill);
            bool takesCloth = bill.IsFixedOrAllowedIngredient(cloth);
            bool leatherBefore = bill.IsFixedOrAllowedIngredient(leather);
            bill.ingredientFilter.SetAllow(leather, true);
            bool leatherAfter = bill.IsFixedOrAllowedIngredient(leather);
            bill.ingredientFilter.SetAllow(humanLeather, true);
            bool takesHuman = bill.IsFixedOrAllowedIngredient(humanLeather);
            notes.Add($"new bill allows {fresh}, takes cloth {takesCloth}, plainleather {leatherBefore} then {leatherAfter} once allowed, "
                + $"human leather once allowed {takesHuman}");
            if (!freshClothOnly)
                problems.Add("a new bill does not allow cloth alone");
            if (!takesCloth || leatherBefore || !leatherAfter || takesHuman)
                problems.Add("a new bill does not take what its filter and the recipe allow");
        }

        if (recipe.MakeNewBill() is Bill_PlushToy emptied && recipe.MakeNewBill() is Bill_PlushToy chosen)
        {
            emptied.ingredientFilter.SetDisallowAll();
            emptied.FillEmptyFilter();
            chosen.ingredientFilter.SetDisallowAll();
            chosen.ingredientFilter.SetAllow(leather, true);
            chosen.FillEmptyFilter();
            bool filled = ClothAlone(emptied);
            bool kept = chosen.ingredientFilter.AllowedDefCount == 1 && chosen.ingredientFilter.Allows(leather);
            notes.Add($"FillEmptyFilter: empty filter gives {Allowed(emptied)}, plainleather filter gives {Allowed(chosen)}");
            if (!filled)
                problems.Add("an empty filter was not filled with cloth alone");
            if (!kept)
                problems.Add("a filter that allowed plainleather was changed");
        }

        notes.Add($"the toy is made from stuff {toyDef.MadeFromStuff}");
        if (toyDef.MadeFromStuff)
            problems.Add("the toy is made from stuff");

        return (problems.Count == 0 ? "PASS " : "FAIL ") + string.Join("; ", notes)
            + (problems.Count > 0 ? "; problems: " + string.Join("; ", problems) : "");
    }

    private static bool ClothAlone(Bill bill) =>
        bill.ingredientFilter.AllowedDefCount == 1 && bill.ingredientFilter.Allows(ThingDefOf.Cloth);

    private static string Allowed(Bill bill) =>
        "[" + string.Join(", ", bill.ingredientFilter.AllowedThingDefs.Select(d => d.defName)) + "]";
}
#endif

using RimWorld;
using Verse;

namespace PlushToys;

// What a toy can be made of: any textile but human leather, mixed freely, while the toy
// itself has no stuff (Design.md section 10).
//
// The toy's recipe is the one the game generates from the def's recipeMaker, and a generated
// recipe can only turn the def's cost list into fixed ingredients, here Cloth and nothing
// else (RecipeDefGenerator.SetIngredients). No def field widens one, so Widen does it on the
// generated recipe at startup: the Cloth ingredient is opened to the Textiles category, which
// holds the leathers and the wools too, and to whatever another mod has put there. The def
// keeps its recipeMaker and its cost list, so the recipe keeps the label and the job string
// the game writes in the player's language.
//
// It is vanilla's patchleather recipe over again (Make_Patchleather): a category for an
// ingredient, a product with no stuff, the ingredients mixed (allowMixingIngredients, so 50
// textiles of any kinds make a toy) and human leather left out, which a toy with no stuff
// would otherwise take with nothing to show for it.
//
// What the widening reaches (1.7.5041 rev1065, decompile-verified):
//   - A product is given a stuff only where its def is made from stuff
//     (GenRecipe.MakeRecipeProducts), and an unfinished thing likewise
//     (Toils_Recipe.MakeUnfinishedThingIfNeeded). The toy and the unfinished toy are not, so
//     whatever goes in, the toy has no stuff: no tint, no name, no stats and no thought from
//     what it was made of.
//   - The toy's market value is worked out from the def's cost list
//     (StatWorker_MarketValue.CalculatedBaseMarketValue), never from what a toy was made of,
//     so every toy is worth its count of cloth and its work.
//   - An ingredient with more than one def allowed is not a fixed one
//     (IngredientCount.IsFixedIngredient), and a thing then has to pass two more filters to
//     be taken for it: the recipe's fixedIngredientFilter and the bill's own filter
//     (Bill.IsFixedOrAllowedIngredient, WorkGiver_DoBill). So the recipe's filter is widened
//     with the ingredient's. A new bill's filter is the recipe's defaultIngredientFilter
//     (the Bill constructor), which the def's recipeMaker names as Cloth alone: a bill takes
//     cloth until the player ticks another textile in its Details window, where vanilla
//     draws the filter for a recipe with an ingredient that is not fixed
//     (Dialog_BillConfig.DoIngredientConfigPane). Bill_PlushToy sees to the bills saved
//     while the recipe's ingredient was a fixed one, whose filters are empty.
//   - A textile counts as one towards the ingredient's count (IngredientValueGetter_Volume),
//     so the count stays the cost list's. A modded textile marked smallVolume would take ten
//     times as many, as it does in every vanilla recipe.
//   - A filter built in code has no category list for ThingFilter.Summary to name, so it
//     would read "usable ingredients" on the toy's info card and in the missing materials
//     message. customSummary is the category's own label, "50x textiles".
//
// Run on every play-data load, before the settings read the recipe (Startup.cs): a reload
// generates the recipe anew.
public static class ToyRecipe
{
    public static void Widen()
    {
        IngredientCount material = Material(PLT_DefOf.PLT_PlushToy, out RecipeDef recipe);
        if (material == null)
            return;

        ThingCategoryDef textiles = ThingCategoryDefOf.Textiles;
        ThingDef humanLeather = ThingDefOf.Human.race?.leatherDef;
        ThingDef[] leftOut = humanLeather == null ? null : new[] { humanLeather };

        material.filter.SetAllow(textiles, allow: true, leftOut);
        material.filter.customSummary = textiles.label;
        recipe.fixedIngredientFilter.SetAllow(textiles, allow: true, leftOut);
        recipe.allowMixingIngredients = true;
    }

    // The ingredient of the recipe that makes the toy which cloth can be, found by what it
    // takes and not by its place on the list, so an ingredient another mod's patch adds is
    // not taken for it. Null when no recipe has one.
    public static IngredientCount Material(ThingDef toyDef, out RecipeDef recipe)
    {
        foreach (RecipeDef candidate in DefDatabase<RecipeDef>.AllDefsListForReading)
        {
            if (candidate.ProducedThingDef != toyDef || candidate.ingredients == null)
                continue;
            IngredientCount found = candidate.ingredients.Find(i => i.filter.Allows(ThingDefOf.Cloth));
            if (found != null)
            {
                recipe = candidate;
                return found;
            }
        }
        recipe = null;
        return null;
    }
}

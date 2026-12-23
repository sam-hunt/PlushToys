using HarmonyLib;
using Verse;
using Verse.AI;

namespace PlushToys.Patches;

// A toy finished at a bench takes the animal and the ribbon colour of the unfinished toy it
// was made from (UnfinishedPlushToy), which is where the player could still change them.
//
// Vanilla hands nothing of an unfinished thing to its product. The finish toil's action
// (Toils_Recipe.FinishRecipeAndStartStoringProduct, 1.7.5041 rev1065) runs in one go:
// CalculateIngredients destroys the unfinished thing through RecipeWorker.ConsumeIngredient,
// GenRecipe.MakeRecipeProducts is drained to a list, and each product passes through
// GenRecipe.PostProcessProduct (private static, returns the Thing; not an iterator, where
// MakeRecipeProducts is). All the while the crafter's current job is the bill job and its
// target B still names the destroyed unfinished thing, which the toil itself reads again
// further down, so the prefix reads the design from there and keeps no state of its own.
//
// A prefix, and one that never skips the original: PostProcessProduct itself sends the letter
// for a masterwork or legendary product (QualityUtility.SendCraftNotification), which names
// the product by its label, so the toy must be the animal that was asked for before the body
// runs. Nothing the body sets (quality, art, style) reads the look or the colour.
//
// The toy has rolled its own look, nickname and ribbon by then (PlushToy.PostMake). SetLook
// keeps that nickname where the new animal is named the same way and rolls it again where
// it is not, as for any change of animal.
//
// Anything else that reaches PostProcessProduct is left alone: a product that is not a toy,
// a crafter with no job or another target B (a mod that makes products outside a bill job),
// and an unfinished toy of vanilla's own class from before this one existed.
[HarmonyPatch(typeof(GenRecipe), "PostProcessProduct")]
public static class GenRecipe_PostProcessProduct_Patch
{
    public static void Prefix(Thing product, Pawn worker)
    {
        if (product is not PlushToy toy)
            return;
        if (worker?.CurJob?.GetTarget(TargetIndex.B).Thing is not UnfinishedPlushToy unfinished)
            return;
        if (unfinished.Look.IsValid)
            toy.SetLook(unfinished.Look);
        toy.SetColor(unfinished.RibbonColor, reportFailure: false);
    }
}

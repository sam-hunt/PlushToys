using HarmonyLib;
using RimWorld;
using Verse;

namespace PlushToys.Patches;

// The toy's recipe makes a Bill_PlushToy, which can name the toy's animal (Design.md section 8).
//
// BillUtility.MakeNewBill (public static extension on RecipeDef, takes the recipe and an
// optional Precept_ThingStyle, returns the Bill; 1.7.5041 rev1065) picks the bill's class
// from the recipe's shape, a Bill_ProductionWithUft for one with an unfinished thing, and no
// def field names a class. It is the one place vanilla constructs a production bill: the
// Add bill menu calls it, and a pasted or loaded bill is built from the class it already
// has. The postfix swaps the result only when it is exactly vanilla's class, so another
// mod's own bill for the recipe is left alone.
[HarmonyPatch(typeof(BillUtility), nameof(BillUtility.MakeNewBill))]
public static class BillUtility_MakeNewBill_Patch
{
    public static void Postfix(RecipeDef recipe, Precept_ThingStyle precept, ref Bill __result)
    {
        if (__result?.GetType() == typeof(Bill_ProductionWithUft) && recipe.ProducedThingDef == PLT_DefOf.PLT_PlushToy)
            __result = new Bill_PlushToy(recipe, precept);
    }
}

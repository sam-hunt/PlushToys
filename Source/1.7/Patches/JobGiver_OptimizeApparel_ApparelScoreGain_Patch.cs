using HarmonyLib;
using RimWorld;
using Verse;

namespace PlushToys.Patches;

// Only children pick a toy up on their own.
//
// Vanilla would send every colonist to storage for one: a toy scores about 1.0 against the
// optimiser's 0.05 threshold (JobGiver_OptimizeApparel, 1.7.5028 rev893). -1000 is the value
// vanilla itself returns for apparel a pawn must not choose. The optimiser takes a worn item
// off only when the outfit policy disallows it, never by score, so this cannot strip a toy an
// adult was told to hold. Babies never run the optimiser. A child's own swap to a fresher toy
// is vanilla scoring and is left alone.
[HarmonyPatch(typeof(JobGiver_OptimizeApparel), nameof(JobGiver_OptimizeApparel.ApparelScoreGain))]
public static class JobGiver_OptimizeApparel_ApparelScoreGain_Patch
{
    public static void Postfix(Pawn pawn, Apparel ap, ref float __result)
    {
        if (ap is PlushToy && !pawn.DevelopmentalStage.Child())
            __result = -1000f;
    }
}

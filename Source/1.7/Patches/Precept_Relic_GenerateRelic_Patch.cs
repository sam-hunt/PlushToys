using System.Collections.Generic;
using HarmonyLib;
using RimWorld;
using Verse;

namespace PlushToys.Patches;

// A plush toy relic takes the look of one of its ideoligion's venerated animals.
//
// Precept_Relic.GenerateRelic (public, no parameters, returns the Thing; 1.7.5028 rev893) makes
// the thing through the normal path, so the toy's own random roll has already run, forces
// Legendary quality and sets StyleSourcePrecept. This postfix re-rolls the look among the kinds
// whose race is one of Ideo.VeneratedAnimals (a list of race ThingDefs), ignoring the category
// settings: a venerated animal in a disabled category still gets its toy. With no venerated
// animal, or none that can be a toy, the first roll stands. Either way the relic loses the
// nickname the roll gave it, for good: the precept's name is the relic's only name.
//
// Ideo and Precept_Relic live in the main assembly, so the patch applies without the DLC, and
// a relic precept only exists with Ideology, so the body never runs without it.
[HarmonyPatch(typeof(Precept_Relic), nameof(Precept_Relic.GenerateRelic))]
public static class Precept_Relic_GenerateRelic_Patch
{
    public static void Postfix(Precept_Relic __instance, Thing __result)
    {
        if (__result is not PlushToy toy)
            return;
        toy.SetNickname(null, typed: true);
        List<ThingDef> venerated = __instance.ideo?.VeneratedAnimals;
        if (venerated.NullOrEmpty())
            return;
        var matching = new List<PawnKindDef>();
        foreach (PawnKindDef kind in ToyPool.AllKinds)
        {
            if (venerated.Contains(kind.race))
                matching.Add(kind);
        }
        if (matching.Count > 0)
            toy.SetLook(ToyPool.RandomLookFor(matching.RandomElement()));
    }
}

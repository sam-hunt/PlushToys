using System.Collections.Generic;
using HarmonyLib;
using RimWorld;
using Verse;

namespace PlushToys.Patches;

// The statue's rebuilt toy gets the look the held toy had.
//
// CompStatue.InitFakePawn (1.7.5028 rev893) makes each worn apparel from its def, so the toy's
// PostMake rolls a random look, adds it to the fake pawn's WornApparel (no Wear, so no
// Notify_Equipped and no Wearer), then calls this empty private instance hook with the fake pawn
// and the saved dictionary. The postfix applies the ToySnapshot to that toy. A statue saved
// without one, or whose animal's mod is gone, keeps the rolled look.
[HarmonyPatch(typeof(CompStatue), "InitFakePawn_HookForMods")]
public static class CompStatue_InitFakePawn_HookForMods_Patch
{
    public static void Postfix(Pawn fakePawn, Dictionary<string, object> additionalSavedPawnDataForMods)
    {
        if (additionalSavedPawnDataForMods == null
            || !additionalSavedPawnDataForMods.TryGetValue(ToySnapshot.Key, out object value)
            || value is not ToySnapshot { look.kind: not null } snapshot)
            return;
        List<Apparel> worn = fakePawn.apparel?.WornApparel;
        if (worn == null)
            return;
        for (int i = 0; i < worn.Count; i++)
        {
            if (worn[i] is PlushToy toy)
            {
                toy.SetLook(snapshot.look);
                return;
            }
        }
    }
}

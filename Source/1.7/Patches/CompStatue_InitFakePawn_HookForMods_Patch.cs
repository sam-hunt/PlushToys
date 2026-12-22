using System.Collections.Generic;
using HarmonyLib;
using RimWorld;
using Verse;

namespace PlushToys.Patches;

// The statue's rebuilt toy gets the look and the nickname the held toy had.
//
// CompStatue.InitFakePawn (1.7.5028 rev893) makes each worn apparel from its def, so the toy's
// PostMake rolls a random look and nickname, adds it to the fake pawn's WornApparel (no Wear,
// so no Notify_Equipped and no Wearer), then calls this empty private instance hook with the
// fake pawn and the saved dictionary. The postfix applies the ToySnapshot to that toy: the
// nickname first and as a typed one, so the change of look does not roll another. The rolled
// nickname never stays. The rolled look stays for a statue saved without a snapshot, or
// whose animal's mod is gone. The rebuilt toy is what the statue draws and what its
// description names (CompStatue_GenerateImageDescription_Patch).
[HarmonyPatch(typeof(CompStatue), "InitFakePawn_HookForMods")]
public static class CompStatue_InitFakePawn_HookForMods_Patch
{
    public static void Postfix(Pawn fakePawn, Dictionary<string, object> additionalSavedPawnDataForMods)
    {
        PlushToy toy = fakePawn.HeldToy();
        if (toy == null)
            return;
        ToySnapshot snapshot = null;
        if (additionalSavedPawnDataForMods != null
            && additionalSavedPawnDataForMods.TryGetValue(ToySnapshot.Key, out object value))
            snapshot = value as ToySnapshot;
        toy.SetNickname(snapshot?.nickname, typed: true);
        if (snapshot is { look.kind: not null })
            toy.SetLook(snapshot.look);
    }
}

using System.Collections.Generic;
using HarmonyLib;
using RimWorld;
using Verse;

namespace PlushToys.Patches;

// A statue of a pawn holding a toy remembers the toy's look and nickname.
//
// CompStatue.CreateSnapshotOfPawn (1.7.5028 rev893) clears additionalSavedPawnDataForMods and
// then calls this empty private instance hook with the pawn and that dictionary. The postfix
// stores a ToySnapshot of the held toy under ToySnapshot.Key; the fake-pawn patch reads it
// back. CompStatue lives in the main assembly, so this applies without Odyssey.
[HarmonyPatch(typeof(CompStatue), "CreateSnapshotOfPawn_HookForMods")]
public static class CompStatue_CreateSnapshotOfPawn_HookForMods_Patch
{
    public static void Postfix(Pawn p, Dictionary<string, object> dictToStoreDataIn)
    {
        PlushToy toy = p.HeldToy();
        if (toy != null && toy.Look.IsValid)
            dictToStoreDataIn[ToySnapshot.Key] = new ToySnapshot(toy.Look, toy.Nickname);
    }
}

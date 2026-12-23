using HarmonyLib;
using RimWorld;
using Verse;

namespace PlushToys.Patches;

// Drops a held toy beside its holder when the holder dies or is downed, each under a setting
// of its own, both off by default (Design.md section 3.3).
//
// Pawn.DropAndForbidEverything(bool keepInventoryAndEquipmentIfInBed = false,
// bool rememberPrimary = false) is where vanilla drops a pawn's weapon, inventory and carried
// thing, and it never touches apparel, so a toy stays in the hand of a corpse or a downed
// pawn. Its callers (1.7.5041 rev1065), and how this postfix tells them apart:
//
//   Pawn.Kill                        a pawn that was spawned, after SetDead and after the
//                                    corpse is made and placed          __instance.Dead
//   Pawn_HealthTracker.MakeDowned    a spawned pawn, the only caller that passes
//                                    rememberPrimary                    rememberPrimary
//   Pawn_GuestTracker (capture)      neither: a prisoner keeps the toy, as it keeps its
//   Pawn.PreTraded                   clothes
//   DistressCallUtility.SpawnCorpses a pawn killed while unspawned, after its corpse is
//                                    spawned                            __instance.Dead
//
// So a pawn that dies or is downed off a map (a caravan, a container) keeps the toy, as it
// keeps its weapon, save where SpawnCorpses then lays its corpse on one.
//
// Death. Apparel.Notify_PawnKilled has run by then (Pawn.PreDeathPawnModifications), so the
// toy is tainted or not as the "Taint toys on death" setting has it, and the two settings
// need nothing of each other. The dead pawn is inside its corpse, so its held map and place
// are the corpse's.
//
// Downed. Two holders keep the toy. One in a bed, as vanilla lets a pawn downed in bed keep
// its weapon (keepInventoryAndEquipmentIfInBed, which MakeDowned passes). And a baby, whose
// life stage is always downed (LifeStageDef.alwaysDowned): it is made downed once, when it
// first has a health state, and a baby that could not hold a toy would be no use.
// Vanilla remembers the weapon a downed pawn dropped (Pawn_MindState.droppedWeapon) and has
// the pawn fetch it once it is up; nothing here remembers the toy. A child picks a toy up
// again as it would any toy, through the apparel optimiser.
//
// The toy is forbidden only for a holder hostile to the player (ToyUtility.ForbiddenWhenDropped),
// the rule the lost-hand drop has (Pawn_ApparelTracker_Notify_LostBodyPart_Patch).
[HarmonyPatch(typeof(Pawn), nameof(Pawn.DropAndForbidEverything))]
public static class Pawn_DropAndForbidEverything_Patch
{
    public static void Postfix(Pawn __instance, bool keepInventoryAndEquipmentIfInBed, bool rememberPrimary)
    {
        PlushToy toy = __instance.HeldToy();
        if (toy == null || __instance.MapHeld == null)
            return;
        PlushToysSettings settings = PlushToysMod.Settings;
        if (__instance.Dead)
        {
            if (!settings.dropOnDeath)
                return;
        }
        else if (!rememberPrimary || !settings.dropOnDowned
            || __instance.ageTracker.CurLifeStage.alwaysDowned
            || (keepInventoryAndEquipmentIfInBed && __instance.InBed()))
        {
            return;
        }
        __instance.apparel.TryDrop(toy, out _, __instance.PositionHeld, forbid: ToyUtility.ForbiddenWhenDropped(__instance));
    }
}

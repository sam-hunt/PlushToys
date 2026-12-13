using System.Collections.Generic;
using HarmonyLib;
using RimWorld;
using Verse;

namespace PlushToys.Patches;

// Drops a held toy when its holder loses the last hand part, instead of letting it vanish.
//
// Vanilla's Notify_LostBodyPart (1.7.5028 rev893) calls Remove on every worn apparel that no
// longer passes ApparelUtility.HasPartsToWear, and Remove only takes the item out of the worn
// list: it is left unspawned, unowned and undestroyed. That is harmless for vanilla apparel in
// practice only because nothing vanilla sits on a body part group a pawn can lose entirely
// and survive. A toy sits on Hands. This prefix moves each such toy out first, to the ground
// when the pawn is on a map and into the inventory otherwise (a caravan), so vanilla's loop
// finds nothing of ours left to remove.
//
// It cannot be done from PlushToy.Notify_Unequipped: an ordinary drop and a move to inventory
// look the same at that moment (no owner, not yet spawned), and placing the toy there would
// double-spawn it.
[HarmonyPatch(typeof(Pawn_ApparelTracker), nameof(Pawn_ApparelTracker.Notify_LostBodyPart))]
public static class Pawn_ApparelTracker_Notify_LostBodyPart_Patch
{
    public static void Prefix(Pawn_ApparelTracker __instance)
    {
        Pawn pawn = __instance.pawn;
        PlushToy toy = pawn.HeldToy();
        if (toy == null || ApparelUtility.HasPartsToWear(pawn, toy.def))
            return;
        bool dropped = pawn.MapHeld != null
            && __instance.TryDrop(toy, out _, pawn.PositionHeld, forbid: pawn.Faction != Faction.OfPlayer);
        if (!dropped && pawn.inventory != null)
            __instance.TryMoveToInventory(toy);
    }
}

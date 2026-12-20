using HarmonyLib;
using RimWorld;
using Verse;

namespace PlushToys.Patches;

// A hand inside an artificial arm counts as a hand for the toy.
//
// ApparelUtility.HasPartsToWear (1.7.5041 rev1065) is true when any not-missing body part is in
// one of the apparel's body part groups. A bionic, archotech or simple prosthetic arm is a
// Hediff_AddedPart on the Shoulder, and Hediff_AddedPart.PostAdd gives every part below it a
// Hediff_MissingPart (recursively, through Hediff_MissingPart.PostAdd), so the hand and its
// fingers count as missing and by that test a pawn with both arms replaced has no part in the
// toy's Hands group.
//
// The test used here is vanilla's own for "this part lives inside an added part":
// HediffSet.AncestorHasDirectlyAddedParts, which PawnCapacityUtility uses to give such a part
// full efficiency. Every wear path (the optimiser, the float menu, being dressed, generation,
// Pawn_ApparelTracker.Wear) and the lost-part check read HasPartsToWear, so this one postfix
// covers picking up, being dressed, generation and Pawn_ApparelTracker.Notify_LostBodyPart,
// where Pawn_ApparelTracker_Notify_LostBodyPart_Patch calls it too.
//
// No state can go stale. A missing-part hediff on the limb itself removes the added part
// before the lost-part notification: Hediff_MissingPart.PostAdd calls
// Pawn_HealthTracker.RestorePart, which removes the other hediffs on that part and below, and
// HediffSet.AddDirect calls Notify_LostBodyPart after PostAdd. The hand then has no added
// ancestor and the toy is let go of as for any lost hand.
//
// What it does not change: a hit to an artificial arm lands on the shoulder (the hand parts
// are missing, so a hit never picks them), which is not in Hands, so the toy takes no share of
// it.
//
// Other mods on this method. Prosthetic No Missing Body Parts (Mlie.ProstheticNoMissingBodyParts,
// read from its 1.7 assembly) postfixes it at first priority, so it runs before this one, and
// for apparel on Hands answers yes when a shoulder carries an arm on that mod's own list. Like
// this postfix it leaves a yes alone and never turns one into a no, so the two cannot undo
// each other in either order: with both loaded an arm on its list is answered there, and any
// other added arm here. Its list is that mod's rule for gloves and is not read for the toy.
[HarmonyPatch(typeof(ApparelUtility), nameof(ApparelUtility.HasPartsToWear))]
public static class ApparelUtility_HasPartsToWear_Patch
{
    public static void Postfix(Pawn p, ThingDef apparel, ref bool __result)
    {
        if (__result || apparel != PLT_DefOf.PLT_PlushToy)
            return;
        var parts = p.RaceProps.body.AllParts;
        var groups = apparel.apparel.bodyPartGroups;
        HediffSet hediffSet = p.health.hediffSet;
        for (int i = 0; i < parts.Count; i++)
        {
            BodyPartRecord part = parts[i];
            for (int j = 0; j < groups.Count; j++)
            {
                if (part.IsInGroup(groups[j]) && hediffSet.AncestorHasDirectlyAddedParts(part))
                {
                    __result = true;
                    return;
                }
            }
        }
    }
}

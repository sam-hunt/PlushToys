using HarmonyLib;
using RimWorld;
using Verse;

namespace PlushToys.Patches;

// Some generated children and babies arrive holding a toy, so toys are seen in the world before
// the player makes one.
//
// PawnApparelGenerator.GenerateStartingApparelFor(Pawn, PawnGenerationRequest) (public static,
// 1.7.5028 rev893) has one caller, PawnGenerator.GenerateGearFor, which runs after health is set
// up and is skipped for newborn-only and ForceNoGear requests. Every generation path that
// produces a child goes through it: peaceful groups' child kinds, child raiders, and the
// refugee, beggar and wanderer quests. The toy def keeps generateCommonality 0, so this is the
// only way a generated pawn gets one.
//
// The method starts with apparel.DestroyAll, so a redress of a world pawn wipes the apparel
// first and the toy never doubles; the holder check is for the first generation only. Player
// starters are left alone: the starting colonists are the player's to equip. The toy is made and
// post-processed (quality and hit points by pawn kind) as PawnApparelGenerator's own GiveToPawn
// does, and Wear runs Notify_Equipped, which adds the holding hediff. Wear refuses a pawn
// without the body parts or outside the def's stage filter, with a warning and the toy left
// in no container, so both are asked first: the filter lists every stage, but it is a field
// on the loaded def that another mod can narrow (ToddlersCompat).
//
// The chance is the childToyChance setting. At 0 the postfix returns before any Rand call, so
// generation draws exactly what it would without this mod.
//
// Rand: above 0, group generation can run inside a Rand.PushState seeded block
// (PawnGroupMakerUtility, for a seeded group such as a preview). The extra rolls here are a
// function of that seed, the load order and the setting, so the same seed gives the same pawns
// in one mod setup and setting; it does not give the same pawns as a setup without this mod.
[HarmonyPatch(typeof(PawnApparelGenerator), nameof(PawnApparelGenerator.GenerateStartingApparelFor))]
public static class PawnApparelGenerator_GenerateStartingApparelFor_Patch
{
    public static void Postfix(Pawn pawn, PawnGenerationRequest request)
    {
        float chance = PlushToysMod.Settings.ChildToyChance;
        if (chance <= 0f)
            return;
        if (pawn.apparel == null
            || !pawn.RaceProps.Humanlike
            || pawn.Dead
            || !pawn.DevelopmentalStage.Juvenile()
            || request.Context == PawnGenerationContext.PlayerStarter
            || pawn.HeldToy() != null)
        {
            return;
        }
        ThingDef toyDef = PLT_DefOf.PLT_PlushToy;
        if (!ApparelUtility.HasPartsToWear(pawn, toyDef) || !toyDef.apparel.PawnCanWear(pawn, ignoreGender: true)
            || !Rand.Chance(chance))
        {
            return;
        }
        Apparel toy = (Apparel)ThingMaker.MakeThing(toyDef);
        PawnGenerator.PostProcessGeneratedGear(toy, pawn);
        pawn.apparel.Wear(toy, dropReplacedApparel: false);
    }
}

using RimWorld;
using Verse;

namespace PlushToys;

// What the code needs to know about The Sims Traits (Goji.TheSimsTraits), with no reference
// to its assembly and no load root: it needs no def of ours, and the one def of its that we
// read is looked up by name. No method of it is patched.
//
// Read on The Sims Traits' 1.7 folder (the mod ships its source there and carries no version
// number), against RimWorld 1.7.5041 rev1065.
//
// Its Childish trait (ST_Childish, a def the mod loads only with Biotech) makes an adult a
// child where needs are concerned: the pawn has the Learning need and no recreation need
// (a prefix and postfix on Pawn_NeedsTracker.ShouldHaveNeed), and the Child test in
// LearningGiver.CanDo and ThinkNode_Priority_Learn.GetPriority passes for it (transpilers),
// as does FailOnChildLearningConditions (a postfix on JobDriver.SetupToils). The pawn's
// developmental stage is still Adult.
//
// Two things are done for it:
//   - A Childish adult holding a toy gets the child's stage of the holding mood, not the
//     adult's (ThoughtWorker_HoldingToy), so the child's settings row is the row that tunes
//     it. The child's mood is what makes up for a child's lack of a recreation need
//     (Defs/ThoughtDefs/HoldingToyMood.xml), and a Childish adult lacks it too.
//   - A Childish adult takes its toy back to storage when its toy play ends
//     (JobDriver_ToyPlay), unless a setting says it keeps it as a child does
//     (PlushToysSettings.childishAdultsPutToysAway). A child gives up chores for its toy;
//     an adult would pay the toy's Manipulation cost at all its work for one it fetched to
//     play with, and no apparel policy that allows toys takes it off again.
//
// The trait is found by name on every play-data load (Resolve) and is null without the mod.
// It is null with the mod too, and that is no fault to log: without Biotech the def is not
// loaded, and Vanilla Traits Expanded's settings can switch any mod's trait off, which takes
// the def out of the database (its DefsRemover, from a static constructor that may run
// before or after ours, and again when its settings are written). A def removed after it
// was found here is held by no new pawn, and a pawn that already has the trait keeps
// both it and the child's mood until the next load, as it keeps the rest of what the trait does.
//
// What needs nothing, for whoever reads this next:
//   - Toy play. LearningGiver_ToyPlay.CanDo asks the base method first, which is the one the
//     mod rewrites, and JobDriver_ToyPlay's fail condition is the one it replaces, so a
//     Childish adult plays with a toy as a child does and fetches one for it. The toy is
//     drawn at the adult's held size.
//   - Nothing else of a child's reaches a Childish adult: it does not pick up a toy unasked
//     (Patches/JobGiver_OptimizeApparel_ApparelScoreGain_Patch.cs asks the developmental
//     stage), and it is not generated holding one. So a toy it holds that the player did
//     not have it wear is one that toy play fetched, or the one it grew up with.
public static class SimsTraitsCompat
{
    public const string PackageId = "Goji.TheSimsTraits";

    private const string ChildishDefName = "ST_Childish";

    // The Childish trait, or null: see the header for when.
    private static TraitDef childish;

    // Run on every play-data load (Startup.Run).
    public static void Resolve()
    {
        childish = ModDetection.IsActive(PackageId)
            ? DefDatabase<TraitDef>.GetNamedSilentFail(ChildishDefName)
            : null;
    }

    // Whether the mod is active with its Childish trait in the database.
    public static bool HasChildishTrait => childish != null;

    public static bool IsChildish(Pawn pawn)
    {
        return childish != null && pawn.story?.traits != null && pawn.story.traits.HasTrait(childish);
    }

    // A child with the trait is a child like any other.
    public static bool IsChildishAdult(Pawn pawn)
    {
        return pawn.DevelopmentalStage.Adult() && IsChildish(pawn);
    }
}

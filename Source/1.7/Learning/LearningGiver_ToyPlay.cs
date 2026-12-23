using RimWorld;
using Verse;
using Verse.AI;

namespace PlushToys;

// The "toy play" learning activity (Defs in 1.7/Mods/Biotech/Defs/LearningDesireDefs/).
//
// A child gets a random set of learning activities (Pawn_LearningTracker draws from every
// LearningDesireDef whose worker says CanGiveDesire, weighted by selectionWeight), and
// JobGiver_Learn then picks randomly among the active ones that pass CanDo (1.7.5028 rev893).
// CanGiveDesire is left at the base's true, so owning no toy never keeps the activity out of
// the draw; it just fails CanDo until a toy exists.
//
// CanDo adds one condition to the base checks (Biotech active, a conscious child with a
// Learning need below 0.9): the child already holds a toy, or an allowed, unforbidden toy sits
// in storage within reach. TryGiveJob sends the child to wear that toy first (a vanilla Wear
// job, the same one the apparel optimiser issues) and queues the play job behind it, so play
// starts as soon as the toy is in hand instead of the child re-rolling its activity
// (ThinkNode_QueuedJob runs ahead of the colonist subtree, and starting a job from the think
// tree leaves the queue alone). Once a toy is held the play job is given directly. Either way
// the job's target A is the spot ToyPlaySpot chose and its target B the toy box that spot is
// at, if there is one. The queue is checked first so repeated
// calls never stack play jobs; a queued job whose fetch failed ends at once in the driver
// (no toy held) and is not requeued.
// Only children pass the base check, and a child is the one age that picks a toy up unasked
// (JobGiver_OptimizeApparel_ApparelScoreGain_Patch), so the two never fight over it.
public class LearningGiver_ToyPlay : LearningGiver
{
    public override bool CanDo(Pawn pawn)
    {
        if (!base.CanDo(pawn))
            return false;
        return pawn.HeldToy() != null || FindStoredToy(pawn) != null;
    }

    public override Job TryGiveJob(Pawn pawn)
    {
        if (pawn.HeldToy() != null)
            return MakePlayJob(pawn);
        PlushToy toy = FindStoredToy(pawn);
        if (toy == null)
            return null;
        if (!HasQueuedPlayJob(pawn))
            pawn.jobs.jobQueue.EnqueueFirst(MakePlayJob(pawn));
        return JobMaker.MakeJob(JobDefOf.Wear, toy);
    }

    private Job MakePlayJob(Pawn pawn)
    {
        IntVec3 spot = ToyPlaySpot.Choose(pawn, out Thing toyBox);
        Job job = toyBox != null ? JobMaker.MakeJob(def.jobDef, spot, toyBox) : JobMaker.MakeJob(def.jobDef, spot);
        job.isLearningDesire = true;
        return job;
    }

    private bool HasQueuedPlayJob(Pawn pawn)
    {
        JobQueue queue = pawn.jobs.jobQueue;
        for (int i = 0; i < queue.Count; i++)
        {
            if (queue[i].job.def == def.jobDef)
                return true;
        }
        return false;
    }

    // The nearest toy the child may take: in a storage place, allowed by the child's apparel
    // policy, not forbidden or burning, wearable by this child (hands left, life stage), and
    // reachable and unreserved. The filters mirror JobGiver_OptimizeApparel's candidate checks,
    // its limit on the danger of the way there included (Pawn.NormalMaxDanger, where a search's
    // own default lets a pawn through fire or vacuum).
    private static PlushToy FindStoredToy(Pawn pawn)
    {
        Map map = pawn.MapHeld;
        if (map == null || !pawn.Spawned || pawn.outfits == null)
            return null;
        ApparelPolicy policy = pawn.outfits.CurrentApparelPolicy;
        return GenClosest.ClosestThingReachable(
            pawn.Position,
            map,
            ThingRequest.ForDef(PLT_DefOf.PLT_PlushToy),
            PathEndMode.ClosestTouch,
            TraverseParms.For(pawn, pawn.NormalMaxDanger()),
            9999f,
            t => t is PlushToy toy
                && policy.filter.Allows(toy)
                && toy.IsInAnyStorage()
                && !toy.IsForbidden(pawn)
                && !toy.IsBurning()
                && toy.def.apparel.developmentalStageFilter.Has(pawn.DevelopmentalStage)
                && ApparelUtility.HasPartsToWear(pawn, toy.def)
                && pawn.CanReserve(toy)) as PlushToy;
    }
}

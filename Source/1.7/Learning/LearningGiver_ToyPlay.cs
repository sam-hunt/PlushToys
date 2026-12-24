using System.Collections.Generic;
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
// in storage within reach. A toy on an outfit stand (Odyssey) counts when the stand lets items
// be taken, which is off until the player turns it on
// (Building_OutfitStand.allowRemovingItems). TryGiveJob sends the child to wear that toy first
// (a vanilla Wear job, the same one the apparel optimiser issues) and queues the play job
// behind it, so play starts as soon as the toy is in hand instead of the child re-rolling its
// activity (ThinkNode_QueuedJob runs ahead of the colonist subtree, and starting a job from
// the think tree leaves the queue alone). Once a toy is held the play job is given directly.
// Either way the job's target A is the spot ToyPlaySpot chose and its target B the toy box
// that spot is at, if there is one. The queue is checked first so repeated calls never stack
// play jobs; a queued job whose fetch failed ends at once in the driver (no toy held) and is
// not requeued.
// A caller that asks for a job and drops it leaves the queued play job behind. A child
// reading for its Learning need is one: every 600 ticks its driver checks for a job of a
// priority this node does not have, so the Wear job is thrown away
// (JobDriver_Reading, Pawn_JobTracker.CheckForJobOverride; 1.7.5041 rev1065). The play job
// then starts when the reading ends and ends at once, as one whose fetch failed does.
// Queueing only for a child with no job would not do: an idle child is given this job by the
// same check, while its wander job is still the current one (JobGiver_Wander's
// checkOverrideOnExpire), and would lose the play after the fetch.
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
    // policy, not forbidden or burning, wearable by this child (hands left, and whatever
    // Apparel.PawnCanWear asks), and reachable and unreserved. The filters mirror
    // JobGiver_OptimizeApparel's candidate checks (1.7.5041 rev1065), its limit on the danger
    // of the way there included (Pawn.NormalMaxDanger, where a search's own default lets a
    // pawn through fire or vacuum). As there, a quest lodger takes nothing: it leaves the map
    // in what it wears.
    //
    // A toy in an apparel source that lets items be taken (an outfit stand) is not spawned, so
    // no search of the map's things finds it. As that job giver does (1.7.5041 rev1065), the
    // haul sources are walked, the stand is what is reserved and reached, and the Wear job
    // still targets the toy: JobDriver_Wear takes it off the stand. The stand is also tested
    // for fire and for being forbidden, on which that driver fails. Distance to the stand is
    // compared with that to the nearest loose toy.
    private static PlushToy FindStoredToy(Pawn pawn)
    {
        Map map = pawn.MapHeld;
        if (map == null || !pawn.Spawned || pawn.outfits == null || pawn.IsQuestLodger())
            return null;
        ApparelPolicy policy = pawn.outfits.CurrentApparelPolicy;
        PlushToy best = GenClosest.ClosestThingReachable(
            pawn.Position,
            map,
            ThingRequest.ForDef(PLT_DefOf.PLT_PlushToy),
            PathEndMode.ClosestTouch,
            TraverseParms.For(pawn, pawn.NormalMaxDanger()),
            9999f,
            t => t is PlushToy toy
                && MayTake(pawn, policy, toy)
                && !toy.IsBurning()
                && pawn.CanReserve(toy)) as PlushToy;
        int bestDistance = best == null ? int.MaxValue : best.Position.DistanceToSquared(pawn.Position);

        List<IHaulSource> sources = map.haulDestinationManager.AllHaulSourcesListForReading;
        for (int i = 0; i < sources.Count; i++)
        {
            if (sources[i] is not IApparelSource { ApparelSourceEnabled: true } source || source is not Thing stand)
                continue;
            int distance = stand.Position.DistanceToSquared(pawn.Position);
            if (distance >= bestDistance || stand.IsForbidden(pawn) || stand.IsBurning())
                continue;
            ThingOwner held = source.GetDirectlyHeldThings();
            for (int j = 0; j < held.Count; j++)
            {
                if (held[j] is PlushToy toy
                    && MayTake(pawn, policy, toy)
                    && pawn.CanReserveAndReach(stand, PathEndMode.OnCell, pawn.NormalMaxDanger()))
                {
                    best = toy;
                    bestDistance = distance;
                    break;
                }
            }
        }
        return best;
    }

    // The checks a toy passes wherever it is stored. PawnCanWear and HasPartsToWear are the
    // two Pawn_ApparelTracker.Wear refuses on, and it refuses after taking the toy off the
    // map, which loses it. PawnCanWear holds the life stage, and it is the method a mod
    // patches to keep apparel from a race.
    private static bool MayTake(Pawn pawn, ApparelPolicy policy, PlushToy toy) =>
        policy.filter.Allows(toy)
        && toy.IsInAnyStorage()
        && !toy.IsForbidden(pawn)
        && toy.PawnCanWear(pawn, ignoreGender: true)
        && ApparelUtility.HasPartsToWear(pawn, toy.def);
}

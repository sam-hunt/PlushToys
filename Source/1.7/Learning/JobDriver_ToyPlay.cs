using System.Collections.Generic;
using RimWorld;
using Verse;
using Verse.AI;

namespace PlushToys;

// The play job of the "toy play" learning activity. It follows JobDriver_Skydreaming (1.7.5028
// rev893): the learning end-conditions, a walk to the spot in target A (ToyPlaySpot picks it),
// then one delay toil of job.def.learningDuration whose tick-interval action feeds
// LearningUtility.LearningTickCheckEnd the elapsed ticks. That call adds to the Learning need
// at the child's LearningRateFactor, which is where the held toy's offset applies, and ends the
// job once the need is nearly full.
// Growth points follow the need level, so nothing else hooks in.
//
// Nothing to reserve: the child plays with a toy it already holds. The job ends if the toy
// leaves the hand, which includes a queued job whose fetch failed (it fails before the walk and
// is not requeued). A job without a valid target A skips the walk and plays where the child
// stands.
public class JobDriver_ToyPlay : JobDriver
{
    public override bool TryMakePreToilReservations(bool errorOnFailed)
    {
        return true;
    }

    protected override IEnumerable<Toil> MakeNewToils()
    {
        this.FailOnChildLearningConditions();
        this.FailOn(() => pawn.HeldToy() == null);
        if (job.targetA.IsValid)
            yield return Toils_Goto.GotoCell(TargetIndex.A, PathEndMode.OnCell);
        Toil toil = ToilMaker.MakeToil("MakeNewToils");
        toil.tickIntervalAction = delta => LearningUtility.LearningTickCheckEnd(pawn, delta);
        toil.defaultCompleteMode = ToilCompleteMode.Delay;
        toil.defaultDuration = job.def.learningDuration;
        yield return toil;
    }
}

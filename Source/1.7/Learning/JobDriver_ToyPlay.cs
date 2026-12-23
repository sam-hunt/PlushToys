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
// The toy's bonus: toy play fills the need faster than a plain activity, by 0.15 times the
// toy's quality factor (15% at normal quality). Vanilla's one such bonus is a school desk's
// blackboards, 0.2 each, which LearningUtility.LearningRateFactor multiplies in for a job at
// that desk and nowhere else (1.7.5041 rev1065). A job cannot add to that method without a
// patch, so the action first adds the bonus share to the need itself, at the same rate
// vanilla's call is about to use (NeedSatisfiedPerTick times LearningRateFactor), and
// vanilla's call then adds the plain share and checks for the end. Need_Learning.Learn
// only raises the level, capped at full. With the +0.05 the held toy gives the child's
// learning rate, toy play runs at about 1.21, a lesson at a desk with one blackboard, and a
// legendary toy's 1.32 stays under two blackboards' 1.4. The bonus is a constant with no
// settings row, as the baby play bonus is (JobDriver_PlayPlush).
//
// Nothing to reserve: the child plays with a toy it already holds. The job ends if the toy
// leaves the hand, which includes a queued job whose fetch failed (it fails before the walk and
// is not requeued). A job without a valid target A skips the walk and plays where the child
// stands.
public class JobDriver_ToyPlay : JobDriver
{
    public const float ToyBonusPerQuality = 0.15f;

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
        toil.tickIntervalAction = delta =>
        {
            PlushToy toy = pawn.HeldToy();
            if (toy != null)
            {
                pawn.needs.learning.Learn(LearningUtility.NeedSatisfiedPerTick * LearningUtility.LearningRateFactor(pawn)
                    * ToyBonusPerQuality * toy.QualityFactor() * delta);
            }
            LearningUtility.LearningTickCheckEnd(pawn, delta);
        };
        toil.defaultCompleteMode = ToilCompleteMode.Delay;
        toil.defaultDuration = job.def.learningDuration;
        yield return toil;
    }
}

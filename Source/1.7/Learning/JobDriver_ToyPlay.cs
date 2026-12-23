using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

namespace PlushToys;

// The play job of the "toy play" learning activity: the child potters about a room with its
// toy. It walks to the spot in target A (ToyPlaySpot picks it), plays there for a few
// seconds, walks to another spot near by in the same room and plays again, until the Learning
// need is nearly full or it has played for job.def.learningDuration, the length of a sky
// dreaming. The loop is JobDriver_NatureRunning's (1.7.5041 rev1065): a wait of 300 to 600
// ticks, then a jump back to the walk, with the need fed during both. Only the first walk,
// to the room, feeds nothing, as sky dreaming's does not. Outdoors or in a huge room there is
// no next spot (ToyPlaySpot.Next) and the child plays on where it stands.
//
// Each tick interval feeds LearningUtility.LearningTickCheckEnd the elapsed ticks. That call
// adds to the Learning need at the child's LearningRateFactor, which is where the held toy's
// offset applies, and ends the job once the need is nearly full.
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
// What shows the play. The toy is not drawn on a holder seen from behind (the node's
// visibleFacing, PlushToy.xml), and a pawn standing on its job's target keeps the facing it
// walked in with (Pawn_RotationTracker.UpdateRotation faces target A, and FaceCell does
// nothing for the pawn's own cell). So each stop handles its own facing and takes one of
// the three the toy shows in. While stopped the child hops on the spot or sways from side
// to side, one or the other for each stop, through ForcedBodyOffset: the hook vanilla's
// dance and its walking play with a baby move a pawn by (JobDriver_Dance,
// JobDriver_PlayWalking), which shifts the whole drawn pawn, the toy with it. The phase
// comes from the game tick offset by the pawn's id, so it holds still while the game is
// paused and two children do not move in step.
//
// The toil list is the same whatever the job holds, so the saved toil index means the same
// toil after a load: a job without a valid target A (one a dev tool made) is given the
// child's own cell by the first toil instead of the walk being left out.
//
// Nothing to reserve: the child plays with a toy it already holds. The job ends if the toy
// leaves the hand, which includes a queued job whose fetch failed (it fails before the walk and
// is not requeued).
public class JobDriver_ToyPlay : JobDriver
{
    public const float ToyBonusPerQuality = 0.15f;

    // Vanilla's wait between two walks of a nature run.
    private static readonly IntRange StopTicks = new IntRange(300, 600);

    // One hop and the rest after it, or one sway there and back, takes this long. The sizes
    // are in cells and sit a little under the dance's (0.14 up, 0.09 to a side): a child is
    // smaller.
    public const int MovePeriodTicks = 90;
    public const float HopHeight = 0.1f;
    public const float SwayWidth = 0.05f;

    private static readonly Rot4[] ToyFacings = { Rot4.East, Rot4.South, Rot4.West };

    private int playedTicks;
    private bool swaying;
    private Toil stop;

    public override Vector3 ForcedBodyOffset
    {
        get
        {
            if (stop == null || !HaveCurToil || CurToil != stop)
                return Vector3.zero;
            return MoveOffset(pawn.HashOffsetTicks(), swaying);
        }
    }

    // Where a child at a stop is drawn, off its cell, at a tick. A hop is the upper half of a
    // sine wave and a rest for the lower; a sway is the whole wave, side to side.
    public static Vector3 MoveOffset(int ticks, bool sway)
    {
        float wave = Mathf.Sin(ticks % MovePeriodTicks * (2f * Mathf.PI / MovePeriodTicks));
        return sway ? new Vector3(wave * SwayWidth, 0f, 0f) : new Vector3(0f, 0f, Mathf.Max(0f, wave) * HopHeight);
    }

    public override bool TryMakePreToilReservations(bool errorOnFailed)
    {
        return true;
    }

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Values.Look(ref playedTicks, "playedTicks", 0);
        Scribe_Values.Look(ref swaying, "swaying", false);
    }

    protected override IEnumerable<Toil> MakeNewToils()
    {
        this.FailOnChildLearningConditions();
        this.FailOn(() => pawn.HeldToy() == null);
        yield return Toils_General.DoAtomic(() =>
        {
            if (!job.targetA.IsValid)
                job.SetTarget(TargetIndex.A, pawn.Position);
        });
        yield return Toils_Goto.GotoCell(TargetIndex.A, PathEndMode.OnCell);

        stop = ToilMaker.MakeToil("Stop");
        stop.initAction = () =>
        {
            ticksLeftThisToil = StopTicks.RandomInRange;
            pawn.Rotation = ToyFacings.RandomElement();
            swaying = Rand.Bool;
            job.locomotionUrgency = LocomotionUrgency.Walk;
        };
        stop.handlingFacing = true;
        stop.tickIntervalAction = Play;
        stop.defaultCompleteMode = ToilCompleteMode.Delay;
        stop.defaultDuration = StopTicks.max;
        yield return stop;

        yield return Toils_General.DoAtomic(() =>
        {
            IntVec3 next = ToyPlaySpot.Next(pawn);
            job.SetTarget(TargetIndex.A, next.IsValid ? next : pawn.Position);
        });
        Toil walk = Toils_Goto.GotoCell(TargetIndex.A, PathEndMode.OnCell);
        walk.tickIntervalAction = Play;
        yield return walk;
        yield return Toils_Jump.Jump(stop);
    }

    // One tick interval of play, walking or stopped: the toy's bonus share, vanilla's plain
    // share with its end check, and the end of the play's own length.
    private void Play(int delta)
    {
        PlushToy toy = pawn.HeldToy();
        if (toy != null)
        {
            pawn.needs.learning.Learn(LearningUtility.NeedSatisfiedPerTick * LearningUtility.LearningRateFactor(pawn)
                * ToyBonusPerQuality * toy.QualityFactor() * delta);
        }
        if (LearningUtility.LearningTickCheckEnd(pawn, delta))
            return;
        playedTicks += delta;
        if (playedTicks >= job.def.learningDuration)
            EndJobWith(JobCondition.Succeeded);
    }
}

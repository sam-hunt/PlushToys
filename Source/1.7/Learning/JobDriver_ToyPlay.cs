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
// no next spot (ToyPlaySpot.Next) and the child plays on where it stands. At a toy box
// (target B, which ToyPlaySpot also picks) the spots are the cells around the box.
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
// settings row.
//
// The toy box's bonus: while the child is at play beside the job's toy box
// (ToyPlaySpot.AtToyBox) another 0.1 is added to that share, whatever the toy's quality and
// however many boxes the room holds. That is half a blackboard for a thing that needs no
// teacher, and it brings play at a box to about 1.31 with a normal toy and 1.42 with a
// legendary one, either side of two blackboards. The box's own inspect line tells the
// player (CompToyBoxInspect).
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
// At a toy box the toys come out. Each stop there puts down two of the toy motes vanilla
// lays round a baby at a toy box (JobDriver_PlayToys, Mote_Toy), on cells beside the child
// in its room, and the play keeps the latest six of them: a mote of that def fades as soon as a
// tick passes without Maintain, so every interval of the play maintains the ones it has and
// the ones let go fade on their own, as all do when the play ends. They are not saved, as
// vanilla's are not, and come back stop by stop after a load.
//
// The toil list is the same whatever the job holds, so the saved toil index means the same
// toil after a load: a job without a valid target A (one a dev tool made) is given the
// child's own cell by the first toil instead of the walk being left out.
//
// Afterwards a child keeps its toy. An adult at toy play is one with The Sims Traits'
// Childish trait (SimsTraitsCompat), and it takes the toy back to storage unless a setting
// says otherwise or the player had it wear the toy: when the play ends, vanilla's own job
// for apparel a policy no longer allows (JobGiver_OptimizeApparel, 1.7.5041 rev1065) is put
// first in the pawn's queue, which takes the toy off and hauls it to the best storage that
// takes it, or leaves it at the pawn's feet when none does. A play cut short by force (a
// draft, a player's order, a job the play resumes after) leaves the toy in hand until the
// next play: the game clears the queue before it ends such a job and puts what comes next
// in it (Pawn_DraftController.Drafted, Pawn_JobTracker.TryTakeOrderedJob and
// SuspendCurrentJob, same build), so a job queued first from here would run ahead of the
// draft, the order or the play itself.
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

    public const float ToyBoxBonus = 0.1f;
    public const int ToyMotesPerStop = 2;
    public const int MaxToyMotes = 6;
    private static readonly FloatRange ToyMoteJitter = new FloatRange(-0.15f, 0.15f);

    private static readonly Rot4[] ToyFacings = { Rot4.East, Rot4.South, Rot4.West };

    private int playedTicks;
    private bool swaying;
    private Toil stop;
    private readonly List<Mote> toyMotes = new List<Mote>();

    private Thing ToyBox => job.targetB.Thing;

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
        AddFinishAction(condition =>
        {
            if (condition != JobCondition.InterruptForced)
                QueuePuttingToyAway();
        });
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
            if (ToyPlaySpot.AtToyBox(pawn, ToyBox))
                ScatterToys();
        };
        stop.handlingFacing = true;
        stop.tickIntervalAction = Play;
        stop.defaultCompleteMode = ToilCompleteMode.Delay;
        stop.defaultDuration = StopTicks.max;
        yield return stop;

        yield return Toils_General.DoAtomic(() =>
        {
            IntVec3 next = ToyPlaySpot.Next(pawn, ToyBox);
            job.SetTarget(TargetIndex.A, next.IsValid ? next : pawn.Position);
        });
        Toil walk = Toils_Goto.GotoCell(TargetIndex.A, PathEndMode.OnCell);
        walk.tickIntervalAction = Play;
        yield return walk;
        yield return Toils_Jump.Jump(stop);
    }

    // The header has who puts a toy away and when.
    private void QueuePuttingToyAway()
    {
        if (!PlushToysMod.Settings.childishAdultsPutToysAway || !SimsTraitsCompat.IsChildishAdult(pawn))
            return;
        PlushToy toy = pawn.HeldToy();
        if (toy == null || !pawn.Spawned || pawn.Dead || pawn.outfits == null
            || !pawn.outfits.forcedHandler.AllowedToAutomaticallyDrop(toy) || pawn.apparel.IsLocked(toy))
        {
            return;
        }
        Job putAway = JobMaker.MakeJob(JobDefOf.RemoveApparel, toy);
        putAway.haulDroppedApparel = true;
        pawn.jobs.jobQueue.EnqueueFirst(putAway);
    }

    // One tick interval of play, walking or stopped: the bonus share of the toy and the toy
    // box, vanilla's plain share with its end check, and the end of the play's own length.
    private void Play(int delta)
    {
        for (int i = toyMotes.Count - 1; i >= 0; i--)
        {
            if (toyMotes[i].Destroyed)
                toyMotes.RemoveAt(i);
            else
                toyMotes[i].Maintain();
        }
        PlushToy toy = pawn.HeldToy();
        float bonus = toy == null ? 0f : ToyBonusPerQuality * toy.QualityFactor();
        if (ToyPlaySpot.AtToyBox(pawn, ToyBox))
            bonus += ToyBoxBonus;
        if (bonus != 0f)
        {
            pawn.needs.learning.Learn(LearningUtility.NeedSatisfiedPerTick * LearningUtility.LearningRateFactor(pawn)
                * bonus * delta);
        }
        if (LearningUtility.LearningTickCheckEnd(pawn, delta))
            return;
        playedTicks += delta;
        if (playedTicks >= job.def.learningDuration)
            EndJobWith(JobCondition.Succeeded);
    }

    // Two more toys on the floor, each on a cell of its own beside the child: in its room,
    // free to stand on (so not under the box or other furniture) and not holding one of this
    // play's toys already. A toy sits near the middle of its cell, clear of any wall.
    private void ScatterToys()
    {
        Map map = pawn.Map;
        Room room = pawn.GetRoom();
        int made = 0;
        foreach (IntVec3 offset in GenAdj.AdjacentCells.InRandomOrder())
        {
            if (made >= ToyMotesPerStop)
                break;
            IntVec3 cell = pawn.Position + offset;
            if (!cell.InBounds(map) || !cell.Standable(map) || cell.GetRoom(map) != room || HasToyMote(cell))
                continue;
            Vector3 loc = cell.ToVector3Shifted() + new Vector3(ToyMoteJitter.RandomInRange, 0f, ToyMoteJitter.RandomInRange);
            Mote mote = MoteMaker.MakeStaticMote(loc, map, ThingDefOf.Mote_Toy);
            if (mote == null)
                break;
            toyMotes.Add(mote);
            made++;
        }
        while (toyMotes.Count > MaxToyMotes)
            toyMotes.RemoveAt(0);
    }

    private bool HasToyMote(IntVec3 cell)
    {
        for (int i = 0; i < toyMotes.Count; i++)
        {
            if (!toyMotes[i].Destroyed && toyMotes[i].Position == cell)
                return true;
        }
        return false;
    }
}

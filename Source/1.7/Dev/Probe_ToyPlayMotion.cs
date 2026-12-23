#if PLT_VISUAL_PROBE
using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

namespace PlushToys;

// What shows a child's toy play (JobDriver_ToyPlay), on the child the probe sent to play in
// its bedroom. Compiled only with -p:VisualProbe=true.
//
// A stop lasts 300 to 600 ticks, longer than the probe's settling time, so this is a run of
// its own at the end: Start puts the child (back) to play, the game runs at its fastest, Tick
// reads the child once every game tick, and Check gives the verdict once Done says four stops
// have been seen. The game must really tick: a pawn ticked by hand never arrives, since its
// path is found by the map's own tick.
//
// Seen at every tick: the child stays in the room and at play, a stop never faces north (the
// toy is not drawn from behind), the stops are not all on one cell, and the child is drawn
// off its cell only at a stop, no further than the driver's sizes, and at some tick of a stop
// it is. The shape of the two moves is read from the driver's own function over one period:
// a hop rises to its height and rests on the ground for half the time, a sway reaches both
// sides.
//
// The stop is told by the job handling its own facing, which only that toil does.
public static class Probe_ToyPlayMotion
{
    private const int StopsWanted = 4;
    private const int MaxTicks = 4000;

    private static Pawn child;
    private static CellRect room;
    private static JobDef playDef;
    private static bool armed;
    private static bool wasStopped;
    private static int stops, ticks, north, outside, offWhileWalking, tooFar, walkTicks, movedTicks, notAtPlay;
    private static float startLearning;
    private static readonly HashSet<IntVec3> Cells = new HashSet<IntVec3>();
    private static readonly HashSet<Rot4> Facings = new HashSet<Rot4>();
    private static readonly List<string> StopNotes = new List<string>();
    private static int stopLength;
    private static bool stopSwayed, stopHopped;

    public static bool Done => !armed || stops > StopsWanted || ticks >= MaxTicks;

    public static void Start(Pawn bedroomChild, CellRect bedroom)
    {
        child = bedroomChild;
        room = bedroom;
        LearningDesireDef desire = DefDatabase<LearningDesireDef>.GetNamedSilentFail("PLT_ToyPlay");
        if (child == null || desire == null || !child.Spawned)
            return;
        playDef = desire.jobDef;
        child.needs.learning.CurLevel = 0.2f;
        if (child.CurJobDef != playDef)
        {
            Job job = desire.Worker.TryGiveJob(child);
            if (job != null)
                child.jobs.StartJob(job, JobCondition.InterruptForced);
        }
        startLearning = child.needs.learning.CurLevel;
        Cells.Clear();
        Facings.Clear();
        StopNotes.Clear();
        stops = ticks = north = outside = offWhileWalking = tooFar = walkTicks = movedTicks = notAtPlay = 0;
        wasStopped = false;
        armed = true;
    }

    public static void Tick()
    {
        if (Done)
            return;
        ticks++;
        if (!child.Spawned || child.CurJobDef != playDef)
        {
            notAtPlay++;
            return;
        }
        bool stopped = child.jobs.HandlingFacing;
        Vector3 offset = child.jobs.curDriver.ForcedBodyOffset;
        if (!room.Contains(child.Position))
            outside++;
        if (stopped)
        {
            if (!wasStopped)
            {
                stops++;
                stopLength = 0;
                stopSwayed = stopHopped = false;
            }
            stopLength++;
            stopSwayed |= offset.x != 0f;
            stopHopped |= offset.z != 0f;
            Cells.Add(child.Position);
            Facings.Add(child.Rotation);
            if (child.Rotation == Rot4.North)
                north++;
            if (offset != Vector3.zero)
                movedTicks++;
            if (Mathf.Abs(offset.x) > JobDriver_ToyPlay.SwayWidth + 0.0001f || offset.z < 0f
                || offset.z > JobDriver_ToyPlay.HopHeight + 0.0001f || offset.y != 0f)
                tooFar++;
        }
        else
        {
            if (wasStopped)
                StopNotes.Add($"{child.Rotation.ToStringHuman()} {stopLength} ticks {(stopSwayed ? "swaying" : stopHopped ? "hopping" : "still")}");
            if (child.pather.Moving)
                walkTicks++;
            if (offset != Vector3.zero)
                offWhileWalking++;
        }
        wasStopped = stopped;
    }

    public static string Check()
    {
        if (!armed)
            return "SKIP not set up";
        armed = false;
        float hopMax = 0f, swayMin = 0f, swayMax = 0f;
        int hopRest = 0;
        for (int t = 0; t < JobDriver_ToyPlay.MovePeriodTicks; t++)
        {
            Vector3 hop = JobDriver_ToyPlay.MoveOffset(t, false);
            Vector3 sway = JobDriver_ToyPlay.MoveOffset(t, true);
            hopMax = Mathf.Max(hopMax, hop.z);
            if (hop.z == 0f)
                hopRest++;
            swayMin = Mathf.Min(swayMin, sway.x);
            swayMax = Mathf.Max(swayMax, sway.x);
        }
        bool shape = Mathf.Abs(hopMax - JobDriver_ToyPlay.HopHeight) < 0.001f
            && hopRest >= JobDriver_ToyPlay.MovePeriodTicks / 2 - 1
            && Mathf.Abs(swayMax - JobDriver_ToyPlay.SwayWidth) < 0.001f
            && Mathf.Abs(swayMin + JobDriver_ToyPlay.SwayWidth) < 0.001f;

        float learning = child.needs.learning?.CurLevel ?? 0f;
        bool pass = notAtPlay == 0 && stops > StopsWanted && Cells.Count >= 2 && north == 0 && outside == 0
            && offWhileWalking == 0 && tooFar == 0 && movedTicks > 0 && walkTicks > 0 && learning > startLearning && shape;
        return (pass ? "PASS " : "FAIL ") + $"{stops} stops on {Cells.Count} cells in {ticks} ticks ({walkTicks} walking), "
            + $"{Facings.Count} facings, stops ended: {string.Join("; ", StopNotes)}, north {north}, ticks outside the room {outside}, ticks not at play {notAtPlay}, "
            + $"drawn off the cell at a stop {movedTicks} ticks and while walking {offWhileWalking}, past the move's size {tooFar}, "
            + $"learning {startLearning:0.00} -> {learning:0.000}, "
            + $"hop to {hopMax:0.###} resting {hopRest} of {JobDriver_ToyPlay.MovePeriodTicks} ticks, sway {swayMin:0.###} to {swayMax:0.###}";
    }
}
#endif

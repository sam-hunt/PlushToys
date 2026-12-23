#if PLT_VISUAL_PROBE
using System;
using System.Collections.Generic;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

namespace PlushToys;

// Toy play at a toy box (ToyPlaySpot, JobDriver_ToyPlay), on the child the probe gave a
// bedroom. Compiled only with -p:VisualProbe=true. It runs last, since a toy box anywhere on
// the map draws every child at toy play to it.
//
// SetUp reads the spot chosen with no toy box on the map (the bedroom), builds a room east of
// the bedroom with a toy box in it, reads the spot again (by the box) and sends the child
// there to play. The game then runs, Tick reading the child and the toy motes on every game
// tick until Done says the child has made three stops by the box and begun a fourth. Check gives the verdict
// with the game paused: the stops were by the box and in its room, toys were laid out there
// and never more than the driver keeps, one interval of play gains the toy's share and the
// box's over the plain rate, the box's inspect text has its line, and a second box put in the
// bedroom then wins the choice over the nearer one.
public static class Probe_ToyBoxPlay
{
    private const int StopsWanted = 3;
    private const int MaxTicks = 6000;

    private static readonly System.Reflection.PropertyInfo CurToilProperty = AccessTools.Property(typeof(JobDriver), "CurToil");

    private static readonly System.Reflection.FieldInfo ToyMotesField = AccessTools.Field(typeof(JobDriver_ToyPlay), "toyMotes");

    private static Pawn child;
    private static CellRect bedroom, playroom;
    private static Thing box;
    private static JobDef playDef;
    private static bool armed, wasStopped;
    private static string setUpNote;
    private static bool setUpOk;
    private static int ticks, stops, stopsAway, maxMotes, motesOutside, notAtPlay;

    public static bool Done => !armed || stops > StopsWanted || ticks >= MaxTicks;

    public static Vector3 Center => playroom.CenterVector3;

    public static bool SetUp(Map map, Pawn bedroomChild, CellRect bedroomInterior, CellRect playroomInterior, IntVec3 door,
        Func<Map, CellRect, IntVec3, Room> buildRoom)
    {
        LearningDesireDef desire = DefDatabase<LearningDesireDef>.GetNamedSilentFail("PLT_ToyPlay");
        if (desire == null || bedroomChild == null || !bedroomChild.Spawned)
            return false;
        child = bedroomChild;
        bedroom = bedroomInterior;
        playroom = playroomInterior;
        playDef = desire.jobDef;

        IntVec3 before = ToyPlaySpot.Choose(child, out Thing boxBefore);
        Room room = buildRoom(map, playroom, door);
        box = ThingMaker.MakeThing(ThingDefOf.ToyBox, GenStuff.DefaultStuffFor(ThingDefOf.ToyBox));
        box.SetFaction(Faction.OfPlayer);
        GenSpawn.Spawn(box, playroom.CenterCell, map);
        IntVec3 after = ToyPlaySpot.Choose(child, out Thing boxAfter);

        child.needs.learning.CurLevel = 0.2f;
        child.jobs.EndCurrentJob(JobCondition.InterruptForced);
        Job job = desire.Worker.TryGiveJob(child);
        if (job != null)
            child.jobs.StartJob(job, JobCondition.InterruptForced);

        setUpOk = boxBefore == null && bedroom.Contains(before)
            && boxAfter == box && playroom.Contains(after) && after != box.Position
            && after.InHorDistOf(box.Position, ToyPlaySpot.BoxRadius)
            && job?.def == playDef && job.targetB.Thing == box && playroom.Contains(job.targetA.Cell);
        setUpNote = $"no box: spot {before} in the bedroom {bedroom.Contains(before)}, box {boxBefore?.def.defName ?? "none"}; "
            + $"with a box at {box.Position} (room proper {room?.ProperRoom}): spot {after}, box chosen {boxAfter == box}; "
            + $"job {job?.def?.defName ?? "none"} at {job?.targetA.Cell.ToString() ?? "-"} with target B {job?.targetB.Thing?.def.defName ?? "none"}";
        ticks = stops = stopsAway = maxMotes = motesOutside = notAtPlay = 0;
        wasStopped = false;
        armed = true;
        return true;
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
        if (stopped && !wasStopped)
        {
            stops++;
            if (!playroom.Contains(child.Position) || !child.Position.InHorDistOf(box.Position, ToyPlaySpot.BoxRadius))
                stopsAway++;
        }
        wasStopped = stopped;
        // The driver's own list: the game keeps no list of motes to count them from.
        if (ToyMotesField?.GetValue(child.jobs.curDriver) is List<Mote> motes)
        {
            int live = 0;
            for (int i = 0; i < motes.Count; i++)
            {
                if (motes[i].Destroyed || motes[i].def != ThingDefOf.Mote_Toy)
                    continue;
                live++;
                if (!playroom.Contains(motes[i].Position))
                    motesOutside++;
            }
            maxMotes = Mathf.Max(maxMotes, live);
        }
    }

    public static string Check()
    {
        if (!armed)
            return "SKIP not set up";
        armed = false;
        Map map = child.Map;

        string bonus = "bonus not measured";
        bool bonusOk = false;
        PlushToy toy = child.HeldToy();
        var toil = child.CurJobDef == playDef ? CurToilProperty?.GetValue(child.jobs.curDriver) as Toil : null;
        if (toy != null && toil?.tickIntervalAction != null)
        {
            const int Ticks = 100;
            child.needs.learning.CurLevel = 0.2f;
            float plain = LearningUtility.NeedSatisfiedPerTick * LearningUtility.LearningRateFactor(child) * Ticks;
            toil.tickIntervalAction(Ticks);
            float gained = child.needs.learning.CurLevel - 0.2f;
            float expected = plain * (1f + JobDriver_ToyPlay.ToyBonusPerQuality * toy.QualityFactor() + JobDriver_ToyPlay.ToyBoxBonus);
            bonusOk = Mathf.Abs(gained - expected) < 0.00001f;
            bonus = $"one {Ticks}-tick interval gained {gained:0.######} (plain {plain:0.######}, expected {expected:0.######}, toy quality factor {toy.QualityFactor():0.##})";
        }

        string inspect = box.GetInspectString();
        string line = "PLT_ToyBoxToyPlay".Translate(JobDriver_ToyPlay.ToyBoxBonus.ToStringPercent());
        bool inspectOk = inspect.Contains(line) && line.Contains("10%");

        // A box in the child's own bedroom wins over the one it is playing beside.
        Thing bedroomBox = ThingMaker.MakeThing(ThingDefOf.ToyBox, GenStuff.DefaultStuffFor(ThingDefOf.ToyBox));
        bedroomBox.SetFaction(Faction.OfPlayer);
        IntVec3 bedroomBoxCell = IntVec3.Invalid;
        foreach (IntVec3 cell in bedroom)
        {
            if (cell.Standable(map) && cell.GetFirstPawn(map) == null)
            {
                bedroomBoxCell = cell;
                break;
            }
        }
        bool bedroomWins = false;
        IntVec3 bedroomSpot = IntVec3.Invalid;
        if (bedroomBoxCell.IsValid)
        {
            GenSpawn.Spawn(bedroomBox, bedroomBoxCell, map);
            bedroomSpot = ToyPlaySpot.Choose(child, out Thing chosen);
            bedroomWins = chosen == bedroomBox && bedroom.Contains(bedroomSpot);
            bedroomBox.Destroy();
        }

        bool pass = setUpOk && notAtPlay == 0 && stops >= StopsWanted && stopsAway == 0
            && maxMotes >= JobDriver_ToyPlay.ToyMotesPerStop && maxMotes <= JobDriver_ToyPlay.MaxToyMotes && motesOutside == 0
            && bonusOk && inspectOk && bedroomWins;
        return (pass ? "PASS " : "FAIL ") + setUpNote + $"; {stops} stops in {ticks} ticks, {stopsAway} away from the box, "
            + $"ticks not at play {notAtPlay}, most toy motes at once {maxMotes} (the driver keeps {JobDriver_ToyPlay.MaxToyMotes}), "
            + $"mote ticks outside the room {motesOutside}, {bonus}, inspect line '{line}' shown {inspectOk}, "
            + $"a box in the bedroom at {bedroomBoxCell} wins {bedroomWins} (spot {bedroomSpot})";
    }
}
#endif

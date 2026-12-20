#if PLT_VISUAL_PROBE
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using RimWorld;
using Verse;
using Verse.AI;

namespace PlushToys;

// Probe checks for a toy that is let go of when its holder dies or is downed
// (Pawn_DropAndForbidEverything_Patch, the "Taint toys on death" setting) and for a toy drawn
// smaller where it shares a cell (Graphic_ToyOnGround.SharedCellScale). Compiled only with
// -p:VisualProbe=true; VisualProbe calls them and logs the verdicts.
//
// What each proves, with the settings forced in memory and put back in a finally, never saved:
//   - CheckDropOnDeath, an adult player-faction holder killed with Pawn.Kill(null), four runs:
//     drop off and taint on, the toy is still worn by the dead pawn and tainted; drop on and
//     taint on, the toy lies on the map within two cells of the corpse, no longer worn,
//     tainted and not forbidden; drop on and taint off, it lies there untainted; drop off
//     and taint off, it is still worn and untainted. Then three more with drop on, for the
//     rule that forbids the dropped toy (ToyUtility.ForbiddenWhenDropped): a holder of a
//     faction at peace with the player and a holder of no faction each leave it not
//     forbidden, and a holder of a hostile faction leaves it forbidden.
//   - CheckDropOnDowned, four runs. Drop off: an adult holder downed keeps the toy. Drop on:
//     the toy lies beside the downed holder, not worn, untainted, not forbidden, and the
//     holding-toy hediff is gone. Drop on, the holder lying in a bed (SetUpBed, ready by the
//     time this runs): it keeps the toy. Drop on, a baby (Biotech) made downed: it keeps the
//     toy.
//   - CheckSharedCell, a vanilla shelf built in the probe area: a toy and a stack of silver
//     in one slot cell and two toys in another each report MultipleItemsPerCellDrawn, a toy
//     alone in a slot cell and a toy alone on the floor do not, and each draws through
//     Graphic_ToyOnGround. The shelf, its items and the lone toy are left standing for the
//     beds shot, which covers them.
//
// Engine facts relied on (1.7.5041 rev1065, decompile-verified):
//   - HealthUtility.DamageUntilDowned(pawn, allowBleedingWounds: false) wounds a pawn that
//     cannot die of it until Pawn_HealthTracker.CheckForStateChange makes it downed
//     (MakeDowned, which calls Pawn.DropAndForbidEverything(true, true) on a spawned pawn). A
//     player pawn has no chance to die when downed.
//   - A baby is already downed once it exists; its private Pawn_HealthTracker.healthState is
//     set back to Mobile and CheckForStateChange(null, null) takes it through MakeDowned again
//     (ShouldBeDowned is true for a life stage that is alwaysDowned).
//   - RestUtility.CurrentBed needs the holder's posture to be lying in bed and a bed occupant
//     slot, which the job's first ticks set, so the bed holder is put to bed at setup and
//     downed after the settling ticks.
//   - Pawn.Kill for a player pawn adds a death letter and a thought for every other colonist;
//     the letters made are removed again, the thoughts left (a death memory, not read by any
//     other check). Downing adds none that matter, but starts a tutor lesson a player who
//     has not met it sees; the lesson is dismissed. Pawn.Kill with no damage info blames
//     no one, so the death of another faction's pawn costs no goodwill.
//   - GenSpawn.Spawn of an item into a cell already at its edifice's MaxItemsInCell moves an
//     older item aside, so a shelf that holds less than two per cell shows as fewer items.
public static class Probe_DownedAndDead
{
    private static readonly AccessTools.FieldRef<Pawn_HealthTracker, PawnHealthState> HealthState =
        AccessTools.FieldRefAccess<Pawn_HealthTracker, PawnHealthState>("healthState");

    // How near the corpse or the downed pawn the dropped toy must lie: GenPlace's near search
    // starts at the pawn's cell and moves out only when it is not free.
    private const int NearCells = 2;

    // Where the holders are killed and downed. VisualProbe lays out nothing there, and any
    // blood is cleared away after each run.
    public static IntVec3 Testbed(IntVec3 mapCenter) => new IntVec3(mapCenter.x + 18, 0, mapCenter.z + 6);

    private static IntVec3 BedCell(IntVec3 mapCenter) => new IntVec3(mapCenter.x + 20, 0, mapCenter.z + 2);

    private static Building_Bed bed;
    private static Pawn bedHolder;
    private static PlushToy bedToy;

    private static ToyLook Look => ToyLineup.LookOf("Husky");

    // A holder asleep in a bed, for the "in a bed" run of CheckDropOnDowned, which runs after
    // the settling ticks.
    public static void SetUpBed(Map map, IntVec3 mapCenter)
    {
        ThingDef def = ThingDefOf.Bed;
        bed = (Building_Bed)ThingMaker.MakeThing(def, GenStuff.DefaultStuffFor(def));
        bed.SetFaction(Faction.OfPlayer);
        GenSpawn.Spawn(bed, BedCell(mapCenter), map, Rot4.North);
        bedHolder = ToyLineup.MakePawn(DevelopmentalStage.Adult, false);
        GenSpawn.Spawn(bedHolder, bed.Position, map);
        bedToy = ToyLineup.GiveToy(bedHolder, Look);
        bedHolder.ownership.ClaimBedIfNonMedical(bed);
        Job job = JobMaker.MakeJob(JobDefOf.LayDown, bed);
        job.forceSleep = true;
        bedHolder.jobs.StartJob(job, JobCondition.InterruptForced);
    }

    private static void Force(bool dropOnDeath, bool dropOnDowned, bool taintOnDeath)
    {
        PlushToysSettings settings = PlushToysMod.Settings;
        settings.dropOnDeath = dropOnDeath;
        settings.dropOnDowned = dropOnDowned;
        settings.taintOnDeath = taintOnDeath;
        ToyUtility.ApplyTaintSetting();
    }

    private static string Verdict(List<string> problems, List<string> notes) =>
        (problems.Count == 0 ? "PASS " : "FAIL ") + string.Join("; ", notes)
        + (problems.Count > 0 ? "; problems: " + string.Join("; ", problems) : "");

    // ----- Death -----

    public static string CheckDropOnDeath(Map map, IntVec3 cell)
    {
        var problems = new List<string>();
        var notes = new List<string>();
        PlushToysSettings settings = PlushToysMod.Settings;
        (bool death, bool downed, bool taint) saved = (settings.dropOnDeath, settings.dropOnDowned, settings.taintOnDeath);
        try
        {
            Faction player = Faction.OfPlayer;
            DeathRun("drop off, taint on", map, cell, drop: false, taint: true, player, expectForbidden: false, problems, notes);
            DeathRun("drop on, taint on", map, cell, drop: true, taint: true, player, expectForbidden: false, problems, notes);
            DeathRun("drop on, taint off", map, cell, drop: true, taint: false, player, expectForbidden: false, problems, notes);
            DeathRun("drop off, taint off", map, cell, drop: false, taint: false, player, expectForbidden: false, problems, notes);

            Faction peaceful = OtherFaction(hostile: false);
            Faction enemy = OtherFaction(hostile: true);
            if (peaceful == null)
                problems.Add("drop on, a peaceful holder: no faction at peace with the player in this world");
            else
                DeathRun($"drop on, a peaceful holder ({peaceful.def.defName})", map, cell, drop: true, taint: true, peaceful, expectForbidden: false, problems, notes);
            DeathRun("drop on, a holder of no faction", map, cell, drop: true, taint: true, null, expectForbidden: false, problems, notes);
            if (enemy == null)
                problems.Add("drop on, a hostile holder: no faction hostile to the player in this world");
            else
                DeathRun($"drop on, a hostile holder ({enemy.def.defName})", map, cell, drop: true, taint: true, enemy, expectForbidden: true, problems, notes);
        }
        finally
        {
            Force(saved.death, saved.downed, saved.taint);
        }
        return Verdict(problems, notes);
    }

    // A humanlike faction of the world that is, or is not, hostile to the player.
    private static Faction OtherFaction(bool hostile) =>
        Find.FactionManager.AllFactionsVisible.FirstOrDefault(faction =>
            !faction.IsPlayer && faction.def.humanlikeFaction && faction.HostileTo(Faction.OfPlayer) == hostile);

    private static void DeathRun(string label, Map map, IntVec3 cell, bool drop, bool taint,
        Faction holderFaction, bool expectForbidden, List<string> problems, List<string> notes)
    {
        Force(dropOnDeath: drop, dropOnDowned: false, taintOnDeath: taint);
        Pawn pawn = ToyLineup.MakePawn(DevelopmentalStage.Adult, false);
        if (pawn.Faction != holderFaction)
            pawn.SetFaction(holderFaction);
        GenSpawn.Spawn(pawn, cell, map);
        PlushToy toy = ToyLineup.GiveToy(pawn, Look);
        List<Letter> lettersBefore = Find.LetterStack.LettersListForReading.ToList();
        try
        {
            pawn.Kill(null);
            Corpse corpse = pawn.Corpse;
            if (!pawn.Dead || corpse == null || !corpse.Spawned)
            {
                problems.Add($"{label}: the holder is dead {pawn.Dead}, corpse spawned {corpse?.Spawned ?? false}");
                return;
            }
            bool worn = pawn.HeldToy() == toy;
            bool onMap = toy.Spawned && toy.Map == map;
            int distance = onMap ? (toy.Position - corpse.Position).LengthHorizontalSquared : -1;
            bool forbidden = toy.IsForbidden(Faction.OfPlayer);
            notes.Add($"{label}: worn {worn}, on map {onMap}"
                + (onMap ? $" at {toy.Position} (corpse {corpse.Position})" : "")
                + $", tainted {toy.WornByCorpse}, forbidden {forbidden}");
            if (drop)
            {
                if (worn || !onMap)
                    problems.Add($"{label}: the toy was not dropped (worn {worn}, on map {onMap})");
                else if (distance > NearCells * NearCells)
                    problems.Add($"{label}: the toy lies {toy.Position}, more than {NearCells} cells from the corpse at {corpse.Position}");
                if (forbidden != expectForbidden)
                    problems.Add($"{label}: the dropped toy is forbidden {forbidden}, expected {expectForbidden}");
            }
            else if (!worn || onMap)
            {
                problems.Add($"{label}: the toy left the corpse (worn {worn}, on map {onMap})");
            }
            if (toy.WornByCorpse != taint)
                problems.Add($"{label}: tainted {toy.WornByCorpse}, expected {taint}");
        }
        finally
        {
            foreach (Letter letter in Find.LetterStack.LettersListForReading.Where(l => !lettersBefore.Contains(l)).ToList())
                Find.LetterStack.RemoveLetter(letter);
            Dispose(pawn, toy, map, cell);
        }
    }

    // ----- Downed -----

    public static string CheckDropOnDowned(Map map, IntVec3 cell)
    {
        var problems = new List<string>();
        var notes = new List<string>();
        PlushToysSettings settings = PlushToysMod.Settings;
        (bool death, bool downed, bool taint) saved = (settings.dropOnDeath, settings.dropOnDowned, settings.taintOnDeath);
        try
        {
            DownedRun("drop off", map, cell, drop: false, expectDropped: false, problems, notes);
            DownedRun("drop on", map, cell, drop: true, expectDropped: true, problems, notes);
            Force(dropOnDeath: false, dropOnDowned: true, taintOnDeath: true);
            DownedInBed(map, problems, notes);
            DownedBaby(map, cell, problems, notes);
        }
        finally
        {
            Force(saved.death, saved.downed, saved.taint);
            Find.ActiveLesson?.Deactivate();
        }
        return Verdict(problems, notes);
    }

    private static int Hands(Pawn pawn) =>
        pawn.health.hediffSet.GetNotMissingParts().Count(part => part.def == BodyPartDefOf.Hand);

    private static void DownedRun(string label, Map map, IntVec3 cell, bool drop, bool expectDropped,
        List<string> problems, List<string> notes)
    {
        Force(dropOnDeath: false, dropOnDowned: drop, taintOnDeath: true);
        Pawn pawn = ToyLineup.MakePawn(DevelopmentalStage.Adult, false);
        GenSpawn.Spawn(pawn, cell, map);
        PlushToy toy = ToyLineup.GiveToy(pawn, Look);
        int handsBefore = Hands(pawn);
        try
        {
            HealthUtility.DamageUntilDowned(pawn, allowBleedingWounds: false);
            bool worn = pawn.HeldToy() == toy;
            bool onMap = toy.Spawned && toy.Map == map;
            bool forbidden = toy.IsForbidden(Faction.OfPlayer);
            bool hediff = pawn.health.hediffSet.HasHediff(PLT_DefOf.PLT_HoldingToy);
            int hands = Hands(pawn);
            notes.Add($"{label}: downed {pawn.Downed}, worn {worn}, on map {onMap}"
                + (onMap ? $" at {toy.Position} (pawn {pawn.Position})" : "")
                + $", tainted {toy.WornByCorpse}, forbidden {forbidden}, hediff {hediff}, hands {handsBefore} -> {hands}");
            if (!pawn.Downed)
            {
                problems.Add($"{label}: the holder was not downed");
                return;
            }
            if (hands != handsBefore)
                problems.Add($"{label}: the wounds cost a hand, so a dropped toy would prove nothing");
            if (expectDropped)
            {
                if (worn || !onMap)
                    problems.Add($"{label}: the toy was not dropped (worn {worn}, on map {onMap})");
                else if ((toy.Position - pawn.Position).LengthHorizontalSquared > NearCells * NearCells)
                    problems.Add($"{label}: the toy lies {toy.Position}, more than {NearCells} cells from the pawn at {pawn.Position}");
                if (toy.WornByCorpse)
                    problems.Add($"{label}: the dropped toy is tainted");
                if (forbidden)
                    problems.Add($"{label}: the dropped toy is forbidden for a player holder");
                if (hediff)
                    problems.Add($"{label}: the holding-toy hediff is still there");
            }
            else if (!worn || onMap)
            {
                problems.Add($"{label}: the toy was let go of (worn {worn}, on map {onMap})");
            }
        }
        finally
        {
            Dispose(pawn, toy, map, cell);
        }
    }

    private static void DownedInBed(Map map, List<string> problems, List<string> notes)
    {
        const string label = "drop on, in a bed";
        if (bedHolder == null || bedToy == null || bed == null)
        {
            problems.Add($"{label}: the bed holder was not set up");
            return;
        }
        Pawn pawn = bedHolder;
        PlushToy toy = bedToy;
        IntVec3 cell = pawn.Position;
        try
        {
            bool inBed = pawn.InBed();
            if (!inBed)
            {
                problems.Add($"{label}: the holder is not in the bed to begin with (spawned {pawn.Spawned}, "
                    + $"job {pawn.CurJobDef?.defName ?? "none"}, posture {pawn.GetPosture()})");
                return;
            }
            HealthUtility.DamageUntilDowned(pawn, allowBleedingWounds: false);
            bool worn = pawn.HeldToy() == toy;
            bool onMap = toy.Spawned;
            notes.Add($"{label}: in bed before {inBed}, downed {pawn.Downed}, worn {worn}, on map {onMap}");
            if (!pawn.Downed)
                problems.Add($"{label}: the holder was not downed");
            else if (!worn || onMap)
                problems.Add($"{label}: the toy was let go of (worn {worn}, on map {onMap})");
        }
        finally
        {
            Dispose(pawn, toy, map, cell);
            if (!bed.Destroyed)
                bed.Destroy();
            bed = null;
            bedHolder = null;
            bedToy = null;
        }
    }

    private static void DownedBaby(Map map, IntVec3 cell, List<string> problems, List<string> notes)
    {
        const string label = "drop on, a baby";
        if (!ModsConfig.BiotechActive)
        {
            notes.Add(label + ": skipped (no Biotech)");
            return;
        }
        Pawn baby = ToyLineup.MakePawn(DevelopmentalStage.Baby, false);
        GenSpawn.Spawn(baby, cell, map);
        PlushToy toy = ToyLineup.GiveToy(baby, Look);
        try
        {
            bool always = baby.ageTracker.CurLifeStage.alwaysDowned;
            bool wasDowned = baby.Downed;
            HealthState(baby.health) = PawnHealthState.Mobile;
            baby.health.CheckForStateChange(null, null);
            bool worn = baby.HeldToy() == toy;
            bool onMap = toy.Spawned;
            notes.Add($"{label}: alwaysDowned {always}, downed before {wasDowned}, downed after {baby.Downed}, "
                + $"worn {worn}, on map {onMap}");
            if (!always)
                problems.Add($"{label}: the baby's life stage is not alwaysDowned");
            else if (!baby.Downed)
                problems.Add($"{label}: the baby was not made downed again, so the run proves nothing");
            else if (!worn || onMap)
                problems.Add($"{label}: the toy was let go of (worn {worn}, on map {onMap})");
        }
        finally
        {
            Dispose(baby, toy, map, cell);
        }
    }

    // Removes what a run made: the pawn or its corpse, the toy wherever it ended up, and any
    // blood around the testbed.
    private static void Dispose(Pawn pawn, PlushToy toy, Map map, IntVec3 cell)
    {
        Corpse corpse = pawn.Corpse;
        if (corpse != null && !corpse.Destroyed)
            corpse.Destroy();
        else if (!pawn.Dead && !pawn.Destroyed)
            pawn.Destroy();
        if (!toy.Destroyed)
            toy.Destroy();
        foreach (IntVec3 c in CellRect.CenteredOn(cell, 4).ClipInsideMap(map))
        {
            foreach (Thing t in map.thingGrid.ThingsListAt(c).Where(t => t is Filth).ToList())
                t.Destroy();
        }
    }

    // ----- Shared cell -----

    // shelfCell is where the shelf is built, loneCell a floor cell for a toy on its own; the
    // detail names every cell so the toys can be found in the beds shot.
    public static string CheckSharedCell(Map map, IntVec3 shelfCell, IntVec3 loneCell)
    {
        var problems = new List<string>();
        var notes = new List<string>();
        ThingDef shelfDef = ThingDef.Named("Shelf");
        var shelf = (Building_Storage)ThingMaker.MakeThing(shelfDef, GenStuff.DefaultStuffFor(shelfDef));
        shelf.SetFaction(Faction.OfPlayer);
        GenSpawn.Spawn(shelf, shelfCell, map);
        List<IntVec3> slots = shelf.AllSlotCellsList();
        notes.Add($"shelf at {shelfCell}, {slots.Count} slot cell(s) {string.Join(" ", slots)}, max items per cell {shelf.MaxItemsInCell}");
        if (slots.Count == 0 || shelf.MaxItemsInCell < 2)
        {
            problems.Add($"the shelf cannot hold two items in a cell (slots {slots.Count}, max {shelf.MaxItemsInCell})");
            return Verdict(problems, notes);
        }

        var sharing = new List<(string what, PlushToy toy)>();
        var alone = new List<(string what, PlushToy toy)>();

        PlushToy withSilver = VisualProbe.GroundToy(map, slots[0], ToyLineup.LookOf("Husky"), null);
        Thing silver = ThingMaker.MakeThing(ThingDefOf.Silver);
        silver.stackCount = 10;
        GenSpawn.Spawn(silver, slots[0], map);
        sharing.Add(($"toy with silver at {slots[0]}", withSilver));

        if (slots.Count >= 2)
        {
            sharing.Add(($"first of two toys at {slots[1]}", VisualProbe.GroundToy(map, slots[1], ToyLineup.LookOf("Thrumbo"), null)));
            sharing.Add(($"second of two toys at {slots[1]}", VisualProbe.GroundToy(map, slots[1], ToyLineup.LookOf("Husky"), UnityEngine.Color.magenta)));
        }
        if (slots.Count >= 3)
            alone.Add(($"toy alone in shelf cell {slots[2]}", VisualProbe.GroundToy(map, slots[2], ToyLineup.LookOf("Husky"), null)));
        alone.Add(($"toy alone on the floor at {loneCell}", VisualProbe.GroundToy(map, loneCell, ToyLineup.LookOf("Husky"), null)));

        foreach ((string what, PlushToy toy) in sharing)
        {
            bool shared = toy.Spawned && toy.MultipleItemsPerCellDrawn();
            int items = toy.Spawned ? toy.Position.GetItemCount(map) : -1;
            notes.Add($"{what}: items in cell {items}, shared {shared}, graphic {toy.Graphic?.GetType().Name ?? "none"}");
            if (!shared)
                problems.Add($"{what}: not drawn as sharing its cell (spawned {toy.Spawned}, {items} item(s) there)");
            if (toy.Graphic is not Graphic_ToyOnGround)
                problems.Add($"{what}: draws as {toy.Graphic?.GetType().Name ?? "nothing"}, not Graphic_ToyOnGround");
        }
        foreach ((string what, PlushToy toy) in alone)
        {
            bool shared = toy.Spawned && toy.MultipleItemsPerCellDrawn();
            int items = toy.Spawned ? toy.Position.GetItemCount(map) : -1;
            notes.Add($"{what}: items in cell {items}, shared {shared}, graphic {toy.Graphic?.GetType().Name ?? "none"}");
            if (shared)
                problems.Add($"{what}: drawn as sharing its cell with {items} item(s) there");
            if (toy.Graphic is not Graphic_ToyOnGround)
                problems.Add($"{what}: draws as {toy.Graphic?.GetType().Name ?? "nothing"}, not Graphic_ToyOnGround");
        }
        return Verdict(problems, notes);
    }
}
#endif

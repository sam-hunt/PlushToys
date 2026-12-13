#if PLT_VISUAL_PROBE
using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using LudeonTK;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;
using Verse.AI;

namespace PlushToys;

// Dev-only screenshot driver, compiled only with -p:VisualProbe=true and active only when the
// game was started with -pltprobe (Scripts/visual-probe.py does both). Once a map exists it
// clears an area, lays the toy lineup and a group of beds, lets the game tick briefly, then
// takes named screenshots and quits the game. Beside the lineup it sets up the cases that are
// read from the trace instead of seen (each logs "probe: check <name>: PASS|FAIL|SKIP ..."):
// a statue of a toy holder, the first-load allowance, generated children, trader stock, a
// holder losing both hands, and the fetch-then-play job queue.
//
// Engine facts relied on (1.7.5028 rev893, decompile-verified):
//   - The game instantiates every GameComponent subclass with a Game argument and calls
//     GameComponentUpdate once per rendered frame, paused or not.
//   - ScreenshotTaker.TakeNonSteamShot(name) writes <save data>/Screenshots/<name>.png through
//     ScreenCapture.CaptureScreenshot, which lands at the end of the frame, so shots are spaced
//     a few frames apart.
//   - UIRoot.screenshotMode.Active hides the UI; Window.drawInScreenshotMode is true by default,
//     so open windows are closed instead.
//   - CameraDriver.SetRootPosAndSize moves the camera; zoom is clamped to
//     config.sizeRange, whose default minimum (11) is lowered to frame the lineup tightly.
//   - A pawn is laid in a bed with a LayDown job (forceSleep) after claiming the bed.
//   - Root.Shutdown() ends the game.
// Heartbeat from boot onward, so a run that never reaches a map still shows how far it got.
[StaticConstructorOnStartup]
public static class VisualProbeBoot
{
    private static int updates;
    private static readonly System.Diagnostics.Stopwatch Clock = System.Diagnostics.Stopwatch.StartNew();
    private static long nextBeat;

    static VisualProbeBoot()
    {
        if (!GenCommandLine.CommandLineArgPassed("pltprobe"))
            return;
        new Harmony("shunter.plushtoys.probe").Patch(AccessTools.Method(typeof(Root), nameof(Root.Update)),
            postfix: new HarmonyMethod(typeof(VisualProbeBoot), nameof(Beat)));
        VisualProbe.Trace("probe: startup reached");
    }

    public static void Beat()
    {
        updates++;
        if (Clock.ElapsedMilliseconds >= nextBeat)
        {
            nextBeat = Clock.ElapsedMilliseconds + 5000;
            VisualProbe.Trace($"probe: root update {updates} state {Current.ProgramState} "
                + $"event {LongEventHandler.AnyEventNowOrWaiting} scene {UnityEngine.SceneManagement.SceneManager.GetActiveScene().name}");
        }
    }
}

public class VisualProbe : GameComponent
{
    private const int StepGapFrames = 10;

    private readonly bool active = GenCommandLine.CommandLineArgPassed("pltprobe");
    private int frames;
    private int stage;
    private int stageFrames;
    private int settleStartTick;
    private bool done;

    private IntVec3 lineupOrigin;
    private IntVec3 bedsCenter;
    private List<LineupEntry> lineup;
    private readonly List<Pawn> sleepers = new List<Pawn>();

    public VisualProbe(Game game)
    {
    }

    public override void GameComponentUpdate()
    {
        if (!active || done)
            return;
        frames++;
        if (frames % 300 == 1)
            Trace($"probe: frame {frames} stage {stage} state {Current.ProgramState}");
        try
        {
            Step();
        }
        catch (Exception ex)
        {
            Trace("probe: failed in stage " + stage);
            Log.Error("[Plush Toys] probe: exception in stage " + stage + ": " + ex);
            Quit();
        }
    }

    private void Step()
    {
        stageFrames++;
        switch (stage)
        {
            case 0:
                if (Current.ProgramState == ProgramState.Playing && Find.CurrentMap != null
                    && !LongEventHandler.AnyEventNowOrWaiting && frames > 180)
                    Advance();
                break;
            case 1:
                SetNoon(Find.CurrentMap);
                SetUp(Find.CurrentMap);
                settleStartTick = Find.TickManager.TicksGame;
                Find.TickManager.CurTimeSpeed = TimeSpeed.Fast;
                Advance();
                break;
            case 2:
                if (Find.TickManager.TicksGame - settleStartTick > 600 || stageFrames > 1500)
                {
                    Find.TickManager.CurTimeSpeed = TimeSpeed.Paused;
                    ReapplyFacings();
                    Check("toy play after settling", ToyPlayAfterSettling);
                    Find.UIRoot.screenshotMode.Active = true;
                    foreach (Window w in new List<Window>(Find.WindowStack.Windows))
                        w.Close(false);
                    Prepare();
                    Advance();
                }
                break;
            case 3:
                Frame(LineupCenter(), 6f);
                Advance();
                break;
            case 4:
                Shot("PLT_probe_lineup_side");
                Advance();
                break;
            case 5:
                Frame(BedsCenter(), 6f);
                Advance();
                break;
            case 6:
                Shot("PLT_probe_beds_side");
                Advance();
                break;
            case 7:
                SetPose(ToyPose.Front);
                Frame(LineupCenter(), 6f);
                Advance();
                break;
            case 8:
                Shot("PLT_probe_lineup_front");
                Advance();
                break;
            case 9:
                SetPose(ToyPose.Side);
                Frame(LineupCenter(), 30f);
                Advance();
                break;
            case 10:
                Shot("PLT_probe_zoomedout");
                Advance();
                break;
            case 11:
                PlushToysMod.Settings.showHeldToys = false;
                PlushToysMod.Settings.Apply();
                Frame(LineupCenter(), 6f);
                Advance();
                break;
            case 12:
                Shot("PLT_probe_lineup_hidden");
                PlushToysMod.Settings.showHeldToys = true;
                PlushToysMod.Settings.Apply();
                Advance();
                break;
            default:
                Trace("probe: done");
                Quit();
                break;
        }
    }

    // Moves to the next stage after a few frames, so the previous change has been drawn.
    private void Advance()
    {
        stage++;
        stageFrames = -StepGapFrames;
    }

    private void SetUp(Map map)
    {
        IntVec3 c = map.Center;
        lineupOrigin = new IntVec3(c.x - 12, 0, c.z + 4);
        bedsCenter = new IntVec3(c.x + 3, 0, c.z);
        var area = new CellRect(c.x - 16, c.z - 9, 40, 19);

        foreach (Pawn p in new List<Pawn>(map.mapPawns.AllPawnsSpawned))
            p.DeSpawn();
        TerrainDef floor = DefDatabase<TerrainDef>.GetNamedSilentFail("Concrete") ?? TerrainDefOf.Soil;
        foreach (IntVec3 cell in area)
        {
            map.roofGrid.SetRoof(cell, null);
            foreach (Thing t in new List<Thing>(map.thingGrid.ThingsListAt(cell)))
            {
                if (!(t is Pawn) && !t.Destroyed && t.def.destroyable)
                    t.Destroy();
            }
            map.terrainGrid.SetTerrain(cell, floor);
            map.snowGrid.SetDepth(cell, 0f);
            map.fogGrid.Unfog(cell);
        }
        Trace("probe: cleared " + area + " and laid " + floor.defName);

        lineup = ToyLineup.Spawn(map, lineupOrigin);
        foreach (LineupEntry e in lineup)
        {
            Trace($"probe: legend row={e.row} col={e.column} cell={e.cell} "
                + $"facing={e.facing} pawn={e.pawn.LabelShort} ({e.description}) "
                + $"toy={e.toy.Kind?.defName ?? "none"}");
        }
        SetUpBeds(map);
        SetUpExtras(map);
    }

    // Midday light, whatever hour the scenario starts at.
    private static void SetNoon(Map map)
    {
        int hours = (13 - GenLocalDate.HourOfDay(map) + 24) % 24;
        if (hours > 0)
            Find.TickManager.DebugSetTicksGame(Find.TickManager.TicksGame + hours * 2500);
        Trace("probe: advanced " + hours + " h to midday");
    }

    // ----- Cases beside the lineup (columns 8 to 10 right of its origin) -----

    private Pawn fetcher;
    private Pawn player;

    private IntVec3 Extra(int dx, int dz) => new IntVec3(lineupOrigin.x + dx, 0, lineupOrigin.z + dz);

    private void SetUpExtras(Map map)
    {
        ToyLook husky = ToyLineup.LookOf("Husky");

        // A dyed toy in the hand and on the ground, beside undyed ones: all should look alike.
        Pawn dyed = ToyLineup.MakePawn(DevelopmentalStage.Adult, false);
        GenSpawn.Spawn(dyed, Extra(8, 0), map);
        PlushToy dyedToy = ToyLineup.GiveToy(dyed, husky);
        dyedToy.DrawColor = Color.magenta;
        dyed.drafter.Drafted = true;
        dyed.Rotation = Rot4.South;
        lineup.Add(new LineupEntry { row = 0, column = 4, cell = dyed.Position, facing = Rot4.South, pawn = dyed, toy = dyedToy, description = "adult, dyed toy" });
        GroundToy(map, Extra(8, -2), husky, Color.magenta);
        GroundToy(map, Extra(9, -2), husky, null);
        GroundToy(map, Extra(10, -2), ToyLineup.LookOf("Thrumbo"), null);

        Check("statue", () => CheckStatue(map));
        Check("lost hands", () => CheckLostHands(map, husky));
        Check("first-load allowance", () => CheckAllowance(map));
        Check("generated children", CheckGeneratedChildren);
        Check("trader stock", () => CheckTraderStock(map));
        Check("toy play jobs", () => CheckToyPlayJobs(map, husky));
    }

    private static void GroundToy(Map map, IntVec3 cell, ToyLook look, Color? dye)
    {
        var toy = (PlushToy)ThingMaker.MakeThing(PLT_DefOf.PLT_PlushToy);
        if (look.IsValid)
            toy.SetLook(look);
        if (dye.HasValue)
            toy.DrawColor = dye.Value;
        GenSpawn.Spawn(toy, cell, map);
    }

    private static void Check(string name, Func<string> body)
    {
        string result;
        try
        {
            result = body();
        }
        catch (Exception ex)
        {
            result = "FAIL exception " + ex;
        }
        Trace("probe: check " + name + ": " + result);
    }

    private static string Verdict(bool pass, string detail) => (pass ? "PASS " : "FAIL ") + detail;

    // The statue's rebuilt toy must carry the subject's look, which proves both CompStatue hook
    // patches run.
    private string CheckStatue(Map map)
    {
        if (!ModsConfig.OdysseyActive)
            return "SKIP no Odyssey";
        Pawn subject = lineup[0].pawn;
        Thing statue = CompStatue.GenerateSpecificStatue(lineup[1].pawn, subject);
        GenSpawn.Spawn(statue, Extra(10, 0), map);
        var fake = (Pawn)AccessTools.Field(typeof(CompStatue), "fakePawn").GetValue(statue.TryGetComp<CompStatue>());
        PlushToy copy = fake?.HeldToy();
        PlushToy original = subject.HeldToy();
        return Verdict(copy != null && original != null && copy.Look == original.Look,
            $"subject toy {original?.Kind?.defName ?? "none"}, statue toy {copy?.Kind?.defName ?? "none"}");
    }

    // Losing both hands must drop the toy at the pawn's feet and lift the hediff.
    private string CheckLostHands(Map map, ToyLook look)
    {
        Pawn pawn = ToyLineup.MakePawn(DevelopmentalStage.Adult, false);
        GenSpawn.Spawn(pawn, Extra(8, -4), map);
        PlushToy toy = ToyLineup.GiveToy(pawn, look);
        bool hadHediff = pawn.health.hediffSet.HasHediff(PLT_DefOf.PLT_HoldingToy);
        foreach (BodyPartRecord hand in pawn.health.hediffSet.GetNotMissingParts().Where(part => part.def == BodyPartDefOf.Hand).ToList())
            pawn.health.AddHediff(HediffDefOf.MissingBodyPart, hand);
        bool pass = hadHediff && pawn.HeldToy() == null && !toy.Destroyed && toy.Spawned
            && toy.Position == pawn.Position && !pawn.health.hediffSet.HasHediff(PLT_DefOf.PLT_HoldingToy);
        return Verdict(pass, $"hediff before {hadHediff}, held after {pawn.HeldToy() != null}, toy spawned {toy.Spawned} "
            + $"at {(toy.Spawned ? toy.Position.ToString() : "-")} (pawn {pawn.Position}), forbidden {toy.IsForbidden(Faction.OfPlayer)}, "
            + $"hediff after {pawn.health.hediffSet.HasHediff(PLT_DefOf.PLT_HoldingToy)}");
    }

    private Zone_Stockpile stockpile;

    // A default stockpile and a shelf get the toy back; a stockpile with one Core sibling
    // unticked does not; of the default policies only Anything and Nudist do.
    private string CheckAllowance(Map map)
    {
        ThingDef toy = PLT_DefOf.PLT_PlushToy;
        stockpile = new Zone_Stockpile(StorageSettingsPreset.DefaultStockpile, map.zoneManager);
        map.zoneManager.RegisterZone(stockpile);
        for (int dx = 8; dx <= 10; dx++)
            stockpile.AddCell(Extra(dx, -6));
        var edited = new Zone_Stockpile(StorageSettingsPreset.DefaultStockpile, map.zoneManager);
        map.zoneManager.RegisterZone(edited);
        edited.AddCell(Extra(8, -7));
        edited.AddCell(Extra(9, -7));
        edited.settings.filter.SetAllow(ThingDef.Named("Apparel_Parka"), false);
        ThingDef shelfDef = ThingDef.Named("Shelf");
        var shelf = (Building_Storage)ThingMaker.MakeThing(shelfDef, GenStuff.DefaultStuffFor(shelfDef));
        shelf.SetFaction(Faction.OfPlayer);
        GenSpawn.Spawn(shelf, Extra(9, -4), map);

        bool before = stockpile.settings.filter.Allows(toy) && shelf.GetStoreSettings().filter.Allows(toy);
        GameComponent_AllowToysOnce.DisallowEverywhere();
        bool cleared = !stockpile.settings.filter.Allows(toy) && !shelf.GetStoreSettings().filter.Allows(toy)
            && !Current.Game.outfitDatabase.AllOutfits.Any(o => o.filter.Allows(toy));
        GameComponent_AllowToysOnce.AllowWhereExpected(out int policies, out int storages);
        string allowed = string.Join(", ", Current.Game.outfitDatabase.AllOutfits.Where(o => o.filter.Allows(toy)).Select(o => o.label));
        bool pass = before && cleared && policies == 2 && storages == 2 && stockpile.settings.filter.Allows(toy)
            && shelf.GetStoreSettings().filter.Allows(toy) && !edited.settings.filter.Allows(toy);
        return Verdict(pass, $"allowed by default {before}, cleared {cleared}, policies {policies} ({allowed}), storages {storages}, "
            + $"edited stockpile allows {edited.settings.filter.Allows(toy)}");
    }

    // About a quarter of generated children hold a toy (with its hediff); adults and player
    // starters never do.
    private static string CheckGeneratedChildren()
    {
        if (!ModsConfig.BiotechActive)
            return "SKIP no Biotech";
        int Count(int n, DevelopmentalStage stage, PawnGenerationContext context, out int hediffs)
        {
            int toys = 0;
            hediffs = 0;
            for (int i = 0; i < n; i++)
            {
                Pawn pawn = PawnGenerator.GeneratePawn(new PawnGenerationRequest(PawnKindDefOf.Colonist, Faction.OfPlayer,
                    context, forceGenerateNewPawn: true, allowDowned: true, canGeneratePawnRelations: false,
                    developmentalStages: stage));
                if (pawn.HeldToy() != null)
                    toys++;
                if (pawn.health.hediffSet.HasHediff(PLT_DefOf.PLT_HoldingToy))
                    hediffs++;
                Find.WorldPawns.PassToWorld(pawn, PawnDiscardDecideMode.Discard);
            }
            return toys;
        }
        int children = Count(200, DevelopmentalStage.Child, PawnGenerationContext.NonPlayer, out int childHediffs);
        int babies = Count(100, DevelopmentalStage.Baby, PawnGenerationContext.NonPlayer, out int babyHediffs);
        int adults = Count(40, DevelopmentalStage.Adult, PawnGenerationContext.NonPlayer, out int _);
        int starters = Count(40, DevelopmentalStage.Child, PawnGenerationContext.PlayerStarter, out int _);
        bool pass = children >= 30 && children <= 70 && children == childHediffs && babies >= 10 && babies <= 40
            && babies == babyHediffs && adults == 0 && starters == 0;
        return Verdict(pass, $"children {children}/200 (hediffs {childHediffs}), babies {babies}/100 (hediffs {babyHediffs}), "
            + $"adults {adults}/40, starter children {starters}/40");
    }

    // Exotic traders stock toys outright, clothes traders buy them, an arms dealer does not.
    private static string CheckTraderStock(Map map)
    {
        ThingSetMakerDef maker = DefDatabase<ThingSetMakerDef>.GetNamed("TraderStock");
        var qualities = new List<string>();
        int Count(string kindName, int runs)
        {
            TraderKindDef kind = DefDatabase<TraderKindDef>.GetNamed(kindName);
            int toys = 0;
            for (int i = 0; i < runs; i++)
            {
                ThingSetMakerParams parms = default;
                parms.traderDef = kind;
                parms.tile = map.Tile;
                foreach (Thing thing in maker.root.Generate(parms))
                {
                    if (thing is PlushToy toy)
                    {
                        toys++;
                        if (qualities.Count < 6 && toy.TryGetQuality(out QualityCategory quality))
                            qualities.Add($"{toy.Kind?.defName ?? "none"} {quality}");
                    }
                    thing.Destroy();
                }
            }
            return toys;
        }
        int orbital = Count("Orbital_Exotic", 20);
        int caravan = Count("Caravan_Outlander_Exotic", 20);
        int bulk = Count("Orbital_BulkGoods", 40);
        bool bulkBuys = DefDatabase<TraderKindDef>.GetNamed("Orbital_BulkGoods").WillTrade(PLT_DefOf.PLT_PlushToy);
        bool armsBuys = DefDatabase<TraderKindDef>.GetNamed("Orbital_CombatSupplier").WillTrade(PLT_DefOf.PLT_PlushToy);
        bool pass = orbital >= 8 && orbital <= 40 && caravan >= 8 && caravan <= 40 && bulkBuys && !armsBuys;
        return Verdict(pass, $"orbital exotic {orbital} toys in 20 stocks, caravan exotic {caravan} in 20, bulk goods {bulk} in 40, "
            + $"bulk goods buys {bulkBuys}, combat supplier buys {armsBuys}, market value {PLT_DefOf.PLT_PlushToy.BaseMarketValue:0.#}, "
            + "samples: " + string.Join("; ", qualities));
    }

    // A child without a toy is sent to wear the stored one with the play job queued behind it;
    // a child holding one gets the play job itself. Both are started and looked at again after
    // the settle time (ToyPlayAfterSettling).
    private string CheckToyPlayJobs(Map map, ToyLook look)
    {
        LearningDesireDef desire = DefDatabase<LearningDesireDef>.GetNamedSilentFail("PLT_ToyPlay");
        if (desire == null)
            return "SKIP no Biotech";
        GroundToy(map, Extra(10, -6), look, null);

        fetcher = ToyLineup.MakePawn(DevelopmentalStage.Child, false);
        fetcher.HeldToy()?.Destroy();
        GenSpawn.Spawn(fetcher, Extra(8, -8), map);
        fetcher.needs.learning.CurLevel = 0.2f;
        bool fetcherCan = desire.Worker.CanDo(fetcher);
        Job fetch = desire.Worker.TryGiveJob(fetcher);
        int queued = fetcher.jobs.jobQueue.Count;
        Job queuedJob = queued > 0 ? fetcher.jobs.jobQueue[0].job : null;
        if (fetch != null)
            fetcher.jobs.StartJob(fetch, JobCondition.InterruptForced);

        player = ToyLineup.MakePawn(DevelopmentalStage.Child, false);
        GenSpawn.Spawn(player, Extra(10, -8), map);
        ToyLineup.GiveToy(player, look);
        player.needs.learning.CurLevel = 0.2f;
        Job play = desire.Worker.TryGiveJob(player);
        if (play != null)
            player.jobs.StartJob(play, JobCondition.InterruptForced);

        bool pass = fetcherCan && fetch?.def == JobDefOf.Wear && queued == 1 && queuedJob.def == desire.jobDef
            && queuedJob.targetA.IsValid && play?.def == desire.jobDef && play.targetA.IsValid;
        return Verdict(pass, $"fetcher can {fetcherCan}, job {fetch?.def?.defName ?? "none"}, queued {queued} "
            + $"({queuedJob?.def?.defName ?? "none"} at {queuedJob?.targetA.Cell.ToString() ?? "-"}), "
            + $"holder job {play?.def?.defName ?? "none"} at {play?.targetA.Cell.ToString() ?? "-"}");
    }

    private string ToyPlayAfterSettling()
    {
        if (fetcher == null || player == null)
            return "SKIP not set up";
        JobDef playDef = DefDatabase<JobDef>.GetNamed("PLT_ToyPlay");
        bool pass = fetcher.HeldToy() != null && fetcher.CurJobDef == playDef && player.CurJobDef == playDef;
        return Verdict(pass, $"fetcher holds {fetcher.HeldToy() != null}, fetcher job {fetcher.CurJobDef?.defName ?? "none"}, "
            + $"fetcher learning {fetcher.needs.learning.CurLevel:0.00}, holder job {player.CurJobDef?.defName ?? "none"}, "
            + $"holder learning {player.needs.learning.CurLevel:0.00}");
    }

    private void SetUpBeds(Map map)
    {
        var beds = new List<(string def, bool needsBiotech)>
        {
            ("Bed", false), ("DoubleBed", false), ("Bedroll", false), ("Crib", true),
        };
        ToyLook look = ToyLineup.LookOf("Husky");
        // Row 0 faces the beds north, row 1 east, to see the toy against both lying poses.
        for (int rowIndex = 0; rowIndex < 2; rowIndex++)
        {
            Rot4 rot = rowIndex == 0 ? Rot4.North : Rot4.East;
            int x = bedsCenter.x - 6;
            int z = bedsCenter.z + (rowIndex == 0 ? 4 : -4);
            foreach ((string defName, bool needsBiotech) in beds)
            {
                x += 3;
                ThingDef def = DefDatabase<ThingDef>.GetNamedSilentFail(defName);
                if (def == null || (needsBiotech && !ModsConfig.BiotechActive))
                {
                    Trace("probe: bed " + defName + " skipped (not available)");
                    continue;
                }
                var bed = (Building_Bed)ThingMaker.MakeThing(def, GenStuff.DefaultStuffFor(def));
                bed.SetFaction(Faction.OfPlayer);
                GenSpawn.Spawn(bed, new IntVec3(x, 0, z), map, rot);
                Pawn pawn = ToyLineup.MakePawn(needsBiotech ? DevelopmentalStage.Baby : DevelopmentalStage.Adult, false);
                GenSpawn.Spawn(pawn, bed.Position, map);
                ToyLineup.GiveToy(pawn, look);
                pawn.ownership.ClaimBedIfNonMedical(bed);
                Job job = JobMaker.MakeJob(JobDefOf.LayDown, bed);
                job.forceSleep = true;
                pawn.jobs.StartJob(job, JobCondition.InterruptForced);
                sleepers.Add(pawn);
                Trace($"probe: bed {defName} rot={rot} cell={bed.Position} pawn={pawn.LabelShort} "
                    + $"toy={pawn.HeldToy()?.Kind?.defName ?? "none"}");
            }
        }

        // One baby carried by an adult.
        if (ModsConfig.BiotechActive)
        {
            IntVec3 cell = new IntVec3(bedsCenter.x + 10, 0, bedsCenter.z);
            Pawn adult = ToyLineup.MakePawn(DevelopmentalStage.Adult, false);
            GenSpawn.Spawn(adult, cell, map);
            ToyLineup.GiveToy(adult, look);
            adult.drafter.Drafted = true;
            adult.Rotation = Rot4.East;
            Pawn baby = ToyLineup.MakePawn(DevelopmentalStage.Baby, false);
            GenSpawn.Spawn(baby, cell + IntVec3.East, map);
            ToyLineup.GiveToy(baby, look);
            int carried = adult.carryTracker.TryStartCarry(baby, 1, false);
            Trace($"probe: carried baby cell={cell} adult={adult.LabelShort} carried={carried}");
        }
    }

    private void ReapplyFacings()
    {
        foreach (LineupEntry e in lineup)
        {
            if (!e.pawn.Spawned)
                continue;
            e.pawn.Rotation = e.facing;
            Trace($"probe: pawn {e.pawn.LabelShort} row={e.row} col={e.column} "
                + $"pos={e.pawn.Position} rot={e.pawn.Rotation} drafted={e.pawn.Drafted} downed={e.pawn.Downed} "
                + $"toy={(e.pawn.HeldToy() != null ? "worn" : "MISSING")}");
        }
        foreach (Pawn p in sleepers)
        {
            Trace($"probe: sleeper {p.LabelShort} inBed={p.InBed()} awake={p.Awake()} "
                + $"toy={(p.HeldToy() != null ? "worn" : "MISSING")}");
        }
    }

    // Everything that must hold before the first frame of the shot.
    private void Prepare()
    {
        Find.CameraDriver.config.sizeRange = new FloatRange(5f, Find.CameraDriver.config.sizeRange.max);
        Find.Selector.ClearSelection();
    }

    private Vector3 LineupCenter()
    {
        int rows = lineup.Count == 0 ? 1 : lineup.Max(e => e.row) + 1;
        return new Vector3(lineupOrigin.x + 3.5f, 0f, lineupOrigin.z - (rows - 1) + 0.5f);
    }

    private Vector3 BedsCenter() => new Vector3(bedsCenter.x + 3.5f, 0f, bedsCenter.z + 0.5f);

    private static void Frame(Vector3 center, float size)
    {
        CameraDriver driver = Find.CameraDriver;
        driver.SetRootPosAndSize(center, size);
        Trace($"probe: camera at ({center.x:0.0}, {center.z:0.0}) size {size}");
    }

    private void SetPose(ToyPose pose)
    {
        // In memory only: the settings are never written to disk.
        PlushToysMod.Settings.pose = pose;
        PlushToysMod.Settings.Apply();
        ReapplyFacings();
        Trace("probe: pose " + pose);
    }

    private static void Shot(string name)
    {
        ScreenshotTaker.TakeNonSteamShot(name);
        Trace("probe: shot " + name);
    }

    // Logged and also appended to a file beside the screenshots, because the game's log is
    // only flushed when it exits and a hung run is killed.
    internal static void Trace(string message)
    {
        string text = "[Plush Toys] " + message;
        Log.Message(text);
        try
        {
            System.IO.File.AppendAllText(
                System.IO.Path.Combine(GenFilePaths.ScreenshotFolderPath, "PLT_probe_trace.txt"),
                DateTime.Now.ToString("HH:mm:ss.fff") + " " + text + "\n");
        }
        catch (System.IO.IOException)
        {
            // Tracing must never break the run.
            Log.Warning("[Plush Toys] probe: could not append to the trace file");
        }
    }

    private void Quit()
    {
        done = true;
        Root.Shutdown();
    }
}
#endif

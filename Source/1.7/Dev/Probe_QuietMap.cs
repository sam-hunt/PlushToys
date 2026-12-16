#if PLT_VISUAL_PROBE
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using RimWorld;
using RimWorld.BaseGen;
using Verse;

namespace PlushToys;

// Keeps the random quicktest map from fighting the probe: an ancient danger that the cleared
// area clips would otherwise wake and send its guards at the lineup. Compiled only with
// -p:VisualProbe=true. Three parts:
//   - Quiet, run before the area is cleared, removes every pawn and every pawn spawner on the
//     whole map, so nothing is left to wake however a danger overlaps the area.
//   - The "quiet map" check, read after the settling ticks, fails if any pawn hostile to the
//     player is on the map; the shots and the settling checks of such a run are not to be
//     trusted. A hostile pawn spawned after Quiet is traced with the call path that spawned
//     it ("probe: hostile spawned ..."), so a failure names its source.
//   - With -pltdanger (Scripts/visual-probe.py --danger) an ancient danger is first built
//     across each edge of the area, which is the case Quiet exists for.
//
// Engine facts relied on (1.7.5041 rev1065, decompile-verified):
//   - MapPawns.RegisterPawn returns early for a pawn whose mindState.Active is false, so
//     MapPawns.AllPawnsSpawned leaves out an ancient danger's dormant guards
//     (SymbolResolver_SinglePawn clears Active under disableSinglePawn). ListerThings holds
//     every spawned thing, those pawns included.
//   - Pawn.Notify_Unfogged sets Active again. FogGrid.Unfog notifies the things in its cell,
//     and a destroyed wall floods the fog off the room behind it
//     (FogGrid.Notify_FogBlockerRemoved), so a danger wakes whole when any part of it is opened.
//   - A hive spawns its first insects from CompSpawnerPawn.CompTick once it is awake, so a
//     dormant hive holds no pawn to remove and the hive itself goes.
//   - SymbolResolver_AncientTemple builds the danger GenStep_ScatterShrines scatters, from
//     the same ResolveParams, and SymbolResolver_Hives the dormant hive it may hold;
//     BaseGen.Generate runs outside map generation.
//     FloodFillerFog.DebugRefogMap fogs the whole map and floods the fog off from a spawned
//     free colonist, as GenStep_Fog leaves a new map.
public static class Probe_QuietMap
{
    private const int DangerSize = 17;
    private const int MaxSpawnTraces = 40;

    private static bool patched;
    private static int spawnTraces;

    public static bool DangersRequested => GenCommandLine.CommandLineArgPassed("pltdanger");

    // Builds an ancient danger across the middle of each edge of the area, half inside it and
    // half outside, then fogs the map again as map generation would have. Run before Quiet,
    // while the quicktest colonists are still spawned.
    public static void BuildDangers(Map map, CellRect area)
    {
        IntVec3 c = area.CenterCell;
        var centers = new[]
        {
            new IntVec3(c.x, 0, area.maxZ), new IntVec3(c.x, 0, area.minZ),
            new IntVec3(area.minX, 0, c.z), new IntVec3(area.maxX, 0, c.z),
        };
        foreach (IntVec3 center in centers)
        {
            CellRect rect = CellRect.CenteredOn(center, DangerSize, DangerSize);
            BaseGen.globalSettings.map = map;
            BaseGen.symbolStack.Push("ancientTemple", new ResolveParams
            {
                rect = rect,
                disableSinglePawn = true,
                disableHives = true,
                makeWarningLetter = true,
            });
            BaseGen.Generate();
            // A danger holds fleshbeasts, mechanoids or a hive by chance; the hive is the one
            // guard that is no pawn, so every danger gets one. Generate drops the map each time.
            BaseGen.globalSettings.map = map;
            BaseGen.symbolStack.Push("hives", new ResolveParams { rect = rect, hivesCount = 1, disableHives = true });
            BaseGen.Generate();
            VisualProbe.Trace("probe: danger at " + rect + ": " + Describe(map, rect.ExpandedBy(2)));
        }
        if (map.mapPawns.FreeColonistsSpawned.Count > 0)
            FloodFillerFog.DebugRefogMap(map);
        foreach (IntVec3 center in centers)
            VisualProbe.Trace($"probe: danger centre {center} fogged {center.Fogged(map)}");
    }

    private static string Describe(Map map, CellRect rect)
    {
        var counts = new Dictionary<string, int>();
        foreach (IntVec3 cell in rect.ClipInsideMap(map))
        {
            foreach (Thing t in map.thingGrid.ThingsListAt(cell))
            {
                if (t.def == ThingDefOf.Wall || t.def.category == ThingCategory.Plant
                    || t.def.category == ThingCategory.Filth || t.Position != cell)
                    continue;
                Count(counts, t is Pawn p ? "pawn " + p.kindDef.defName : t.def.defName);
            }
        }
        return Listed(counts);
    }

    // The player's pawns are despawned, not destroyed: they are the quicktest colonists, and
    // the game keeps references to them.
    public static void Quiet(Map map)
    {
        var removed = new Dictionary<string, int>();
        foreach (Thing t in new List<Thing>(map.listerThings.ThingsInGroup(ThingRequestGroup.Pawn)))
        {
            if (t.Faction == Faction.OfPlayer)
            {
                t.DeSpawn();
                continue;
            }
            Count(removed, (t.Faction?.def.defName ?? "wild") + " pawn");
            t.Destroy();
        }
        foreach (Thing t in new List<Thing>(map.listerThings.AllThings))
        {
            if (t.Destroyed || t is Pawn || t.TryGetComp<CompSpawnerPawn>() == null)
                continue;
            Count(removed, t.def.defName);
            t.Destroy();
        }
        VisualProbe.Trace("probe: quieted the map, removed " + (removed.Count == 0 ? "nothing" : Listed(removed)));

        if (!patched)
        {
            new Harmony("shunter.plushtoys.probe.quiet").Patch(
                AccessTools.Method(typeof(Pawn), nameof(Pawn.SpawnSetup)),
                postfix: new HarmonyMethod(typeof(Probe_QuietMap), nameof(TraceSpawn)));
            patched = true;
        }
    }

    public static void TraceSpawn(Pawn __instance)
    {
        if (spawnTraces >= MaxSpawnTraces || !__instance.HostileTo(Faction.OfPlayer))
            return;
        spawnTraces++;
        var frames = new System.Diagnostics.StackTrace(2, false).GetFrames() ?? [];
        string via = string.Join(" < ", frames.Take(10)
            .Select(f => f.GetMethod()?.DeclaringType?.Name + "." + f.GetMethod()?.Name));
        VisualProbe.Trace($"probe: hostile spawned {__instance.kindDef?.defName} "
            + $"faction {__instance.Faction?.def.defName ?? "none"} at {__instance.Position} via {via}");
    }

    private static void Count(Dictionary<string, int> counts, string key) =>
        counts[key] = counts.TryGetValue(key, out int n) ? n + 1 : 1;

    private static string Listed(Dictionary<string, int> counts) =>
        string.Join(", ", counts.OrderBy(kv => kv.Key).Select(kv => kv.Key + " x" + kv.Value));

    // Read from ListerThings as Quiet does: a dormant hostile is still one a later step could wake.
    public static string Check(Map map)
    {
        List<Pawn> hostile = map.listerThings.ThingsInGroup(ThingRequestGroup.Pawn).OfType<Pawn>()
            .Where(p => p.HostileTo(Faction.OfPlayer)).ToList();
        string detail = hostile.Count == 0
            ? "no hostile pawn on the map"
            : hostile.Count + " hostile: " + string.Join(", ", hostile.Take(12)
                .Select(p => $"{p.kindDef.defName} at {p.Position} ({p.CurJobDef?.defName ?? "no job"})"));
        return (hostile.Count == 0 ? "PASS " : "FAIL ") + detail;
    }
}
#endif

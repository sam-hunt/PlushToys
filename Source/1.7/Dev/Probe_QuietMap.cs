#if PLT_VISUAL_PROBE
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;

namespace PlushToys;

// Keeps the random quicktest map from fighting the probe: an ancient danger that the cleared
// area clips would otherwise wake and send its guards at the lineup. Compiled only with
// -p:VisualProbe=true. Quiet, run before the area is cleared, removes every pawn and every
// pawn spawner on the whole map, so nothing is left to wake however a danger overlaps the
// area. The "quiet map" check, read after the settling ticks, fails if anything hostile to
// the player is on the map; the shots and the settling checks of such a run are not to be
// trusted.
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
public static class Probe_QuietMap
{
    // The player's pawns are despawned, not destroyed: they are the quicktest colonists, and
    // the game keeps references to them.
    public static void Quiet(Map map)
    {
        int pawns = 0;
        int spawners = 0;
        foreach (Thing t in new List<Thing>(map.listerThings.ThingsInGroup(ThingRequestGroup.Pawn)))
        {
            if (t.Faction == Faction.OfPlayer)
            {
                t.DeSpawn();
                continue;
            }
            pawns++;
            t.Destroy();
        }
        foreach (Thing t in new List<Thing>(map.listerThings.AllThings))
        {
            if (t.Destroyed || t is Pawn || t.TryGetComp<CompSpawnerPawn>() == null)
                continue;
            spawners++;
            t.Destroy();
        }
        VisualProbe.Trace($"probe: quieted the map, removed {pawns} pawn(s) and {spawners} pawn spawner(s)");
    }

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

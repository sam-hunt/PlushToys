#if PLT_VISUAL_PROBE
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;

namespace PlushToys;

// Probe case for the toy drawn on an outfit stand (Building_OutfitStand_DrawAt_Patch), which
// only a running game shows: PLT_probe_stands, and the check "toys on outfit stands".
// Compiled only with -p:VisualProbe=true; VisualProbe runs it as the last case, and shoots
// the same stands twice more: with "Show held toys" off, which a stand does not follow
// (PLT_probe_stands_held_off, every toy still there), and with "Show toys on outfit stands"
// off (PLT_probe_stands_hidden, no toy on any stand).
//
// SetUp clears a patch of its own north of the size ladder and outside the cleared area, and
// stands two rows of stands in it, one empty cell between neighbours. West to east:
//   - north row, outfit stands, each with a husky toy but the last: facing south, east, west,
//     north (no toy shown), south in a shirt and pants, south with a rifle (no toy shown),
//     and south with nothing on it;
//   - south row, kid outfit stands (Biotech), each with a toy: facing south, east, west, and
//     south in a romper.
// The check passes when the postfix is on DrawAt, every stand took what it was given and the
// rifle's stand holds a weapon. What is drawn is read from the shot.
public static class Probe_OutfitStands
{
    public const float FrameSize = 4.2f;

    // The rows' z from the map centre, and the west column's x.
    private const int AdultRowZ = 28;
    private const int KidRowZ = 26;
    private const int WestColumnX = -6;
    private const int ColumnGap = 2;

    private static int stands;
    private static int kidStands;
    private static int toys;
    private static int clothes;
    private static Building_OutfitStand armed;
    private static readonly List<string> Refused = new List<string>();

    public static Vector3 Center(IntVec3 mapCenter) =>
        new Vector3(mapCenter.x + 0.5f, 0f, mapCenter.z + (AdultRowZ + KidRowZ) / 2f + 0.5f);

    public static void SetUp(Map map, ToyLook look)
    {
        IntVec3 c = map.Center;
        Clear(map, new CellRect(c.x - 10, c.z + 21, 21, 13));
        stands = kidStands = toys = clothes = 0;
        armed = null;
        Refused.Clear();

        ThingDef adult = DefDatabase<ThingDef>.GetNamedSilentFail("Building_OutfitStand");
        if (adult == null)
        {
            Refused.Add("no Building_OutfitStand def");
            return;
        }
        Stand(map, adult, 0, AdultRowZ, Rot4.South, look);
        Stand(map, adult, 1, AdultRowZ, Rot4.East, look);
        Stand(map, adult, 2, AdultRowZ, Rot4.West, look);
        Stand(map, adult, 3, AdultRowZ, Rot4.North, look);
        Building_OutfitStand dressed = Stand(map, adult, 4, AdultRowZ, Rot4.South, look);
        Dress(dressed, "Apparel_BasicShirt");
        Dress(dressed, "Apparel_Pants");
        armed = Stand(map, adult, 5, AdultRowZ, Rot4.South, look);
        Arm(armed, "Gun_BoltActionRifle");
        Stand(map, adult, 6, AdultRowZ, Rot4.South, null);

        ThingDef kid = DefDatabase<ThingDef>.GetNamedSilentFail("Building_KidOutfitStand");
        if (kid == null)
            return;
        kidStands += Stand(map, kid, 0, KidRowZ, Rot4.South, look) != null ? 1 : 0;
        kidStands += Stand(map, kid, 1, KidRowZ, Rot4.East, look) != null ? 1 : 0;
        kidStands += Stand(map, kid, 2, KidRowZ, Rot4.West, look) != null ? 1 : 0;
        Building_OutfitStand romper = Stand(map, kid, 3, KidRowZ, Rot4.South, look);
        kidStands += romper != null ? 1 : 0;
        Dress(romper, "Apparel_KidRomper");
    }

    public static string Check()
    {
        var method = AccessTools.Method(typeof(Building_OutfitStand), "DrawAt");
        bool patched = method != null
            && (Harmony.GetPatchInfo(method)?.Postfixes.Any(p => p.owner == "shunter.plushtoys") ?? false);
        bool weapon = armed?.HeldWeapon != null;
        bool shown = PlushToysMod.Settings.showToysOnStands;
        bool pass = patched && Refused.Count == 0 && weapon && shown;
        return (pass ? "PASS " : "FAIL ") + $"postfix applied {patched}, {stands} stands ({kidStands} of them kid stands), "
            + $"{toys} toys, {clothes} clothes, weapon held {weapon}, toys on stands shown {shown}"
            + (Refused.Count > 0 ? "; problems: " + string.Join("; ", Refused) : "");
    }

    private static void Clear(Map map, CellRect area)
    {
        TerrainDef floor = DefDatabase<TerrainDef>.GetNamedSilentFail("Concrete") ?? TerrainDefOf.Soil;
        foreach (IntVec3 cell in area)
        {
            map.roofGrid.SetRoof(cell, null);
            foreach (Thing t in new List<Thing>(map.thingGrid.ThingsListAt(cell)))
            {
                if (!t.Destroyed && t.def.destroyable)
                    t.Destroy();
            }
            map.terrainGrid.SetTerrain(cell, floor);
            map.snowGrid.SetDepth(cell, 0f);
            map.fogGrid.Unfog(cell);
        }
    }

    // A player's stand in the given column and row, holding a toy of the look unless it is null.
    private static Building_OutfitStand Stand(Map map, ThingDef def, int column, int rowZ, Rot4 rot, ToyLook? look)
    {
        IntVec3 cell = map.Center + new IntVec3(WestColumnX + column * ColumnGap, 0, rowZ);
        Thing thing = ThingMaker.MakeThing(def, GenStuff.DefaultStuffFor(def));
        thing.SetFaction(Faction.OfPlayer);
        GenSpawn.Spawn(thing, cell, map, rot);
        if (thing is not Building_OutfitStand stand)
        {
            Refused.Add($"{def.defName} spawned as {thing.GetType().Name}");
            return null;
        }
        stands++;
        if (look is ToyLook chosen)
        {
            var toy = (PlushToy)ThingMaker.MakeThing(PLT_DefOf.PLT_PlushToy);
            if (chosen.IsValid)
                toy.SetLook(chosen);
            if (Put(stand, toy))
                toys++;
        }
        return stand;
    }

    private static void Dress(Building_OutfitStand stand, string defName)
    {
        ThingDef def = DefDatabase<ThingDef>.GetNamedSilentFail(defName);
        if (def == null)
            Refused.Add("no " + defName + " def");
        else if (stand != null && Put(stand, (Apparel)ThingMaker.MakeThing(def, GenStuff.DefaultStuffFor(def))))
            clothes++;
    }

    // AddApparel takes anything, so what the stand would accept from a hauler is asked first.
    private static bool Put(Building_OutfitStand stand, Apparel apparel)
    {
        if (stand.CanEverStoreThing(apparel) && stand.HasRoomForApparelOfDef(apparel.def) && stand.AddApparel(apparel))
            return true;
        Refused.Add($"{stand.def.defName} at {stand.Position} refused {apparel.def.defName}");
        return false;
    }

    private static void Arm(Building_OutfitStand stand, string defName)
    {
        ThingDef def = DefDatabase<ThingDef>.GetNamedSilentFail(defName);
        if (stand == null || def == null)
        {
            Refused.Add("no stand or def for " + defName);
            return;
        }
        Thing weapon = ThingMaker.MakeThing(def, GenStuff.DefaultStuffFor(def));
        if (!stand.CanEverStoreThing(weapon) || !stand.TryAddHeldWeapon(weapon))
            Refused.Add($"{stand.def.defName} at {stand.Position} refused {defName}");
    }
}
#endif

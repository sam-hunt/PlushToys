using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;

namespace PlushToys;

// One-shot fix for a save the mod is added to: ticks the plush toy in the apparel policies and
// storage filters where the player evidently allows its sibling apparel.
//
// Why: a filter saves the list of defs it allows, and nothing in the game re-adds a def that
// appeared after the filter was made. On a save that predates the mod the toy is therefore
// unticked everywhere, so children never fetch one and nothing hauls toys to storage. A new game
// builds its filters from categories and already includes the toy, so it is left alone.
//
// Heuristic: a filter gets the toy when it already allows a whole reference set of Core defs.
// Core is the one content pack certain to have existed when any save was made, so a DLC or mod
// added later cannot read as "the player unticked this".
// - Storage: every other Core def sharing a thingCategories entry with the toy (ApparelMisc,
//   the ordinary clothes), less what the storage's parent settings forbid. A default stockpile,
//   shelf or outfit stand passes.
// - Apparel policy: every Core apparel def (the default Anything policy), or every Core apparel
//   def covering neither Legs nor Torso (the default Nudist policy). Those are the two default
//   policies a fresh game lets the toy into. The category rule would be wrong here: the default
//   Worker policy allows all the ordinary clothes by their outfit tag, and the toy has none.
// Hit-point and quality ranges and special filters are left alone.
//
// Engine facts (1.7.5028 rev893):
// - Game.FillComponents creates a component with Activator.CreateInstance(type, game), so the
//   (Game) constructor is required. A component absent from an old save is created fresh on load
//   with the field defaults. LoadedGame runs after maps, zones, the outfit database and
//   FinalizeInit; StartedNewGame is the new-game counterpart.
// - ThingFilter.Allows(ThingDef) is a plain membership test of allowedDefs; SetAllow adds the def
//   and notifies the owner.
// - A grouped shelf returns its StorageGroup's settings, so settings are de-duplicated by
//   reference. StorageGroup.GetParentStoreSettings is its first member's, or null when empty.
// - ModContentPack.IsCoreMod is a package id check for ludeon.rimworld.
//
// Known limits: storage that is not spawned (minified shelves, blueprints, a gravship in flight)
// is not reached. Removing and re-adding the mod loses the flag, so the fix runs again.
public class GameComponent_AllowToysOnce : GameComponent
{
    private bool done;

    public GameComponent_AllowToysOnce(Game game)
    {
    }

    public override void ExposeData()
    {
        Scribe_Values.Look(ref done, "done", false);
    }

    public override void StartedNewGame()
    {
        done = true;
    }

    public override void LoadedGame()
    {
        if (done)
            return;
        done = true;
        AllowWhereExpected(out int policies, out int storages);
        Log.Message($"[Plush Toys] Allowed the plush toy in {policies} apparel policies and {storages} storage filters.");
    }

    public static void AllowWhereExpected(out int policies, out int storages)
    {
        policies = 0;
        storages = 0;
        ThingDef toy = PLT_DefOf.PLT_PlushToy;
        if (toy == null || Current.Game == null)
            return;

        List<ThingDef> reference = ReferenceSet(toy);

        List<ThingDef> allApparel = DefDatabase<ThingDef>.AllDefs
            .Where(d => d.IsApparel && d != toy && d.modContentPack?.IsCoreMod == true)
            .ToList();
        List<ThingDef> bareLimbApparel = allApparel
            .Where(d => !d.apparel.bodyPartGroups.Contains(BodyPartGroupDefOf.Legs)
                && !d.apparel.bodyPartGroups.Contains(BodyPartGroupDefOf.Torso))
            .ToList();

        List<ApparelPolicy> outfits = Current.Game.outfitDatabase?.AllOutfits;
        if (outfits != null)
        {
            foreach (ApparelPolicy policy in outfits)
            {
                ThingFilter filter = policy.filter;
                if (filter == null || filter.Allows(toy))
                    continue;
                if (AllowsAll(filter, allApparel) || AllowsAll(filter, bareLimbApparel))
                {
                    filter.SetAllow(toy, true);
                    policies++;
                }
            }
        }

        foreach ((StorageSettings settings, StorageSettings limit) in AllStorage())
        {
            if (settings.filter.Allows(toy) || (limit != null && !limit.filter.Allows(toy)))
                continue;
            List<ThingDef> expected = limit == null ? reference : reference.Where(limit.filter.Allows).ToList();
            if (AllowsAll(settings.filter, expected))
            {
                settings.filter.SetAllow(toy, true);
                storages++;
            }
        }
    }

    // Unticks the toy in every apparel policy and storage filter: the state of a save that
    // predates the mod. For the dev-mode action that shows the allowance working.
    public static void DisallowEverywhere()
    {
        ThingDef toy = PLT_DefOf.PLT_PlushToy;
        if (toy == null || Current.Game == null)
            return;
        List<ApparelPolicy> outfits = Current.Game.outfitDatabase?.AllOutfits;
        if (outfits != null)
        {
            foreach (ApparelPolicy policy in outfits)
                policy.filter?.SetAllow(toy, false);
        }
        foreach ((StorageSettings settings, StorageSettings _) in AllStorage())
            settings.filter.SetAllow(toy, false);
    }

    // Every distinct storage filter the player owns on a map, with the settings that limit it
    // (null when nothing does).
    private static List<(StorageSettings settings, StorageSettings limit)> AllStorage()
    {
        var found = new List<(StorageSettings, StorageSettings)>();
        var seen = new HashSet<StorageSettings>();
        void Add(IStoreSettingsParent parent)
        {
            StorageSettings settings = parent.GetStoreSettings();
            if (settings?.filter != null && seen.Add(settings))
                found.Add((settings, parent.GetParentStoreSettings()));
        }
        foreach (Map map in Find.Maps)
        {
            foreach (Zone zone in map.zoneManager.AllZones)
            {
                if (zone is Zone_Stockpile stockpile)
                    Add(stockpile);
            }
            foreach (IHaulDestination destination in map.haulDestinationManager.AllHaulDestinationsListForReading)
            {
                if (destination is Thing thing && thing.Faction != Faction.OfPlayer)
                    continue;
                Add(destination);
            }
            foreach (StorageGroup group in map.storageGroups.StorageGroupsForReading)
                Add(group);
        }
        return found;
    }

    private static List<ThingDef> ReferenceSet(ThingDef toy)
    {
        if (toy.thingCategories == null)
            return new List<ThingDef>();
        return DefDatabase<ThingDef>.AllDefs
            .Where(d => d != toy && d.modContentPack?.IsCoreMod == true && d.thingCategories != null
                && d.thingCategories.Any(toy.thingCategories.Contains))
            .ToList();
    }

    private static bool AllowsAll(ThingFilter filter, List<ThingDef> defs)
    {
        if (defs.Count == 0)
            return false;
        foreach (ThingDef def in defs)
        {
            if (!filter.Allows(def))
                return false;
        }
        return true;
    }
}

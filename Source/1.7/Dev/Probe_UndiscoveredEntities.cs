#if PLT_VISUAL_PROBE
using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using RimWorld;
using Verse;

namespace PlushToys;

// Probe check for the "Hide undiscovered entities" setting (ToyPool.Undiscovered). Compiled
// only with -p:VisualProbe=true; VisualProbe calls it once a map exists and logs the verdict.
// It places nothing on the map.
//
// With entities in the pool it proves that an entity race the game still hides is left out of
// the picker's list and of every roll, the fallback to the whole pool included, while a toy's
// own look of such a kind stays listed; that a race comes back once discovered; and that the
// setting off lets every one in. The race it discovers is hidden again and the settings are
// put back before it returns. Without Anomaly the pool has no entity, and the check says so.
//
// Engine facts relied on (1.7.5041 rev1065, decompile-verified):
//   - HiddenItemsManager starts a new game with every hiddenWhileUndiscovered ThingDef hidden.
//   - HiddenItemsManager.SetDiscovered sets a listed def's entry in the private hiddenItemDefs
//     to false; no public method hides one again, so the check writes true back itself.
public static class Probe_UndiscoveredEntities
{
    private const int Seed = 7041;
    private const int Rolls = 400;
    private const int ShortRolls = 200;

    public static string Check()
    {
        List<PawnKindDef> entityKinds = ToyPool.AllKinds.Where(IsEntity).ToList();
        if (entityKinds.Count == 0)
            return "PASS no entity in the pool";

        var problems = new List<string>();
        PlushToysSettings settings = PlushToysMod.Settings;
        bool wasAnimals = settings.animals;
        bool wasDryads = settings.dryads;
        bool wasInsectoids = settings.insectoids;
        bool wasMechanoids = settings.mechanoids;
        bool wasDrones = settings.drones;
        bool wasEntities = settings.entities;
        bool wasHiding = settings.hideUndiscoveredEntities;
        ThingDef discovered = null;
        AccessTools.FieldRef<HiddenItemsManager, Dictionary<ThingDef, bool>> hiddenDefs = null;
        try
        {
            settings.entities = true;
            settings.hideUndiscoveredEntities = true;
            ToyPool.RefreshEnabled();
            var hidden = new HashSet<PawnKindDef>(entityKinds.Where(k => Find.HiddenItemsManager.Hidden(k.race)));
            if (hidden.Count == 0)
                return "PASS no entity race is hidden, the rest skipped";
            bool allHidden = hidden.Count == entityKinds.Count;

            // (a) The picker's list.
            foreach (PawnKindDef kind in hidden.Where(k => !ToyPool.Undiscovered(k)))
                problems.Add($"hidden {kind.defName} is not undiscovered");
            ToyLook plain = ToyPool.EnabledLooks.FirstOrDefault(l => !IsEntity(l.kind));
            if (!plain.IsValid)
            {
                problems.Add("no enabled look outside the entities");
            }
            else
            {
                List<ToyLook> offered = ToyPool.LooksToOffer(plain, false);
                int expected = ToyPool.EnabledLooks.Count(l => !ToyPool.Undiscovered(l.kind));
                if (offered.Any(l => hidden.Contains(l.kind)))
                    problems.Add("the picker offers a hidden entity");
                if (offered.Count != expected)
                    problems.Add($"the picker offers {offered.Count} looks of {expected}");
                int everything = ToyPool.LooksToOffer(plain, true).Count;
                if (everything != ToyPool.AllLooks.Count)
                    problems.Add($"everything is {everything} looks of {ToyPool.AllLooks.Count}");
            }

            // (b) A toy that is already a hidden entity.
            ToyLook own = ToyPool.LooksOf(entityKinds.First(hidden.Contains))[0];
            List<ToyLook> ownOffer = ToyPool.LooksToOffer(own, false);
            int copies = ownOffer.Count(l => l == own);
            if (copies != 1)
                problems.Add($"a toy's own hidden look is listed {copies} times");
            if (ownOffer.Any(l => l != own && hidden.Contains(l.kind)))
                problems.Add("a toy's own hidden look brings other hidden looks with it");

            // (c) Rolls, then rolls with the entities alone, which leave nothing enabled to
            // roll while every one is hidden.
            Rand.PushState(Seed);
            try
            {
                CheckRolls("with entities on", Rolls, k => !hidden.Contains(k), problems);

                settings.animals = false;
                settings.dryads = false;
                settings.insectoids = false;
                settings.mechanoids = false;
                settings.drones = false;
                ToyPool.RefreshEnabled();
                CheckRolls("with entities alone", ShortRolls, EntitiesAloneRoll(), problems);

                // (d) One race discovered.
                if (AccessTools.Field(typeof(HiddenItemsManager), "hiddenItemDefs")?.FieldType != typeof(Dictionary<ThingDef, bool>))
                {
                    problems.Add("HiddenItemsManager has no hiddenItemDefs to hide a race again with");
                }
                else
                {
                    hiddenDefs = AccessTools.FieldRefAccess<HiddenItemsManager, Dictionary<ThingDef, bool>>("hiddenItemDefs");
                    discovered = entityKinds.First(hidden.Contains).race;
                    Find.HiddenItemsManager.SetDiscovered(discovered);
                    List<PawnKindDef> back = entityKinds.Where(k => k.race == discovered).ToList();
                    if (back.Any(ToyPool.Undiscovered))
                        problems.Add($"discovered {discovered.defName} is still undiscovered");
                    if (plain.IsValid)
                    {
                        List<ToyLook> offered = ToyPool.LooksToOffer(plain, false);
                        if (ToyPool.EnabledLooks.Any(l => back.Contains(l.kind) && !offered.Contains(l)))
                            problems.Add($"the picker leaves out discovered {discovered.defName}");
                    }
                    CheckRolls($"with {discovered.defName} discovered", ShortRolls, EntitiesAloneRoll(), problems);
                }
            }
            finally
            {
                Rand.PopState();
            }
            if (discovered != null)
            {
                hiddenDefs(Find.HiddenItemsManager)[discovered] = true;
                if (!Find.HiddenItemsManager.Hidden(discovered))
                    problems.Add($"{discovered.defName} could not be hidden again");
            }

            // (e) The setting off.
            Restore();
            settings.entities = true;
            settings.hideUndiscoveredEntities = false;
            ToyPool.RefreshEnabled();
            if (hidden.Any(ToyPool.Undiscovered))
                problems.Add("an entity is undiscovered with the setting off");
            if (plain.IsValid)
            {
                int offered = ToyPool.LooksToOffer(plain, false).Count;
                if (offered != ToyPool.EnabledLooks.Count)
                    problems.Add($"with the setting off the picker offers {offered} looks of {ToyPool.EnabledLooks.Count}");
            }

            if (problems.Count > 0)
                return "FAIL " + string.Join("; ", problems);
            string met = allHidden ? "" : " (already discovered: "
                + string.Join(", ", entityKinds.Where(k => !hidden.Contains(k)).Select(k => k.defName)) + ")";
            return $"PASS {hidden.Count} hidden entity kinds{met} kept out of {Rolls + ShortRolls} rolls and the picker, "
                + $"{discovered.defName} back in once discovered, all in with the setting off";
        }
        finally
        {
            if (discovered != null)
                hiddenDefs(Find.HiddenItemsManager)[discovered] = true;
            Restore();
            ToyPool.RefreshEnabled();
        }

        void Restore()
        {
            settings.animals = wasAnimals;
            settings.dryads = wasDryads;
            settings.insectoids = wasInsectoids;
            settings.mechanoids = wasMechanoids;
            settings.drones = wasDrones;
            settings.entities = wasEntities;
            settings.hideUndiscoveredEntities = wasHiding;
        }
    }

    private static bool IsEntity(PawnKindDef kind) =>
        ToyPool.TryGetCategory(kind, out ToyCategory category) && category == ToyCategory.Entity;

    // What a roll may give while the entities are the only category on: an enabled entity
    // that is not undiscovered, and where there is none, any kind that is not (the fallback
    // to the whole pool).
    private static Func<PawnKindDef, bool> EntitiesAloneRoll()
    {
        var open = new HashSet<PawnKindDef>(ToyPool.EnabledKinds.Where(k => !ToyPool.Undiscovered(k)));
        if (open.Count > 0)
            return k => IsEntity(k) && open.Contains(k);
        return k => !ToyPool.Undiscovered(k);
    }

    private static void CheckRolls(string when, int count, Func<PawnKindDef, bool> allowed, List<string> problems)
    {
        for (int i = 0; i < count; i++)
        {
            ToyLook look = ToyPool.RandomLook();
            if (look.IsValid && allowed(look.kind))
                continue;
            problems.Add($"{when}, roll {i} gave {(look.IsValid ? look.kind.defName : "no look")}");
            return;
        }
    }
}
#endif

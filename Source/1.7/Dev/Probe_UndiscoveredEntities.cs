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
// With entities in the pool it proves that ToyPool.Undiscovered answers for every entity kind
// by the entity codex's record of its race, or by the game's hidden defs where the race has no
// codex entry; that such a kind is left out of the picker's list and of every roll, the
// fallback to the whole pool included, while a toy's own look of one stays listed; that a
// race comes back once the codex has it, with the hidden defs untouched; that a race with its
// codex entry taken away follows the hidden defs; and that the setting off lets every one in.
// The codex, the hidden defs, the race's codex entry and the settings are put back before it
// returns. Without Anomaly the pool has no entity, and the check says so.
//
// The PASS line counts the undiscovered kinds the game no longer hides, the cases where the
// two records differ.
//
// Engine facts relied on (1.7.5041 rev1065, decompile-verified):
//   - EntityCodex keeps the discovered races in the private set discoveredEntities, which
//     Discovered(ThingDef) reads. Its SetDiscovered methods also send messages and letters and
//     write other state, so the check adds to the set and removes from it itself.
//   - ThingDef.entityCodexEntry is a public field the codex entry defs fill in as they resolve
//     their references; every entity race of the DLC has one.
//   - HiddenItemsManager starts a new game with every hiddenWhileUndiscovered ThingDef hidden.
//   - HiddenItemsManager.SetDiscovered sets a listed def's entry in the private hiddenItemDefs
//     to false; no public method hides one again, so the check writes true back itself.
//   - Map generation can put dormant fleshbeasts in an ancient danger, which unhides their
//     races at once while the codex, which passes over fogged things, does not record them.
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
        bool wasFish = settings.fish;
        bool wasHiding = settings.hideUndiscoveredEntities;
        // What the check has changed and not yet put back; null where there is nothing to undo.
        ThingDef recorded = null;
        ThingDef unhidden = null;
        ThingDef unlinked = null;
        EntityCodexEntryDef entry = null;
        AccessTools.FieldRef<EntityCodex, HashSet<ThingDef>> codexRaces = null;
        AccessTools.FieldRef<HiddenItemsManager, Dictionary<ThingDef, bool>> hiddenDefs = null;
        try
        {
            settings.entities = true;
            settings.hideUndiscoveredEntities = true;
            ToyPool.RefreshEnabled();
            // Worked out here from the game's records, apart from ToyPool's own test.
            var undiscovered = new HashSet<PawnKindDef>(entityKinds.Where(k => k.race.entityCodexEntry != null
                ? !Find.EntityCodex.Discovered(k.race)
                : Find.HiddenItemsManager.Hidden(k.race)));
            foreach (PawnKindDef kind in entityKinds.Where(k => ToyPool.Undiscovered(k) != undiscovered.Contains(k)))
                problems.Add($"{kind.defName} is {(undiscovered.Contains(kind) ? "not " : "")}undiscovered to the pool");
            if (undiscovered.Count == 0)
            {
                return problems.Count > 0
                    ? "FAIL " + string.Join("; ", problems)
                    : "PASS every entity kind is discovered, the rest skipped";
            }
            List<string> unhiddenKinds = entityKinds
                .Where(k => undiscovered.Contains(k) && !Find.HiddenItemsManager.Hidden(k.race))
                .Select(k => k.defName)
                .ToList();

            // (a) The picker's list.
            ToyLook plain = ToyPool.EnabledLooks.FirstOrDefault(l => !IsEntity(l.kind));
            if (!plain.IsValid)
            {
                problems.Add("no enabled look outside the entities");
            }
            else
            {
                List<ToyLook> offered = ToyPool.LooksToOffer(plain, false);
                int expected = ToyPool.EnabledLooks.Count(l => !ToyPool.Undiscovered(l.kind));
                if (offered.Any(l => undiscovered.Contains(l.kind)))
                    problems.Add("the picker offers an undiscovered entity");
                if (offered.Count != expected)
                    problems.Add($"the picker offers {offered.Count} looks of {expected}");
                int everything = ToyPool.LooksToOffer(plain, true).Count;
                if (everything != ToyPool.AllLooks.Count)
                    problems.Add($"everything is {everything} looks of {ToyPool.AllLooks.Count}");
            }

            // (b) A toy that is already an undiscovered entity.
            ToyLook own = ToyPool.LooksOf(entityKinds.First(undiscovered.Contains))[0];
            List<ToyLook> ownOffer = ToyPool.LooksToOffer(own, false);
            int copies = ownOffer.Count(l => l == own);
            if (copies != 1)
                problems.Add($"a toy's own undiscovered look is listed {copies} times");
            if (ownOffer.Any(l => l != own && undiscovered.Contains(l.kind)))
                problems.Add("a toy's own undiscovered look brings other undiscovered looks with it");

            // (c) Rolls, then rolls with the entities alone, which leave nothing enabled to
            // roll while every one is undiscovered.
            ThingDef codexRace = entityKinds
                .FirstOrDefault(k => undiscovered.Contains(k) && k.race.entityCodexEntry != null)?.race;
            Rand.PushState(Seed);
            try
            {
                CheckRolls("with entities on", Rolls, k => !undiscovered.Contains(k), problems);

                settings.animals = false;
                settings.dryads = false;
                settings.insectoids = false;
                settings.mechanoids = false;
                settings.drones = false;
                settings.fish = false;
                ToyPool.RefreshEnabled();
                CheckRolls("with entities alone", ShortRolls, EntitiesAloneRoll(), problems);

                // (d) One race recorded in the codex, then taken out of it again.
                if (codexRace != null)
                {
                    if (AccessTools.Field(typeof(EntityCodex), "discoveredEntities")?.FieldType != typeof(HashSet<ThingDef>))
                    {
                        problems.Add("EntityCodex has no discoveredEntities set to record a race in");
                    }
                    else
                    {
                        codexRaces = AccessTools.FieldRefAccess<EntityCodex, HashSet<ThingDef>>("discoveredEntities");
                        bool wasHidden = Find.HiddenItemsManager.Hidden(codexRace);
                        List<PawnKindDef> back = entityKinds.Where(k => k.race == codexRace).ToList();
                        recorded = codexRace;
                        codexRaces(Find.EntityCodex).Add(codexRace);
                        if (back.Any(ToyPool.Undiscovered))
                            problems.Add($"{codexRace.defName} in the codex is still undiscovered");
                        if (plain.IsValid)
                        {
                            List<ToyLook> offered = ToyPool.LooksToOffer(plain, false);
                            if (ToyPool.EnabledLooks.Any(l => back.Contains(l.kind) && !offered.Contains(l)))
                                problems.Add($"the picker leaves out {codexRace.defName}, which the codex has");
                        }
                        CheckRolls($"with {codexRace.defName} in the codex", ShortRolls, EntitiesAloneRoll(), problems);
                        codexRaces(Find.EntityCodex).Remove(codexRace);
                        recorded = null;
                        if (!back.All(ToyPool.Undiscovered))
                            problems.Add($"{codexRace.defName} out of the codex again is not undiscovered");
                        if (Find.HiddenItemsManager.Hidden(codexRace) != wasHidden)
                            problems.Add($"recording {codexRace.defName} in the codex changed whether it is hidden");
                    }
                }
            }
            finally
            {
                Rand.PopState();
            }

            // The fallback: a race without a codex entry follows the hidden defs. A race still
            // hidden is taken where there is one, so both answers are seen.
            ThingDef fallbackRace = (entityKinds.FirstOrDefault(k => undiscovered.Contains(k) && Find.HiddenItemsManager.Hidden(k.race))
                ?? entityKinds.First(undiscovered.Contains)).race;
            List<PawnKindDef> ofRace = entityKinds.Where(k => k.race == fallbackRace).ToList();
            bool stillHidden = Find.HiddenItemsManager.Hidden(fallbackRace);
            string fallback = null;
            if (stillHidden
                && AccessTools.Field(typeof(HiddenItemsManager), "hiddenItemDefs")?.FieldType != typeof(Dictionary<ThingDef, bool>))
            {
                problems.Add("HiddenItemsManager has no hiddenItemDefs to hide a race again with");
            }
            else
            {
                if (stillHidden)
                    hiddenDefs = AccessTools.FieldRefAccess<HiddenItemsManager, Dictionary<ThingDef, bool>>("hiddenItemDefs");
                entry = fallbackRace.entityCodexEntry;
                unlinked = fallbackRace;
                try
                {
                    fallbackRace.entityCodexEntry = null;
                    if (!stillHidden)
                    {
                        if (ofRace.Any(ToyPool.Undiscovered))
                            problems.Add($"{fallbackRace.defName}, unhidden and without a codex entry, is undiscovered");
                        fallback = $"without a codex entry {fallbackRace.defName}, already unhidden by the game, is let in";
                    }
                    else
                    {
                        if (!ofRace.All(ToyPool.Undiscovered))
                            problems.Add($"{fallbackRace.defName}, hidden and without a codex entry, is not undiscovered");
                        unhidden = fallbackRace;
                        Find.HiddenItemsManager.SetDiscovered(fallbackRace);
                        if (ofRace.Any(ToyPool.Undiscovered))
                            problems.Add($"{fallbackRace.defName}, unhidden and without a codex entry, is undiscovered");
                        hiddenDefs(Find.HiddenItemsManager)[fallbackRace] = true;
                        if (Find.HiddenItemsManager.Hidden(fallbackRace))
                            unhidden = null;
                        else
                            problems.Add($"{fallbackRace.defName} could not be hidden again");
                        fallback = $"without a codex entry {fallbackRace.defName} follows the hidden list";
                    }
                }
                finally
                {
                    fallbackRace.entityCodexEntry = entry;
                    unlinked = null;
                }
            }

            // (e) The setting off.
            Restore();
            settings.entities = true;
            settings.hideUndiscoveredEntities = false;
            ToyPool.RefreshEnabled();
            if (undiscovered.Any(ToyPool.Undiscovered))
                problems.Add("an entity is undiscovered with the setting off");
            if (plain.IsValid)
            {
                int offered = ToyPool.LooksToOffer(plain, false).Count;
                if (offered != ToyPool.EnabledLooks.Count)
                    problems.Add($"with the setting off the picker offers {offered} looks of {ToyPool.EnabledLooks.Count}");
            }

            if (problems.Count > 0)
                return "FAIL " + string.Join("; ", problems);
            string already = unhiddenKinds.Count == 0
                ? "none already unhidden by the game"
                : $"{unhiddenKinds.Count} already unhidden by the game: {string.Join(", ", unhiddenKinds)}";
            string codex = codexRace != null
                ? $"{codexRace.defName} back in once the codex has it"
                : "no undiscovered race has a codex entry";
            return $"PASS {undiscovered.Count} undiscovered entity kinds ({already}) kept out of "
                + $"{Rolls + ShortRolls} rolls and the picker; {codex}; {fallback}; all in with the setting off";
        }
        finally
        {
            if (unlinked != null)
                unlinked.entityCodexEntry = entry;
            if (recorded != null)
                codexRaces(Find.EntityCodex).Remove(recorded);
            if (unhidden != null)
                hiddenDefs(Find.HiddenItemsManager)[unhidden] = true;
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
            settings.fish = wasFish;
            settings.hideUndiscoveredEntities = wasHiding;
        }
    }

    private static bool IsEntity(PawnKindDef kind) =>
        ToyPool.TryGetCategory(kind, out ToyCategory category) && category == ToyCategory.Entity;

    // What a roll may give while the entities are the only category on: an enabled entity
    // that is not undiscovered, and where there is none, anything that is not (the fallback
    // to the whole pool, fish included, whose looks have no kind).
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
            problems.Add($"{when}, roll {i} gave {(look.IsValid ? look.Source.defName : "no look")}");
            return;
        }
    }
}
#endif

#if PLT_VISUAL_PROBE
using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using RimWorld;
using RimWorld.Planet;
using UnityEngine;
using Verse;
using Verse.AI;

namespace PlushToys;

// Probe checks for the unfinished toy (Things/UnfinishedPlushToy.cs) and the hand-over of its
// design to the finished toy (Patches/GenRecipe_PostProcessProduct_Patch.cs). Compiled only
// with -p:VisualProbe=true; VisualProbe calls them in its last stages, once the map shots are
// taken, and logs the verdicts.
//
// What the checks prove:
//   - CheckLook ("unfinished toy look"): a thing made through ThingMaker rolls a look the pool
//     holds (when the pool is not empty) and SetLook gives it another.
//   - CheckGizmo ("unfinished toy gizmo"): selected alone, outside god mode, it offers no Choose
//     animal button with "Allow changing a toy's animal" at Never and exactly one, not labelled
//     "DEV: ", at While unfinished and at Any time; in god mode it offers one at Never, labelled
//     "DEV: ", and one not so labelled at Any time.
//   - The hand-over ("unfinished toy hand-over") through the vanilla path with no stand-in: a
//     colonist is given the job the bench's work giver gives for the toy's bill, walks to the
//     cloth, makes the unfinished toy at the bench and works on it. The probe then gives the
//     unfinished toy another animal and a ribbon colour no toy rolls (the stored colour is a
//     private field, set by reflection), marks it complete (UnfinishedThing.debugCompleted, the
//     vanilla dev button's flag) and lets the colonist finish. The toy that comes off the bench
//     must have that look and that ribbon colour.
//   - "unfinished toy label": the unfinished toy, once the bench has bound its recipe, is
//     labelled "unfinished <animal> plush toy" for the animal it was given (read as the probe
//     gives it, before the finish destroys it).
//
// The crafting runs across game ticks: VisualProbe unpauses at the fast speed and polls once per
// frame (PollUnfinished, PollProduct) in stages of its own, pausing as each wait ends, so the
// vanilla job drives the work and the probe only reads it. A wait that times out leaves the
// state incomplete and the checks say how far it got. CleanUp removes everything the case
// placed; the settings the checks change are put back in the checks themselves.
//
// Engine facts relied on (1.7.5041 rev1065, decompile-verified):
//   - WorkGiver_DoBill.JobOnThing(pawn, bench, forced) returns the DoBill job for the first
//     bill the pawn can start: it finds the ingredients (TryFindBestBillIngredients) and
//     queues them as target B. Pawn_JobTracker.TryTakeOrderedJob starts it.
//   - Toils_Recipe.MakeUnfinishedThingIfNeeded makes the unfinished thing through
//     ThingMaker, sets its Creator to the crafter and spawns it on the bench's cell as the
//     job's target B; DoRecipeWork then counts the work down every tick interval and reads
//     UnfinishedThing.debugCompleted each time, zeroing the work left when it is set, so
//     setting it at any point finishes the toy on the next tick interval.
//   - FinishRecipeAndStartStoringProduct makes the products and spawns them at the crafter's
//     feet for a bill that drops on the floor (the default of a new bill).
//   - The crafting spot has an interaction cell one south of it, where the crafter stands,
//     and the work giver DoBillsUseCraftingSpot names it in fixedBillGiverDefs.
public static class Probe_UnfinishedToy
{
    // The crafting area: a free rectangle of this size in the cleared area, with the crafter at
    // its south-west corner, the crafting spot one east and one north of that (its interaction
    // cell is the one south of it, in the rectangle) and the cloth three east of the corner.
    private const int AreaWidth = 4;
    private const int AreaHeight = 3;

    private static string Verdict(bool pass, string detail) => (pass ? "PASS " : "FAIL ") + detail;

    private static ThingDef UnfinishedDef => DefDatabase<ThingDef>.GetNamed("PLT_UnfinishedPlushToy");

    // The cleared area of VisualProbe's lineup, beds and set pieces (SetUp), where nothing the
    // probe lays out is outside.
    private static CellRect ClearedArea(IntVec3 mapCenter) => new CellRect(mapCenter.x - 16, mapCenter.z - 19, 40, 38);

    // The first rectangle of the cleared area whose cells are all open floor: standable, empty
    // and unroofed, which leaves out the walled rooms the other cases build.
    private static bool TryFindFreeRect(Map map, IntVec3 mapCenter, int width, int height, out CellRect found)
    {
        CellRect area = ClearedArea(mapCenter);
        for (int z = area.minZ; z <= area.maxZ - height + 1; z++)
        {
            for (int x = area.minX; x <= area.maxX - width + 1; x++)
            {
                var rect = new CellRect(x, z, width, height);
                if (rect.Cells.All(c => c.Standable(map) && !c.Roofed(map) && map.thingGrid.ThingsListAtFast(c).Count == 0))
                {
                    found = rect;
                    return true;
                }
            }
        }
        found = default;
        return false;
    }

    // ----- Look -----

    public static string CheckLook()
    {
        if (ThingMaker.MakeThing(UnfinishedDef) is not UnfinishedPlushToy unfinished)
            return $"FAIL {UnfinishedDef.defName} is made as {UnfinishedDef.thingClass.Name}, not an UnfinishedPlushToy";
        try
        {
            ToyLook rolled = unfinished.Look;
            bool poolEmpty = ToyPool.AllLooks.Count == 0;
            bool rolledOk = poolEmpty || (rolled.IsValid && ToyPool.Contains(rolled.kind));

            ToyLook other = ToyPool.AllLooks.FirstOrDefault(l => l.kind != rolled.kind);
            bool changedOk = true;
            string changed = "no other look in the pool";
            if (other.IsValid)
            {
                unfinished.SetLook(other);
                changedOk = unfinished.Look == other && unfinished.Look != rolled;
                changed = $"set {VisualProbe.LookText(other)}, reads {VisualProbe.LookText(unfinished.Look)}";
            }
            return Verdict(rolledOk && changedOk, $"pool of {ToyPool.AllLooks.Count} looks, rolled {VisualProbe.LookText(rolled)} "
                + $"(valid {rolled.IsValid}, in the pool {rolled.IsValid && ToyPool.Contains(rolled.kind)}), ribbon {unfinished.RibbonColor}; {changed}");
        }
        finally
        {
            if (!unfinished.Destroyed)
                unfinished.Destroy();
        }
    }

    // ----- Gizmo by setting -----

    public static string CheckGizmo(Map map, IntVec3 mapCenter)
    {
        if (!TryFindFreeRect(map, mapCenter, 1, 1, out CellRect free))
            return "FAIL no free cell to put the unfinished toy on";
        if (ThingMaker.MakeThing(UnfinishedDef) is not UnfinishedPlushToy unfinished)
            return $"FAIL {UnfinishedDef.defName} is not an UnfinishedPlushToy";
        GenSpawn.Spawn(unfinished, free.CenterCell, map);

        PlushToysSettings settings = PlushToysMod.Settings;
        AnimalChange animalChange = settings.animalChange;
        bool wasDevMode = Prefs.DevMode;
        bool wasGodMode = DebugSettings.godMode;
        try
        {
            Find.Selector.ClearSelection();
            Find.Selector.Select(unfinished, false, false);
            bool single = Find.Selector.SingleSelectedThing == unfinished;
            bool pass = single;
            var details = new List<string> { $"selected alone {single}" };

            List<Command_ChooseAnimal> Buttons() => unfinished.GetGizmos().OfType<Command_ChooseAnimal>().ToList();
            string Label(List<Command_ChooseAnimal> buttons) => buttons.Count == 1 ? buttons[0].defaultLabel : "none";

            DebugSettings.godMode = false;
            foreach (AnimalChange setting in new[] { AnimalChange.Never, AnimalChange.WhileUnfinished, AnimalChange.AnyTime })
            {
                settings.animalChange = setting;
                List<Command_ChooseAnimal> buttons = Buttons();
                bool want = setting != AnimalChange.Never;
                bool ok = want
                    ? buttons.Count == 1 && !Label(buttons).StartsWith("DEV: ") && unfinished.CanChooseAnimal
                    : buttons.Count == 0 && !unfinished.CanChooseAnimal;
                pass &= ok;
                details.Add($"{setting}: {buttons.Count} button(s) labelled \"{Label(buttons)}\", can choose {unfinished.CanChooseAnimal}");
            }

            // God mode: a button at Never, labelled as a dev one, and a plain one where the
            // setting allows it.
            VisualProbe.SetDevMode(true);
            DebugSettings.godMode = true;
            foreach (AnimalChange setting in new[] { AnimalChange.Never, AnimalChange.AnyTime })
            {
                settings.animalChange = setting;
                List<Command_ChooseAnimal> buttons = Buttons();
                string label = Label(buttons);
                bool ok = buttons.Count == 1 && label.StartsWith("DEV: ") == (setting == AnimalChange.Never);
                pass &= ok;
                details.Add($"god mode, {setting}: {buttons.Count} button(s) labelled \"{label}\"");
            }
            return Verdict(pass, string.Join("; ", details));
        }
        finally
        {
            settings.animalChange = animalChange;
            VisualProbe.SetDevMode(wasDevMode);
            DebugSettings.godMode = wasGodMode;
            Find.Selector.ClearSelection();
            if (!unfinished.Destroyed)
                unfinished.Destroy();
        }
    }

    // ----- The hand-over, through a colonist's own job -----

    private static Building bench;
    private static Pawn crafter;
    private static Thing cloth;
    private static RecipeDef recipe;
    private static string startError;
    private static bool started;
    private static HashSet<int> knownToys;

    private static UnfinishedPlushToy unfinished;
    private static ToyLook chosenLook;
    private static Color chosenRibbon;
    private static PlushToy product;
    private static string changeError;
    private static bool labelOk;
    private static string labelText = "the label was not read";

    // A ribbon colour outside the pastels a toy rolls (ToyRibbon.RandomColor).
    private static readonly Color DistinctRibbon = Color.magenta;

    // Lays out the bench, the cloth and the crafter and gives the crafter the job the bench's
    // work giver offers; a failure is kept and told by the checks, not thrown.
    public static void StartCrafting(Map map, IntVec3 mapCenter)
    {
        started = false;
        try
        {
            startError = TryStartCrafting(map, mapCenter);
        }
        catch (Exception ex)
        {
            startError = "exception " + ex;
        }
        started = startError == null;
        VisualProbe.Trace("probe: unfinished toy crafting " + (started ? "started" : "not started: " + startError));
    }

    private static string TryStartCrafting(Map map, IntVec3 mapCenter)
    {
        recipe = DefDatabase<RecipeDef>.GetNamedSilentFail("Make_PLT_PlushToy")
            ?? DefDatabase<RecipeDef>.AllDefsListForReading.FirstOrDefault(r => r.ProducedThingDef == PLT_DefOf.PLT_PlushToy);
        if (recipe == null)
            return "no recipe makes the toy";
        ThingDef benchDef = DefDatabase<ThingDef>.GetNamedSilentFail("CraftingSpot");
        if (benchDef == null)
            return "no CraftingSpot def";
        WorkGiverDef giverDef = DefDatabase<WorkGiverDef>.AllDefsListForReading
            .FirstOrDefault(g => g.fixedBillGiverDefs != null && g.fixedBillGiverDefs.Contains(benchDef));
        if (giverDef?.Worker is not WorkGiver_DoBill giver)
            return "no bill work giver for " + benchDef.defName;
        if (!TryFindFreeRect(map, mapCenter, AreaWidth, AreaHeight, out CellRect area))
            return "no free area of " + AreaWidth + "x" + AreaHeight + " cells";

        knownToys = new HashSet<int>(map.listerThings.ThingsOfDef(PLT_DefOf.PLT_PlushToy).Select(t => t.thingIDNumber));

        bench = (Building)ThingMaker.MakeThing(benchDef, benchDef.MadeFromStuff ? GenStuff.DefaultStuffFor(benchDef) : null);
        bench.SetFaction(Faction.OfPlayer);
        GenSpawn.Spawn(bench, new IntVec3(area.minX + 1, 0, area.minZ + 1), map);

        cloth = ThingMaker.MakeThing(ThingDefOf.Cloth);
        cloth.stackCount = cloth.def.stackLimit;
        GenSpawn.Spawn(cloth, new IntVec3(area.minX + 3, 0, area.minZ + 1), map);

        if (bench is not IBillGiver billGiver)
            return benchDef.defName + " is not a bill giver";
        Bill bill = recipe.MakeNewBill();
        billGiver.BillStack.AddBill(bill);

        crafter = ToyLineup.MakePawn(DevelopmentalStage.Adult, false);
        if (crafter.skills != null)
            crafter.skills.GetSkill(SkillDefOf.Crafting).Level = 8;
        GenSpawn.Spawn(crafter, new IntVec3(area.minX, 0, area.minZ), map);

        Job job = giver.JobOnThing(crafter, bench, forced: true);
        if (job == null)
            return $"{giverDef.defName} gave {crafter.LabelShort} no job for the bill ({billGiver.BillStack.Count} bill(s) on the bench)";
        if (!crafter.jobs.TryTakeOrderedJob(job, JobTag.Misc))
            return $"{crafter.LabelShort} refused the {job.def.defName} job";
        VisualProbe.Trace($"probe: unfinished toy crafting: {crafter.LabelShort} took {job.def.defName} at {bench.def.defName} {bench.Position}, "
            + $"{job.targetQueueB?.Count ?? 0} ingredient target(s)");
        return null;
    }

    // True once the crafter's unfinished toy is on the map (or crafting never started, so there
    // is nothing to wait for). Read once per frame while the game runs.
    public static bool PollUnfinished()
    {
        if (!started)
            return true;
        if (unfinished != null)
            return true;
        unfinished = crafter.Map?.listerThings.ThingsOfDef(UnfinishedDef).OfType<UnfinishedPlushToy>()
            .FirstOrDefault(u => u.Creator == crafter && !u.Destroyed);
        return unfinished != null;
    }

    // Gives the unfinished toy another animal and a ribbon colour of its own, remembers both,
    // and marks it complete. The game is paused while this runs; the stage after unpauses.
    public static void ChangeAndComplete()
    {
        changeError = null;
        if (!started)
            return;
        if (unfinished == null)
        {
            changeError = $"no unfinished toy appeared ({crafter.LabelShort} doing {crafter.CurJobDef?.defName ?? "nothing"} at {crafter.Position})";
            VisualProbe.Trace("probe: unfinished toy: " + changeError);
            return;
        }
        ToyLook rolled = unfinished.Look;
        ToyLook other = ToyLineup.LookOf("Thrumbo");
        if (other.kind == rolled.kind)
            other = ToyLineup.LookOf("Husky");
        if (other.kind == rolled.kind)
            other = ToyPool.AllLooks.FirstOrDefault(l => l.kind != rolled.kind);
        unfinished.SetLook(other);
        AccessTools.Field(typeof(UnfinishedPlushToy), "ribbonColor").SetValue(unfinished, DistinctRibbon);
        chosenLook = unfinished.Look;
        chosenRibbon = unfinished.RibbonColor;

        // The label is read now, while the unfinished toy exists and has the recipe the bench
        // bound to it.
        string label = unfinished.LabelNoCount;
        string expected = "UnfinishedItem".Translate(PlushToy.PlainLabelFor(chosenLook, PLT_DefOf.PLT_PlushToy));
        bool names = !chosenLook.IsValid || label.IndexOf(chosenLook.kind.label, StringComparison.OrdinalIgnoreCase) >= 0;
        labelOk = unfinished.Recipe == recipe && names && label == expected;
        labelText = $"recipe bound {unfinished.Recipe?.defName ?? "none"}, label '{label}' (expected '{expected}', "
            + $"names the animal '{chosenLook.kind?.label ?? "none"}' {names})";

        unfinished.debugCompleted = true;
        VisualProbe.Trace($"probe: unfinished toy at {unfinished.Position}: rolled {VisualProbe.LookText(rolled)}, "
            + $"changed to {VisualProbe.LookText(chosenLook)}, ribbon {chosenRibbon}, work left {unfinished.workLeft:0}");
    }

    // True once a toy that was not on the map before has come off the bench, spawned or already
    // in the crafter's hand. Read once per frame while the game runs.
    public static bool PollProduct()
    {
        if (!started || unfinished == null)
            return true;
        if (product != null)
            return true;
        Map map = crafter.MapHeld ?? unfinished.MapHeld;
        PlushToy fresh = map?.listerThings.ThingsOfDef(PLT_DefOf.PLT_PlushToy).OfType<PlushToy>()
            .FirstOrDefault(t => !knownToys.Contains(t.thingIDNumber));
        PlushToy held = crafter.HeldToy();
        if (fresh == null && held != null && !knownToys.Contains(held.thingIDNumber))
            fresh = held;
        product = fresh;
        return product != null;
    }

    public static string CheckHandOver()
    {
        if (!started)
            return "FAIL crafting did not start: " + startError;
        if (changeError != null)
            return "FAIL " + changeError;
        if (product == null)
            return $"FAIL no toy came off the bench in time ({crafter.LabelShort} doing {crafter.CurJobDef?.defName ?? "nothing"}, "
                + $"unfinished toy destroyed {unfinished.Destroyed}, work left {unfinished.workLeft:0})";
        bool lookOk = product.Look == chosenLook;
        bool ribbonOk = product.RibbonColor == chosenRibbon;
        return Verdict(lookOk && ribbonOk && unfinished.Destroyed,
            $"made by {crafter.LabelShort}, unfinished toy had {VisualProbe.LookText(chosenLook)} with ribbon {chosenRibbon}; "
            + $"the toy has {VisualProbe.LookText(product.Look)} (look {(lookOk ? "ok" : "BAD")}) with ribbon {product.RibbonColor} "
            + $"(ribbon {(ribbonOk ? "ok" : "BAD")}); unfinished toy destroyed {unfinished.Destroyed}; toy label '{product.Label}'");
    }

    public static string CheckLabel()
    {
        if (!started)
            return "FAIL crafting did not start: " + startError;
        if (changeError != null)
            return "FAIL " + changeError;
        return Verdict(labelOk, labelText);
    }

    // ----- Clean up -----

    public static void CleanUp()
    {
        try
        {
            if (crafter != null)
            {
                crafter.jobs?.StopAll();
                if (crafter.Spawned)
                    crafter.DeSpawn();
                Find.WorldPawns.PassToWorld(crafter, PawnDiscardDecideMode.Discard);
            }
            foreach (Thing thing in new Thing[] { product, unfinished, cloth, bench })
            {
                if (thing != null && !thing.Destroyed)
                    thing.Destroy();
            }
        }
        finally
        {
            bench = null;
            crafter = null;
            cloth = null;
            product = null;
            unfinished = null;
            recipe = null;
            knownToys = null;
            started = false;
        }
    }
}
#endif

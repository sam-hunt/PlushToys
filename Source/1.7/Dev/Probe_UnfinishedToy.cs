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
//     textiles, makes the unfinished toy at the bench and works on it. The probe then gives the
//     unfinished toy another animal and a ribbon colour no toy rolls (the stored colour is a
//     private field, set by reflection), marks it complete (UnfinishedThing.debugCompleted, the
//     vanilla dev button's flag) and lets the colonist finish. The toy that comes off the bench
//     must have that look and that ribbon colour.
//   - "toy from mixed textiles": the crafter has a stack of cloth and one of plainleather,
//     each smaller than the recipe's count, and the bill allows both, so the toy takes some of
//     each. The unfinished toy, when first found, holds both and no others, as many in all as
//     the ingredient's count, and neither it nor the finished toy has a stuff.
//   - "unfinished toy label": the unfinished toy, once the bench has bound its recipe, is
//     labelled "unfinished <animal> plush toy" for the animal it was given (read as the probe
//     gives it, before the finish destroys it).
//
//   - The animal on the toy's bill (Bills/Bill_PlushToy.cs): "bill animal" proves that
//     the recipe's new bill is a Bill_PlushToy, that its label names the animal it is given and
//     goes back to the recipe's own when the animal is cleared on a copy, that its Clone keeps
//     the animal, and that the unfinished toy the crafter makes has the bill's animal when
//     first found, before the probe changes it with SetLook (the hand-over check below then
//     proves that change, made at the gizmo, wins over the bill). With "Allow changing a
//     toy's animal" at Never the bill keeps its animal but its label is the recipe's own and
//     an unfinished toy asked to take the bill's animal keeps its own. The bill's Details
//     window is shot as PLT_probe_bill while the bench and the bill exist and the crafter has
//     no job.
//
// The crafting runs across game ticks: VisualProbe unpauses at the fast speed and polls once per
// frame (PollUnfinished, PollProduct) in stages of its own, pausing as each wait ends, so the
// vanilla job drives the work and the probe only reads it. The set-up (SetUpCrafting) and the
// job (StartJob) are separate calls, with the bill's window opened, shot and closed between
// them while the game is paused. A wait that times out leaves the
// state incomplete and the checks say how far it got. CleanUp removes everything the case
// placed; the settings the checks change are put back in the checks themselves.
//
// Engine facts relied on (1.7.5041 rev1065, decompile-verified):
//   - WorkGiver_DoBill.JobOnThing(pawn, bench, forced) returns the DoBill job for the first
//     bill the pawn can start: it finds the ingredients (TryFindBestBillIngredients) and
//     queues them as target B. Pawn_JobTracker.TryTakeOrderedJob starts it.
//   - For a recipe that allows mixing, TryFindBestBillIngredientsInSet_AllowMix sorts what
//     was found by value per unit and then by distance from the bench's interaction cell, and
//     takes from each stack in turn until the ingredient's count is met, among the things the
//     bill's filter allows.
//   - Toils_Recipe.MakeUnfinishedThingIfNeeded makes the unfinished thing through
//     ThingMaker, sets its Creator to the crafter and spawns it on the bench's cell as the
//     job's target B, with the things the job gathered as its ingredients; DoRecipeWork then
//     counts the work down every tick interval and reads UnfinishedThing.debugCompleted each
//     time, zeroing the work left when it is set, so setting it at any point finishes the toy
//     on the next tick interval.
//   - FinishRecipeAndStartStoringProduct makes the products and spawns them at the crafter's
//     feet for a bill that drops on the floor (the default of a new bill).
//   - The crafting spot has an interaction cell one south of it, where the crafter stands,
//     and the work giver DoBillsUseCraftingSpot names it in fixedBillGiverDefs.
public static class Probe_UnfinishedToy
{
    // The crafting area: a free rectangle of this size in the cleared area, with the crafter at
    // its south-west corner, the crafting spot one east and one north of that (its interaction
    // cell is the one south of it, in the rectangle), the cloth three east and one north of the
    // corner and the leather one north of the cloth.
    private const int AreaWidth = 4;
    private const int AreaHeight = 3;

    // The size of each of the two textile stacks, less than the recipe's count of 50.
    private const int TextileStack = 30;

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
            bool rolledOk = poolEmpty || (rolled.IsValid && ToyPool.Contains(rolled.Source));

            ToyLook other = ToyPool.AllLooks.FirstOrDefault(l => l.Source != rolled.Source);
            bool changedOk = true;
            string changed = "no other look in the pool";
            if (other.IsValid)
            {
                unfinished.SetLook(other);
                changedOk = unfinished.Look == other && unfinished.Look != rolled;
                changed = $"set {VisualProbe.LookText(other)}, reads {VisualProbe.LookText(unfinished.Look)}";
            }
            return Verdict(rolledOk && changedOk, $"pool of {ToyPool.AllLooks.Count} looks, rolled {VisualProbe.LookText(rolled)} "
                + $"(valid {rolled.IsValid}, in the pool {rolled.IsValid && ToyPool.Contains(rolled.Source)}), ribbon {unfinished.RibbonColor}; {changed}");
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
    private static Thing leather;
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

    private static WorkGiverDef giverDef;
    private static WorkGiver_DoBill giver;
    private static IBillGiver billGiver;
    private static Bill_PlushToy toyBill;
    private static ToyLook billLook;
    private static bool setUp;
    private static string billAnimalNotes = "the bill was not made";
    private static bool billAnimalOk;
    private static string billSeenText = "the unfinished toy was not seen";
    private static bool billSeenOk;
    private static bool mixedOk;
    private static string mixedText = "the unfinished toy was not seen";

    // The bill the crafter works from and the bench it is on, for the bill's window; null until
    // SetUpCrafting has made them.
    public static Bill_PlushToy ToyBill => setUp ? toyBill : null;

    public static IntVec3 BenchPosition => bench.Position;

    public static Vector3 BenchDrawPos => bench.DrawPos;

    // Lays out the bench, the textiles, the crafter and the bill, which is given an animal and
    // allows the leather; the crafter has no job yet (StartJob). A failure is kept and told by
    // the checks, not thrown.
    public static void SetUpCrafting(Map map, IntVec3 mapCenter)
    {
        setUp = false;
        started = false;
        unfinished = null;
        product = null;
        toyBill = null;
        billAnimalNotes = "the bill was not made";
        billAnimalOk = false;
        billSeenText = "the unfinished toy was not seen";
        billSeenOk = false;
        mixedOk = false;
        mixedText = "the unfinished toy was not seen";
        try
        {
            startError = TrySetUpCrafting(map, mapCenter);
        }
        catch (Exception ex)
        {
            startError = "exception " + ex;
        }
        setUp = startError == null;
        VisualProbe.Trace("probe: unfinished toy crafting " + (setUp ? "set up" : "not set up: " + startError));
    }

    private static string TrySetUpCrafting(Map map, IntVec3 mapCenter)
    {
        recipe = DefDatabase<RecipeDef>.GetNamedSilentFail("Make_PLT_PlushToy")
            ?? DefDatabase<RecipeDef>.AllDefsListForReading.FirstOrDefault(r => r.ProducedThingDef == PLT_DefOf.PLT_PlushToy);
        if (recipe == null)
            return "no recipe makes the toy";
        ThingDef benchDef = DefDatabase<ThingDef>.GetNamedSilentFail("CraftingSpot");
        if (benchDef == null)
            return "no CraftingSpot def";
        giverDef = DefDatabase<WorkGiverDef>.AllDefsListForReading
            .FirstOrDefault(g => g.fixedBillGiverDefs != null && g.fixedBillGiverDefs.Contains(benchDef));
        giver = giverDef?.Worker as WorkGiver_DoBill;
        if (giver == null)
            return "no bill work giver for " + benchDef.defName;
        if (!TryFindFreeRect(map, mapCenter, AreaWidth, AreaHeight, out CellRect area))
            return "no free area of " + AreaWidth + "x" + AreaHeight + " cells";

        knownToys = new HashSet<int>(map.listerThings.ThingsOfDef(PLT_DefOf.PLT_PlushToy).Select(t => t.thingIDNumber));

        bench = (Building)ThingMaker.MakeThing(benchDef, benchDef.MadeFromStuff ? GenStuff.DefaultStuffFor(benchDef) : null);
        bench.SetFaction(Faction.OfPlayer);
        GenSpawn.Spawn(bench, new IntVec3(area.minX + 1, 0, area.minZ + 1), map);

        ThingDef leatherDef = DefDatabase<ThingDef>.GetNamedSilentFail("Leather_Plain");
        if (leatherDef == null)
            return "no Leather_Plain def";
        cloth = ThingMaker.MakeThing(ThingDefOf.Cloth);
        cloth.stackCount = TextileStack;
        GenSpawn.Spawn(cloth, new IntVec3(area.minX + 3, 0, area.minZ + 1), map);
        leather = ThingMaker.MakeThing(leatherDef);
        leather.stackCount = TextileStack;
        GenSpawn.Spawn(leather, new IntVec3(area.minX + 3, 0, area.minZ + 2), map);

        billGiver = bench as IBillGiver;
        if (billGiver == null)
            return benchDef.defName + " is not a bill giver";
        Bill bill = recipe.MakeNewBill();
        billGiver.BillStack.AddBill(bill);
        bill.ingredientFilter.SetAllow(leatherDef, true);
        CheckBillAnimalAtSetUp(bill);

        crafter = ToyLineup.MakePawn(DevelopmentalStage.Adult, false);
        if (crafter.skills != null)
            crafter.skills.GetSkill(SkillDefOf.Crafting).Level = 8;
        GenSpawn.Spawn(crafter, new IntVec3(area.minX, 0, area.minZ), map);
        return null;
    }

    // The bill's side of "bill animal", read as the bill is made and given its animal.
    private static void CheckBillAnimalAtSetUp(Bill bill)
    {
        toyBill = bill as Bill_PlushToy;
        if (toyBill == null)
        {
            billAnimalOk = false;
            billAnimalNotes = $"recipe.MakeNewBill() returned a {bill.GetType().Name}, not a Bill_PlushToy";
            return;
        }
        billLook = ToyLineup.LookOf("Husky");
        if (!billLook.IsValid)
            billLook = ToyPool.AllLooks.FirstOrDefault();
        toyBill.SetLook(billLook);
        billLook = toyBill.Look;
        string animal = billLook.Source?.label ?? "none";
        string label = toyBill.Label;
        bool labelNames = billLook.IsValid && label.IndexOf(animal, StringComparison.OrdinalIgnoreCase) >= 0;

        Bill_PlushToy clone = toyBill.Clone() as Bill_PlushToy;
        bool cloneOk = clone != null && clone.Look == toyBill.Look;
        string cloneLabel = "none";
        bool clearedOk = false;
        if (clone != null)
        {
            clone.ClearLook();
            cloneLabel = clone.Label;
            clearedOk = cloneLabel == recipe.label && !clone.Look.IsValid;
        }

        // At Never the bill names no animal: its label is the recipe's own, and an unfinished
        // toy of another animal keeps it when asked to take the bill's.
        string neverLabel;
        bool neverKept = false;
        AnimalChange animalChange = PlushToysMod.Settings.animalChange;
        var asked = (UnfinishedPlushToy)ThingMaker.MakeThing(UnfinishedDef);
        try
        {
            PlushToysMod.Settings.animalChange = AnimalChange.Never;
            neverLabel = toyBill.Label;
            ToyLook own = ToyPool.AllLooks.FirstOrDefault(l => l.Source != billLook.Source);
            if (own.IsValid)
            {
                asked.SetLook(own);
                own = asked.Look;
                asked.TakeBillDesign(toyBill);
                neverKept = asked.Look == own;
            }
        }
        finally
        {
            PlushToysMod.Settings.animalChange = animalChange;
            asked.Destroy();
        }
        bool neverOk = neverLabel == recipe.label && neverKept && toyBill.Look == billLook;

        billAnimalOk = labelNames && cloneOk && clearedOk && neverOk;
        billAnimalNotes = $"made a Bill_PlushToy, animal set {VisualProbe.LookText(billLook)}, label '{label}' (names '{animal}' {labelNames}); "
            + $"clone is a Bill_PlushToy with the same look {cloneOk}, label after ClearLook '{cloneLabel}' "
            + $"(recipe's own '{recipe.label}', {clearedOk}); at Never: label '{neverLabel}', an unfinished toy asked keeps its own {neverKept}, "
            + $"the bill still holds its animal {toyBill.Look == billLook} ({(neverOk ? "ok" : "BAD")}); "
            + $"animal change setting {animalChange}";
    }

    // Gives the crafter the job the bench's work giver offers for the bill and unpauses nothing:
    // the stage that calls it sets the speed.
    public static void StartJob()
    {
        started = false;
        if (!setUp)
            return;
        try
        {
            startError = TryStartJob();
        }
        catch (Exception ex)
        {
            startError = "exception " + ex;
        }
        started = startError == null;
        VisualProbe.Trace("probe: unfinished toy crafting " + (started ? "started" : "not started: " + startError));
    }

    private static string TryStartJob()
    {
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
        if (unfinished == null)
            return false;
        ReadIngredients();
        return true;
    }

    // The unfinished toy's side of "toy from mixed textiles", read as it is first found, since
    // finishing the toy consumes its ingredients.
    private static void ReadIngredients()
    {
        IngredientCount material = ToyRecipe.Material(PLT_DefOf.PLT_PlushToy, out RecipeDef toyRecipe);
        if (material == null)
        {
            mixedOk = false;
            mixedText = "no recipe for the toy has an ingredient that cloth can be";
            return;
        }
        int required = material.CountRequiredOfFor(ThingDefOf.Cloth, toyRecipe);
        List<Thing> held = unfinished.ingredients;
        int total = held.Sum(t => t.stackCount);
        int clothCount = held.Where(t => t.def == cloth.def).Sum(t => t.stackCount);
        int leatherCount = held.Where(t => t.def == leather.def).Sum(t => t.stackCount);
        mixedOk = clothCount > 0 && leatherCount > 0 && clothCount + leatherCount == total && total == required
            && unfinished.Stuff == null;
        mixedText = $"unfinished toy holds {string.Join(", ", held.Select(t => $"{t.stackCount} {t.def.defName}"))} "
            + $"({total} of {required}), stuff {unfinished.Stuff?.defName ?? "none"}";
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

        // The animal the unfinished toy had when the probe first found it, which the bill
        // gave it as work began.
        billSeenOk = toyBill != null && billLook.IsValid && rolled == billLook;
        billSeenText = $"the unfinished toy had {VisualProbe.LookText(rolled)} when first found, the bill's animal is "
            + (toyBill == null ? "none (no Bill_PlushToy)" : VisualProbe.LookText(billLook));

        // Another animal than the bill's, whatever the toy had.
        bool Differs(ToyLook l) => l.Source != rolled.Source && l.Source != billLook.Source;
        ToyLook other = ToyLineup.LookOf("Thrumbo");
        if (!Differs(other))
            other = ToyLineup.LookOf("Husky");
        if (!Differs(other))
            other = ToyPool.AllLooks.FirstOrDefault(Differs);
        unfinished.SetLook(other);
        AccessTools.Field(typeof(UnfinishedPlushToy), "ribbonColor").SetValue(unfinished, DistinctRibbon);
        chosenLook = unfinished.Look;
        chosenRibbon = unfinished.RibbonColor;

        // The label is read now, while the unfinished toy exists and has the recipe the bench
        // bound to it.
        string label = unfinished.LabelNoCount;
        string expected = "PLT_UnfinishedToyLabel".Translate(PlushToy.PlainLabelFor(chosenLook, PLT_DefOf.PLT_PlushToy));
        bool names = !chosenLook.IsValid || label.IndexOf(chosenLook.Source.label, StringComparison.OrdinalIgnoreCase) >= 0;
        labelOk = unfinished.Recipe == recipe && names && label == expected;
        labelText = $"recipe bound {unfinished.Recipe?.defName ?? "none"}, label '{label}' (expected '{expected}', "
            + $"names the animal '{chosenLook.Source?.label ?? "none"}' {names})";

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

    // The verdict on the bill's animal, with the bill's own side read at set-up and the
    // unfinished toy's read as the probe found it.
    public static string CheckBillAnimal()
    {
        if (!setUp && !started)
            return "FAIL crafting was not set up: " + startError;
        if (toyBill == null)
            return "FAIL " + billAnimalNotes;
        if (!started)
            return "FAIL crafting did not start: " + startError + "; " + billAnimalNotes;
        return Verdict(billAnimalOk && billSeenOk, $"{billAnimalNotes}; {billSeenText} ({(billSeenOk ? "ok" : "BAD")})");
    }

    public static string CheckMixed()
    {
        if (!started)
            return "FAIL crafting did not start: " + startError;
        if (product == null)
            return "FAIL no toy came off the bench; " + mixedText;
        return Verdict(mixedOk && product.Stuff == null, $"{mixedText}; finished toy stuff {product.Stuff?.defName ?? "none"}");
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
            foreach (Thing thing in new Thing[] { product, unfinished, cloth, leather, bench })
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
            leather = null;
            product = null;
            unfinished = null;
            recipe = null;
            knownToys = null;
            toyBill = null;
            billGiver = null;
            giver = null;
            giverDef = null;
            started = false;
            setUp = false;
        }
    }
}
#endif

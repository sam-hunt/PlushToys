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
// two statues of toy holders, one holding a small toy and one a large one (Odyssey: each toy
// drawn under the toy shader in the statue's colour and named by the statue's description, and
// both redrawn after a settings change),
// tainted toys (held by a fresh, a rotting and a dessicated corpse and by a living pawn, and on
// the ground; seen in the lineup shots too, and the corpses checked again for a redraw after a
// settings change), the first-load allowance, generated children,
// trader stock, the settings rows for what a held toy does (Probe_EffectSettings.cs, which
// destroys its one holder), the settings rows for what a toy takes to make
// (Probe_CraftingSettings.cs, which places nothing), what the toy can be made of
// (Probe_ToyRecipe.cs, likewise), a holder losing both hands, a holder with
// both arms replaced by artificial
// ones (Probe_ReplacedArms.cs: kept under every kind of arm, put back on, let go of as the
// arms are lost), the fetch-then-play job queue, the setting that skips unsupported animals
// (Probe_UnsupportedAnimals.cs, which places nothing), the toys of
// kinds drawn in parts (Probe_WholeArt.cs, likewise), the toys of fish and their setting
// (Probe_Fish.cs, likewise), the setting that hides
// undiscovered entities (Probe_UndiscoveredEntities.cs, likewise), a mod's node patched onto
// one of Core's render trees and the mesh of a mirrored toy on the ground (Probe_ModArt.cs,
// likewise),
// the fit that
// evens out toy sizes and the centre that places their bodies (Probe_Fit.cs, likewise), the
// outline every toy is brought up to (Probe_Outline.cs, likewise), the toy shaders the game
// can draw with and the "Use plain shaders" setting (Probe_PlainShaders.cs, likewise, with
// PLT_probe_sizes_plain, the left half of the size ladder under the setting, and the
// settings window under it and with a toy shader marked as broken, as the last shots),
// the ribbon on every toy
// (Probe_Ribbon.cs, which builds a holder of its own that is never placed or drawn), a map with
// nothing hostile on it (Probe_QuietMap.cs, which also empties the map of pawns first), and an unfinished
// toy on the ground right of the shelf (seen in the lineup shots too), and full hands: the toy
// is not drawn while the holder carries something or its weapon is drawn ("full hands" for the
// rifle pawn and an unarmed one, "full hands carrying" for the adult carrying a baby, and the
// rifle pawn undrafted and drafted again, close up and zoomed out, as "weapon put away" and
// "weapon drawn again"), hits to a holder's hands (Probe_HandHits.cs: the toy is worn by them,
// with Combat Extended's armour maths too), a holder with a Combat Extended shield and one
// with a Vanilla Expanded Framework shield, undrafted and drafted again with the rifle pawn
// (Probe_Shield.cs: no toy while the shield is drawn; each skipped without its mods), three
// toddlers left of the lineup and Toddlers' baby apparel settings (Probe_Toddlers.cs: a
// toddler holds a toy, and every setting leaves it wearable;
// skipped without that mod), an adult with The Sims Traits' Childish trait
// (Probe_SimsTraits.cs: the child's mood from a held toy, and the toy taken back to storage
// after toy play; skipped without that mod), and the toy of the carried baby while "Show toys held by carried
// pawns" is off (Probe_CarriedHolder.cs: hidden with no redraw asked for, back when the adult
// puts the baby down, gone again when it picks it up, shown again as the setting is put
// back, with a shot of the baby in the adult's arms as PLT_probe_carried_holder; then the
// fresh lineup corpse hauled by the unarmed pawn and put down again with the camera zoomed
// out, where the corpse is drawn from an atlas frame: its toy goes while it is carried, comes
// back, and the stale state clears), and that baby and its carrier under Simple Baby Carry
// (Probe_SimpleBabyCarry.cs: no toy drawn over the carried baby, the carrier's toy kept with a
// sling, shot as PLT_probe_sbc_sling, and gone in bare arms; skipped without that mod, and
// with it the carried baby cases of Probe_CarriedHolder.cs are skipped instead). South of the
// lineup and beds,
// outside every close-up frame, it sets up more: a caravan holder losing both hands, a relic
// toy, a toy on an outfit stand, the mood thoughts and the show-off interaction, baby play and
// the room boost in small walled rooms, and a child walking to its own bedroom to play and
// moving about it as it does (Probe_ToyPlayMotion.cs), then drawn to a toy box in a room
// built at the end, shot as PLT_probe_toy_box (Probe_ToyBoxPlay.cs); the
// nickname rules are checked there too, on toys that are never placed. The pool's looks are
// checked beside the lineup ("looks": counts and shapes for a few vanilla kinds, a face for
// every look, the roll, the picker's list). After the map shots it opens the animal picker (as
// set, then in god mode with every look in the pool), the rename dialog and the settings window
// one at a time for a shot each (PLT_probe_picker, PLT_probe_picker_all, PLT_probe_picker_info
// with the selected look's info card open over the picker, PLT_probe_rename,
// PLT_probe_toy_info with the renamed toy's own info card on its Animal row, which is then
// checked to follow a change of animal under the open card (Probe_ToyInfoCard.cs),
// PLT_probe_settings, PLT_probe_settings_held_off with "Show held toys" off, which greys
// the rows under it, and PLT_probe_settings_sizes with every held size at its largest; the
// window's previews of held toys are in all three and checked at each, Probe_Preview.cs),
// and with Ideology the styling station on its apparel colour tab, with the
// first lineup holder's toy previewed in red (PLT_probe_styling, and the "styling station"
// check that the dialog opened with the toy listed), then shows the UI with a toy on the ground selected for a shot of its
// inspect pane and gizmo bar (a selected holder offers none of the toy's gizmos, checked
// first; with animal changes never allowed, or allowed only while a toy is unfinished (the default),
// a finished toy offers the Choose animal button only in god mode, labelled "DEV: ", checked as
// "dev gizmos"). Last, a crafting spot with the toy's bill, an animal set on it, has its Details
// window shot (PLT_probe_bill), then with the game running a colonist crafts a
// toy at the bench from cloth and leather mixed, and the unfinished toy's design reaches the
// finished one (Probe_UnfinishedToy.cs).
// North of the lineup, outside every close-up frame, a size ladder of toys from small to large
// authored animals (a child, an adult and a toy on the ground per column) is shot whole and by
// halves (PLT_probe_sizes*). With -pltdumptex it also writes each ladder animal's texture and
// mask as PLT_probe_tex_*.png and traces the material's details. With -pltshadercost it ends
// by timing the toy shaders against the art's own materials (Probe_ShaderCost.cs). The very
// last case stands two rows of outfit stands with toys on them further north still, on ground
// cleared then, shot as PLT_probe_stands and again under each of the two settings that could
// hide them (Probe_OutfitStands.cs; Odyssey, skipped without it), and the settings window
// scrolled to the foot of its Display section (PLT_probe_settings_display_foot) and on to its
// Toy types section (PLT_probe_settings_toy_types).
//
// Engine facts relied on (1.7.5028 rev893, decompile-verified):
//   - The game instantiates every GameComponent subclass with a Game argument and calls
//     GameComponentUpdate once per rendered frame, paused or not.
//   - ScreenshotTaker.TakeNonSteamShot(name) writes <save data>/Screenshots/<name>.png through
//     ScreenCapture.CaptureScreenshot, which lands at the end of the frame, so shots are spaced
//     a few frames apart.
//   - UIRoot.screenshotMode.Active hides the UI; Window.drawInScreenshotMode is true by default,
//     so open windows are closed instead. UIRoot_Play calls WindowStack.WindowStackOnGUI
//     whatever the mode, and WindowStack and Window.WindowOnGUI skip only windows with
//     drawInScreenshotMode false; neither Dialog_ModSettings nor our Dialog_ChooseAnimal and
//     Dialog_RenameToy sets it, so those three draw in screenshot mode.
//   - Dialog_ModSettings(Mod) writes the mod's settings to disk in PreClose, so the probe opens
//     a subclass whose PreClose does not. Selector.SelectorOnGUI opens the inspect tab once
//     something is selected; MainTabsRoot.SetCurrentTab opens it at once.
//   - CaravanMaker.MakeCaravan(pawns, faction, tile, true) despawns nothing it need not and
//     holds the pawns in the caravan, so Thing.MapHeld is null for them; Caravan.RemoveAllPawns
//     and WorldObject.Destroy undo it.
//   - HediffSet.AddDirect calls Pawn_ApparelTracker.Notify_LostBodyPart after a missing part
//     is added.
//   - Precept_Relic: Precept_ThingDef.Init keeps a ThingDef set beforehand (setting it needs
//     Precept.ideo, for the style reset), then names the precept; GenerateRelic makes the thing
//     at forced Legendary quality and sets StyleSourcePrecept; Precept_ThingStyle
//     .TransformThingLabel gives "<name>, relic". Ideo.VeneratedAnimals is cached and cleared
//     by Ideo.RecachePrecepts, which AddPrecept calls; IdeoFoundation adds venerated animals as
//     PreceptMaker.MakePrecept(PreceptDefOf.AnimalVenerated) and Init picks the animal.
//   - Toils_Recipe makes the unfinished thing as ThingMaker.MakeThing(recipe.unfinishedThingDef,
//     stuff), with stuff the dominant ingredient only when that def is stuff-made, and binds
//     it to the bill; UnfinishedThing.Recipe is the private recipeInt the bound bill sets, and
//     a bill outside a bill stack throws in Bill.DeletedOrDereferenced, so the probe sets the
//     field instead. UnfinishedThing.LabelNoCount is "UnfinishedItem" with the product's label
//     when the thing has no stuff.
//   - ThoughtHandler.GetAllMoodThoughts lists memories with a non-zero offset and the active
//     situational thoughts (rebuilt at once while dirty, as on a fresh pawn). A nullifying
//     trait leaves a situational thought active with Thought.MoodOffset 0; MoodOffset is the
//     stage's baseMoodEffect times ThoughtWorker.MoodMultiplier. MemoryThoughtHandler
//     .TryGainMemory checks CanGetThought without the nullified test.
//   - Pawn_InteractionsTracker.TryInteractWith needs CanInteractNowWith (no interaction in the
//     last 120 ticks, recipient spawned within 6 cells in line of sight, both awake and able to
//     talk), never reads RandomSelectionWeight, gives the recipientThought and adds a
//     PlayLogEntry_Interaction at index 0 of PlayLog.AllEntries.
//   - BabyPlayUtility.GetRoomPlayGainFactors returns 1 for a baby in no room or a huge one, so
//     the nearby-toy boost is tried in a walled, roofed room. Room.ContainedAndAdjacentThings is
//     rebuilt on every read, and a cell's room is rebuilt on demand after walls go up
//     (RegionGrid.GetValidRegionAt).
//   - CameraDriver.SetRootPosAndSize moves the camera; zoom is clamped to
//     config.sizeRange, whose default minimum (11) is lowered to frame the lineup tightly.
//   - A pawn is laid in a bed with a LayDown job (forceSleep) after claiming the bed.
//   - PawnRenderTree keeps its draw requests in the private list drawRequests, rebuilt in
//     ParallelPreDraw when the draw parms change or the root's requestRecache is set, and
//     holding only the nodes whose worker said CanDrawNow. Each request's node is its public
//     field. The tree draws a pawn from it up close; PawnRenderer.RenderCache runs the same
//     pre-draw to bake an atlas frame, so the list says whether the toy is in either.
//   - A humanlike pawn is drawn from an atlas frame once CameraDriver.ZoomRootSize is above 18
//     (PawnRenderer.CachedPawnTextureMinCameraZoom), unless it carries something.
//   - Pawn_DraftController.Drafted changes the job at once (EndCurrentJob finds a new one),
//     so a paused game still shows the weapon coming out or going away, a frame later in the
//     draw; PawnRenderUtility.CarryWeaponOpenly is true for a drafted pawn.
//   - Root.Shutdown() ends the game.
//   - Game textures are not CPU-readable; TextureAtlasHelper.MakeReadableTextureInstance blits
//     one to a temporary render texture and reads it back into a new Texture2D, which
//     EncodeToPNG encodes and the caller destroys.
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

    // How many frames a crafting stage waits for the colonist's work before it gives up: the
    // walk to the textiles and the bench, the crafter making the unfinished toy, and the
    // finishing, at the fast speed.
    private const int CraftWaitFrames = 3000;
    private const int PlayWaitFrames = 3000;

    // The gap after a stage that undrafts or drafts the rifle pawn: the watch in
    // PlushToy.DrawWornExtras reacts a frame late and a re-bake of the atlas frame follows
    // a frame after that, so the check waits well past both.
    private const int TransitionGapFrames = 20;

    // How far down the settings window is scrolled for the shot of its Display section's foot.
    private const float DisplayFootScroll = 220f;

    // And for the shot of its Toy types section, whose header is then near the top.
    private const float ToyTypesScroll = 720f;

    // Zoomed out beyond this camera root size a humanlike pawn is drawn from a baked atlas
    // frame (PawnRenderer.CachedPawnTextureMinCameraZoom).
    internal const float AtlasZoomMin = 18f;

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
    private readonly List<LineupEntry> ladder = new List<LineupEntry>();
    private readonly List<PawnKindDef> ladderKinds = new List<PawnKindDef>();

    public VisualProbe(Game game)
    {
    }

    public override void GameComponentTick()
    {
        if (!active)
            return;
        Probe_ToyPlayMotion.Tick();
        Probe_ToyBoxPlay.Tick();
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
        if (stageFrames < 0)
            return;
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
                    Check("quiet map", () => Probe_QuietMap.Check(Find.CurrentMap));
                    Check("toy play after settling", ToyPlayAfterSettling);
                    Check("bedroom play after settling", BedroomPlayAfterSettling);
                    Check("holding toy mood", () => CheckHoldingToyMood(Find.CurrentMap));
                    Check("childish adult's toy mood", () => Probe_SimsTraits.CheckChildishMood(
                        Find.CurrentMap, South(19, -12), ToyLineup.LookOf("Husky")));
                    Check("childish adult puts its toy away", () => Probe_SimsTraits.CheckPutsToyAway(
                        Find.CurrentMap, South(20, -12), South(20, -13), ToyLineup.LookOf("Husky")));
                    Check("show off", () => CheckShowOff(Find.CurrentMap));
                    Check("tainted toys", CheckTaintedToys);
                    Check("drop on downed", () => Probe_DownedAndDead.CheckDropOnDowned(Find.CurrentMap, Probe_DownedAndDead.Testbed(mapCenter)));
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
                Shot("PLT_probe_lineup");
                Advance();
                break;
            // Full hands at close zoom: the pawns have been drawn for many frames by now.
            case 5:
                Check("full hands", CheckFullHands);
                Check("shield drawn", () => Probe_Shield.CombatExtended.Check(true, HeldToyRequested));
                Check("framework shield drawn", () => Probe_Shield.VanillaExpanded.Check(true, HeldToyRequested));
                Check("toddlers keep the toy's stage filter", Probe_Toddlers.CheckStageFilter);
                Check("toddlers hold toys", () => Probe_Toddlers.CheckHolding(toddlers, HeldToyRequested));
                Advance();
                break;
            case 6:
                UndraftRifle();
                Probe_Shield.CombatExtended.Draft(false);
                Probe_Shield.VanillaExpanded.Draft(false);
                Advance(TransitionGapFrames);
                break;
            case 7:
                Check("weapon put away", () => CheckRifleToy(false, false));
                Check("shield put away", () => Probe_Shield.CombatExtended.Check(false, HeldToyRequested));
                Check("framework shield put away", () => Probe_Shield.VanillaExpanded.Check(false, HeldToyRequested));
                RedraftRifle();
                Probe_Shield.CombatExtended.Draft(true);
                Probe_Shield.VanillaExpanded.Draft(true);
                Advance(TransitionGapFrames);
                break;
            case 8:
                Check("weapon drawn again", () => CheckRifleToy(true, false));
                Check("shield drawn again", () => Probe_Shield.CombatExtended.Check(true, HeldToyRequested));
                Check("framework shield drawn again", () => Probe_Shield.VanillaExpanded.Check(true, HeldToyRequested));
                Advance();
                break;
            case 9:
                Frame(BedsCenter(), 6f);
                Advance();
                break;
            case 10:
                Shot("PLT_probe_beds");
                Advance();
                break;
            // The carrying adult stands in the beds frame.
            case 11:
                Check("full hands carrying", CheckFullHandsCarrying);
                Advance();
                break;
            // The carried baby's toy and "Show toys held by carried people" (Probe_CarriedHolder.cs),
            // still with the beds in frame. The setting is changed in memory only, with no Apply
            // and no redraw asked for, and the stage after the checks puts it back.
            case 12:
                Check("carried holder shown", () => Probe_CarriedHolder.CheckShown(carryingAdult, carriedBaby, HeldToyRequested));
                Check("simple baby carry carried baby", () => Probe_SimpleBabyCarry.CheckCarriedBaby(carryingAdult, carriedBaby));
                Probe_CarriedHolder.Hide();
                Probe_SimpleBabyCarry.WearSling(carryingAdult, carriedBaby);
                Advance(TransitionGapFrames);
                break;
            case 13:
                Check("carried holder hidden", () => Probe_CarriedHolder.CheckHidden(carryingAdult, carriedBaby, HeldToyRequested));
                Check("simple baby carry carried baby, setting off",
                    () => Probe_SimpleBabyCarry.CheckCarriedBaby(carryingAdult, carriedBaby));
                Check("simple baby carry sling",
                    () => Probe_SimpleBabyCarry.CheckSling(carryingAdult, carriedBaby, true, HeldToyRequested));
                // With that mod PutDown does nothing, so the shot shows what the checks saw.
                if (ModDetection.IsActive(SimpleBabyCarryCompat.PackageId))
                    Shot("PLT_probe_sbc_sling");
                Probe_CarriedHolder.PutDown(carryingAdult);
                Advance(TransitionGapFrames);
                break;
            case 14:
                Check("carried holder put down", () => Probe_CarriedHolder.CheckPutDown(carryingAdult, carriedBaby, HeldToyRequested));
                Probe_CarriedHolder.PickUp(carryingAdult, carriedBaby);
                Probe_SimpleBabyCarry.RemoveSling(carryingAdult, carriedBaby);
                Advance(TransitionGapFrames);
                break;
            case 15:
                Check("carried holder picked up", () => Probe_CarriedHolder.CheckPickedUp(carryingAdult, carriedBaby, HeldToyRequested));
                Check("simple baby carry sling off",
                    () => Probe_SimpleBabyCarry.CheckSling(carryingAdult, carriedBaby, false, HeldToyRequested));
                Shot("PLT_probe_carried_holder");
                Advance();
                break;
            // A shot is captured at the end of its frame, so the setting goes back one stage later.
            case 16:
                Probe_CarriedHolder.Restore();
                Advance(TransitionGapFrames);
                break;
            case 17:
                Check("carried holder restored", () => Probe_CarriedHolder.CheckRestored(carryingAdult, carriedBaby, HeldToyRequested));
                Advance();
                break;
            case 18:
                // What closing the settings window does.
                PlushToysMod.Settings.Apply();
                ReapplyFacings();
                Frame(LineupCenter(), 30f);
                Advance();
                break;
            case 19:
                Shot("PLT_probe_zoomedout");
                Advance();
                break;
            case 20:
                Check("corpse holders redrawn", CheckCorpsesRedrawn);
                Check("statues redrawn", CheckStatuesRedrawn);
                Advance();
                break;
            // A hauled corpse, whose holder is drawn from an atlas frame at this zoom
            // (Probe_CarriedHolder.cs). The setting goes back in a stage of its own.
            case 21:
                Probe_CarriedHolder.Hide();
                Probe_CarriedHolder.Haul(UnarmedEntry()?.pawn, FreshCorpseHolder());
                Advance(TransitionGapFrames);
                break;
            case 22:
                Check("hauled corpse hidden", () => Probe_CarriedHolder.CheckHauledCorpseHidden(UnarmedEntry()?.pawn, FreshCorpseHolder(), HeldToyRequested));
                Probe_CarriedHolder.PutDownCorpse(UnarmedEntry()?.pawn);
                Advance(TransitionGapFrames);
                break;
            case 23:
                Check("hauled corpse put down", () => Probe_CarriedHolder.CheckHauledCorpsePutDown(UnarmedEntry()?.pawn, FreshCorpseHolder(), HeldToyRequested));
                Advance();
                break;
            case 24:
                Probe_CarriedHolder.Restore();
                Advance(TransitionGapFrames);
                break;
            // The same weapon transitions zoomed out, where the pawns are drawn from atlas frames.
            case 25:
                UndraftRifle();
                Advance(TransitionGapFrames);
                break;
            case 26:
                Check("weapon put away, zoomed out", () => CheckRifleToy(false, true));
                RedraftRifle();
                Advance(TransitionGapFrames);
                break;
            case 27:
                Check("weapon drawn again, zoomed out", () => CheckRifleToy(true, true));
                Advance();
                break;
            // The size ladder, whole and by halves.
            case 28:
                Frame(LadderCenter(0, LadderLast), LadderFrameSize(0, LadderLast));
                Advance();
                break;
            case 29:
                Shot("PLT_probe_sizes");
                Advance();
                break;
            case 30:
                Frame(LadderCenter(0, LadderSplit - 1), LadderFrameSize(0, LadderSplit - 1));
                Advance();
                break;
            case 31:
                Shot("PLT_probe_sizes_left");
                Advance();
                break;
            case 32:
                Frame(LadderCenter(LadderSplit, LadderLast), LadderFrameSize(LadderSplit, LadderLast));
                Advance();
                break;
            case 33:
                Shot("PLT_probe_sizes_right");
                Advance();
                break;
            case 34:
                PlushToysMod.Settings.showHeldToys = false;
                PlushToysMod.Settings.Apply();
                Frame(LineupCenter(), 6f);
                Advance();
                break;
            case 35:
                Shot("PLT_probe_lineup_hidden");
                Advance();
                break;
            // A shot is captured at the end of its frame, so whatever it shows is undone one
            // stage later, never in the shot's own frame.
            // The measurements and the faces are dropped here, so the picker builds the faces
            // of the rows in view and measures their art while it draws them, as its first
            // opening in a game does ("fit in the picker").
            case 36:
                PlushToysMod.Settings.showHeldToys = true;
                DropToyArt();
                PlushToysMod.Settings.Apply();
                OpenWindow(() => new Dialog_ChooseAnimal(PickerToy()));
                Advance();
                break;
            case 37:
                WindowShot("PLT_probe_picker");
                Advance();
                break;
            // The picker in god mode lists every look in the pool; god mode is switched off again
            // in the next stage, after the shot.
            case 38:
                Check("fit in the picker", Probe_Fit.CheckAfterPicker);
                CloseWindow();
                GodMode(true);
                OpenWindow(() => new Dialog_ChooseAnimal(PickerToy()));
                Advance();
                break;
            case 39:
                WindowShot("PLT_probe_picker_all");
                Advance();
                break;
            // The picker again as set, with the info card of its selected look open over it,
            // as the button after the look's name opens it (Probe_PickerInfoCard.cs).
            case 40:
                CloseWindow();
                GodMode(false);
                pickerInfoLook = ToyPool.Canonical(PickerToy().Look);
                OpenWindow(() => new Dialog_ChooseAnimal(PickerToy()));
                Probe_PickerInfoCard.Open(pickerInfoLook);
                Advance();
                break;
            case 41:
                WindowShot("PLT_probe_picker_info");
                Check("picker info card", () => Probe_PickerInfoCard.Check(probeWindow, pickerInfoLook));
                Advance();
                break;
            case 42:
                Probe_PickerInfoCard.Close();
                CloseWindow();
                OpenWindow(() => new Dialog_RenameToy(RenameToy()));
                Advance();
                break;
            case 43:
                WindowShot("PLT_probe_rename");
                Advance();
                break;
            // The info card of that toy, its Animal row selected once the card has drawn,
            // then the toy given another animal under the open card (Probe_ToyInfoCard.cs).
            case 44:
                CloseWindow();
                OpenWindow(() => Probe_ToyInfoCard.Open(RenameToy()));
                Advance();
                break;
            case 45:
                Probe_ToyInfoCard.SelectRow();
                Advance();
                break;
            case 46:
                WindowShot("PLT_probe_toy_info");
                Check("toy info card", Probe_ToyInfoCard.CheckShown);
                Advance();
                break;
            // A stage of its own: a shot is taken at the end of its frame, after this.
            case 47:
                Probe_ToyInfoCard.ChangeAnimal();
                Advance();
                break;
            case 48:
                Check("toy info card after a change", Probe_ToyInfoCard.CheckFollowed);
                Advance();
                break;
            case 49:
                CloseWindow();
                OpenWindow(() => new ProbeModSettingsDialog(LoadedModManager.GetMod<PlushToysMod>()));
                Advance();
                break;
            case 50:
                WindowShot("PLT_probe_settings");
                Check("held toy preview", () => Probe_Preview.Check(true, HeldToyRequested));
                Advance();
                break;
            case 51:
                // The child rows under "Show held toys" grey out with it, and the previews
                // lose their toys. In memory only, and put back before the window closes.
                PlushToysMod.Settings.showHeldToys = false;
                Advance();
                break;
            case 52:
                WindowShot("PLT_probe_settings_held_off");
                Check("held toy preview, held off", () => Probe_Preview.Check(false, HeldToyRequested));
                Advance();
                break;
            case 53:
                // The previews follow the size rows: every held size at its largest.
                PlushToysMod.Settings.showHeldToys = true;
                Probe_Preview.SetSizes(true);
                Advance();
                break;
            case 54:
                WindowShot("PLT_probe_settings_sizes");
                Check("held toy preview, largest", () => Probe_Preview.Check(true, HeldToyRequested));
                Advance();
                break;
            case 55:
                Probe_Preview.SetSizes(false);
                CloseWindow();
                OpenStylingStation();
                Advance();
                break;
            case 56:
                WindowShot("PLT_probe_styling");
                CheckStylingStation();
                Advance();
                break;
            case 57:
                CloseWindow();
                ShowGizmos();
                Advance();
                break;
            case 58:
                Shot("PLT_probe_gizmos");
                Advance();
                break;
            case 59:
                Find.Selector.ClearSelection();
                Advance();
                break;
            // The unfinished toy (Probe_UnfinishedToy.cs): its look and its gizmo, then the bench,
            // the textiles, the crafter and the toy's bill with an animal on it, and
            // the bill's Details window shot with the game still paused. Then a colonist crafts a
            // toy at the bench with the game running, the probe reads the unfinished toy's
            // animal, changes it and completes it, and the finished toy is read. The game runs
            // only while a crafting stage waits and is paused again after.
            case 60:
                Check("unfinished toy look", Probe_UnfinishedToy.CheckLook);
                Check("unfinished toy gizmo", () => Probe_UnfinishedToy.CheckGizmo(Find.CurrentMap, mapCenter));
                Probe_UnfinishedToy.SetUpCrafting(Find.CurrentMap, mapCenter);
                if (Probe_UnfinishedToy.ToyBill != null)
                {
                    Frame(Probe_UnfinishedToy.BenchDrawPos, 8f);
                    OpenWindow(() => new Dialog_PlushToyBillConfig(Probe_UnfinishedToy.ToyBill, Probe_UnfinishedToy.BenchPosition));
                }
                else
                    Trace("probe: shot PLT_probe_bill skipped, no Bill_PlushToy was made");
                Advance();
                break;
            case 61:
                WindowShot("PLT_probe_bill");
                Advance();
                break;
            // A shot is captured at the end of its frame, so the window is closed a stage later.
            case 62:
                CloseWindow();
                Advance();
                break;
            case 63:
                Probe_UnfinishedToy.StartJob();
                Find.TickManager.CurTimeSpeed = TimeSpeed.Fast;
                Advance();
                break;
            case 64:
                if (Probe_UnfinishedToy.PollUnfinished() || stageFrames > CraftWaitFrames)
                {
                    Find.TickManager.CurTimeSpeed = TimeSpeed.Paused;
                    Advance();
                }
                break;
            case 65:
                Probe_UnfinishedToy.ChangeAndComplete();
                Find.TickManager.CurTimeSpeed = TimeSpeed.Fast;
                Advance();
                break;
            case 66:
                if (Probe_UnfinishedToy.PollProduct() || stageFrames > CraftWaitFrames)
                {
                    Find.TickManager.CurTimeSpeed = TimeSpeed.Paused;
                    Advance();
                }
                break;
            case 67:
                Check("bill animal", Probe_UnfinishedToy.CheckBillAnimal);
                Check("unfinished toy hand-over", Probe_UnfinishedToy.CheckHandOver);
                Check("unfinished toy label", Probe_UnfinishedToy.CheckLabel);
                Check("toy from mixed textiles", Probe_UnfinishedToy.CheckMixed);
                Probe_UnfinishedToy.CleanUp();
                Advance();
                break;
            // A child's toy play seen over four stops (Probe_ToyPlayMotion.cs), which GameComponentTick reads.
            case 68:
                Probe_ToyPlayMotion.Start(bedroomChild, bedroomInterior);
                Find.TickManager.CurTimeSpeed = TimeSpeed.Ultrafast;
                Advance();
                break;
            case 69:
                if (Probe_ToyPlayMotion.Done || stageFrames > PlayWaitFrames)
                {
                    Find.TickManager.CurTimeSpeed = TimeSpeed.Paused;
                    Check("toy play motion", Probe_ToyPlayMotion.Check);
                    Advance();
                }
                break;
            // Toy play at a toy box (Probe_ToyBoxPlay.cs), in a room built for it now: a box on
            // the map any sooner would draw the other children at play to it.
            case 70:
                if (Probe_ToyBoxPlay.SetUp(Find.CurrentMap, bedroomChild, bedroomInterior,
                    new CellRect(mapCenter.x + 10, mapCenter.z - 17, 4, 3), South(12, -14), BuildRoom))
                {
                    Frame(Probe_ToyBoxPlay.Center, 5f);
                    Find.TickManager.CurTimeSpeed = TimeSpeed.Ultrafast;
                }
                Advance();
                break;
            case 71:
                if (Probe_ToyBoxPlay.Done || stageFrames > PlayWaitFrames)
                {
                    Find.TickManager.CurTimeSpeed = TimeSpeed.Paused;
                    Advance(TransitionGapFrames);
                }
                break;
            case 72:
                Shot("PLT_probe_toy_box");
                Advance();
                break;
            case 73:
                Check("toy box play", Probe_ToyBoxPlay.Check);
                Advance();
                break;
            // The toy shaders' GPU cost (Probe_ShaderCost.cs), many frames long, when asked for.
            case 74:
                if (!GenCommandLine.CommandLineArgPassed("pltshadercost") || Probe_ShaderCost.Step())
                    Advance();
                break;
            // "Use plain shaders" on and applied: first from far enough out that every holder
            // and statue is drawn and so takes its graphic again, for the check, then the
            // left half of the size ladder, to set beside PLT_probe_sizes_left.
            case 75:
                PlushToysMod.Settings.plainShaders = true;
                PlushToysMod.Settings.Apply();
                Find.UIRoot.screenshotMode.Active = true;
                Frame(LineupCenter(), 30f);
                Advance(TransitionGapFrames);
                break;
            case 76:
                Check("plain shaders applied", () => Probe_PlainShaders.CheckApplied(Find.CurrentMap, statuePawns));
                Frame(LadderCenter(0, LadderSplit - 1), LadderFrameSize(0, LadderSplit - 1));
                Advance(TransitionGapFrames);
                break;
            case 77:
                Shot("PLT_probe_sizes_plain");
                Advance();
                break;
            case 78:
                PlushToysMod.Settings.plainShaders = false;
                PlushToysMod.Settings.Apply();
                Advance();
                break;
            // The settings window with the box ticked as a click ticks it, nothing applied:
            // the held toy tiles follow at once. Then with the box clear and a toy shader
            // marked as broken, scrolled to the row, which is ticked and locked.
            case 79:
                OpenWindow(() => new ProbeModSettingsDialog(LoadedModManager.GetMod<PlushToysMod>()));
                Advance();
                break;
            case 80:
                PlushToysMod.Settings.plainShaders = true;
                Advance(TransitionGapFrames);
                break;
            case 81:
                WindowShot("PLT_probe_settings_plain");
                Check("plain shaders in the previews", Probe_PlainShaders.CheckPreview);
                Advance();
                break;
            case 82:
                PlushToysMod.Settings.plainShaders = false;
                Probe_PlainShaders.SetBroken(true);
                Probe_PlainShaders.ScrollSettingsToEnd();
                Advance(TransitionGapFrames);
                break;
            case 83:
                WindowShot("PLT_probe_settings_forced");
                Check("plain shaders forced in the previews", Probe_PlainShaders.CheckPreview);
                Advance();
                break;
            case 84:
                Probe_PlainShaders.SetBroken(false);
                CloseWindow();
                PlushToysMod.Settings.Apply();
                Advance();
                break;
            // Toys on outfit stands (Probe_OutfitStands.cs), on ground cleared for them now.
            case 85:
                if (!ModsConfig.OdysseyActive)
                {
                    Check("toys on outfit stands", () => "SKIP no Odyssey");
                    Advance();
                    break;
                }
                SetNoon(Find.CurrentMap);
                Find.Selector.ClearSelection();
                Find.UIRoot.screenshotMode.Active = true;
                Probe_OutfitStands.SetUp(Find.CurrentMap, ToyLineup.LookOf("Husky"));
                Frame(Probe_OutfitStands.Center(mapCenter), Probe_OutfitStands.FrameSize);
                Advance(TransitionGapFrames);
                break;
            case 86:
                if (ModsConfig.OdysseyActive)
                {
                    Shot("PLT_probe_stands");
                    Check("toys on outfit stands", Probe_OutfitStands.Check);
                }
                Advance();
                break;
            // The same stands under the two settings: a stand does not follow "Show held
            // toys", and "Show toys on outfit stands" hides every stand's toy.
            case 87:
                if (ModsConfig.OdysseyActive)
                {
                    PlushToysMod.Settings.showHeldToys = false;
                    PlushToysMod.Settings.Apply();
                }
                Advance();
                break;
            case 88:
                if (ModsConfig.OdysseyActive)
                    Shot("PLT_probe_stands_held_off");
                Advance();
                break;
            case 89:
                if (ModsConfig.OdysseyActive)
                {
                    PlushToysMod.Settings.showHeldToys = true;
                    PlushToysMod.Settings.showToysOnStands = false;
                    PlushToysMod.Settings.Apply();
                }
                Advance();
                break;
            case 90:
                if (ModsConfig.OdysseyActive)
                    Shot("PLT_probe_stands_hidden");
                Advance();
                break;
            // The settings window once more, scrolled to the foot of its Display section for
            // the rows the earlier shots end above, "Show toys on outfit stands" the last of
            // them. The scroll position is the window's own private field.
            case 91:
                PlushToysMod.Settings.showToysOnStands = true;
                PlushToysMod.Settings.Apply();
                Find.UIRoot.screenshotMode.Active = false;
                AccessTools.Field(typeof(PlushToysSettings), "scrollPosition")
                    ?.SetValue(PlushToysMod.Settings, new Vector2(0f, DisplayFootScroll));
                OpenWindow(() => new ProbeModSettingsDialog(LoadedModManager.GetMod<PlushToysMod>()));
                Advance();
                break;
            case 92:
                WindowShot("PLT_probe_settings_display_foot");
                Advance();
                break;
            // And once scrolled on to the Toy types section, for its grid of category cells.
            case 93:
                AccessTools.Field(typeof(PlushToysSettings), "scrollPosition")
                    ?.SetValue(PlushToysMod.Settings, new Vector2(0f, ToyTypesScroll));
                Advance();
                break;
            case 94:
                WindowShot("PLT_probe_settings_toy_types");
                Advance();
                break;
            case 95:
                CloseWindow();
                AccessTools.Field(typeof(PlushToysSettings), "scrollPosition")
                    ?.SetValue(PlushToysMod.Settings, Vector2.zero);
                Advance();
                break;
            default:
                Trace("probe: done");
                Quit();
                break;
        }
    }

    // Moves to the next stage after a few frames, so the previous change has been drawn.
    private void Advance(int gapFrames = StepGapFrames)
    {
        stage++;
        stageFrames = -gapFrames;
    }

    private void SetUp(Map map)
    {
        IntVec3 c = map.Center;
        mapCenter = c;
        lineupOrigin = new IntVec3(c.x - 12, 0, c.z + 4);
        bedsCenter = new IntVec3(c.x + 3, 0, c.z);
        // z from c.z + 9 down to c.z - 9 for the lineup and beds, on to c.z - 19 for the set
        // pieces south of them (SetUpSouth), and up to c.z + 18 for the size ladder north of them.
        var area = new CellRect(c.x - 16, c.z - 19, 40, 38);

        Probe_QuietMap.Quiet(map);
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
        SetUpSouth(map);
        SetUpLadder(map);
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
    private List<Pawn> toddlers;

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
        plainGroundToy = GroundToy(map, Extra(9, -2), husky, null);
        GroundToy(map, Extra(10, -2), ToyLineup.LookOf("Thrumbo"), null);

        // Tainted toys, which should be drawn rotten wherever they are: held by a fresh, a
        // rotting and a dessicated corpse, held by a living pawn, and on the ground beside the
        // clean ones.
        corpseHolders.Add((CorpseHolder(map, Extra(-2, 0), husky, RotStage.Fresh), RotDrawMode.Fresh));
        corpseHolders.Add((CorpseHolder(map, Extra(9, 0), husky, RotStage.Rotting), RotDrawMode.Rotting));
        corpseHolders.Add((CorpseHolder(map, Extra(12, -2), husky, RotStage.Dessicated), RotDrawMode.Dessicated));
        taintedHolder = ToyLineup.MakePawn(DevelopmentalStage.Adult, false);
        GenSpawn.Spawn(taintedHolder, Extra(11, 0), map);
        PlushToy taintedToy = ToyLineup.GiveToy(taintedHolder, husky);
        taintedToy.WornByCorpse = true;
        taintedHolder.Drawer.renderer.SetAllGraphicsDirty();
        taintedHolder.drafter.Drafted = true;
        taintedHolder.Rotation = Rot4.South;
        lineup.Add(new LineupEntry { row = 0, column = 5, cell = taintedHolder.Position, facing = Rot4.South, pawn = taintedHolder, toy = taintedToy, description = "adult, tainted toy" });
        taintedGroundToy = GroundToy(map, Extra(11, -2), husky, null);
        taintedGroundToy.WornByCorpse = true;

        // A holder with a Combat Extended shield and one with a Vanilla Expanded Framework
        // shield, left of the lineup; neither without its mods.
        Probe_Shield.CombatExtended.SetUp(map, Extra(-2, -4), husky);
        Probe_Shield.VanillaExpanded.SetUp(map, Extra(-3, -4), husky);
        // Toddlers around the first shield holder, left of the lineup; none without Toddlers.
        toddlers = Probe_Toddlers.SetUp(map, new[] { Extra(-2, -2), Extra(-2, -6), Extra(-2, -8) }, husky);

        Check("statue", () => CheckStatue(map));
        Check("lost hands", () => CheckLostHands(map, husky));
        Check("replaced arms", () => Probe_ReplacedArms.Check(map, Extra(14, -4), husky));
        Check("hand hits", () => Probe_HandHits.Check(map, Extra(14, -4), husky));
        Check("drop on death", () => Probe_DownedAndDead.CheckDropOnDeath(map, Probe_DownedAndDead.Testbed(mapCenter)));
        Check("first-load allowance", () => CheckAllowance(map));
        Check("generated children", CheckGeneratedChildren);
        Check("trader stock", () => CheckTraderStock(map));
        Check("toy play jobs", () => CheckToyPlayJobs(map, husky));
        Check("effect settings", () => Probe_EffectSettings.Check(map));
        Check("crafting settings", () => Probe_CraftingSettings.Check(map));
        Check("toy recipe textiles", Probe_ToyRecipe.Check);
        Check("unfinished toy", () => CheckUnfinishedToy(map));
        Check("unsupported animals", Probe_UnsupportedAnimals.Check);
        Check("whole art", Probe_WholeArt.Check);
        Check("fish", Probe_Fish.Check);
        Check("undiscovered entities", Probe_UndiscoveredEntities.Check);
        Check("patched tree and mirrored ground toy", Probe_ModArt.Check);
        Check("looks", CheckLooks);
        Check("fit", Probe_Fit.Check);
        Check("centre", Probe_Fit.CheckCentre);
        Check("outline", Probe_Outline.Check);
        Check("toy shaders", Probe_PlainShaders.CheckStartup);
        Check("plain shaders setting", Probe_PlainShaders.CheckSetting);
        Check("broken toy shader", Probe_PlainShaders.CheckBroken);
        // After the checks that look for a toy to fetch: the shelf's toys are not for them.
        Probe_DownedAndDead.SetUpBed(map, mapCenter);
        Check("shared cell scale", () => Probe_DownedAndDead.CheckSharedCell(map, Extra(16, -4), Extra(20, -4)));
    }

    // "Elk (stage 1, female, alt 2)": a look as a trace line names it.
    internal static string LookText(ToyLook look) =>
        $"{look.Source?.defName ?? "no look"} (stage {look.lifeStageIndex}"
        + (look.female ? ", female" : "") + (look.altIndex >= 0 ? $", alt {look.altIndex}" : "") + ")";

    // The pool's looks (ToyPool): the counts and shapes of a few vanilla kinds, that every look
    // builds a face and no two looks of a type build the same art, that the roll reaches every
    // look of a kind, that a look left out as a repeat is named by the listed one (Canonical),
    // and the picker's list (LooksToOffer). A kind that is absent or not in the
    // pool is skipped.
    private static string CheckLooks()
    {
        var problems = new List<string>();
        var skipped = new List<string>();

        void Shape(string defName, int count, Func<IReadOnlyList<ToyLook>, bool> shape = null, string shapeText = null)
        {
            PawnKindDef kind = DefDatabase<PawnKindDef>.GetNamedSilentFail(defName);
            if (kind == null || !ToyPool.Contains(kind))
            {
                skipped.Add(defName);
                return;
            }
            IReadOnlyList<ToyLook> looks = ToyPool.LooksOf(kind);
            if (looks.Count != count)
                problems.Add($"{defName} has {looks.Count} looks [{string.Join(", ", looks.Select(LookText))}], expected {count}");
            else if (shape != null && !shape(looks))
                problems.Add($"{defName} looks [{string.Join(", ", looks.Select(LookText))}] are not {shapeText}");
        }

        Shape("Pig", 2, l => l[1].lifeStageIndex == 1 && !l[1].female && l[1].altIndex < 0,
            "the piglet's art then the darker boar's");
        Shape("Elk", 2, l => l[1].lifeStageIndex > 0 && !l[1].female && l[1].altIndex < 0,
            "the plain art then an older stage's male art");
        Shape("Deer", 3);
        Shape("Cow", 2, l => l[1].female, "the plain art then the female art");
        Shape("Horse", 7);
        Shape("HermitCrab", 3, l => l[1].altIndex == 1 && l[2].altIndex == 2,
            "the body then the two shells that differ from it");
        Shape("Mech_Scyther", 2, l => l[1].lifeStageIndex == 1, "the plain art then the second stage's");

        // Every look builds a face, and a type's looks build different art (alternates may
        // differ in colour alone).
        int built = 0;
        foreach (IGrouping<Def, ToyLook> typeLooks in ToyPool.AllLooks.GroupBy(l => l.Source))
        {
            var seen = new Dictionary<(Texture, Color, Shader, Texture), ToyLook>();
            foreach (ToyLook look in typeLooks)
            {
                Graphic_ToyFace face = ToyGraphics.FaceFor(look);
                if (face == null)
                {
                    problems.Add($"{LookText(look)} builds no face");
                    continue;
                }
                built++;
                Material mat = face.MatSingle;
                var key = (mat.mainTexture, mat.color, mat.shader, (Texture)mat.GetMaskTexture());
                if (seen.TryGetValue(key, out ToyLook same))
                    problems.Add($"{LookText(look)} builds the same art as {LookText(same)}");
                else
                    seen[key] = look;
            }
        }

        // The roll reaches every look of a kind that has two, and no other.
        string roll = "skipped";
        PawnKindDef elk = DefDatabase<PawnKindDef>.GetNamedSilentFail("Elk");
        if (elk != null && ToyPool.Contains(elk))
        {
            IReadOnlyList<ToyLook> elkLooks = ToyPool.LooksOf(elk);
            var counts = new Dictionary<ToyLook, int>();
            int outside = 0;
            Rand.PushState(20240601);
            try
            {
                for (int i = 0; i < 300; i++)
                {
                    ToyLook rolled = ToyPool.RandomLookFor(elk);
                    if (!elkLooks.Contains(rolled))
                        outside++;
                    counts[rolled] = counts.TryGetValue(rolled, out int n) ? n + 1 : 1;
                }
            }
            finally
            {
                Rand.PopState();
            }
            roll = string.Join(", ", elkLooks.Select(l => $"{LookText(l)} x{(counts.TryGetValue(l, out int n) ? n : 0)}"));
            foreach (ToyLook l in elkLooks)
            {
                if (!counts.ContainsKey(l))
                    problems.Add($"300 Elk rolls never gave {LookText(l)}");
            }
            if (outside > 0)
                problems.Add($"{outside} of 300 Elk rolls gave a look outside LooksOf(Elk)");
        }

        // A look the pool leaves out because it repeats listed art is named by the listed one.
        PawnKindDef crab = DefDatabase<PawnKindDef>.GetNamedSilentFail("HermitCrab");
        if (crab != null && ToyPool.Contains(crab))
        {
            ToyLook named = ToyPool.Canonical(new ToyLook(crab, altIndex: 0));
            if (named != new ToyLook(crab))
                problems.Add($"Canonical(HermitCrab alt 0) is {LookText(named)}, expected the body");
        }
        if (elk != null && ToyPool.Contains(elk))
        {
            ToyLook named = ToyPool.Canonical(new ToyLook(elk, female: true, lifeStageIndex: 1));
            if (named != new ToyLook(elk))
                problems.Add($"Canonical(Elk stage 1 female) is {LookText(named)}, expected the youngest stage's art");
        }

        // Named in the trace so the design's counts can be read off a run.
        string beyond = string.Join(", ", ToyPool.AllLooks
            .Where(l => l.altIndex < 0 && (l.lifeStageIndex > 0 || l.female)).Select(LookText));

        string offer = CheckLooksToOffer(problems);

        return Verdict(problems.Count == 0,
            $"{ToyPool.AllLooks.Count} looks of {ToyPool.AllTypes.Count} toy types, {built} faces built, Elk rolls {roll}; {offer}"
            + (skipped.Count > 0 ? $"; skipped [{string.Join(", ", skipped)}]" : "")
            + $"; female and older-stage looks [{beyond}]"
            + (problems.Count > 0 ? $"; problems [{string.Join("; ", problems)}]" : ""));
    }

    // ToyPool.LooksToOffer: the enabled looks, every look when asked, and a current look the
    // settings have filtered out put back once with its type's looks together. When nothing is
    // filtered out, the Animals category is switched off for the third case and put back.
    private static string CheckLooksToOffer(List<string> problems)
    {
        IReadOnlyList<ToyLook> all = ToyPool.AllLooks;
        IReadOnlyList<ToyLook> enabled = ToyPool.EnabledLooks;
        if (enabled.Count == 0)
            return "picker lists skipped, no enabled look";

        int plain = ToyPool.LooksToOffer(enabled[0], false).Count;
        int everything = ToyPool.LooksToOffer(enabled[0], true).Count;
        int shown = enabled.Count(l => !ToyPool.Undiscovered(l.kind));
        if (plain != shown)
            problems.Add($"LooksToOffer(enabled look, false) has {plain}, enabled looks to show are {shown}");
        if (everything != all.Count)
            problems.Add($"LooksToOffer(enabled look, true) has {everything}, all looks are {all.Count}");

        PlushToysSettings settings = PlushToysMod.Settings;
        bool wasAnimals = settings.animals;
        try
        {
            ToyLook hidden = all.FirstOrDefault(l => !enabled.Contains(l));
            if (!hidden.IsValid)
            {
                PawnKindDef pig = DefDatabase<PawnKindDef>.GetNamedSilentFail("Pig");
                if (pig == null || !ToyPool.Contains(pig))
                    return $"picker lists {plain}/{everything}, filtered-out look skipped";
                settings.animals = false;
                ToyPool.RefreshEnabled();
                enabled = ToyPool.EnabledLooks;
                hidden = ToyPool.LooksOf(pig)[0];
                shown = enabled.Count(l => !ToyPool.Undiscovered(l.kind));
            }

            List<ToyLook> offered = ToyPool.LooksToOffer(hidden, false);
            int copies = offered.Count(l => l == hidden);
            if (offered.Count != shown + 1)
                problems.Add($"LooksToOffer({LookText(hidden)}, false) has {offered.Count}, enabled looks to show are {shown}");
            if (copies != 1)
                problems.Add($"LooksToOffer({LookText(hidden)}, false) lists it {copies} times");
            var finished = new HashSet<Def>();
            Def run = null;
            foreach (ToyLook look in offered)
            {
                if (look.Source == run)
                    continue;
                if (run != null)
                    finished.Add(run);
                run = look.Source;
                if (finished.Contains(run))
                {
                    problems.Add($"LooksToOffer({LookText(hidden)}, false) splits the looks of {run.defName}");
                    break;
                }
            }
            return $"picker lists {plain}/{everything}/{offered.Count} (enabled {enabled.Count}, all {all.Count}, filtered-out {LookText(hidden)})";
        }
        finally
        {
            settings.animals = wasAnimals;
            ToyPool.RefreshEnabled();
        }
    }

    // The unfinished thing of the toy's recipe, made as a bench makes it: our own def and class,
    // no stuff (so no cloth in its name and no cloth tint), named after the animal it will be,
    // and drawing a texture that was found (a path with no file gives BaseContent.BadTex).
    private string CheckUnfinishedToy(Map map)
    {
        List<RecipeDef> recipes = DefDatabase<RecipeDef>.AllDefsListForReading
            .Where(r => r.ProducedThingDef == PLT_DefOf.PLT_PlushToy).ToList();
        if (recipes.Count == 0)
            return "FAIL no recipe makes the toy";
        RecipeDef recipe = recipes[0];
        ThingDef def = recipe.unfinishedThingDef;
        if (def == null)
            return $"FAIL {recipe.defName} has no unfinished thing";

        if (ThingMaker.MakeThing(def, def.MadeFromStuff ? ThingDefOf.Cloth : null) is not UnfinishedPlushToy unfinished)
            return $"FAIL {def.defName} is not made as an UnfinishedPlushToy";
        AccessTools.Field(typeof(UnfinishedThing), "recipeInt").SetValue(unfinished, recipe);
        unfinished.workLeft = recipe.WorkAmountTotal(unfinished) / 2f;
        GenSpawn.Spawn(unfinished, Extra(12, -4), map);

        string expectedLabel = "PLT_UnfinishedToyLabel".Translate(PlushToy.PlainLabelFor(unfinished.Look, PLT_DefOf.PLT_PlushToy));
        Material material = unfinished.Graphic?.MatSingle;
        Texture texture = material == null ? null : material.mainTexture;
        bool pass = recipes.All(r => r.unfinishedThingDef == def)
            && def.defName == "PLT_UnfinishedPlushToy"
            && unfinished.Stuff == null
            && unfinished.LabelNoCount == expectedLabel
            && unfinished.DrawColor == Color.white
            && texture != null && texture != BaseContent.BadTex;
        return Verdict(pass, $"{recipes.Count} recipe(s), def {def.defName}, def label '{def.label}', stuff {unfinished.Stuff?.defName ?? "none"}, "
            + $"label '{unfinished.LabelNoCount}', colour {unfinished.DrawColor}, texture {unfinished.Graphic?.path}");
    }

    private readonly List<(Pawn pawn, RotDrawMode mode)> corpseHolders = new List<(Pawn pawn, RotDrawMode mode)>();
    private Pawn taintedHolder;
    private PlushToy taintedGroundToy;
    // The undyed, untainted toy on the ground in the lineup: the one selected for the gizmo shot.
    private PlushToy plainGroundToy;

    private static Pawn CorpseHolder(Map map, IntVec3 cell, ToyLook look, RotStage stage)
    {
        Pawn pawn = ToyLineup.MakePawn(DevelopmentalStage.Adult, false);
        GenSpawn.Spawn(pawn, cell, map);
        ToyLineup.GiveToy(pawn, look);
        pawn.Kill(null);
        if (stage != RotStage.Fresh)
            pawn.Corpse.GetComp<CompRottable>().RotImmediately(stage);
        return pawn;
    }

    // A tainted toy must be drawn rotten wherever it is, as vanilla draws tainted apparel: in the
    // hand of a corpse at every rot stage (the death itself must taint the toy and redraw the
    // holder), in a living hand, and on the ground. Run after the settle, when the render trees
    // have been drawn and resolved.
    private string CheckTaintedToys()
    {
        bool pass = true;
        var detail = new List<string>();
        foreach ((Pawn pawn, RotDrawMode mode) in corpseHolders)
        {
            RotDrawMode actual = pawn.Drawer.renderer.CurRotDrawMode;
            string held = HeldTainted(pawn, mode, out bool ok);
            pass &= ok && actual == mode;
            detail.Add($"{mode} corpse (rot mode {actual}): {held}");
        }
        detail.Add("living holder: " + HeldTainted(taintedHolder, RotDrawMode.Fresh, out bool living));
        Color rotten = RottenColorOf(taintedGroundToy);
        Material groundMat = taintedGroundToy.Graphic.MatSingleFor(taintedGroundToy);
        bool ground = groundMat.color.IndistinguishableFrom(rotten) && groundMat.GetMaskTexture() == null
            && taintedGroundToy.DrawColor.IndistinguishableFrom(rotten);
        detail.Add($"ground: material {groundMat.shader.name} {groundMat.color}, DrawColor {taintedGroundToy.DrawColor} (expected {rotten})");
        return Verdict(pass && living && ground, string.Join("; ", detail));
    }

    // The rotten mix of the colour a toy's art has when it is not tainted. A pooled material
    // holds its colour at 8 bits a channel, so compare with IndistinguishableFrom.
    private static Color RottenColorOf(PlushToy toy) =>
        PawnRenderUtility.GetRottenColor(ToyGraphics.FaceFor(toy.Look).MatSingle.color);

    private static string HeldTainted(Pawn holder, RotDrawMode mode, out bool pass)
    {
        pass = false;
        PlushToy toy = holder.HeldToy();
        PawnRenderNode node = FindHeldToyNode(holder.Drawer.renderer.renderTree.rootNode);
        if (toy == null || node == null)
            return $"toy {toy != null}, held-toy node {node != null}";
        var parms = new PawnDrawParms
        {
            pawn = holder,
            facing = Rot4.South,
            rotDrawMode = mode,
            tint = Color.white,
            dead = holder.Dead,
        };
        bool draws = node.Worker.CanDrawNow(node, parms);
        bool taintedFace = node.PrimaryGraphic == ToyGraphics.FaceFor(toy.Look, ToyFaceKind.Tainted);
        Material mat = node.PrimaryGraphic?.NodeGetMat(parms);
        if (mat == null)
            return "held-toy node has no material";
        MaterialPropertyBlock block = node.Worker.GetMaterialPropertyBlock(node, mat, parms);
        Color drawn = block.GetColor(ShaderPropertyIDs.Color);
        block.Clear();
        Color rotten = RottenColorOf(toy);
        bool masked = mat.GetMaskTexture() != null;
        pass = toy.WornByCorpse && draws && taintedFace && drawn.IndistinguishableFrom(rotten) && !masked
            && toy.DrawColor.IndistinguishableFrom(rotten);
        return $"tainted {toy.WornByCorpse}, draws {draws}, tainted face {taintedFace}, shader {mat.shader.name} "
            + $"(masked {masked}), drawn {drawn}, DrawColor {toy.DrawColor} (expected {rotten})";
    }

    // Drops every measurement and every face in the middle of a game, which play never does
    // (ToyGraphics.Invalidate is for a play-data reload, from the main menu). It destroys the
    // toy materials under whatever draws with them, so everything that does is redrawn: the
    // statues here, as the game redraws one that is painted, since no settings change
    // reaches a statue, and the holders and corpses by the Apply the caller follows with.
    private static void DropToyArt()
    {
        ToyFit.Clear();
        ToyGraphics.Invalidate();
        foreach (Map map in Find.Maps)
        {
            foreach (Thing art in map.listerThings.ThingsInGroup(ThingRequestGroup.Art))
                art.TryGetComp<CompStatue>()?.Notify_ColorChanged();
        }
    }

    // The lineup corpse that holds a toy and has not rotted.
    private Pawn FreshCorpseHolder() => corpseHolders.FirstOrDefault(c => c.mode == RotDrawMode.Fresh).pawn;

    // A settings change redraws every holder (ToyUtility.DirtyAllHolders has to reach
    // corpses), and each corpse's node must then hold the graphic its toy has now. Run with
    // the corpses in view, a few frames after a settings change.
    private string CheckCorpsesRedrawn()
    {
        bool pass = true;
        var detail = new List<string>();
        foreach ((Pawn pawn, RotDrawMode mode) in corpseHolders)
        {
            PawnRenderNode node = FindHeldToyNode(pawn.Drawer.renderer.renderTree.rootNode);
            PlushToy toy = pawn.HeldToy();
            bool current = node != null && toy != null && node.PrimaryGraphic == toy.HandGraphic;
            pass &= current;
            detail.Add($"{mode} {current}");
        }
        return Verdict(pass, "node graphic is the toy's current one: " + string.Join(", ", detail));
    }

    internal static PawnRenderNode FindHeldToyNode(PawnRenderNode node)
    {
        if (node == null)
            return null;
        if (node is PawnRenderNode_HeldToy)
            return node;
        if (node.children != null)
        {
            foreach (PawnRenderNode child in node.children)
            {
                PawnRenderNode found = FindHeldToyNode(child);
                if (found != null)
                    return found;
            }
        }
        return null;
    }

    internal static PlushToy GroundToy(Map map, IntVec3 cell, ToyLook look, Color? dye)
    {
        var toy = (PlushToy)ThingMaker.MakeThing(PLT_DefOf.PLT_PlushToy);
        if (look.IsValid)
            toy.SetLook(look);
        if (dye.HasValue)
            toy.DrawColor = dye.Value;
        GenSpawn.Spawn(toy, cell, map);
        return toy;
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

    // The fake pawns the statues draw, filled by CheckStatue.
    private readonly List<Pawn> statuePawns = new List<Pawn>();

    // Two statues: of the first lineup holder, whose toy is given a nickname for it, and of the
    // south-facing one in the lineup's last row, whose toy is a large animal's and is left
    // without one. Each rebuilt toy must carry the subject's look and nickname, which proves
    // both CompStatue hook patches run, be drawn with the Statue face's toy material in the
    // statue's colour, and be named by the statue's description, the same on every read.
    private string CheckStatue(Map map)
    {
        if (!ModsConfig.OdysseyActive)
            return "SKIP no Odyssey";
        Pawn crafter = lineup[1].pawn;
        int lastRow = lineup.Max(e => e.row);
        Pawn large = lineup.FirstOrDefault(e => e.row == lastRow && e.facing == Rot4.South)?.pawn;
        var details = new List<string>();
        bool pass = CheckOneStatue(map, crafter, lineup[0].pawn, Extra(10, 0), "Bellatrix", details);
        if (large != null)
            pass &= CheckOneStatue(map, crafter, large, Extra(11, -4), null, details);
        else
            details.Add("no south-facing pawn in the last row, large statue skipped");
        return Verdict(pass, string.Join("; ", details));
    }

    // The subject's toy has the nickname (none for null) while the statue is made, and its own
    // again afterwards.
    private bool CheckOneStatue(Map map, Pawn crafter, Pawn subject, IntVec3 cell, string nickname, List<string> details)
    {
        PlushToy original = subject.HeldToy();
        string ownName = original?.Nickname;
        bool ownTyped = original?.NicknameTyped ?? false;
        original?.SetNickname(nickname, typed: true);
        Thing statue;
        try
        {
            statue = CompStatue.GenerateSpecificStatue(crafter, subject);
        }
        finally
        {
            original?.SetNickname(ownName, ownTyped);
        }
        GenSpawn.Spawn(statue, cell, map);
        CompStatue comp = statue.TryGetComp<CompStatue>();
        var fake = (Pawn)AccessTools.Field(typeof(CompStatue), "fakePawn").GetValue(comp);
        PlushToy copy = fake?.HeldToy();
        string toys = $"subject toy {original?.Kind?.defName ?? "none"}, statue toy {copy?.Kind?.defName ?? "none"}";
        if (copy == null || original == null)
        {
            details.Add(toys);
            return false;
        }
        statuePawns.Add(fake);

        fake.Drawer.renderer.EnsureGraphicsInitialized();
        PawnRenderNode node = FindHeldToyNode(fake.Drawer.renderer.renderTree.rootNode);
        Color? statueColor = fake.Drawer.renderer.StatueColor;
        Graphic_ToyFace face = ToyGraphics.FaceFor(copy.Look, ToyFaceKind.Statue);
        if (node == null || face == null || statueColor == null)
        {
            details.Add($"{toys}, held-toy node {node != null}, statue face {face != null}, statue colour {statueColor != null}");
            return false;
        }
        bool isFace = node.PrimaryGraphic == face;
        Material toyMat = face.ToyMat;
        bool styled = toyMat != null && face.NodeGetMat(default) == toyMat
            && toyMat.shader == ToyGraphics.ToyShader("PLT_ToyCutout");
        var parms = new PawnDrawParms
        {
            pawn = fake,
            facing = Rot4.South,
            tint = Color.white,
            flags = PawnRenderFlags.Statue,
            statueColor = statueColor,
        };
        Material mat = node.PrimaryGraphic?.NodeGetMat(parms);
        if (mat == null)
        {
            details.Add($"{toys}, held-toy node has no material");
            return false;
        }
        MaterialPropertyBlock block = node.Worker.GetMaterialPropertyBlock(node, mat, parms);
        Color drawn = block.GetColor(ShaderPropertyIDs.Color);
        block.Clear();
        string text = comp.GenerateImageDescription();
        bool described = !text.NullOrEmpty() && !text.Contains("[") && !text.Contains("ERR")
            && text.IndexOf(copy.Kind.label, StringComparison.OrdinalIgnoreCase) >= 0
            && (nickname == null || text.Contains(nickname))
            && text == comp.GenerateImageDescription();
        details.Add($"{toys}, statue toy nickname \"{copy.Nickname ?? "none"}\", statue face {isFace}, "
            + $"toy material {styled}, shader {mat.shader.name}, drawn {drawn} (statue colour {statueColor.Value}), "
            + $"description \"{text}\"");
        return original.Look == copy.Look && copy.Nickname == nickname && described && isFace && styled
            && drawn.IndistinguishableFrom(statueColor.Value);
    }

    // A settings change redraws no statue, so it must leave each statue's node with the Statue
    // face of its toy's look and that face with a live toy material (ToyGraphics keeps its
    // faces through one). Run a few frames after a settings change.
    private string CheckStatuesRedrawn()
    {
        if (!ModsConfig.OdysseyActive)
            return "SKIP no Odyssey";
        bool pass = statuePawns.Count > 0;
        var detail = new List<string>();
        foreach (Pawn fake in statuePawns)
        {
            PawnRenderNode node = FindHeldToyNode(fake.Drawer.renderer.renderTree.rootNode);
            PlushToy toy = fake.HeldToy();
            Graphic_ToyFace face = toy == null ? null : ToyGraphics.FaceFor(toy.Look, ToyFaceKind.Statue);
            bool current = node != null && face != null && node.PrimaryGraphic == face;
            bool live = face != null && face.ToyMat != null;
            pass &= current && live;
            detail.Add($"{toy?.Kind?.defName ?? "none"} current {current}, material live {live}");
        }
        return Verdict(pass, $"{statuePawns.Count} statue(s): " + string.Join("; ", detail));
    }

    // Losing both hands must drop the toy at the pawn's feet, not forbidden for a colonist,
    // and lift the hediff: not in the drop itself, which runs inside the adding of the injury,
    // but on the health tracker's next pass (PlushToy.Notify_Unequipped).
    private string CheckLostHands(Map map, ToyLook look)
    {
        Pawn pawn = ToyLineup.MakePawn(DevelopmentalStage.Adult, false);
        GenSpawn.Spawn(pawn, Extra(8, -4), map);
        PlushToy toy = ToyLineup.GiveToy(pawn, look);
        bool hadHediff = pawn.health.hediffSet.HasHediff(PLT_DefOf.PLT_HoldingToy);
        foreach (BodyPartRecord hand in pawn.health.hediffSet.GetNotMissingParts().Where(part => part.def == BodyPartDefOf.Hand).ToList())
            pawn.health.AddHediff(HediffDefOf.MissingBodyPart, hand);
        bool hediffLeft = pawn.health.hediffSet.HasHediff(PLT_DefOf.PLT_HoldingToy);
        pawn.health.HealthTick();
        bool hediffAfter = pawn.health.hediffSet.HasHediff(PLT_DefOf.PLT_HoldingToy);
        bool pass = hadHediff && pawn.HeldToy() == null && !toy.Destroyed && toy.Spawned
            && toy.Position == pawn.Position && !toy.IsForbidden(Faction.OfPlayer)
            && hediffLeft && !hediffAfter;
        return Verdict(pass, $"hediff before {hadHediff}, held after {pawn.HeldToy() != null}, toy spawned {toy.Spawned} "
            + $"at {(toy.Spawned ? toy.Position.ToString() : "-")} (pawn {pawn.Position}), forbidden {toy.IsForbidden(Faction.OfPlayer)}, "
            + $"hediff left by the drop {hediffLeft}, hediff a health tick later {hediffAfter}");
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

    // Bulk goods traders of every tech tier stock toys outright. A trader with a clothing line
    // buys them (the visiting outlander trader stands for those); an exotic goods trader and
    // an arms dealer have none and do not.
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
        bool Deals(string kindName) => DefDatabase<TraderKindDef>.GetNamed(kindName).WillTrade(PLT_DefOf.PLT_PlushToy);
        bool InRange(int toys) => toys >= 8 && toys <= 45;
        int tribal = Count("Caravan_Neolithic_BulkGoods", 20);
        int outlander = Count("Caravan_Outlander_BulkGoods", 20);
        int orbital = Count("Orbital_BulkGoods", 20);
        int exotic = Count("Orbital_Exotic", 20) + Count("Caravan_Outlander_Exotic", 20);
        bool visitorBuys = Deals("Visitor_Outlander_Standard");
        bool exoticBuys = Deals("Orbital_Exotic") || Deals("Caravan_Outlander_Exotic");
        bool armsBuys = Deals("Orbital_CombatSupplier");
        bool pass = InRange(tribal) && InRange(outlander) && InRange(orbital) && exotic == 0
            && visitorBuys && !exoticBuys && !armsBuys;
        return Verdict(pass, $"bulk goods toys in 20 stocks each: tribal {tribal}, outlander {outlander}, orbital {orbital}; "
            + $"exotic {exotic} in 40, visiting trader buys {visitorBuys}, exotic buys {exoticBuys}, combat supplier buys {armsBuys}, "
            + $"market value {PLT_DefOf.PLT_PlushToy.BaseMarketValue:0.#}, samples: " + string.Join("; ", qualities));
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
        string bonus = ToyPlayBonus(player, playDef, out bool bonusOk);
        return Verdict(pass && bonusOk, $"fetcher holds {fetcher.HeldToy() != null}, fetcher job {fetcher.CurJobDef?.defName ?? "none"}, "
            + $"fetcher learning {fetcher.needs.learning.CurLevel:0.00}, holder job {player.CurJobDef?.defName ?? "none"}, "
            + $"holder learning {player.needs.learning.CurLevel:0.00}, {bonus}");
    }

    private static readonly System.Reflection.PropertyInfo CurToilProperty = AccessTools.Property(typeof(JobDriver), "CurToil");

    // One interval of the play toil, run by hand on a child at play with a Legendary toy:
    // the Learning need must rise by the plain share, vanilla's rate for the interval, plus
    // the toy's bonus share of it (JobDriver_ToyPlay).
    private static string ToyPlayBonus(Pawn child, JobDef playDef, out bool ok)
    {
        ok = false;
        PlushToy toy = child.HeldToy();
        if (toy == null || child.CurJobDef != playDef)
            return "bonus not measured (no child at play)";
        var toil = CurToilProperty?.GetValue(child.jobs.curDriver) as Toil;
        if (toil?.tickIntervalAction == null)
            return "bonus not measured (the child is not in the play toil)";
        toy.TryGetComp<CompQuality>()?.SetQuality(QualityCategory.Legendary, null);
        const int Ticks = 100;
        child.needs.learning.CurLevel = 0.2f;
        float before = child.needs.learning.CurLevel;
        float plain = LearningUtility.NeedSatisfiedPerTick * LearningUtility.LearningRateFactor(child) * Ticks;
        toil.tickIntervalAction(Ticks);
        float gained = child.needs.learning.CurLevel - before;
        float expected = plain * (1f + JobDriver_ToyPlay.ToyBonusPerQuality * toy.QualityFactor());
        ok = Mathf.Abs(gained - expected) < 0.00001f && gained > plain * 1.1f;
        return $"one {Ticks}-tick interval with a legendary toy gained {gained:0.######} (plain {plain:0.######}, expected {expected:0.######})";
    }

    // ----- Cases south of the lineup and beds (z from c.z - 17 to c.z - 10) -----
    //
    // The close-up frames reach about 6 cells either side of c.z, so nothing here shows in
    // them. West to east along z = c.z - 17 .. c.z - 13: the room boost room and the
    // child's bedroom (3 x 4 interiors with a door in the north wall); along
    // z = c.z - 12: the relic and a plain toy, then (spawned after the settle) the show-off
    // pair and a Psychopath holder. The child starts at (c.x + 5, c.z - 10).

    private IntVec3 mapCenter;
    private Pawn bedroomChild;
    private CellRect bedroomInterior;

    private IntVec3 South(int dx, int dz) => new IntVec3(mapCenter.x + dx, 0, mapCenter.z + dz);

    private void SetUpSouth(Map map)
    {
        ToyLook husky = ToyLineup.LookOf("Husky");
        Check("lost hands in a caravan", () => CheckLostHandsInCaravan(map, husky));
        Check("relic", () => CheckRelic(map, husky));
        Check("toy on an outfit stand", () => CheckToyOnOutfitStand(map, husky));
        Check("toy fetched from an outfit stand", () => CheckFetchFromOutfitStand(map));
        Check("ribbon", Probe_Ribbon.Check);
        Check("size settings", Probe_Size.Check);
        Check("toy nicknames", CheckToyNicknames);
        Check("baby room boost", () => CheckBabyRoomBoost(map, husky));
        Check("bedroom play job", () => CheckBedroomPlayJob(map, husky));
    }

    // Walls around the interior, a door at the given wall cell, and a constructed roof over the
    // lot, all the player's. Returns the interior's room.
    private static Room BuildRoom(Map map, CellRect interior, IntVec3 door)
    {
        CellRect outer = interior.ExpandedBy(1);
        foreach (IntVec3 cell in outer.EdgeCells)
        {
            ThingDef def = cell == door ? ThingDefOf.Door : ThingDefOf.Wall;
            Thing wall = ThingMaker.MakeThing(def, GenStuff.DefaultStuffFor(def));
            wall.SetFaction(Faction.OfPlayer);
            GenSpawn.Spawn(wall, cell, map);
        }
        foreach (IntVec3 cell in outer)
            map.roofGrid.SetRoof(cell, RoofDefOf.RoofConstructed);
        return interior.CenterCell.GetRoom(map);
    }

    private static string RoomText(Room room) =>
        room == null ? "no room" : $"room {room.ID} cells {room.CellCount} proper {room.ProperRoom} huge {room.IsHuge}";

    private static void FillNeeds(Pawn pawn)
    {
        if (pawn.needs?.food != null)
            pawn.needs.food.CurLevelPercentage = 1f;
        if (pawn.needs?.rest != null)
            pawn.needs.rest.CurLevelPercentage = 1f;
        if (pawn.needs?.joy != null)
            pawn.needs.joy.CurLevelPercentage = 1f;
    }

    private static bool Near(float a, float b) => Mathf.Abs(a - b) < 0.001f;

    // A holder away from any map, here in a caravan, loses both hands: the toy must go into
    // the inventory (the patch's off-map branch) and the hediff must lift on the next health
    // tick, as on a map.
    private static string CheckLostHandsInCaravan(Map map, ToyLook look)
    {
        Pawn pawn = ToyLineup.MakePawn(DevelopmentalStage.Adult, false);
        PlushToy toy = ToyLineup.GiveToy(pawn, look);
        Caravan caravan = CaravanMaker.MakeCaravan(new List<Pawn> { pawn }, Faction.OfPlayer, map.Tile, true);
        try
        {
            bool inCaravan = pawn.GetCaravan() == caravan && pawn.MapHeld == null;
            bool hadHediff = pawn.health.hediffSet.HasHediff(PLT_DefOf.PLT_HoldingToy);
            foreach (BodyPartRecord hand in pawn.health.hediffSet.GetNotMissingParts().Where(part => part.def == BodyPartDefOf.Hand).ToList())
                pawn.health.AddHediff(HediffDefOf.MissingBodyPart, hand);
            bool inInventory = pawn.inventory.innerContainer.Contains(toy);
            pawn.health.HealthTick();
            bool hediffAfter = pawn.health.hediffSet.HasHediff(PLT_DefOf.PLT_HoldingToy);
            bool pass = inCaravan && hadHediff && pawn.HeldToy() == null && inInventory && !toy.Destroyed
                && !toy.Spawned && !hediffAfter;
            return Verdict(pass, $"in caravan off-map {inCaravan}, hediff before {hadHediff}, held after {pawn.HeldToy() != null}, "
                + $"in inventory {inInventory}, destroyed {toy.Destroyed}, spawned {toy.Spawned}, "
                + $"holder {toy.ParentHolder?.ToString() ?? "none"}, hediff a health tick later {hediffAfter}");
        }
        finally
        {
            caravan.RemoveAllPawns();
            caravan.Destroy();
        }
    }

    // A relic precept for the toy generates a Legendary relic toy named by the precept, with
    // one of the ideoligion's venerated animals, and a relic on the ground has neither toy
    // gizmo while a plain one has Choose animal; it has no nickname either.
    private string CheckRelic(Map map, ToyLook look)
    {
        if (!ModsConfig.IdeologyActive)
            return "SKIP no Ideology";
        Ideo playerIdeo = Faction.OfPlayer.ideos?.PrimaryIdeo;
        // Another faction's ideoligion where there is one, so the colony's moods are untouched.
        Ideo ideo = Find.IdeoManager.IdeosListForReading.FirstOrDefault(i => !i.hidden && i != playerIdeo) ?? playerIdeo;
        if (ideo == null)
            return "FAIL no ideoligion to hold the relic precept";
        string veneration = EnsureVeneratedToyAnimal(ideo);

        var precept = (Precept_Relic)PreceptMaker.MakePrecept(PreceptDefOf.IdeoRelic);
        precept.ideo = ideo;
        precept.ThingDef = PLT_DefOf.PLT_PlushToy;
        ideo.AddPrecept(precept, init: true);
        Thing thing = precept.GenerateRelic();
        if (thing is not PlushToy relic)
            return Verdict(false, $"relic is {thing?.def?.defName ?? "null"}, not a plush toy");
        GenSpawn.Spawn(relic, South(10, -12), map);
        PlushToy plain = (PlushToy)ThingMaker.MakeThing(PLT_DefOf.PLT_PlushToy);
        if (look.IsValid)
            plain.SetLook(look);
        GenSpawn.Spawn(plain, South(12, -12), map);

        bool legendary = relic.TryGetQuality(out QualityCategory quality) && quality == QualityCategory.Legendary;
        string label = relic.LabelNoCount;
        bool named = !precept.Label.NullOrEmpty() && label.Contains(precept.Label);
        List<ThingDef> venerated = ideo.VeneratedAnimals;
        bool anyToyable = venerated.Any(race => ToyPool.AllKinds.Any(k => k.race == race));
        bool animalOk = !anyToyable || (relic.Kind != null && venerated.Contains(relic.Kind.race));

        List<string> relicGizmos;
        List<string> plainGizmos;
        AnimalChange animalChange = PlushToysMod.Settings.animalChange;
        PlushToysMod.Settings.animalChange = AnimalChange.AnyTime;
        try
        {
            relicGizmos = GizmosWhenSelected(relic);
            plainGizmos = GizmosWhenSelected(plain);
        }
        finally
        {
            PlushToysMod.Settings.animalChange = animalChange;
            Find.Selector.ClearSelection();
        }

        bool pass = relic.IsRelic && legendary && named && animalOk && relicGizmos.Count == 0 && plainGizmos.Count == 1
            && relic.Nickname == null;
        return Verdict(pass, $"ideo {ideo.name} ({veneration}), venerated [{string.Join(", ", venerated.Select(r => r.defName))}], "
            + $"relic animal {relic.Kind?.defName ?? "none"}, is relic {relic.IsRelic}, quality {quality}, "
            + $"relic nickname \"{relic.Nickname ?? "none"}\", "
            + $"precept name \"{precept.Label}\", label \"{label}\", relic gizmos [{string.Join(", ", relicGizmos)}], "
            + $"plain toy gizmos [{string.Join(", ", plainGizmos)}]");
    }

    // Makes sure the ideoligion venerates at least one animal that can be a toy: adds a
    // venerated-animal precept the way IdeoFoundation does when it venerates none, and moves
    // it onto a toy animal when Init picked one that cannot be a toy.
    private static string EnsureVeneratedToyAnimal(Ideo ideo)
    {
        static bool Toyable(ThingDef race) => ToyPool.AllKinds.Any(k => k.race == race);
        if (ideo.VeneratedAnimals.Any(Toyable))
            return "already venerates a toy animal";
        var animal = (Precept_Animal)PreceptMaker.MakePrecept(PreceptDefOf.AnimalVenerated);
        ideo.AddPrecept(animal, init: true);
        if (Toyable(animal.ThingDef))
            return "added venerated " + animal.ThingDef.defName;
        PawnKindDef kind = DefDatabase<PawnKindDef>.GetNamedSilentFail("Husky");
        if (kind == null || !ToyPool.Contains(kind))
            kind = ToyPool.AllKinds.FirstOrDefault(k => k.RaceProps.Animal);
        if (kind == null)
            return "no toy animal to venerate";
        string picked = animal.ThingDef?.defName ?? "none";
        animal.ThingDef = kind.race;
        ideo.RecachePrecepts();
        return $"added venerated {picked}, moved to {kind.race.defName}";
    }

    // A toy on an outfit stand is not spawned, and selected the way ITab_ContentsOutfitStand
    // selects it (1.7.5028 rev893) it still offers the Choose animal gizmo.
    private string CheckToyOnOutfitStand(Map map, ToyLook look)
    {
        if (!ModsConfig.OdysseyActive)
            return "SKIP no Odyssey";
        ThingDef standDef = DefDatabase<ThingDef>.GetNamedSilentFail("Building_OutfitStand");
        if (standDef == null)
            return "FAIL Building_OutfitStand def is missing";
        Thing standThing = ThingMaker.MakeThing(standDef, GenStuff.DefaultStuffFor(standDef));
        standThing.SetFaction(Faction.OfPlayer);
        GenSpawn.Spawn(standThing, South(21, -12), map);
        if (standThing is not Building_OutfitStand stand)
            return $"FAIL {standDef.defName} spawned as {standThing.GetType().Name}, not an outfit stand";
        var toy = (PlushToy)ThingMaker.MakeThing(PLT_DefOf.PLT_PlushToy);
        if (look.IsValid)
            toy.SetLook(look);
        bool canStore = stand.CanEverStoreThing(toy);
        bool added = stand.AddApparel(toy);
        if (!added)
            return $"FAIL stand refused the toy (can ever store {canStore}, room {stand.HasRoomForApparelOfDef(toy.def)})";

        List<string> labels;
        bool single;
        AnimalChange animalChange = PlushToysMod.Settings.animalChange;
        PlushToysMod.Settings.animalChange = AnimalChange.AnyTime;
        try
        {
            Find.Selector.ClearSelection();
            Find.Selector.Select(toy, false, false);
            single = Find.Selector.SingleSelectedThing == toy;
            labels = ToyGizmoLabels(toy.GetGizmos());
        }
        finally
        {
            PlushToysMod.Settings.animalChange = animalChange;
            Find.Selector.ClearSelection();
        }
        outfitStand = stand;
        standToy = toy;
        bool pass = !toy.Spawned && single && labels.Count == 1;
        return Verdict(pass, $"stand accepted the toy {added} (can ever store {canStore}), in the stand "
            + $"{stand.HeldItems.Contains(toy)}, spawned {toy.Spawned}, selected alone {single}, toy gizmos [{string.Join(", ", labels)}]");
    }

    // The stand of the check above and the toy on it, for the check below.
    private Building_OutfitStand outfitStand;
    private PlushToy standToy;

    // The toy play giver's own search (LearningGiver_ToyPlay.FindStoredToy) passes over a toy
    // on a stand that keeps its items, which is how a stand is built, and finds it once the
    // stand lets them be taken. The Wear job the giver makes of it then takes the stand as its
    // second target, which is where JobDriver_Wear takes the toy from (1.7.5041 rev1065). The
    // taker stands on the stand's interaction cell, so no loose toy is nearer.
    private string CheckFetchFromOutfitStand(Map map)
    {
        if (outfitStand == null || standToy == null)
            return ModsConfig.OdysseyActive ? "FAIL no outfit stand with a toy on it" : "SKIP no Odyssey";
        System.Reflection.MethodInfo find = AccessTools.Method(typeof(LearningGiver_ToyPlay), "FindStoredToy");
        System.Reflection.MethodInfo allow = AccessTools.Method(typeof(Building_OutfitStand), "SetAllowHauling");
        if (find == null || allow == null)
            return $"FAIL FindStoredToy found {find != null}, SetAllowHauling found {allow != null}";
        Pawn taker = ToyLineup.MakePawn(ModsConfig.BiotechActive ? DevelopmentalStage.Child : DevelopmentalStage.Adult, false);
        taker.HeldToy()?.Destroy();
        GenSpawn.Spawn(taker, outfitStand.InteractionCell, map);
        var kept = find.Invoke(null, new object[] { taker }) as PlushToy;
        allow.Invoke(outfitStand, new object[] { true });
        var offered = find.Invoke(null, new object[] { taker }) as PlushToy;
        Thing takenFrom = null;
        if (offered == standToy)
        {
            taker.jobs.StartJob(JobMaker.MakeJob(JobDefOf.Wear, offered), JobCondition.InterruptForced);
            takenFrom = taker.CurJobDef == JobDefOf.Wear ? taker.CurJob.targetB.Thing : null;
        }
        taker.Destroy();
        allow.Invoke(outfitStand, new object[] { false });
        bool pass = kept != standToy && offered == standToy && takenFrom == outfitStand;
        return Verdict(pass, $"found while the stand keeps its items {kept == standToy}, found once it lets them be taken "
            + $"{offered == standToy}, the Wear job takes it from the stand {takenFrom == outfitStand}");
    }

    // The Choose animal label, if a thing offers it, while it alone is selected.
    private static List<string> GizmosWhenSelected(Thing thing)
    {
        Find.Selector.ClearSelection();
        Find.Selector.Select(thing, false, false);
        return ToyGizmoLabels(thing.GetGizmos());
    }

    private static List<string> ToyGizmoLabels(IEnumerable<Gizmo> gizmos)
    {
        string choose = "PLT_ChooseAnimal".Translate();
        return gizmos.OfType<Command>().Select(c => c.defaultLabel).Where(l => l == choose).ToList();
    }

    // Nicknames follow the look: kept across a change that needs the same kind of name, rolled
    // again across one that does not (unless typed or cleared by hand), absent for a kind with
    // no namer, and the rename button in the inspect header is patched. A named toy's label is
    // its name and the def's label, without the animal, an unnamed one's names the animal, and
    // the inspect string of either opens with the animal's line. Toys are never spawned.
    private static string CheckToyNicknames()
    {
        ToyLook husky = ToyLineup.LookOf("Husky");
        ToyLook other = default;
        foreach (PawnKindDef kind in ToyPool.AllKinds)
        {
            var candidate = new ToyLook(kind);
            if (kind.RaceProps.Animal && kind != husky.kind && !ToyPool.HasFemaleArt(kind)
                && ToyNames.NamerFor(kind, Gender.Male) != null && !ToyNames.NamedDifferently(husky, candidate))
            {
                other = candidate;
                break;
            }
        }
        if (!husky.IsValid || !husky.kind.RaceProps.Animal || !other.IsValid)
            return $"FAIL no second animal without female art and with the husky's namer (husky {husky.kind?.defName ?? "none"})";
        if (ToyNames.NamedDifferently(husky, other))
            return $"FAIL {other.kind.defName} is named differently from {husky.kind.defName}";
        PawnKindDef mechKind = ToyPool.AllKinds.FirstOrDefault(k => k.RaceProps.IsMechanoid);
        if (mechKind == null)
            return "FAIL no mechanoid kind in the toy pool";
        var mech = new ToyLook(mechKind);

        var made = new List<PlushToy>();
        PlushToy Make(ToyLook look)
        {
            var toy = (PlushToy)ThingMaker.MakeThing(PLT_DefOf.PLT_PlushToy);
            made.Add(toy);
            toy.SetLook(look);
            return toy;
        }
        try
        {
            PlushToy a = Make(husky);
            string first = a.Nickname;
            string expected = "PLT_ToyLabelNamed".Translate(first ?? "", PLT_DefOf.PLT_PlushToy.label);
            string animalLine = "PLT_ToyAnimal".Translate() + ": " + husky.kind.LabelCap;
            bool caseA = !first.NullOrEmpty() && !a.NicknameTyped && a.ToyName == expected
                && a.LabelNoCount.StartsWith(expected + " (", StringComparison.Ordinal)
                && a.GetInspectString().StartsWith(animalLine + "\n", StringComparison.Ordinal);

            string labelA = a.LabelNoCount;
            string inspectA = a.GetInspectString().Replace("\n", " | ");
            a.SetLook(other);
            bool caseB = a.Nickname == first;

            a.SetLook(mech);
            bool biotech = ModsConfig.BiotechActive;
            bool differs = ToyNames.NamedDifferently(other, mech);
            bool caseC = biotech
                ? differs && !a.Nickname.NullOrEmpty() && a.Nickname != first
                : !ToyNames.HasNamer(mech) && a.Nickname == null;
            string branchC = biotech ? "Biotech: mechanoid namer" : "no Biotech: no mechanoid namer";

            PlushToy typed = Make(husky);
            typed.SetNickname("Biscuit", typed: true);
            typed.SetLook(mech);
            bool afterMech = typed.Nickname == "Biscuit";
            typed.SetLook(husky);
            bool caseD = afterMech && typed.Nickname == "Biscuit";

            PlushToy cleared = Make(husky);
            cleared.SetNickname(null, typed: true);
            cleared.SetLook(mech);
            bool afterMechCleared = cleared.Nickname == null;
            cleared.SetLook(husky);
            bool caseE = afterMechCleared && cleared.Nickname == null && cleared.ToyName == cleared.PlainLabel
                && cleared.PlainLabel.IndexOf(husky.kind.label, StringComparison.OrdinalIgnoreCase) >= 0
                && cleared.GetInspectString().StartsWith(animalLine + "\n", StringComparison.Ordinal);

            string detailF = "skipped (no Anomaly)";
            bool caseF = true;
            if (ModsConfig.AnomalyActive)
            {
                PawnKindDef entity = ToyPool.AllKinds.FirstOrDefault(k => k.RaceProps.IsAnomalyEntity);
                if (entity == null)
                {
                    detailF = "no entity kind in the toy pool";
                    caseF = false;
                }
                else
                {
                    var entityLook = new ToyLook(entity);
                    PlushToy untyped = Make(husky);
                    untyped.SetLook(entityLook);
                    caseF = !ToyNames.HasNamer(entityLook) && untyped.Nickname == null;
                    detailF = $"{entity.defName} has namer {ToyNames.HasNamer(entityLook)}, nickname {untyped.Nickname ?? "none"}";
                }
            }

            System.Reflection.MethodInfo method = AccessTools.Method(typeof(RenameUIUtility), nameof(RenameUIUtility.DrawRenameButton),
                new[] { typeof(Rect), typeof(IRenameable) });
            HarmonyLib.Patches info = method == null ? null : Harmony.GetPatchInfo(method);
            bool caseG = info != null && info.Prefixes.Any(p => p.owner == "shunter.plushtoys");

            bool pass = caseA && caseB && caseC && caseD && caseE && caseF && caseG;
            return Verdict(pass, $"a fresh husky toy named \"{first ?? "none"}\" untyped {!a.NicknameTyped}, labelled "
                + $"'{labelA}' and inspected as '{inspectA}', ok {caseA}; "
                + $"b husky to {other.kind.defName} keeps it {caseB}; c to {mechKind.defName} ({branchC}) {caseC}, "
                + $"namer differs {differs}, nickname \"{a.Nickname ?? "none"}\"; d typed name survives {caseD}; "
                + $"e cleared name stays cleared and the toy is labelled '{cleared.LabelNoCount}' {caseE}; f {detailF} {caseF}; g header button prefix applied {caseG}");
        }
        finally
        {
            foreach (PlushToy toy in made)
                toy.Destroy();
        }
    }

    // A baby holding a toy, or a toy lying in its room within range, raises the room play
    // factor by 1.1, and the two together still by 1.1.
    private string CheckBabyRoomBoost(Map map, ToyLook look)
    {
        if (!ModsConfig.BiotechActive)
            return "SKIP no Biotech";
        Room built = BuildRoom(map, new CellRect(mapCenter.x - 5, mapCenter.z - 16, 4, 3), South(-3, -13));
        Pawn baby = ToyLineup.MakePawn(DevelopmentalStage.Baby, false);
        baby.HeldToy()?.Destroy();
        GenSpawn.Spawn(baby, South(-4, -15), map);
        Room room = baby.GetRoom();
        float bare = BabyPlayUtility.GetRoomPlayGainFactors(baby);
        PlushToy held = ToyLineup.GiveToy(baby, look);
        float holding = BabyPlayUtility.GetRoomPlayGainFactors(baby);
        held.Destroy();
        GroundToy(map, South(-2, -15), look, null);
        float nearby = BabyPlayUtility.GetRoomPlayGainFactors(baby);
        ToyLineup.GiveToy(baby, look);
        float both = BabyPlayUtility.GetRoomPlayGainFactors(baby);
        bool pass = room != null && room == built && !room.IsHuge && Near(holding, bare * 1.1f) && Near(nearby, bare * 1.1f)
            && Near(both, bare * 1.1f);
        return Verdict(pass, $"{RoomText(room)} (built {built?.ID.ToString() ?? "none"}), no toy {bare:0.####}, holding {holding:0.####}, "
            + $"toy on the floor {nearby:0.####}, both {both:0.####}");
    }

    // A child holding a toy, with a bed of its own in a closed room a few cells away, is
    // given a play job whose spot is in that room; after the settle time it must be there.
    private string CheckBedroomPlayJob(Map map, ToyLook look)
    {
        LearningDesireDef desire = DefDatabase<LearningDesireDef>.GetNamedSilentFail("PLT_ToyPlay");
        if (desire == null)
            return "SKIP no Biotech";
        bedroomInterior = new CellRect(mapCenter.x + 3, mapCenter.z - 16, 4, 3);
        Room room = BuildRoom(map, bedroomInterior, South(5, -13));
        var bed = (Building_Bed)ThingMaker.MakeThing(ThingDefOf.Bed, GenStuff.DefaultStuffFor(ThingDefOf.Bed));
        bed.SetFaction(Faction.OfPlayer);
        GenSpawn.Spawn(bed, South(3, -16), map, Rot4.North);

        Pawn child = ToyLineup.MakePawn(DevelopmentalStage.Child, false);
        GenSpawn.Spawn(child, South(5, -10), map);
        ToyLineup.GiveToy(child, look);
        FillNeeds(child);
        child.needs.learning.CurLevel = 0.2f;
        child.ownership.ClaimBedIfNonMedical(bed);
        bool owns = child.ownership.OwnedBed == bed;
        Job job = desire.Worker.TryGiveJob(child);
        bool inRoom = job != null && job.targetA.IsValid && bedroomInterior.Contains(job.targetA.Cell);
        if (job != null)
            child.jobs.StartJob(job, JobCondition.InterruptForced);
        bedroomChild = child;

        bool pass = owns && room != null && room.ProperRoom && job?.def == desire.jobDef && inRoom;
        return Verdict(pass, $"{RoomText(room)}, interior {bedroomInterior}, owns bed {owns}, child at {child.Position}, "
            + $"job {job?.def?.defName ?? "none"} at {job?.targetA.Cell.ToString() ?? "-"}, spot in the bedroom {inRoom}");
    }

    private string BedroomPlayAfterSettling()
    {
        if (bedroomChild == null)
            return "SKIP not set up";
        JobDef playDef = DefDatabase<JobDef>.GetNamed("PLT_ToyPlay");
        bool inRoom = bedroomInterior.Contains(bedroomChild.Position);
        bool pass = inRoom && bedroomChild.CurJobDef == playDef;
        return Verdict(pass, $"child at {bedroomChild.Position} (bedroom {bedroomInterior}), in the bedroom {inRoom}, "
            + $"job {bedroomChild.CurJobDef?.defName ?? "none"}, toil {bedroomChild.jobs.curDriver?.CurToilString ?? "-"}, "
            + $"learning {bedroomChild.needs.learning?.CurLevel.ToString("0.00") ?? "-"}");
    }

    // The holding mood is on at the stage for each age, scaled by the toy's quality, and does
    // nothing for a Psychopath. Read from the lineup pawns after they have ticked. An adult
    // that The Sims Traits has generated Childish is passed over: its stage is the child's
    // (Probe_SimsTraits.cs has that check).
    private string CheckHoldingToyMood(Map map)
    {
        ThoughtDef def = DefDatabase<ThoughtDef>.GetNamed("PLT_HoldingToyMood");
        var notes = new List<string>();
        bool pass = true;
        List<Pawn> holders = lineup.Select(e => e.pawn)
            .Where(p => p.Spawned && p.HeldToy() != null && !ThoughtUtility.ThoughtNullified(p, def)
                && !SimsTraitsCompat.IsChildish(p)).ToList();
        Pawn Pick(DevelopmentalStage stage, Pawn other) => holders.FirstOrDefault(p => p != other && p.DevelopmentalStage == stage);

        float Measure(string label, Pawn pawn, QualityCategory quality, int stage, bool needsBiotech)
        {
            if (pawn == null)
            {
                bool expectedMissing = needsBiotech && !ModsConfig.BiotechActive;
                pass &= expectedMissing;
                notes.Add(label + (expectedMissing ? " skipped (no Biotech)" : " MISSING"));
                return 0f;
            }
            PlushToy toy = pawn.HeldToy();
            toy.TryGetComp<CompQuality>()?.SetQuality(quality, null);
            Thought thought = MoodThought(pawn, def);
            float expected = def.stages[stage].baseMoodEffect * toy.QualityFactor();
            float offset = thought?.MoodOffset() ?? 0f;
            pass &= thought != null && thought.CurStageIndex == stage && Near(offset, expected);
            notes.Add($"{label} {pawn.LabelShort}: stage {thought?.CurStageIndex.ToString() ?? "absent"}, "
                + $"offset {offset:0.##} (expected {expected:0.##})");
            return offset;
        }

        Pawn adult = Pick(DevelopmentalStage.Adult, null);
        float normal = Measure("adult normal", adult, QualityCategory.Normal, 2, false);
        float legendary = Measure("adult legendary", Pick(DevelopmentalStage.Adult, adult), QualityCategory.Legendary, 2, false);
        Measure("child normal", Pick(DevelopmentalStage.Child, null), QualityCategory.Normal, 1, true);
        Measure("baby normal", Pick(DevelopmentalStage.Baby, null), QualityCategory.Normal, 0, true);
        notes.Add($"legendary/normal {(normal == 0f ? 0f : legendary / normal):0.##}");

        Pawn psychopath = ToyLineup.MakePawn(DevelopmentalStage.Adult, false);
        if (!psychopath.story.traits.HasTrait(TraitDefOf.Psychopath))
            psychopath.story.traits.GainTrait(new Trait(TraitDefOf.Psychopath, 0, true));
        GenSpawn.Spawn(psychopath, South(18, -12), map);
        ToyLineup.GiveToy(psychopath, ToyLineup.LookOf("Husky"));
        psychopath.drafter.Drafted = true;
        Thought psychoThought = MoodThought(psychopath, def);
        float psychoOffset = psychoThought?.MoodOffset() ?? 0f;
        pass &= psychoOffset == 0f;
        notes.Add($"psychopath {psychopath.LabelShort}: {(psychoThought == null ? "absent" : "present")}, offset {psychoOffset:0.##}, "
            + $"nullified {ThoughtUtility.ThoughtNullified(psychopath, def)}");
        return Verdict(pass, string.Join("; ", notes));
    }

    private static Thought MoodThought(Pawn pawn, ThoughtDef def)
    {
        var thoughts = new List<Thought>();
        pawn.needs?.mood?.thoughts?.GetAllMoodThoughts(thoughts);
        return thoughts.FirstOrDefault(t => t.def == def);
    }

    // Show-off weights by age and toy, then one forced interaction between two fresh adults:
    // the recipient's memory and the play log line.
    private string CheckShowOff(Map map)
    {
        InteractionDef def = DefDatabase<InteractionDef>.GetNamed("PLT_ShowOffToy");
        ThoughtDef shown = DefDatabase<ThoughtDef>.GetNamed("PLT_ShownToy");
        Pawn initiator = ToyLineup.MakePawn(DevelopmentalStage.Adult, false);
        GenSpawn.Spawn(initiator, South(15, -12), map);
        ToyLineup.GiveToy(initiator, ToyLineup.LookOf("Husky"));
        initiator.drafter.Drafted = true;
        Pawn recipient = ToyLineup.MakePawn(DevelopmentalStage.Adult, false);
        recipient.HeldToy()?.Destroy();
        GenSpawn.Spawn(recipient, South(16, -12), map);
        recipient.drafter.Drafted = true;

        InteractionWorker worker = def.Worker;
        Pawn child = lineup.Select(e => e.pawn).FirstOrDefault(p => p.Spawned && p.HeldToy() != null && p.DevelopmentalStage == DevelopmentalStage.Child);
        Pawn baby = lineup.Select(e => e.pawn).FirstOrDefault(p => p.Spawned && p.HeldToy() != null && p.DevelopmentalStage == DevelopmentalStage.Baby);
        float adultWeight = worker.RandomSelectionWeight(initiator, recipient);
        float noToyWeight = worker.RandomSelectionWeight(recipient, initiator);
        float childWeight = child == null ? -1f : worker.RandomSelectionWeight(child, recipient);
        float babyWeight = baby == null ? -1f : worker.RandomSelectionWeight(baby, recipient);
        bool weights = Near(adultWeight, 0.02f) && noToyWeight == 0f
            && (child == null ? !ModsConfig.BiotechActive : Near(childWeight, 0.02f))
            && (baby == null ? !ModsConfig.BiotechActive : babyWeight == 0f);

        LogEntry newestBefore = Find.PlayLog.AllEntries.FirstOrDefault();
        bool interacted = initiator.interactions.TryInteractWith(recipient, def);
        LogEntry newest = Find.PlayLog.AllEntries.FirstOrDefault();
        string text = newest != null && newest != newestBefore ? newest.ToGameStringFromPOV(initiator) : null;
        bool textOk = !text.NullOrEmpty() && !text.Contains("[") && text.IndexOf("error", StringComparison.OrdinalIgnoreCase) < 0;
        bool memory = recipient.needs.mood.thoughts.memories.Memories.Any(m => m.def == shown && m.otherPawn == initiator);
        bool pass = weights && interacted && memory && textOk;
        return Verdict(pass, $"weights adult holder {adultWeight:0.###}, no toy {noToyWeight:0.###}, "
            + $"child holder {(child == null ? "none" : childWeight.ToString("0.###"))}, baby holder {(baby == null ? "none" : babyWeight.ToString("0.###"))}; "
            + $"interacted {interacted}, recipient memory {memory}, log \"{text ?? "(no new entry)"}\"");
    }

    // ----- Size ladder north of the lineup (z from c.z + 12 to c.z + 16) -----
    //
    // Toys of animals from small to large authored art, then three whose bodies fill their
    // textures least like the rest (the hare's is small in its texture, the rat's and the
    // alligator's are slivers), two whose bodies sit furthest off the middle of theirs (the
    // alpaca's high like the thrumbo's, the goat's low) and the revenant, a kind drawn in parts
    // whose toy is the race's picture of the whole animal, so its head shows in the shot; one
    // column per animal, 2 cells apart from x = c.x - 14: a
    // child holding the toy facing south at z = c.z + 16, an adult facing east at c.z + 14
    // and the toy on the ground at c.z + 12. The close-up frames reach about 6.5 cells either
    // side of c.z, so none shows it. The ladder keeps its own pawn list so that LineupCenter,
    // which reads the main lineup's rows, does not move.
    //
    // Under it, at z = c.z + 10 and in the whole-ladder shot only, a row of toys on the ground
    // in older-stage looks, each beside its animal's first look: the pig's is the one world
    // draw under PLT_ToyCutoutSkin, so that shader is compiled in every run. The row ends on
    // fish (Odyssey), each on the ground and held by an adult facing south right of it.

    private static readonly string[] LadderKindNames =
    {
        "Chicken", "GuineaPig", "Bluebird", "Cat", "Husky", "Megaspider", "Deer", "Elephant",
        "Thrumbo", "Mech_CentipedeBlaster", "HiveQueen", "Hare", "Rat", "Alligator",
        "Alpaca", "Revenant", "Goat",
    };

    private static readonly string[] OlderLookKindNames = { "Pig", "Elk", "Deer", "Ostrich", "Mech_Scyther" };

    private static readonly string[] LadderFishNames = { "Fish_Salmon", "Fish_Marlin", "Fish_Guppy" };

    private int LadderLast => ladderKinds.Count - 1;

    private int LadderSplit => (ladderKinds.Count + 1) / 2;

    private Vector3 LadderCenter(int first, int last) =>
        new Vector3(mapCenter.x - 14 + first + last + 0.5f, 0f, mapCenter.z + 14.5f);

    // The camera size (half the view's height in cells) that fits the columns from first to
    // last across a 16:9 view with a little margin, and never closer than the rows need.
    private static float LadderFrameSize(int first, int last) =>
        Mathf.Max(3.5f, ((last - first) * 2 + 2.5f) * 9f / 32f);

    private void SetUpLadder(Map map)
    {
        IntVec3 c = mapCenter;
        DevelopmentalStage childStage = ModsConfig.BiotechActive ? DevelopmentalStage.Child : DevelopmentalStage.Adult;
        foreach (string name in LadderKindNames)
        {
            PawnKindDef kind = DefDatabase<PawnKindDef>.GetNamedSilentFail(name);
            if (kind == null || !ToyPool.Contains(kind))
            {
                Trace("probe: ladder skips " + name + (kind == null ? " (no such kind)" : " (not in the toy pool)"));
                continue;
            }
            int col = ladderKinds.Count;
            int x = c.x - 14 + col * 2;
            var look = new ToyLook(kind);
            var cells = new[] { new IntVec3(x, 0, c.z + 16), new IntVec3(x, 0, c.z + 14), new IntVec3(x, 0, c.z + 12) };
            if (cells.Any(cell => !cell.InBounds(map)))
            {
                Trace("probe: ladder skips " + name + " (cells out of bounds)");
                continue;
            }
            ladderKinds.Add(kind);
            AddLadderPawn(map, 0, col, cells[0], Rot4.South, childStage, look, "ladder " + (childStage == DevelopmentalStage.Child ? "child" : "adult") + ", " + name);
            AddLadderPawn(map, 1, col, cells[1], Rot4.East, DevelopmentalStage.Adult, look, "ladder adult, " + name);
            GroundToy(map, cells[2], look, null);
            Vector2? drawSize = kind.lifeStages?.FirstOrDefault()?.bodyGraphicData?.drawSize;
            Trace($"probe: ladder col={col} x={x} kind={name} drawSize={(drawSize.HasValue ? drawSize.Value.ToString() : "unknown")}");
        }

        int olderX = c.x - 14;
        foreach (string name in OlderLookKindNames)
        {
            PawnKindDef kind = DefDatabase<PawnKindDef>.GetNamedSilentFail(name);
            if (kind == null || !ToyPool.Contains(kind))
                continue;
            foreach (ToyLook look in ToyPool.LooksOf(kind))
            {
                var cell = new IntVec3(olderX, 0, c.z + 10);
                if (look.altIndex >= 0 || !cell.InBounds(map))
                    continue;
                GroundToy(map, cell, look, null);
                Graphic_ToyFace face = ToyGraphics.FaceFor(look);
                Trace($"probe: older looks x={olderX} {LookText(look)} world shader {face?.WorldMat.shader.name ?? "none"} "
                    + $"(supported {face?.WorldMat.shader.isSupported})");
                olderX++;
            }
            olderX++;
        }

        foreach (string name in LadderFishNames)
        {
            ThingDef fish = DefDatabase<ThingDef>.GetNamedSilentFail(name);
            var cell = new IntVec3(olderX, 0, c.z + 10);
            IntVec3 beside = cell + IntVec3.East;
            if (fish == null || !ToyPool.Contains(fish) || !cell.InBounds(map) || !beside.InBounds(map))
                continue;
            var look = new ToyLook(fish);
            GroundToy(map, cell, look, null);
            AddLadderPawn(map, 2, olderX - (c.x - 14), beside, Rot4.South, DevelopmentalStage.Adult, look, "ladder adult, " + name);
            Trace($"probe: ladder fish x={olderX} {name}");
            olderX += 3;
        }

        if (GenCommandLine.CommandLineArgPassed("pltdumptex"))
        {
            foreach (PawnKindDef kind in ladderKinds)
                DumpTexture(kind);
        }
    }

    private void AddLadderPawn(Map map, int row, int col, IntVec3 cell, Rot4 facing, DevelopmentalStage stage,
        ToyLook look, string description)
    {
        Pawn pawn = ToyLineup.MakePawn(stage, false);
        GenSpawn.Spawn(pawn, cell, map);
        PlushToy toy = ToyLineup.GiveToy(pawn, look);
        ToyLineup.HoldStill(pawn);
        pawn.Rotation = facing;
        ladder.Add(new LineupEntry { row = row, column = col, cell = cell, facing = facing, pawn = pawn, toy = toy, description = description });
    }

    // Writes the animal's own texture (and its mask under CutoutComplex) as a PNG beside the
    // screenshots, for prototyping offline; the files are game art and stay out of the repo.
    private static void DumpTexture(PawnKindDef kind)
    {
        try
        {
            Graphic_ToyFace face = ToyGraphics.FaceFor(new ToyLook(kind));
            Material mat = face?.MatSingle;
            if (mat == null || mat.mainTexture is not Texture2D tex)
            {
                Trace($"probe: tex {kind.defName} FAILED no material or texture");
                return;
            }
            bool complex = mat.shader == ShaderDatabase.CutoutComplex;
            WritePng(tex, $"PLT_probe_tex_{kind.defName}.png");
            if (complex && mat.GetTexture(ShaderPropertyIDs.MaskTex) is Texture2D mask)
                WritePng(mask, $"PLT_probe_tex_{kind.defName}_mask.png");
            Vector2? drawSize = kind.lifeStages?.FirstOrDefault()?.bodyGraphicData?.drawSize;
            Trace($"probe: tex {kind.defName} name={tex.name} size={tex.width}x{tex.height} mips={tex.mipmapCount} "
                + $"filter={tex.filterMode} shader={mat.shader.name} color={mat.color} "
                + $"colorTwo={(complex ? mat.GetColor(ShaderPropertyIDs.ColorTwo).ToString() : "n/a")} "
                + $"drawSize={(drawSize.HasValue ? drawSize.Value.ToString() : "unknown")} mirrored={face.mirrored}");
        }
        catch (Exception ex)
        {
            Trace($"probe: tex {kind.defName} FAILED {ex.Message}");
        }
    }

    private static void WritePng(Texture2D source, string fileName)
    {
        Texture2D readable = TextureAtlasHelper.MakeReadableTextureInstance(source);
        try
        {
            System.IO.File.WriteAllBytes(System.IO.Path.Combine(GenFilePaths.ScreenshotFolderPath, fileName),
                readable.EncodeToPNG());
        }
        finally
        {
            UnityEngine.Object.Destroy(readable);
        }
    }

    // ----- Window shots and the gizmo shot -----

    private Window probeWindow;
    private ToyLook pickerInfoLook;

    private void OpenWindow(Func<Window> make)
    {
        try
        {
            probeWindow = make();
            Find.WindowStack.Add(probeWindow);
            Trace($"probe: opened {probeWindow.GetType().Name}");
        }
        catch (Exception ex)
        {
            probeWindow = null;
            Log.Error("[Plush Toys] probe: could not open a window: " + ex);
        }
    }

    private void WindowShot(string name)
    {
        if (probeWindow == null || !Find.WindowStack.IsOpen(probeWindow))
        {
            Trace($"probe: shot {name} skipped, window {probeWindow?.GetType().Name ?? "none"} not open");
            return;
        }
        Shot(name);
    }

    private void CloseWindow()
    {
        if (probeWindow != null && Find.WindowStack.IsOpen(probeWindow))
            probeWindow.Close(false);
        Trace($"probe: closed {probeWindow?.GetType().Name ?? "no window"}, {Find.WindowStack.Count} window(s) left");
        probeWindow = null;
    }

    // A horse toy on its last look, so the picker opens with a selection well into the grid.
    private static PlushToy PickerToy()
    {
        var toy = (PlushToy)ThingMaker.MakeThing(PLT_DefOf.PLT_PlushToy);
        PawnKindDef horse = DefDatabase<PawnKindDef>.GetNamedSilentFail("Horse");
        if (horse != null && ToyPool.Contains(horse))
        {
            IReadOnlyList<ToyLook> looks = ToyPool.LooksOf(horse);
            toy.SetLook(looks[looks.Count - 1]);
            Trace($"probe: picker on Horse, {looks.Count} looks, selected {LookText(toy.Look)}");
        }
        else
        {
            Trace($"probe: picker on {toy.Kind?.defName ?? "none"} (Horse not in the pool)");
        }
        return toy;
    }

    private Pawn stylingPawn;
    private string stylingError;

    // The styling station dialog for the first lineup holder, with a station spawned for it;
    // Dialog_StylingStation is Ideology's.
    private void OpenStylingStation()
    {
        if (!ModsConfig.IdeologyActive)
        {
            Trace("probe: check styling station: SKIP no Ideology");
            return;
        }
        Map map = Find.CurrentMap;
        stylingPawn = lineup[0].pawn;
        Thing station = ThingMaker.MakeThing(ThingDefOf.StylingStation, GenStuff.DefaultStuffFor(ThingDefOf.StylingStation));
        station.SetFaction(Faction.OfPlayer);
        GenSpawn.Spawn(station, South(20, -15), map);
        OpenWindow(() =>
        {
            Window dialog = Probe_Ribbon.StylingDialog(stylingPawn, station, out stylingError);
            return dialog ?? throw new InvalidOperationException(stylingError);
        });
    }

    private void CheckStylingStation()
    {
        if (!ModsConfig.IdeologyActive)
            return;
        Check("styling station", () => Probe_Ribbon.CheckStylingStation(probeWindow, stylingPawn, stylingError));
    }

    private static PlushToy RenameToy()
    {
        var toy = (PlushToy)ThingMaker.MakeThing(PLT_DefOf.PLT_PlushToy);
        ToyLook look = ToyLineup.LookOf("Husky");
        if (look.IsValid)
            toy.SetLook(look);
        toy.SetNickname("Biscuit", typed: true);
        return toy;
    }

    // The UI back on. A selected adult holder offers none of the toy's gizmos; then a toy lying
    // on the ground is selected alone, the inspect tab open and the camera on the toy, so the
    // shot shows its inspect pane and its gizmo bar with the Choose animal button.
    private void ShowGizmos()
    {
        Find.UIRoot.screenshotMode.Active = false;
        PlushToysMod.Settings.animalChange = AnimalChange.AnyTime;
        Pawn holder = lineup.Select(e => e.pawn)
            .FirstOrDefault(p => p.Spawned && p.HeldToy() != null && p.DevelopmentalStage == DevelopmentalStage.Adult);
        if (holder == null)
        {
            Trace("probe: no adult holder to select");
            return;
        }
        Find.Selector.ClearSelection();
        Find.Selector.Select(holder, false, false);
        Check("held toy gizmos", () =>
        {
            List<string> labels = ToyGizmoLabels(holder.GetGizmos());
            return Verdict(labels.Count == 0 && Find.Selector.SingleSelectedThing == holder && holder.IsColonistPlayerControlled,
                $"{holder.LabelShort} selected alone {Find.Selector.SingleSelectedThing == holder}, "
                + $"colonist player controlled {holder.IsColonistPlayerControlled}, toy gizmos [{string.Join(", ", labels)}]");
        });

        PlushToy toy = plainGroundToy;
        if (toy == null || !toy.Spawned)
        {
            Trace("probe: no toy on the ground to select");
            return;
        }
        Find.Selector.ClearSelection();
        Find.Selector.Select(toy, false, false);
        Find.MainTabsRoot.SetCurrentTab(MainButtonDefOf.Inspect, false);
        Frame(toy.DrawPos, 8f);
        Check("ground toy gizmos", () =>
        {
            List<Gizmo> gizmos = toy.GetGizmos().ToList();
            List<string> labels = ToyGizmoLabels(gizmos);
            bool chooseIsCommand = gizmos.OfType<Command_ChooseAnimal>().Any();
            return Verdict(labels.Count == 1 && chooseIsCommand && Find.Selector.SingleSelectedThing == toy,
                $"selected alone {Find.Selector.SingleSelectedThing == toy}, toy gizmos [{string.Join(", ", labels)}], "
                + $"choose animal is a Command_ChooseAnimal {chooseIsCommand}");
        });
        Check("dev gizmos", () => CheckDevGizmos(toy));
    }

    // With animal changes never allowed, and with them allowed only while a toy is unfinished (the
    // default, which a finished toy is not), a toy selected alone offers no Choose animal button
    // and CanChooseAnimal is false; in god mode it offers one labelled "DEV: " and CanChooseAnimal
    // is true. The setting, dev mode and god mode are put back as they were.
    private static string CheckDevGizmos(PlushToy toy)
    {
        PlushToysSettings settings = PlushToysMod.Settings;
        AnimalChange animalChange = settings.animalChange;
        bool wasDevMode = Prefs.DevMode;
        bool wasGodMode = DebugSettings.godMode;
        try
        {
            bool single = Find.Selector.SingleSelectedThing == toy;
            bool pass = single;
            var details = new List<string> { $"selected alone {single}" };
            foreach (AnimalChange setting in new[] { AnimalChange.Never, AnimalChange.WhileUnfinished })
            {
                settings.animalChange = setting;
                DebugSettings.godMode = false;
                List<Command_ChooseAnimal> off = toy.GetGizmos().OfType<Command_ChooseAnimal>().ToList();
                bool canOff = toy.CanChooseAnimal;

                SetDevMode(true);
                DebugSettings.godMode = true;
                List<Command_ChooseAnimal> on = toy.GetGizmos().OfType<Command_ChooseAnimal>().ToList();
                bool canOn = toy.CanChooseAnimal;
                string label = on.Count == 1 ? on[0].defaultLabel : "none";

                pass &= off.Count == 0 && !canOff && on.Count == 1 && label.StartsWith("DEV: ") && canOn;
                details.Add($"{setting}: god mode off: {off.Count} button(s), can choose {canOff}; "
                    + $"god mode on: {on.Count} button(s) labelled \"{label}\", can choose {canOn}");
            }
            return Verdict(pass, string.Join("; ", details));
        }
        finally
        {
            settings.animalChange = animalChange;
            SetDevMode(wasDevMode);
            DebugSettings.godMode = wasGodMode;
        }
    }

    private bool savedDevMode;
    private bool savedGodMode;

    // Switches dev mode and god mode on, or puts them back as the switching-on call found
    // them.
    private void GodMode(bool on)
    {
        if (on)
        {
            savedDevMode = Prefs.DevMode;
            savedGodMode = DebugSettings.godMode;
            SetDevMode(true);
            DebugSettings.godMode = true;
        }
        else
        {
            SetDevMode(savedDevMode);
            DebugSettings.godMode = savedGodMode;
        }
        Trace($"probe: dev mode {Prefs.DevMode}, god mode {DebugSettings.godMode}");
    }

    // Sets the dev mode pref in memory only: the Prefs.DevMode setter also applies the prefs
    // and, switching dev mode off, resets other dev prefs.
    internal static void SetDevMode(bool on)
    {
        object data = AccessTools.Field(typeof(Prefs), "data").GetValue(null);
        AccessTools.Field(typeof(PrefsData), "devMode").SetValue(data, on);
    }

    // ----- Full hands: the toy is not drawn while the holder carries something or its weapon is drawn -----

    private static readonly System.Reflection.FieldInfo DrawRequestsField =
        AccessTools.Field(typeof(PawnRenderTree), "drawRequests");

    private Pawn carryingAdult;
    private Pawn carriedBaby;

    // True while the pawn's render tree holds a draw request for the held-toy node: the live
    // result of the pipeline, whether the tree draws the pawn or an atlas frame bakes it.
    private static bool HeldToyRequested(Pawn pawn)
    {
        PawnRenderTree tree = pawn.Drawer?.renderer?.renderTree;
        if (tree == null || DrawRequestsField.GetValue(tree) is not List<PawnGraphicDrawRequest> requests)
            return false;
        foreach (PawnGraphicDrawRequest request in requests)
        {
            if (request.node is PawnRenderNode_HeldToy)
                return true;
        }
        return false;
    }

    // The south-facing pawn of the rifle row.
    private LineupEntry RifleEntry() =>
        lineup?.FirstOrDefault(e => e.pawn.Spawned && e.facing == Rot4.South && e.pawn.equipment?.Primary != null);

    // The south-facing pawn of row 0: drafted, no weapon.
    private LineupEntry UnarmedEntry() =>
        lineup?.FirstOrDefault(e => e.pawn.Spawned && e.row == 0 && e.facing == Rot4.South && e.pawn.equipment?.Primary == null);

    private static string HandsText(Pawn pawn) =>
        $"{pawn.LabelShort} drafted {pawn.Drafted}, job {pawn.CurJobDef?.defName ?? "none"}, "
        + $"weapon drawn {ToyUtility.WeaponDrawn(pawn)}, toy requested {HeldToyRequested(pawn)}";

    // A drawn weapon hides the toy, a pawn with no weapon keeps it. Run at close zoom with the
    // lineup in frame.
    private string CheckFullHands()
    {
        LineupEntry rifle = RifleEntry();
        LineupEntry unarmed = UnarmedEntry();
        if (rifle == null || unarmed == null)
            return $"FAIL lineup has a south-facing rifle pawn {rifle != null}, a south-facing unarmed row-0 pawn {unarmed != null}";
        bool pass = ToyUtility.WeaponDrawn(rifle.pawn) && !HeldToyRequested(rifle.pawn)
            && !ToyUtility.WeaponDrawn(unarmed.pawn) && HeldToyRequested(unarmed.pawn);
        return Verdict(pass, $"rifle pawn: {HandsText(rifle.pawn)}; unarmed pawn: {HandsText(unarmed.pawn)}");
    }

    // A carried thing hides the toy: the adult carrying a baby, run with the beds in frame. The
    // baby is only logged. Without Biotech there is no carrying adult and nothing is checked.
    // Whether the adult carries the baby is read from the tracker's container: Simple Baby Carry
    // answers CarriedThing without the baby.
    private string CheckFullHandsCarrying()
    {
        if (carryingAdult == null)
            return ModsConfig.BiotechActive ? "FAIL no carrying adult was set up" : "SKIP no Biotech, no carrying adult";
        Thing carried = carryingAdult.carryTracker.CarriedThing;
        bool carrying = carryingAdult.carryTracker.innerContainer.Contains(carriedBaby);
        bool requested = HeldToyRequested(carryingAdult);
        return Verdict(carrying && !requested, $"adult {carryingAdult.LabelShort} carrying the baby {carrying} "
            + $"(CarriedThing {carried?.LabelShort ?? "nothing"}, baby in bare arms under Simple Baby Carry "
            + $"{SimpleBabyCarryCompat.BabyInBareArms(carryingAdult)}), toy requested {requested}; "
            + $"baby {carriedBaby?.LabelShort ?? "none"}: toy requested {(carriedBaby == null ? "-" : HeldToyRequested(carriedBaby).ToString())}");
    }

    // The rifle pawn's toy after it put its weapon away (weaponOut false) or drew it again.
    // Zoomed out, the camera must also be past the atlas threshold, else the atlas path was not
    // exercised.
    private string CheckRifleToy(bool weaponOut, bool zoomedOut)
    {
        LineupEntry rifle = RifleEntry();
        if (rifle == null)
            return "FAIL no south-facing rifle pawn in the lineup";
        float zoom = Find.CameraDriver.ZoomRootSize;
        bool zoomOk = !zoomedOut || zoom > AtlasZoomMin;
        bool pass = zoomOk && ToyUtility.WeaponDrawn(rifle.pawn) == weaponOut && HeldToyRequested(rifle.pawn) == !weaponOut;
        return Verdict(pass, $"{HandsText(rifle.pawn)}, camera root size {zoom:0.#}"
            + (zoomedOut ? $" (zoomed out needs more than {AtlasZoomMin:0}: {zoomOk})" : ""));
    }

    private void UndraftRifle()
    {
        LineupEntry rifle = RifleEntry();
        if (rifle == null)
        {
            Trace("probe: no rifle pawn to undraft");
            return;
        }
        rifle.pawn.drafter.Drafted = false;
        Trace($"probe: undrafted {rifle.pawn.LabelShort}");
    }

    private void RedraftRifle()
    {
        LineupEntry rifle = RifleEntry();
        if (rifle == null)
            return;
        rifle.pawn.drafter.Drafted = true;
        rifle.pawn.Rotation = rifle.facing;
        Trace($"probe: drafted {rifle.pawn.LabelShort} again, facing {rifle.pawn.Rotation}");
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
            carryingAdult = adult;
            carriedBaby = baby;
            Trace($"probe: carried baby cell={cell} adult={adult.LabelShort} carried={carried}");
        }
    }

    private void ReapplyFacings()
    {
        Probe_Toddlers.Face(toddlers);
        foreach (LineupEntry e in ladder)
        {
            if (e.pawn.Spawned)
                e.pawn.Rotation = e.facing;
        }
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
        Find.CameraDriver.config.sizeRange = new FloatRange(3f, Find.CameraDriver.config.sizeRange.max);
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

// The mod settings window as the options menu opens it, except that closing it does not write
// the settings to disk: the probe changes them in memory only.
public class ProbeModSettingsDialog : Dialog_ModSettings
{
    public ProbeModSettingsDialog(Mod mod) : base(mod)
    {
    }

    public override void PreClose()
    {
    }
}
#endif

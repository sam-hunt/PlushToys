#if PLT_VISUAL_PROBE
using System;
using System.Linq;
using RimWorld;
using Verse;

namespace PlushToys;

// Probe checks for "Show toys held by carried people" (PlushToysSettings.showToysOfCarriedPawns,
// ToyUtility.HiddenAsCarried). Compiled only with -p:VisualProbe=true; VisualProbe calls them,
// one stage apart with drawn frames between, and logs the verdicts. Both parts change the
// setting in memory only, with no PlushToysSettings.Apply and no redraw asked for, and put it
// back in a stage of their own that no check can skip.
//
// Part one: a living carried holder, the tree path. The case uses the baby the adult of the
// beds frame carries (VisualProbe.SetUpBeds), with that frame at close zoom. Each check is made
// after the frames the stage before it waited for:
//   - shown: the setting at its default, the baby carried: the baby's tree asks for the toy.
//   - hidden: the setting off: the baby's tree has stopped asking for the toy. This is the
//     point of the part: the node's watch alone (PawnRenderNode_HeldToy.RecacheRequested) must
//     make the tree ask again.
//   - put down: still off, the adult puts the baby down: the baby is not carried and its tree
//     asks for the toy again, in the same way.
//   - picked up: the adult picks the baby up as the probe first did: the tree has dropped the
//     toy again. A shot follows, showing the baby in the adult's arms with no toy.
//   - restored: the setting back on, the carried baby's tree asks for the toy.
// The adult is left carrying the baby, as it was before the part.
//
// With Simple Baby Carry the baby is in that mod's carry (SimpleBabyCarryCompat.InCarry), which
// draws it itself and takes it out of the carry tracker's CarriedThing, so its tree is not
// asked: the part's checks are skipped and the baby is neither put down nor picked up.
// Probe_SimpleBabyCarry has the checks for that carry. Part two runs either way.
//
// Part two: a hauled corpse, the atlas path. The first lineup corpse (fresh, holding a toy)
// is carried by the unarmed row-0 pawn and put down on the cell it lay on, with the camera
// zoomed out at the lineup. A corpse's pawn is held by the Corpse and the Corpse by the carrier
// (ToyUtility.Carried), and a fresh or rotting corpse's pawn is drawn from a baked atlas frame
// at this zoom, where its tree is not asked on every draw, so PlushToy.DrawWornExtras is the
// watch (the "Carried holder" paragraph there). Two things are proved by each check: the toy
// goes (and comes back) and the toy's answer is not stale afterwards, since a stale answer
// that never cleared would have the frame baked again every frame.
//   - hauled corpse hidden: the setting off, the corpse carried: Carried, no toy requested,
//     the toy's CarriedAnswerStale false.
//   - hauled corpse put down: still off, the corpse put down: not Carried, the toy requested,
//     CarriedAnswerStale false. The carrier's own toy is logged, which its full hands hid.
// The verdicts name the camera root size and the corpse's rot stage; whether the atlas was
// used is read from those (above VisualProbe.AtlasZoomMin and not dessicated,
// PawnRenderer.CachedPawnTextureMinCameraZoom), not from the renderer.
//
// Every check of part one passes only at a camera root size at or below
// VisualProbe.AtlasZoomMin, where the tree draws a humanlike pawn and has fresh draw requests
// to read; every check of part two only above it.
//
// Engine facts relied on (1.7.5041 rev1065, decompile-verified):
//   - Pawn_CarryTracker.TryDropCarriedThing(IntVec3, ThingPlaceMode, out Thing) places the
//     carried thing back on the map near the cell; TryStartCarry takes a spawned thing out of
//     the map into the tracker, a Corpse (stack limit 1) as vanilla's haul job does.
//   - The game is paused here, so nothing but these parts moves a pawn, and the paused game
//     still draws every frame.
public static class Probe_CarriedHolder
{
    private static bool settingWasShown = true;

    private static string Skip(Pawn adult, Pawn baby)
    {
        if (adult != null && baby != null)
            return null;
        return ModsConfig.BiotechActive ? "FAIL no carrying adult was set up" : "SKIP no Biotech, no carrying adult";
    }

    private static string Verdict(bool pass, string detail, float zoom, bool zoomOk) =>
        (pass && zoomOk ? "PASS " : "FAIL ") + detail + $"; camera root size {zoom:0.#}"
        + $" (the tree draws the pawn up to {VisualProbe.AtlasZoomMin:0}: {zoomOk})";

    private static string Report(Pawn adult, Pawn baby, Func<Pawn, bool> heldToyRequested,
        bool wantCarried, bool wantRequested, bool wantHiddenAsCarried)
    {
        string skip = Skip(adult, baby);
        if (skip != null)
            return skip;
        if (SimpleBabyCarryCompat.InCarry(baby))
            return "SKIP Simple Baby Carry draws the carried baby itself, its tree is not asked (Probe_SimpleBabyCarry)";
        float zoom = Find.CameraDriver.ZoomRootSize;
        bool carried = ToyUtility.Carried(baby);
        bool requested = heldToyRequested(baby);
        bool hidden = ToyUtility.HiddenAsCarried(baby);
        bool pass = carried == wantCarried && requested == wantRequested && hidden == wantHiddenAsCarried;
        return Verdict(pass, $"baby {baby.LabelShort} carried {carried} (wanted {wantCarried}), toy requested {requested} "
            + $"(wanted {wantRequested}), hidden as carried {hidden} (wanted {wantHiddenAsCarried}), setting "
            + $"{PlushToysMod.Settings.showToysOfCarriedPawns}", zoom, zoom <= VisualProbe.AtlasZoomMin);
    }

    public static string CheckShown(Pawn adult, Pawn baby, Func<Pawn, bool> heldToyRequested) =>
        Report(adult, baby, heldToyRequested, wantCarried: true, wantRequested: true, wantHiddenAsCarried: false);

    public static string CheckHidden(Pawn adult, Pawn baby, Func<Pawn, bool> heldToyRequested) =>
        Report(adult, baby, heldToyRequested, wantCarried: true, wantRequested: false, wantHiddenAsCarried: true);

    public static string CheckPutDown(Pawn adult, Pawn baby, Func<Pawn, bool> heldToyRequested) =>
        Report(adult, baby, heldToyRequested, wantCarried: false, wantRequested: true, wantHiddenAsCarried: false);

    public static string CheckPickedUp(Pawn adult, Pawn baby, Func<Pawn, bool> heldToyRequested) =>
        Report(adult, baby, heldToyRequested, wantCarried: true, wantRequested: false, wantHiddenAsCarried: true);

    public static string CheckRestored(Pawn adult, Pawn baby, Func<Pawn, bool> heldToyRequested) =>
        Report(adult, baby, heldToyRequested, wantCarried: true, wantRequested: true, wantHiddenAsCarried: false);

    // In memory only: no Apply, so no render tree is dirtied.
    public static void Hide()
    {
        settingWasShown = PlushToysMod.Settings.showToysOfCarriedPawns;
        PlushToysMod.Settings.showToysOfCarriedPawns = false;
        VisualProbe.Trace("probe: carried holder: toys of carried pawns off, nothing redrawn");
    }

    public static void Restore()
    {
        PlushToysMod.Settings.showToysOfCarriedPawns = settingWasShown;
        VisualProbe.Trace($"probe: carried holder: toys of carried pawns back to {settingWasShown}, nothing redrawn");
    }

    public static void PutDown(Pawn adult)
    {
        if (adult == null)
            return;
        if (adult.carryTracker.innerContainer.OfType<Pawn>().Any(SimpleBabyCarryCompat.InCarry))
        {
            VisualProbe.Trace("probe: carried holder: put down skipped, the baby is in Simple Baby Carry's carry");
            return;
        }
        bool dropped = adult.carryTracker.TryDropCarriedThing(adult.Position, ThingPlaceMode.Near, out Thing thing);
        VisualProbe.Trace($"probe: carried holder: {adult.LabelShort} put down {thing?.LabelShort ?? "nothing"}: {dropped}");
    }

    public static void PickUp(Pawn adult, Pawn baby)
    {
        if (adult == null || baby == null)
            return;
        if (SimpleBabyCarryCompat.InCarry(baby))
        {
            VisualProbe.Trace("probe: carried holder: pick up skipped, the baby is in Simple Baby Carry's carry");
            return;
        }
        int carried = adult.carryTracker.TryStartCarry(baby, 1, false);
        VisualProbe.Trace($"probe: carried holder: {adult.LabelShort} picked up {baby.LabelShort}: {carried}");
    }

    // ----- Part two: a hauled corpse seen zoomed out -----

    private static IntVec3 corpseCell;

    private static string AtlasVerdict(bool pass, string detail, Pawn corpsePawn)
    {
        float zoom = Find.CameraDriver.ZoomRootSize;
        bool zoomOk = zoom > VisualProbe.AtlasZoomMin;
        RotStage rot = corpsePawn.Corpse?.GetRotStage() ?? RotStage.Fresh;
        return (pass && zoomOk ? "PASS " : "FAIL ") + detail + $"; camera root size {zoom:0.#}"
            + $" (the atlas draws the pawn above {VisualProbe.AtlasZoomMin:0}: {zoomOk}), corpse rot stage {rot}";
    }

    public static void Haul(Pawn carrier, Pawn corpsePawn)
    {
        Corpse corpse = corpsePawn?.Corpse;
        if (carrier == null || corpse == null)
            return;
        corpseCell = corpse.Position;
        int carried = carrier.carryTracker.TryStartCarry(corpse, 1, false);
        VisualProbe.Trace($"probe: carried holder: {carrier.LabelShort} hauled the corpse of {corpsePawn.LabelShort} from {corpseCell}: {carried}");
    }

    public static void PutDownCorpse(Pawn carrier)
    {
        if (carrier == null)
            return;
        bool dropped = carrier.carryTracker.TryDropCarriedThing(corpseCell, ThingPlaceMode.Near, out Thing thing);
        VisualProbe.Trace($"probe: carried holder: {carrier.LabelShort} put down {thing?.LabelShort ?? "nothing"} "
            + $"near {corpseCell}, now at {thing?.Position.ToString() ?? "-"}: {dropped}");
    }

    private static string ReportCorpse(Pawn carrier, Pawn corpsePawn, Func<Pawn, bool> heldToyRequested,
        bool wantCarried, bool wantRequested)
    {
        if (carrier == null || corpsePawn?.Corpse == null)
            return $"FAIL no hauling setup: carrier {carrier != null}, corpse {corpsePawn?.Corpse != null}";
        PlushToy toy = corpsePawn.HeldToy();
        if (toy == null)
            return "FAIL the corpse holds no toy";
        bool carried = ToyUtility.Carried(corpsePawn);
        bool requested = heldToyRequested(corpsePawn);
        bool stale = toy.CarriedAnswerStale(corpsePawn);
        bool pass = carried == wantCarried && requested == wantRequested && !stale;
        return AtlasVerdict(pass, $"corpse of {corpsePawn.LabelShort} carried {carried} (wanted {wantCarried}), toy requested "
            + $"{requested} (wanted {wantRequested}), toy hiddenAsCarried {toy.hiddenAsCarried}, hidden as carried "
            + $"{ToyUtility.HiddenAsCarried(corpsePawn)}, answer stale {stale} (wanted False), setting "
            + $"{PlushToysMod.Settings.showToysOfCarriedPawns}, carrier {carrier.LabelShort} toy requested {heldToyRequested(carrier)}",
            corpsePawn);
    }

    public static string CheckHauledCorpseHidden(Pawn carrier, Pawn corpsePawn, Func<Pawn, bool> heldToyRequested) =>
        ReportCorpse(carrier, corpsePawn, heldToyRequested, wantCarried: true, wantRequested: false);

    public static string CheckHauledCorpsePutDown(Pawn carrier, Pawn corpsePawn, Func<Pawn, bool> heldToyRequested) =>
        ReportCorpse(carrier, corpsePawn, heldToyRequested, wantCarried: false, wantRequested: true);
}
#endif

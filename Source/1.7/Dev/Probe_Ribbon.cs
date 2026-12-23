#if PLT_VISUAL_PROBE
using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;

namespace PlushToys;

// Probe checks for the ribbon on every toy (ToyRibbon). Compiled only with -p:VisualProbe=true;
// VisualProbe calls them and logs the verdicts. Check places nothing on the map; the lineup,
// the ground toys and the styling station shot show the result.
//
// What Check proves, each in a toy or a holder of its own:
//   - A new toy has an active CompColorable, its RibbonColor is the comp's colour, and that
//     colour is not white (PostMake rolled one).
//   - A toy on the ground draws through Graphic_ToyOnGround, and the face is still reachable
//     through it, as the game's icons reach it. Setting the colour drops the cached graphic
//     and the new one carries the new colour.
//   - A tainted toy's RibbonColor is the rotten mix of the comp's colour.
//   - A holder's held-toy node has the ribbon node as its one child, which takes the toy's
//     RibbonColor, and takes a new one when the toy is recoloured and the tree is built again.
//   - The "ribbon on held toys" setting stops the ribbon node drawing and leaves the held-toy
//     node alone. The setting is changed in memory only and put back, never saved.
//
// The holder is not placed on the map and is never drawn, so the tree is built by hand
// (PawnRenderer.EnsureGraphicsInitialized) and no frame has to pass between the steps.
//
// CheckStylingStation proves the styling station dialog opens on its apparel colour tab with
// the toy among the colours it previews, and that the toy's row was handed the pastels after
// the station's own colours (Widgets_ColorSelector_Patch, with its setting at the default);
// the shot shows the row and the three portraits in the colour set for the toy.
// StylingDialog builds the dialog.
//
// Engine facts relied on (1.7.5041 rev1065, decompile-verified):
//   - CompColorable.Color is the comp's colour once it is active and the def's graphic colour
//     before; CompColorableUtility.SetColor activates it, and ends in Thing.Notify_ColorChanged.
//   - Apparel.DrawColor is that colour, mixed to the rotten colour (PawnRenderUtility
//     .GetRottenColor) when WornByCorpse is set.
//   - Apparel.Notify_ColorChanged of a worn apparel has the wearer's tracker report a change
//     (Pawn_ApparelTracker.Notify_ApparelChanged), which dirties the render tree;
//     PawnRenderTree.SetDirty drops the root node, and EnsureInitialized sets the tree up again.
//   - Dialog_StylingStation keeps the colour it previews for each worn apparel that has a
//     CompColorable in the private dictionary apparelColors, filled by the constructor, and
//     its tab in the private field curTab. The constructor only stores the station; the
//     station is read when the dialog is accepted.
public static class Probe_Ribbon
{
    // Not among the pastels a toy rolls, nor white.
    private static readonly Color Picked = Color.red;

    private static readonly AccessTools.FieldRef<Dialog_StylingStation, Dictionary<Apparel, Color>> ApparelColors =
        AccessTools.FieldRefAccess<Dialog_StylingStation, Dictionary<Apparel, Color>>("apparelColors");

    private static readonly System.Reflection.FieldInfo CurTab =
        AccessTools.Field(typeof(Dialog_StylingStation), "curTab");

    private static PlushToy NewToy() => (PlushToy)ThingMaker.MakeThing(PLT_DefOf.PLT_PlushToy);

    public static string Check()
    {
        var problems = new List<string>();
        var notes = new List<string>();
        PlushToy toy = NewToy();
        PlushToy tainted = NewToy();
        try
        {
            CheckColour(toy, problems, notes);
            CheckGround(toy, problems, notes);
            CheckTainted(tainted, problems, notes);
        }
        finally
        {
            toy.Destroy();
            tainted.Destroy();
        }
        CheckHeld(problems, notes);
        return (problems.Count == 0 ? "PASS " : "FAIL ") + string.Join("; ", notes)
            + (problems.Count > 0 ? "; problems: " + string.Join("; ", problems) : "");
    }

    private static void CheckColour(PlushToy toy, List<string> problems, List<string> notes)
    {
        CompColorable comp = toy.TryGetComp<CompColorable>();
        if (comp == null || !comp.Active)
        {
            problems.Add($"a new toy has colour comp {comp != null}, active {comp?.Active ?? false}");
            return;
        }
        notes.Add($"new toy ribbon {toy.RibbonColor}");
        if (!toy.RibbonColor.IndistinguishableFrom(comp.Color))
            problems.Add($"RibbonColor {toy.RibbonColor} is not the comp's {comp.Color}");
        if (toy.RibbonColor.IndistinguishableFrom(Color.white))
            problems.Add("a new toy's ribbon is white");
    }

    private static void CheckGround(PlushToy toy, List<string> problems, List<string> notes)
    {
        Graphic before = toy.Graphic;
        if (before is not Graphic_ToyOnGround)
            problems.Add($"a toy on the ground draws as {before?.GetType().Name ?? "nothing"}, not Graphic_ToyOnGround");
        if (before?.ExtractInnerGraphicFor(toy) is not Graphic_ToyFace)
            problems.Add($"the face is reached as {before?.ExtractInnerGraphicFor(toy)?.GetType().Name ?? "nothing"}, not Graphic_ToyFace");
        toy.SetColor(Picked);
        Graphic after = toy.Graphic;
        notes.Add($"ground graphic {after?.GetType().Name ?? "none"}, recoloured {toy.RibbonColor}");
        if (ReferenceEquals(before, after))
            problems.Add("a new colour kept the cached ground graphic");
        if (!toy.RibbonColor.IndistinguishableFrom(Picked))
            problems.Add($"RibbonColor {toy.RibbonColor} is not the colour set, {Picked}");
    }

    private static void CheckTainted(PlushToy toy, List<string> problems, List<string> notes)
    {
        Color colour = toy.TryGetComp<CompColorable>().Color;
        toy.WornByCorpse = true;
        Color rotten = PawnRenderUtility.GetRottenColor(colour);
        notes.Add($"tainted ribbon {toy.RibbonColor}");
        if (!toy.RibbonColor.IndistinguishableFrom(rotten))
            problems.Add($"a tainted toy's RibbonColor {toy.RibbonColor} is not the rotten mix {rotten}");
    }

    // A holder of its own that is never spawned: its tree is built by hand, so nothing is
    // drawn and no lineup pawn changes colour. Pawns that are made and left are discarded by
    // the world pawns, as the other cases' are.
    private static void CheckHeld(List<string> problems, List<string> notes)
    {
        Pawn holder = ToyLineup.MakePawn(DevelopmentalStage.Adult, false);
        PlushToy toy = ToyLineup.GiveToy(holder, ToyLineup.LookOf("Husky"));
        bool held = PlushToysMod.Settings.ribbonOnHeldToys;
        try
        {
            holder.Drawer.renderer.EnsureGraphicsInitialized();
            PawnRenderNode toyNode = VisualProbe.FindHeldToyNode(holder.Drawer.renderer.renderTree.rootNode);
            PawnRenderNode_ToyRibbon ribbon = RibbonNode(toyNode, problems);
            if (ribbon == null)
                return;
            Graphic graphic = ribbon.PrimaryGraphic;
            notes.Add($"held ribbon {graphic?.color.ToString() ?? "has no graphic"}");
            if (graphic == null)
                problems.Add("the ribbon node has no graphic");
            else if (!graphic.color.IndistinguishableFrom(toy.RibbonColor))
                problems.Add($"the ribbon node's colour {graphic.color} is not the toy's {toy.RibbonColor}");

            toy.SetColor(Picked);
            holder.Drawer.renderer.EnsureGraphicsInitialized();
            toyNode = VisualProbe.FindHeldToyNode(holder.Drawer.renderer.renderTree.rootNode);
            ribbon = RibbonNode(toyNode, problems);
            if (ribbon == null)
                return;
            Color? taken = ribbon.PrimaryGraphic?.color;
            notes.Add($"held ribbon recoloured {taken?.ToString() ?? "has no graphic"}");
            if (taken == null || !taken.Value.IndistinguishableFrom(Picked))
                problems.Add($"after a recolour the ribbon node's colour is {taken?.ToString() ?? "missing"}, not {Picked}");

            // The setting is read by the workers at draw time, so no tree is rebuilt for it.
            var parms = new PawnDrawParms
            {
                pawn = holder,
                facing = Rot4.South,
                rotDrawMode = RotDrawMode.Fresh,
                tint = Color.white,
            };
            bool onToy = toyNode.Worker.CanDrawNow(toyNode, parms);
            bool onRibbon = ribbon.Worker.CanDrawNow(ribbon, parms);
            PlushToysMod.Settings.ribbonOnHeldToys = false;
            PlushToysMod.Settings.Apply();
            bool offToy = toyNode.Worker.CanDrawNow(toyNode, parms);
            bool offRibbon = ribbon.Worker.CanDrawNow(ribbon, parms);
            notes.Add($"setting on: toy {onToy}, ribbon {onRibbon}; off: toy {offToy}, ribbon {offRibbon}");
            if (!onToy || !onRibbon || !offToy || offRibbon)
                problems.Add("the held setting does not switch the ribbon node alone");
        }
        finally
        {
            PlushToysMod.Settings.ribbonOnHeldToys = held;
            PlushToysMod.Settings.Apply();
            toy.Destroy();
        }
    }

    private static PawnRenderNode_ToyRibbon RibbonNode(PawnRenderNode toyNode, List<string> problems)
    {
        if (toyNode == null)
        {
            problems.Add("the holder's tree has no held-toy node");
            return null;
        }
        if (toyNode.children == null || toyNode.children.Length != 1 || toyNode.children[0] is not PawnRenderNode_ToyRibbon ribbon)
        {
            problems.Add("the held-toy node's children are [" + string.Join(", ",
                (toyNode.children ?? Array.Empty<PawnRenderNode>()).Select(c => c.GetType().Name)) + "], not one ribbon node");
            return null;
        }
        return ribbon;
    }

    // The styling station dialog on its apparel colour tab, previewing the toy in a colour
    // that is not its own. Null, with the reason in error, when it cannot be built.
    public static Dialog_StylingStation StylingDialog(Pawn pawn, Thing station, out string error)
    {
        error = null;
        try
        {
            var dialog = new Dialog_StylingStation(pawn, station);
            CurTab.SetValue(dialog, Dialog_StylingStation.StylingTab.ApparelColor);
            PlushToy toy = pawn.HeldToy();
            if (toy != null)
                ApparelColors(dialog)[toy] = Picked;
            return dialog;
        }
        catch (Exception ex)
        {
            error = ex.ToString();
            return null;
        }
    }

    // Run while the dialog is open and has been drawn, which is when the toy's row is handed
    // its colours.
    public static string CheckStylingStation(Window window, Pawn pawn, string error)
    {
        if (error != null)
            return "FAIL the dialog could not be built: " + error;
        if (window is not Dialog_StylingStation dialog || !Find.WindowStack.IsOpen(dialog))
            return "FAIL the styling station dialog is not open";
        PlushToy toy = pawn.HeldToy();
        if (toy == null)
            return "FAIL the holder has no toy";
        bool listed = ApparelColors(dialog).TryGetValue(toy, out Color previewed);
        bool onTab = CurTab.GetValue(dialog) is Dialog_StylingStation.StylingTab.ApparelColor;
        IReadOnlyList<Color> row = Patches.Widgets_ColorSelector_Patch.RowColors;
        int pastels = ToyRibbon.Pastels.Count;
        bool offered = row.Count > pastels;
        for (int i = 0; offered && i < pastels; i++)
            offered = row[row.Count - pastels + i].IndistinguishableFrom(ToyRibbon.Pastels[i]);
        return (listed && onTab && previewed.IndistinguishableFrom(Picked) && offered ? "PASS " : "FAIL ")
            + $"dialog open, on the apparel colour tab {onTab}, toy listed {listed}"
            + (listed ? $", previewed {previewed}, own colour {toy.RibbonColor}" : "")
            + $", the toy's row has {row.Count} colours, the pastels last {offered}";
    }
}
#endif

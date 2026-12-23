#if PLT_VISUAL_PROBE
using System.Collections.Generic;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;

namespace PlushToys;

// Probe check for the size settings (the four "Size of toys held by ..." rows, "Size of toys
// not being held", "Size of ribbons"). Compiled only with -p:VisualProbe=true; VisualProbe
// calls it and logs the verdict. It places nothing on the map: the toys and the holders are
// its own and never drawn, as Probe_Ribbon's are.
//
// What Check proves:
//   - At the defaults the ground graphic is the face's size, and the held-toy node's worker
//     answers ScaleFor with the face's proportions at the share its holder's row defaults
//     to, for an adult, a preteen, a child and a baby alike.
//   - The ground setting, in cells, scales the toy's ground graphic and its DrawSize to that
//     many cells against ToyGraphics.GroundSize, and leaves the face (the hand's graphic,
//     which the icons and Probe_Fit also read) and every held scale as they were.
//   - Each held row sets the share for a holder of its own age and for no other, and never
//     for a statue's draw, which stays at the row's default. It moves neither the ground
//     graphic nor the face.
//   - The ribbon setting, at its default and at both ends of its range, sets the share of a
//     typical toy that the ribbon node's worker answers ScaleFor with, the face's size
//     taken back out, and the side of the ribbon's plane on the ground. A statue's ribbon
//     stays at the default share, and the plane's drop under its origin is the same at
//     every setting. It moves neither the ground graphic, the face nor any held scale.
//
// The settings are changed in memory only and put back, never saved. A Tunable keeps its
// value private, so the check writes the field: float.MinValue is the Tunable's "unset",
// which reads as the default.
public static class Probe_Size
{
    private const float Unset = float.MinValue;
    private const float Close = 0.001f;

    // The held rows' ages, in the order of Rows, and the stage each row's holder is
    // generated at. A generated child is of any age from three to twelve, so the two
    // child rows' holders are then given an age either side of nine.
    private static readonly string[] Stages = { "Adult", "Preteen", "Child", "Baby" };
    private static readonly DevelopmentalStage[] Generated =
        { DevelopmentalStage.Adult, DevelopmentalStage.Child, DevelopmentalStage.Child, DevelopmentalStage.Baby };
    private const int PreteenRow = 1;
    private const int ChildRow = 2;
    private const float PreteenYears = 10.5f;
    private const float ChildYears = 5.5f;

    private static readonly float[] HeldSettings = { 20f, 80f };
    private static readonly float[] GroundSettings = { 0.5f, 1.5f };
    private static readonly float[] RibbonSettings = { Unset, 30f, 60f };

    private static readonly AccessTools.FieldRef<Tunable, float> Value =
        AccessTools.FieldRefAccess<Tunable, float>("value");

    private static Tunable[] Rows(PlushToysSettings settings) =>
        new[] { settings.heldToySizeAdult, settings.heldToySizePreteen, settings.heldToySizeChild, settings.heldToySizeBaby };

    public static string Check()
    {
        var problems = new List<string>();
        var notes = new List<string>();
        PlushToysSettings settings = PlushToysMod.Settings;
        Tunable[] rows = Rows(settings);
        var wasHeld = new float[rows.Length];
        for (int i = 0; i < rows.Length; i++)
            wasHeld[i] = Value(rows[i]);
        float wasGround = Value(settings.groundToySize);
        float wasRibbon = Value(settings.ribbonSize);
        var holders = new Pawn[Stages.Length];
        var toys = new PlushToy[Stages.Length];
        try
        {
            for (int i = 0; i < Stages.Length; i++)
            {
                holders[i] = ToyLineup.MakePawn(Generated[i], false);
                if (i == PreteenRow || i == ChildRow)
                    holders[i].ageTracker.AgeBiologicalTicks = (long)((i == PreteenRow ? PreteenYears : ChildYears) * GenDate.TicksPerYear);
                toys[i] = ToyLineup.GiveToy(holders[i], ToyLineup.LookOf("Husky"));
            }
            for (int i = 0; i < Stages.Length; i++)
            {
                if (holders[i].IsOlderChild() != (i == PreteenRow))
                    problems.Add($"the {Stages[i]} holder is {(i == PreteenRow ? "not " : "")}an older child");
            }
            PlushToy toy = toys[0];

            Set(settings, holders, -1, Unset, Unset);
            Vector2 face = toy.HandGraphic.drawSize;
            Vector2 ground = toy.Graphic.drawSize;
            notes.Add($"at the defaults: face {face}, ground {ground}");
            if (!Same(ground, face))
                problems.Add("at the default the ground graphic is not the face's size");
            for (int i = 0; i < Stages.Length; i++)
            {
                float share = rows[i].DefaultValue / 100f;
                notes.Add($"{Stages[i]} at {rows[i].DefaultValue}%: held scale {HeldScale(holders[i], statue: false)}");
                CheckHeld(problems, $"at the defaults, {Stages[i]}", holders[i], toys[i], share, share);
            }

            foreach (float cells in GroundSettings)
            {
                float factor = cells / ToyGraphics.GroundSize;
                Set(settings, holders, -1, Unset, cells);
                notes.Add($"ground {cells} cells: graphic {toy.Graphic.drawSize}, DrawSize {toy.DrawSize}");
                if (!(toy.Graphic is Graphic_ToyOnGround))
                    problems.Add($"ground {cells}: the toy's graphic is a {toy.Graphic.GetType().Name}");
                if (!Same(toy.Graphic.drawSize, face * factor) || !Same(toy.DrawSize, face * factor))
                    problems.Add($"ground {cells}: the ground graphic is not {factor} of the face's size");
                if (!Same(toy.HandGraphic.drawSize, face))
                    problems.Add($"ground {cells}: the face changed size");
                for (int i = 0; i < Stages.Length; i++)
                {
                    float share = rows[i].DefaultValue / 100f;
                    CheckHeld(problems, $"ground {cells}, {Stages[i]}", holders[i], toys[i], share, share);
                }
            }

            for (int row = 0; row < rows.Length; row++)
            {
                foreach (float percent in HeldSettings)
                {
                    Set(settings, holders, row, percent, Unset);
                    notes.Add($"{Stages[row]} row {percent}%: held scale {HeldScale(holders[row], statue: false)}");
                    for (int i = 0; i < Stages.Length; i++)
                    {
                        float byDefault = rows[i].DefaultValue / 100f;
                        CheckHeld(problems, $"{Stages[row]} row {percent}%, {Stages[i]}", holders[i], toys[i],
                            i == row ? percent / 100f : byDefault, byDefault);
                    }
                    if (!Same(toy.Graphic.drawSize, ground) || !Same(toy.HandGraphic.drawSize, face))
                        problems.Add($"{Stages[row]} row {percent}%: the ground graphic or the face changed size");
                }
            }

            float ribbonByDefault = settings.ribbonSize.DefaultValue / 100f;
            foreach (float percent in RibbonSettings)
            {
                Set(settings, holders, -1, Unset, Unset, percent);
                float share = percent == Unset ? ribbonByDefault : percent / 100f;
                string what = $"ribbon {(percent == Unset ? settings.ribbonSize.DefaultValue : percent)}%";
                Bounds plane = ToyRibbon.GroundMesh(1f).bounds;
                notes.Add($"{what}: ground plane {plane.size}, middle {plane.center}");
                if (!Same(new Vector2(plane.size.x, plane.size.z), Vector2.one * (share * ToyGraphics.GroundSize)))
                    problems.Add($"{what}: the ground plane's side is not that share of a typical toy's");
                if (Mathf.Abs(plane.center.z + ToyRibbon.Drop * ToyGraphics.GroundSize) >= Close)
                    problems.Add($"{what}: the ground plane's drop moved");
                if (!Same(toy.Graphic.drawSize, ground) || !Same(toy.HandGraphic.drawSize, face))
                    problems.Add($"{what}: the ground graphic or the face changed size");
                for (int i = 0; i < Stages.Length; i++)
                {
                    float byDefault = rows[i].DefaultValue / 100f;
                    CheckHeld(problems, $"{what}, {Stages[i]}", holders[i], toys[i], byDefault, byDefault);
                    CheckRibbon(problems, $"{what}, {Stages[i]}", holders[i], toys[i], share, ribbonByDefault);
                }
            }
        }
        finally
        {
            for (int i = 0; i < rows.Length; i++)
                Value(rows[i]) = wasHeld[i];
            Value(settings.groundToySize) = wasGround;
            Value(settings.ribbonSize) = wasRibbon;
            settings.Apply();
            foreach (PlushToy made in toys)
                made?.Destroy();
        }
        return (problems.Count == 0 ? "PASS " : "FAIL ") + string.Join("; ", notes)
            + (problems.Count > 0 ? "; problems: " + string.Join("; ", problems) : "");
    }

    // What closing the settings window does after the sliders are moved: the held row at
    // index row is given held and the other held rows are unset (no row at -1), the ground
    // row is given ground and the ribbon row is given ribbon.
    private static void Set(PlushToysSettings settings, Pawn[] holders, int row, float held, float ground,
        float ribbon = Unset)
    {
        Tunable[] rows = Rows(settings);
        for (int i = 0; i < rows.Length; i++)
            Value(rows[i]) = i == row ? held : Unset;
        Value(settings.groundToySize) = ground;
        Value(settings.ribbonSize) = ribbon;
        settings.Apply();
        foreach (Pawn holder in holders)
            holder.Drawer.renderer.EnsureGraphicsInitialized();
    }

    // A holder's toy is drawn at its face's size against ToyGraphics.GroundSize times the
    // share: onPawn for the holder itself, onStatue for a statue's draw of it.
    private static void CheckHeld(List<string> problems, string what, Pawn holder, PlushToy toy, float onPawn, float onStatue)
    {
        Vector2 face = toy.HandGraphic.drawSize / ToyGraphics.GroundSize;
        Vector3 pawn = HeldScale(holder, statue: false);
        Vector3 statue = HeldScale(holder, statue: true);
        if (!Same(new Vector2(pawn.x, pawn.z), face * onPawn))
            problems.Add($"{what}: the held scale {pawn} is not {onPawn} of the body mesh");
        if (!Same(new Vector2(statue.x, statue.z), face * onStatue))
            problems.Add($"{what}: a statue's scale {statue} is not {onStatue} of the body mesh");
    }

    // The ribbon node's own scale takes the face's size back out and puts the share of a
    // typical toy's in: onPawn for the holder itself, onStatue for a statue's draw of it.
    private static void CheckRibbon(List<string> problems, string what, Pawn holder, PlushToy toy, float onPawn, float onStatue)
    {
        PawnRenderNode toyNode = VisualProbe.FindHeldToyNode(holder.Drawer.renderer.renderTree.rootNode);
        if (toyNode?.children == null || toyNode.children.Length != 1 || toyNode.children[0] is not PawnRenderNode_ToyRibbon node)
        {
            problems.Add($"{what}: the held-toy node has no single ribbon node under it");
            return;
        }
        Vector2 face = toy.HandGraphic.drawSize;
        var typical = new Vector2(ToyGraphics.GroundSize / face.x, ToyGraphics.GroundSize / face.y);
        Vector3 pawn = node.Worker.ScaleFor(node, Parms(holder, statue: false));
        Vector3 statue = node.Worker.ScaleFor(node, Parms(holder, statue: true));
        if (!Same(new Vector2(pawn.x, pawn.z), typical * onPawn))
            problems.Add($"{what}: the ribbon's scale {pawn} is not {onPawn} of a typical toy");
        if (!Same(new Vector2(statue.x, statue.z), typical * onStatue))
            problems.Add($"{what}: a statue's ribbon scale {statue} is not {onStatue} of a typical toy");
    }

    private static Vector3 HeldScale(Pawn holder, bool statue)
    {
        PawnRenderNode node = VisualProbe.FindHeldToyNode(holder.Drawer.renderer.renderTree.rootNode);
        return node.Worker.ScaleFor(node, Parms(holder, statue));
    }

    private static PawnDrawParms Parms(Pawn holder, bool statue) =>
        new PawnDrawParms
        {
            pawn = holder,
            facing = Rot4.South,
            rotDrawMode = RotDrawMode.Fresh,
            tint = Color.white,
            flags = statue ? PawnRenderFlags.Statue : PawnRenderFlags.None,
        };

    private static bool Same(Vector2 a, Vector2 b) => Mathf.Abs(a.x - b.x) < Close && Mathf.Abs(a.y - b.y) < Close;
}
#endif

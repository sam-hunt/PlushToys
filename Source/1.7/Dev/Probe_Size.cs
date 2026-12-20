#if PLT_VISUAL_PROBE
using System.Collections.Generic;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;

namespace PlushToys;

// Probe check for the two size settings ("Size of held toys", "Size of toys not being held").
// Compiled only with -p:VisualProbe=true; VisualProbe calls it and logs the verdict. It places
// nothing on the map: the toy and the holder are its own and never drawn, as Probe_Ribbon's are.
//
// What Check proves, at each of a smaller and a larger setting:
//   - The ground setting scales the toy's ground graphic and its DrawSize, and leaves the
//     face (the hand's graphic, which the icons and Probe_Fit also read) as it was.
//   - The held setting scales what the held-toy node's worker answers ScaleFor with on a
//     pawn, and not for a statue's draw.
//   - Neither setting moves the other's size.
//
// The settings are changed in memory only and put back, never saved. A Tunable keeps its
// value private, so the check writes the field: -1 is the Tunable's "unset", which reads as
// the default.
public static class Probe_Size
{
    private const float Unset = -1f;
    private const float Close = 0.001f;

    private static readonly float[] Settings = { 50f, 150f };

    private static readonly AccessTools.FieldRef<Tunable, float> Value =
        AccessTools.FieldRefAccess<Tunable, float>("value");

    public static string Check()
    {
        var problems = new List<string>();
        var notes = new List<string>();
        PlushToysSettings settings = PlushToysMod.Settings;
        float wasHeld = Value(settings.heldToySize);
        float wasGround = Value(settings.groundToySize);
        Pawn holder = ToyLineup.MakePawn(DevelopmentalStage.Adult, false);
        PlushToy toy = ToyLineup.GiveToy(holder, ToyLineup.LookOf("Husky"));
        try
        {
            Set(settings, Unset, Unset);
            holder.Drawer.renderer.EnsureGraphicsInitialized();
            Vector2 face = toy.HandGraphic.drawSize;
            Vector2 ground = toy.Graphic.drawSize;
            Vector3 held = HeldScale(holder, statue: false);
            Vector3 statue = HeldScale(holder, statue: true);
            notes.Add($"at the defaults: face {face}, ground {ground}, held scale {held}, statue scale {statue}");
            if (!Same(ground, face))
                problems.Add("at the default the ground graphic is not the face's size");

            foreach (float percent in Settings)
            {
                float factor = percent / 100f;

                Set(settings, Unset, percent);
                holder.Drawer.renderer.EnsureGraphicsInitialized();
                notes.Add($"ground {percent}%: graphic {toy.Graphic.drawSize}, DrawSize {toy.DrawSize}");
                if (!(toy.Graphic is Graphic_ToyOnGround))
                    problems.Add($"ground {percent}%: the toy's graphic is a {toy.Graphic.GetType().Name}");
                if (!Same(toy.Graphic.drawSize, ground * factor) || !Same(toy.DrawSize, ground * factor))
                    problems.Add($"ground {percent}%: the ground graphic is not {factor} of its default size");
                if (!Same(toy.HandGraphic.drawSize, face))
                    problems.Add($"ground {percent}%: the face changed size");
                if (!Same(HeldScale(holder, statue: false), held))
                    problems.Add($"ground {percent}%: the held scale moved");

                Set(settings, percent, Unset);
                holder.Drawer.renderer.EnsureGraphicsInitialized();
                Vector3 scaled = HeldScale(holder, statue: false);
                notes.Add($"held {percent}%: scale {scaled}, statue {HeldScale(holder, statue: true)}");
                if (!Same(new Vector2(scaled.x, scaled.z), new Vector2(held.x, held.z) * factor))
                    problems.Add($"held {percent}%: the held scale is not {factor} of its default");
                if (!Same(HeldScale(holder, statue: true), statue))
                    problems.Add($"held {percent}%: a statue's scale moved");
                if (!Same(toy.Graphic.drawSize, ground) || !Same(toy.HandGraphic.drawSize, face))
                    problems.Add($"held {percent}%: the ground graphic or the face changed size");
            }
        }
        finally
        {
            Value(settings.heldToySize) = wasHeld;
            Value(settings.groundToySize) = wasGround;
            settings.Apply();
            toy.Destroy();
        }
        return (problems.Count == 0 ? "PASS " : "FAIL ") + string.Join("; ", notes)
            + (problems.Count > 0 ? "; problems: " + string.Join("; ", problems) : "");
    }

    // What closing the settings window does after the two sliders are moved.
    private static void Set(PlushToysSettings settings, float held, float ground)
    {
        Value(settings.heldToySize) = held;
        Value(settings.groundToySize) = ground;
        settings.Apply();
    }

    private static Vector3 HeldScale(Pawn holder, bool statue)
    {
        PawnRenderNode node = VisualProbe.FindHeldToyNode(holder.Drawer.renderer.renderTree.rootNode);
        var parms = new PawnDrawParms
        {
            pawn = holder,
            facing = Rot4.South,
            rotDrawMode = RotDrawMode.Fresh,
            tint = Color.white,
            flags = statue ? PawnRenderFlags.Statue : PawnRenderFlags.None,
        };
        return node.Worker.ScaleFor(node, parms);
    }

    private static bool Same(Vector2 a, Vector2 b) => Mathf.Abs(a.x - b.x) < Close && Mathf.Abs(a.y - b.y) < Close;

    private static bool Same(Vector3 a, Vector3 b) =>
        Mathf.Abs(a.x - b.x) < Close && Mathf.Abs(a.y - b.y) < Close && Mathf.Abs(a.z - b.z) < Close;
}
#endif

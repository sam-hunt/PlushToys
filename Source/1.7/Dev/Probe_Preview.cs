#if PLT_VISUAL_PROBE
using System.Collections;
using System.Collections.Generic;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;

namespace PlushToys;

// Probe checks for the held toy previews in the settings window's Display
// section (HeldToyPreview). Compiled only with -p:VisualProbe=true; VisualProbe calls them
// while its settings window is open and logs the verdicts. The tiles themselves are seen
// in the settings shots (PLT_probe_settings, PLT_probe_settings_held_off and
// PLT_probe_settings_sizes, which SetSizes frames: every held size and the size of toys
// not being held at their largest). The last tile, the toy that is not being held, is no
// pawn and has nothing to check that the shots do not show: it stays in the second shot
// and is at its largest in the third.
//
// What Check proves, of the tiles the open window has drawn:
//   - There is one for the old adult, and with Biotech one each before it for the baby,
//     the child and the preteen, youngest first, each holding a husky toy with the
//     lavender ribbon. The preteen is the one holder past its first child stage.
//   - Each has a texture of its own that has been rendered into.
//   - Each holder's held-toy node draws the toy's face with its toy shader material, the
//     one that brings the outline up to the weight every toy carries (ToyGraphics), as a
//     holder on the map does. The verdict names the shader and the ink it adds.
//   - With "Show held toys" on, each holder's render tree holds a draw request for the
//     held-toy node; with it off, none does. The request list is rebuilt by the render the
//     tile makes after the setting changes, so this is also the proof that a tile follows
//     the window's rows.
//
// The preview keeps its tiles private, so the check reads them by reflection, as it reads
// a Tunable's value (Probe_Size).
public static class Probe_Preview
{
    private const float Unset = float.MinValue;

    private static readonly int InkId = Shader.PropertyToID("_PLT_Ink");

    private static readonly AccessTools.FieldRef<Tunable, float> Value =
        AccessTools.FieldRefAccess<Tunable, float>("value");

    public static string Check(bool shown, System.Func<Pawn, bool> heldToyRequested)
    {
        var problems = new List<string>();
        if (AccessTools.Field(typeof(HeldToyPreview), "tiles").GetValue(null) is not IList tiles)
            return "FAIL no tiles were built";
        var stages = new List<string>();
        var shaders = new List<string>();
        foreach (object tile in tiles)
        {
            var pawn = (Pawn)AccessTools.Field(tile.GetType(), "pawn").GetValue(tile);
            var texture = (RenderTexture)AccessTools.Field(tile.GetType(), "texture").GetValue(tile);
            string stage = pawn.IsOlderChild() ? "Preteen" : pawn.DevelopmentalStage.ToString();
            stages.Add(stage);
            if (texture == null || !texture.IsCreated())
                problems.Add($"the {stage} tile has no rendered texture");
            PlushToy toy = pawn.HeldToy();
            if (toy == null)
                problems.Add($"the {stage} holds no toy");
            else
            {
                if (toy.Kind?.defName != "Husky")
                    problems.Add($"the {stage}'s toy is a {toy.Kind?.defName ?? "blank"}");
                if (toy.RibbonColor != ToyRibbon.Lavender)
                    problems.Add($"the {stage}'s ribbon is {toy.RibbonColor}");
            }
            PawnRenderNode node = VisualProbe.FindHeldToyNode(pawn.Drawer.renderer.renderTree.rootNode);
            if (node?.PrimaryGraphic is not Graphic_ToyFace face)
                problems.Add($"the {stage}'s held-toy node has no toy face");
            else if (face.ToyMat == null || face.NodeGetMat(default) != face.ToyMat)
                problems.Add($"the {stage}'s toy is drawn without a toy shader ({face.NodeGetMat(default).shader.name})");
            else
                shaders.Add($"{stage} {face.ToyMat.shader.name} ink {face.ToyMat.GetVector(InkId).x:0.0000}");
            if (heldToyRequested(pawn) != shown)
                problems.Add($"the {stage}'s toy is {(shown ? "not drawn" : "drawn")}");
            if (pawn.Spawned || pawn.Faction != null)
                problems.Add($"the {stage} is spawned or has a faction");
        }
        string expected = ModsConfig.BiotechActive ? "Baby, Child, Preteen, Adult" : "Adult";
        if (string.Join(", ", stages) != expected)
            problems.Add("the tiles are " + string.Join(", ", stages));
        string summary = $"{stages.Count} tile(s), toys {(shown ? "drawn" : "hidden")}; {string.Join(", ", shaders)}";
        return problems.Count == 0 ? "PASS " + summary : "FAIL " + string.Join("; ", problems);
    }

    // Sets every held size and the size of toys not being held to its largest, or back to
    // its default. In memory only.
    public static void SetSizes(bool largest)
    {
        PlushToysSettings settings = PlushToysMod.Settings;
        foreach (Tunable row in new[] { settings.heldToySizeAdult, settings.heldToySizePreteen,
            settings.heldToySizeChild, settings.heldToySizeBaby })
            Value(row) = largest ? 80f : Unset;
        Value(settings.groundToySize) = largest ? 1.5f : Unset;
    }
}
#endif

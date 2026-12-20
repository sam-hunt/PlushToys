#if PLT_VISUAL_PROBE
using System.Collections;
using System.Collections.Generic;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;

namespace PlushToys;

// Probe checks for the held toy previews at the foot of the settings window's Display
// section (HeldToyPreview). Compiled only with -p:VisualProbe=true; VisualProbe calls them
// while its settings window is open and logs the verdicts. The tiles themselves are seen
// in the settings shots (PLT_probe_settings, PLT_probe_settings_held_off and
// PLT_probe_settings_sizes, which SetSizes frames: every held size at its largest).
//
// What Check proves, of the tiles the open window has drawn:
//   - There is one for the old adult, and with Biotech one each side of it for the child
//     and the baby, in that order, each holding a husky toy with the lavender ribbon.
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
    private const float Unset = -1f;

    private static readonly int InkId = Shader.PropertyToID("_PLT_Ink");

    private static readonly AccessTools.FieldRef<Tunable, float> Value =
        AccessTools.FieldRefAccess<Tunable, float>("value");

    public static string Check(bool shown, System.Func<Pawn, bool> heldToyRequested)
    {
        var problems = new List<string>();
        if (AccessTools.Field(typeof(HeldToyPreview), "tiles").GetValue(null) is not IList tiles)
            return "FAIL no tiles were built";
        var stages = new List<DevelopmentalStage>();
        var shaders = new List<string>();
        foreach (object tile in tiles)
        {
            var pawn = (Pawn)AccessTools.Field(tile.GetType(), "pawn").GetValue(tile);
            var texture = (RenderTexture)AccessTools.Field(tile.GetType(), "texture").GetValue(tile);
            DevelopmentalStage stage = pawn.DevelopmentalStage;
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
            PawnRenderNode node = HeldToyNode(pawn.Drawer.renderer.renderTree.rootNode);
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
        DevelopmentalStage[] expected = ModsConfig.BiotechActive
            ? new[] { DevelopmentalStage.Child, DevelopmentalStage.Adult, DevelopmentalStage.Baby }
            : new[] { DevelopmentalStage.Adult };
        if (!stages.SequenceEqualTo(expected))
            problems.Add("the tiles are " + string.Join(", ", stages));
        string summary = $"{stages.Count} tile(s), toys {(shown ? "drawn" : "hidden")}; {string.Join(", ", shaders)}";
        return problems.Count == 0 ? "PASS " + summary : "FAIL " + string.Join("; ", problems);
    }

    private static PawnRenderNode HeldToyNode(PawnRenderNode node)
    {
        if (node == null || node is PawnRenderNode_HeldToy)
            return node;
        if (node.children != null)
        {
            foreach (PawnRenderNode child in node.children)
            {
                PawnRenderNode found = HeldToyNode(child);
                if (found != null)
                    return found;
            }
        }
        return null;
    }

    // Sets every held size to its largest, or back to its default. In memory only.
    public static void SetSizes(bool largest)
    {
        PlushToysSettings settings = PlushToysMod.Settings;
        foreach (Tunable row in new[] { settings.heldToySizeAdult, settings.heldToySizeChild, settings.heldToySizeBaby })
            Value(row) = largest ? 80f : Unset;
    }

    private static bool SequenceEqualTo(this List<DevelopmentalStage> a, DevelopmentalStage[] b)
    {
        if (a.Count != b.Length)
            return false;
        for (int i = 0; i < b.Length; i++)
        {
            if (a[i] != b[i])
                return false;
        }
        return true;
    }
}
#endif

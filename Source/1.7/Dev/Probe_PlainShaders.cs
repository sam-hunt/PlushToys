#if PLT_VISUAL_PROBE
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Reflection;
using UnityEngine;
using Verse;

namespace PlushToys;

// Probe checks for the two ways a toy ends up drawn without a toy shader: the startup check
// that finds a toy shader the game cannot draw with (ToyShaders), and the "Use plain
// shaders" setting (ToyGraphics.PlainShaders). Compiled only with -p:VisualProbe=true;
// VisualProbe calls them once a map exists and logs the verdicts. They place nothing on the
// map; PLT_probe_sizes_plain shows the setting on the size ladder.
//
// What they prove:
//   - The game registers and compiles all three toy shaders, as the startup check found.
//   - The game's compiler reports a source that is not GLSL, which is the call the startup
//     check rests on, and the report reaches ToyShaders as a fault.
//   - A toy shader marked as broken is left out of the faces built after it (they draw
//     with their animal's own material) and out of the ribbon, and comes back once it is
//     marked as working. The mark is set by reflection: no shipped code breaks a shader.
//   - With the setting on, a look has a plain face of its own, drawn with the animal's
//     material on every draw path and sized as the toy face is, the toy face a node may
//     still hold is untouched, and the ribbon is under Cutout; with it off again the toy
//     face and the toy shader are back.
//   - Once the setting is applied, no toy on the map, no holder's node and no statue's has
//     a toy material left, and no ribbon node is under the toy shader.
public static class Probe_PlainShaders
{
    // Not GLSL, and under a name no shader has, so nothing of it is kept in the game's cache.
    private const string BrokenSource = "#version 450\nlayout(location = 0) out vec4 outColor;\nvoid main() { outColor = PLT_probe_no_such_function(); }\n";
    private const string BrokenName = "Mesh.PLT_ProbeBroken.frag";

    private static readonly FieldInfo Unusable = typeof(ToyShaders).GetField("unusable", BindingFlags.NonPublic | BindingFlags.Static);

    // The startup check, on the real shaders and on a broken one. The time is of a second
    // run, which the game's cache answers; a first run compiles.
    public static string CheckStartup()
    {
        var problems = new List<string>();
        foreach (string defName in ToyShaders.All)
        {
            if (!ToyShaders.Usable(defName))
                problems.Add($"{defName} failed the startup check");
        }

        Stopwatch watch = Stopwatch.StartNew();
        ToyShaders.Check();
        watch.Stop();

        string fault = ToyShaders.CompileFault(BrokenSource, BrokenName);
        if (fault == null)
            problems.Add("a broken source compiled");
        string firstLine = (fault ?? "none").Split('\n')[0].Trim();

        return (problems.Count == 0 ? "PASS " : "FAIL ")
            + $"{ToyShaders.All.Count} toy shaders usable, checked again in {watch.Elapsed.TotalMilliseconds:0.0} ms, "
            + $"broken source reported as: {firstLine}"
            + (problems.Count == 0 ? "" : "; " + string.Join("; ", problems));
    }

    // A toy shader marked as broken, then as working again. Faces are dropped and built
    // afresh on each side, as VisualProbe's DropToyArt does between its stages; the caller
    // follows with it and an Apply, which redraws whatever held a material destroyed here.
    public static string CheckBroken()
    {
        if (Unusable?.GetValue(null) is not HashSet<string> unusable)
            return "FAIL ToyShaders.unusable not found";
        ToyLook look = LookUnder(ToyShaders.Cutout);
        if (!look.IsValid)
            return "FAIL no look draws under " + ToyShaders.Cutout;

        var problems = new List<string>();
        unusable.Add(ToyShaders.Cutout);
        try
        {
            ToyGraphics.Invalidate();
            Graphic_ToyFace face = ToyGraphics.FaceFor(look);
            if (face == null)
                problems.Add("no face while broken");
            else if (face.ToyMat != null || face.WorldMat != face.MatSingle)
                problems.Add("a face built while broken has a toy material");
            if (ToyRibbon.GraphicFor(Color.white).Shader != ShaderDatabase.Cutout)
                problems.Add("the ribbon is not under Cutout while broken");
            Graphic_ToyFace other = ToyGraphics.FaceFor(LookUnder(ToyShaders.CutoutComplex));
            if (other != null && other.ToyMat == null)
                problems.Add("a face of another toy shader lost its toy material");
        }
        finally
        {
            unusable.Remove(ToyShaders.Cutout);
            ToyGraphics.Invalidate();
        }
        Graphic_ToyFace back = ToyGraphics.FaceFor(look);
        if (back == null || back.ToyMat == null || back.ToyMat.shader != ToyGraphics.ToyShader(ToyShaders.Cutout))
            problems.Add("the face has no toy material once the shader works again");
        return (problems.Count == 0 ? "PASS " : "FAIL ") + $"tried on {look.kind.defName}"
            + (problems.Count == 0 ? "" : "; " + string.Join("; ", problems));
    }

    // The setting, on one look of each toy shader: the look's plain face is another face
    // with the animal's material alone, and the face a node may still hold is left as it
    // was. Leaves the setting as it found it.
    public static string CheckSetting()
    {
        var problems = new List<string>();
        var tried = new List<string>();
        bool before = PlushToysMod.Settings.plainShaders;
        try
        {
            foreach (string defName in ToyShaders.All)
            {
                PlushToysMod.Settings.plainShaders = false;
                ToyLook look = LookUnder(defName);
                Graphic_ToyFace face = look.IsValid ? ToyGraphics.FaceFor(look) : null;
                if (face == null)
                {
                    problems.Add($"no look draws under {defName}");
                    continue;
                }
                string name = look.kind.defName;
                tried.Add($"{name} ({defName})");
                Material toyMat = face.ToyMat;
                Material own = face.MatSingle;

                PlushToysMod.Settings.plainShaders = true;
                Graphic_ToyFace plain = ToyGraphics.FaceFor(look);
                if (plain == null || plain == face)
                    problems.Add($"{name} has no plain face of its own");
                else
                {
                    if (plain.ToyMat != null)
                        problems.Add($"{name}'s plain face has a toy material");
                    if (plain.WorldMat != own || plain.NodeGetMat(default) != own || plain.MatSingleFor(null) != own || plain.MatSingle != own)
                        problems.Add($"{name}'s plain face is not drawn with its animal's material");
                    if (plain.drawSize != face.drawSize || plain.fit != face.fit || plain.mirrored != face.mirrored)
                        problems.Add($"{name}'s plain face is not sized as its toy face is");
                    if (ToyGraphics.FaceFor(look) != plain)
                        problems.Add($"{name}'s plain face is built again on every call");
                }
                if (face.ToyMat != toyMat || face.WorldMat != toyMat || face.NodeGetMat(default) != toyMat)
                    problems.Add($"{name}'s toy face changed under the setting");

                PlushToysMod.Settings.plainShaders = false;
                if (ToyGraphics.FaceFor(look) != face)
                    problems.Add($"{name} does not get its toy face back");
            }

            PlushToysMod.Settings.plainShaders = true;
            if (ToyRibbon.GraphicFor(Color.white).Shader != ShaderDatabase.Cutout)
                problems.Add("the ribbon is not under Cutout while the setting is on");
            PlushToysMod.Settings.plainShaders = false;
            if (ToyRibbon.GraphicFor(Color.white).Shader != ToyGraphics.ToyShader(ToyShaders.Cutout))
                problems.Add("the ribbon is not under the toy shader while the setting is off");
        }
        finally
        {
            PlushToysMod.Settings.plainShaders = before;
        }
        return (problems.Count == 0 ? "PASS " : "FAIL ") + "tried on " + string.Join(", ", tried)
            + (problems.Count == 0 ? "" : "; " + string.Join("; ", problems));
    }

    // What the world draws with the setting on and applied: every toy on a map, held or
    // not, and every statue's toy, by the graphic its node or the thing itself holds.
    public static string CheckApplied(Map map, IEnumerable<Pawn> statuePawns)
    {
        var problems = new List<string>();
        int loose = 0, held = 0, statues = 0;
        foreach (Thing thing in map.listerThings.ThingsOfDef(PLT_DefOf.PLT_PlushToy))
        {
            if (thing is not PlushToy toy)
                continue;
            loose++;
            if (toy.HandGraphic is Graphic_ToyFace face && face.ToyMat != null)
                problems.Add($"{toy.ThingID} on the map still has a toy material");
        }
        foreach (Pawn pawn in map.mapPawns.AllPawnsSpawned.Concat(statuePawns))
        {
            PawnRenderTree tree = pawn.Drawer?.renderer?.renderTree;
            if (tree?.rootNode == null || pawn.HeldToy() == null && !statuePawns.Contains(pawn))
                continue;
            foreach (PawnRenderNode node in Nodes(tree.rootNode))
            {
                if (node is PawnRenderNode_HeldToy && node.PrimaryGraphic is Graphic_ToyFace nodeFace)
                {
                    if (statuePawns.Contains(pawn))
                        statues++;
                    else
                        held++;
                    if (nodeFace.ToyMat != null)
                        problems.Add($"{pawn.LabelShort}'s held toy node still has a toy material");
                }
                else if (node is PawnRenderNode_ToyRibbon && node.PrimaryGraphic != null
                    && node.PrimaryGraphic.Shader != ShaderDatabase.Cutout)
                    problems.Add($"{pawn.LabelShort}'s ribbon node is under {node.PrimaryGraphic.Shader.name}");
            }
        }
        if (loose == 0 || held == 0)
            problems.Add("nothing to look at");
        return (problems.Count == 0 ? "PASS " : "FAIL ") + $"{loose} toy(s) on the map, {held} held toy node(s), {statues} statue toy node(s)"
            + (problems.Count == 0 ? "" : "; " + string.Join("; ", problems.Take(8)));
    }

    private static IEnumerable<PawnRenderNode> Nodes(PawnRenderNode node)
    {
        yield return node;
        if (node.children == null)
            yield break;
        foreach (PawnRenderNode child in node.children)
        {
            foreach (PawnRenderNode inner in Nodes(child))
                yield return inner;
        }
    }

    // The first look of the pool whose toy material is under the named toy shader.
    private static ToyLook LookUnder(string defName)
    {
        Shader shader = ToyGraphics.ToyShader(defName);
        return ToyPool.AllLooks.FirstOrDefault(look =>
        {
            Graphic_ToyFace face = ToyGraphics.FaceFor(look);
            return face != null && face.ToyMat != null && face.ToyMat.shader == shader;
        });
    }
}
#endif

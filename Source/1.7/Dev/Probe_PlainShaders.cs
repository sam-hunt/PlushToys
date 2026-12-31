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
//   - With one toy shader marked as broken, a look of every toy shader gets its plain
//     face and the ribbon Cutout, whatever the setting says, and all are back once the
//     mark is gone. The mark is set by reflection: no shipped code breaks a shader.
//   - The settings window's held toy tiles take the plain faces with the click, and its
//     row is ticked and locked while a toy shader is broken (PLT_probe_settings_plain,
//     PLT_probe_settings_forced, the second scrolled to the row).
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

    private static readonly FieldInfo Broken = typeof(ToyShaders).GetField("broken", BindingFlags.NonPublic | BindingFlags.Static);

    // The startup check, on the real shaders and on a broken one. The time is of a second
    // run, which the game's cache answers; a first run compiles.
    public static string CheckStartup()
    {
        var problems = new List<string>();
        if (ToyShaders.AnyBroken)
            problems.Add("a toy shader failed the startup check");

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

    // Marks a toy shader as broken, or all of them as working again, as the startup check
    // would. By reflection: no shipped code breaks a shader. False when the mark is not found.
    public static bool SetBroken(bool on)
    {
        if (Broken?.GetValue(null) is not HashSet<string> broken)
            return false;
        if (on)
            broken.Add(ToyShaders.CutoutSkin);
        else
            broken.Clear();
        return true;
    }

    // One toy shader marked as broken, with the setting off: a look of every toy shader gets
    // its plain face and the ribbon Cutout, and all are back once the mark is gone.
    public static string CheckBroken()
    {
        var problems = new List<string>();
        var looks = ToyShaders.All.Select(LookUnder).Where(look => look.IsValid).ToList();
        if (looks.Count != ToyShaders.All.Count)
            return "FAIL not every toy shader has a look";
        bool before = PlushToysMod.Settings.plainShaders;
        PlushToysMod.Settings.plainShaders = false;
        if (!SetBroken(true))
            return "FAIL ToyShaders.broken not found";
        try
        {
            if (!ToyShaders.AnyBroken || !ToyGraphics.PlainShaders)
                problems.Add("a broken toy shader does not have toys drawn plain");
            foreach (ToyLook look in looks)
            {
                Graphic_ToyFace face = ToyGraphics.FaceFor(look);
                if (face == null || face.ToyMat != null || face.WorldMat != face.MatSingle)
                    problems.Add($"{look.Source.defName} has a toy material while a toy shader is broken");
            }
            if (ToyRibbon.GraphicFor(Color.white).Shader != ShaderDatabase.Cutout)
                problems.Add("the ribbon is not under Cutout while a toy shader is broken");
        }
        finally
        {
            SetBroken(false);
            PlushToysMod.Settings.plainShaders = before;
        }
        foreach (ToyLook look in looks)
        {
            if (ToyGraphics.FaceFor(look)?.ToyMat == null)
                problems.Add($"{look.Source.defName} has no toy material once the shaders work again");
        }
        return (problems.Count == 0 ? "PASS " : "FAIL ") + "tried on " + string.Join(", ", looks.Select(look => look.Source.defName))
            + (problems.Count == 0 ? "" : "; " + string.Join("; ", problems));
    }

    // The settings window's held toy tiles while toys are drawn plain: each holder's node
    // has taken the toy's plain face, which it does only when the tile is rendered again.
    public static string CheckPreview()
    {
        if (typeof(HeldToyPreview).GetField("tiles", BindingFlags.NonPublic | BindingFlags.Static)?.GetValue(null) is not System.Collections.IList tiles)
            return "FAIL no tiles were built";
        var problems = new List<string>();
        foreach (object tile in tiles)
        {
            var pawn = (Pawn)tile.GetType().GetField("pawn").GetValue(tile);
            PawnRenderNode node = VisualProbe.FindHeldToyNode(pawn.Drawer.renderer.renderTree.rootNode);
            if (node?.PrimaryGraphic is not Graphic_ToyFace face)
                problems.Add($"the {pawn.DevelopmentalStage} tile's node has no toy face");
            else if (face.ToyMat != null)
                problems.Add($"the {pawn.DevelopmentalStage} tile is still drawn with {face.ToyMat.shader.name}");
        }
        return (problems.Count == 0 ? "PASS " : "FAIL ") + $"{tiles.Count} tile(s), plain {ToyGraphics.PlainShaders}, "
            + $"setting {PlushToysMod.Settings.plainShaders}, a toy shader broken {ToyShaders.AnyBroken}"
            + (problems.Count == 0 ? "" : "; " + string.Join("; ", problems));
    }

    // Scrolls the settings window's list to its end, where the Compatibility section is.
    public static void ScrollSettingsToEnd()
    {
        const BindingFlags flags = BindingFlags.NonPublic | BindingFlags.Instance;
        FieldInfo height = typeof(PlushToysSettings).GetField("contentHeight", flags);
        FieldInfo scroll = typeof(PlushToysSettings).GetField("scrollPosition", flags);
        if (scroll == null)
            return;
        float y = height?.GetValue(PlushToysMod.Settings) is float h ? h : 10000f;
        scroll.SetValue(PlushToysMod.Settings, new Vector2(0f, y));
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
                string name = look.Source.defName;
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
                    Vector2 withRoom = plain.drawSize * face.room;
                    if (Mathf.Abs(withRoom.x - face.drawSize.x) > 0.0001f || Mathf.Abs(withRoom.y - face.drawSize.y) > 0.0001f
                        || plain.fit != face.fit || plain.room != 1f || plain.turn != face.turn || plain.mirrored != face.mirrored)
                        problems.Add($"{name}'s plain face is not sized as its toy face is without the room");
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

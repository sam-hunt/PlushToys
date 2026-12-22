#if PLT_VISUAL_PROBE
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using HarmonyLib;
using UnityEngine;
using Verse;

namespace PlushToys;

// GPU cost benchmark for the toy shaders (1.7/Shaders/PLT_Toy*.glsl) against the material the
// same art would otherwise be drawn with. Compiled only with -p:VisualProbe=true and run only
// when the game was started with -pltshadercost (Scripts/visual-probe.py --shader-cost);
// VisualProbe calls Step once a frame until it returns true.
//
// How: toys are drawn some number of times over (the layers), with each face's toy material
// and then with its own, and frame time is read off the wall clock. Two kinds of layer:
//   grid   a quad per cell in view at a ground toy's size, cycling through a few looks: toys
//          as a map has them, many draws of few pixels each
//   fill   one quad of one look stretched over the whole view: the same pixels in one draw
// The slope of frame time against layers is the cost of a layer, and the difference of the
// two materials' slopes is what the toy shader adds to it.
//
// Why layers: one layer is far below what makes the GPU the bottleneck, and wall-clock frame
// time only shows GPU cost while the GPU is the bottleneck. Why fill: a grid layer is a
// thousand draws, and enough of them to load the GPU cost more to submit than to shade, so
// the grid cases show the two materials costing the same and nothing of the shader. A fill
// layer shades as many pixels in one draw. Its art is magnified where a toy's is shrunk, so
// its texture reads are the cheaper of the two to serve; read it as a lower bound, close.
// Read a slope only from layer counts whose frame time stands clear of the baseline.
//
// Depth. A layer behind another's opaque art could be rejected by depth before it is shaded,
// and the fill cases would then read low. Three controls: the fill layers submitted nearest
// first (reversed), all at one altitude (flat), and the ghost cases, copies of the
// materials with an alpha under every shader's cut, so that each fragment does its texture
// reads and is then dropped, writing neither depth nor colour, and no layer can hide
// another. The ghosts leave out the masked look, whose tint only reaches the alpha where
// its mask is red. Where the ghost slope is no higher than the fill slope, depth hid
// nothing and the fill slope is the cost of a whole layer.
//
// The frame cap is asked off through Waylith.UnityCompat.UnityRuntime.Current.Screen.ApplyVSyncMode
// (1.7.5041 rev1065), reached by reflection so the mod references nothing of it. The frame
// time stays at the display's all the same while a frame is short, so the baseline shows
// the cap and only frames longer than it measure anything.
public static class Probe_ShaderCost
{
    private const int WarmUpFrames = 30;
    private const int MeasuredFrames = 90;

    // The warm-up frame of the one-layer toy case that is shot.
    private const int ShotFrame = 5;

    // A case whose warm-up frames average more than this is the last layer count run.
    private const double TooSlowMs = 250.0;

    private const float LayerStep = 0.001f;

    private sealed class Case
    {
        public string name;
        public int layers;
        public bool toy;
        public bool fill;
        public bool reversed;
        public bool flat;
        public bool ghost;
        public double? median;
    }

    private static readonly int[] GridLayers = { 1, 8, 32 };

    private static readonly int[] FillLayers = { 64, 128, 256, 512 };

    private static readonly int[] GhostLayers = { 128, 256, 512 };

    // The layer count of the reversed and flat controls.
    private const int ControlLayers = 256;

    // Under the alpha every shader here cuts at (PLT_EDGE_CUT in PLT_ToyInk.glsl is the lowest).
    private const float GhostAlpha = 0.02f;

    private static readonly List<Graphic_ToyFace> faces = new List<Graphic_ToyFace>();
    private static readonly List<string> lookNames = new List<string>();
    private static readonly List<(Vector3 position, int look)> quads = new List<(Vector3, int)>();
    private static readonly List<Case> cases = new List<Case>();

    // The ghost copies of the unmasked faces' materials: vanilla, toy. Destroyed in Restore.
    private static readonly List<(Graphic_ToyFace face, Material vanilla, Material toy)> ghosts =
        new List<(Graphic_ToyFace, Material, Material)>();
    private static readonly List<double> times = new List<double>();

    private static bool started;
    private static int current;
    private static int frame;
    private static long last;
    private static double warmUpTotal;
    private static int layerLimit = int.MaxValue;
    private static Vector3 cameraPosition;
    private static float cameraSize;
    private static Vector3 viewCentre;
    private static Vector2 viewSize;

    private static bool capLifted;
    private static int previousFrameRate;
    private static object screen;
    private static object previousVSync;

    public static bool Step()
    {
        if (!started)
        {
            started = true;
            SetUp();
            return false;
        }
        // Held every frame: the quads are placed for this view, and the player's mouse and
        // keys still move the camera while the probe runs.
        Find.CameraDriver.SetRootPosAndSize(cameraPosition, cameraSize);
        // The view rect follows the camera from the frame after it is moved.
        if (quads.Count == 0 && !BuildGrid())
        {
            Trace("nothing to draw, skipped");
            Restore();
            return true;
        }

        long now = Stopwatch.GetTimestamp();
        double ms = (now - last) * 1000.0 / Stopwatch.Frequency;
        last = now;
        Case c = cases[current];
        if (frame > WarmUpFrames)
            times.Add(ms);
        else if (frame > 0)
        {
            warmUpTotal += ms;
            if (frame == WarmUpFrames && warmUpTotal / WarmUpFrames > TooSlowMs && c.fill && c.layers < layerLimit)
            {
                layerLimit = c.layers;
                Trace($"{c.name} warms up at {warmUpTotal / WarmUpFrames:0.0} ms, skipping more than {c.layers} layers");
            }
        }

        if (times.Count < MeasuredFrames)
        {
            Draw(c);
            // One shot early in a warm-up, to show that the quads are really drawn.
            if (c.toy && c.layers == 1 && frame == ShotFrame)
                ScreenshotTaker.TakeNonSteamShot("PLT_probe_shader_cost");
            frame++;
            return false;
        }

        Report(c);
        frame = 0;
        warmUpTotal = 0.0;
        times.Clear();
        do
            current++;
        while (current < cases.Count && cases[current].fill && cases[current].layers > layerLimit);
        if (current < cases.Count)
            return false;

        Summarise();
        Restore();
        return true;
    }

    private static void SetUp()
    {
        Find.TickManager.CurTimeSpeed = TimeSpeed.Paused;
        Find.UIRoot.screenshotMode.Active = true;
        Find.Selector.ClearSelection();
        // The probe lowers the live config's minimum, so the vanilla one is read from a new one.
        CameraDriver driver = Find.CameraDriver;
        cameraPosition = driver.MapPosition.ToVector3Shifted();
        cameraSize = new CameraMapConfig_Normal().sizeRange.min;
        driver.SetRootPosAndSize(cameraPosition, cameraSize);
        LiftFrameCap();

        AddLook("Husky", 0);
        AddLook("Thrumbo", 0);
        AddLook("Pig", 1);

        cases.Add(new Case { name = "baseline" });
        foreach (int n in GridLayers)
        {
            cases.Add(new Case { name = $"grid vanilla x{n}", layers = n });
            cases.Add(new Case { name = $"grid toy x{n}", layers = n, toy = true });
        }
        foreach (int n in FillLayers)
        {
            cases.Add(new Case { name = $"fill vanilla x{n}", layers = n, fill = true });
            cases.Add(new Case { name = $"fill toy x{n}", layers = n, fill = true, toy = true });
        }
        cases.Add(new Case { name = $"fill toy x{ControlLayers} reversed", layers = ControlLayers, fill = true, toy = true, reversed = true });
        cases.Add(new Case { name = $"fill toy x{ControlLayers} flat", layers = ControlLayers, fill = true, toy = true, flat = true });

        foreach (Graphic_ToyFace face in faces)
        {
            if (face.MatSingle.GetMaskTexture() != null)
                continue;
            ghosts.Add((face, Ghost(face.MatSingle), Ghost(face.WorldMat)));
        }
        if (ghosts.Count == 0)
            Trace("no unmasked look, ghost cases skipped");
        else
        {
            foreach (int n in GhostLayers)
            {
                cases.Add(new Case { name = $"ghost vanilla x{n}", layers = n, fill = true, ghost = true });
                cases.Add(new Case { name = $"ghost toy x{n}", layers = n, fill = true, ghost = true, toy = true });
            }
        }
        cases.Add(new Case { name = "baseline again" });
    }

    private static Material Ghost(Material source)
    {
        Color color = source.color;
        color.a = GhostAlpha;
        return new Material(source) { color = color };
    }

    private static void AddLook(string kindName, int lifeStageIndex)
    {
        PawnKindDef kind = DefDatabase<PawnKindDef>.GetNamedSilentFail(kindName);
        var look = new ToyLook(kind, lifeStageIndex: lifeStageIndex);
        Graphic_ToyFace face = kind == null ? null : ToyGraphics.FaceFor(look);
        if (face == null || face.ToyMat == null)
        {
            Trace($"skipping {kindName}: " + (face == null ? "no face" : "no toy shader"));
            return;
        }
        faces.Add(face);
        lookNames.Add(VisualProbe.LookText(look));
    }

    private static bool BuildGrid()
    {
        if (faces.Count == 0)
            return false;
        CellRect view = Find.CameraDriver.CurrentViewRect;
        view.ClipInsideMap(Find.CurrentMap);
        viewCentre = view.CenterVector3;
        viewCentre.y = AltitudeLayer.MetaOverlays.AltitudeFor();
        viewSize = new Vector2(view.Width, view.Height);
        foreach (IntVec3 cell in view)
        {
            Vector3 position = cell.ToVector3Shifted();
            position.y = AltitudeLayer.MetaOverlays.AltitudeFor();
            quads.Add((position, quads.Count % faces.Count));
        }
        return quads.Count > 0;
    }

    // Layer 0 is the farthest from the camera and is submitted first, or last when reversed.
    private static void Draw(Case c)
    {
        for (int i = 0; i < c.layers; i++)
        {
            int layer = c.reversed ? c.layers - 1 - i : i;
            var lift = new Vector3(0f, c.flat ? 0f : layer * LayerStep, 0f);
            if (c.fill)
            {
                Graphic_ToyFace whole = c.ghost ? ghosts[layer % ghosts.Count].face : faces[layer % faces.Count];
                Material mat = !c.ghost ? (c.toy ? whole.WorldMat : whole.MatSingle)
                    : c.toy ? ghosts[layer % ghosts.Count].toy : ghosts[layer % ghosts.Count].vanilla;
                var stretch = new Vector3(viewSize.x / whole.drawSize.x, 1f, viewSize.y / whole.drawSize.y);
                Graphics.DrawMesh(whole.MeshAt(Rot4.South), Matrix4x4.TRS(viewCentre + lift, Quaternion.identity, stretch), mat, 0);
                continue;
            }
            foreach ((Vector3 position, int look) in quads)
            {
                Graphic_ToyFace face = faces[look];
                Graphics.DrawMesh(face.MeshAt(Rot4.South), position + lift, Quaternion.identity,
                    c.toy ? face.WorldMat : face.MatSingle, 0);
            }
        }
    }

    private static void Report(Case c)
    {
        var sorted = times.OrderBy(t => t).ToList();
        c.median = (sorted[(sorted.Count - 1) / 2] + sorted[sorted.Count / 2]) / 2.0;
        Trace($"{c.name}: median {c.median:0.000} mean {sorted.Average():0.000} min {sorted[0]:0.000} "
            + $"max {sorted[sorted.Count - 1]:0.000} over {sorted.Count} frames, {(c.fill ? c.layers : c.layers * quads.Count)} quads/frame");
    }

    private static void Summarise()
    {
        string looks = string.Join("; ", faces.Select((f, i) =>
            $"{lookNames[i]} toy {f.WorldMat.shader.name} vanilla {f.MatSingle.shader.name} "
            + $"quad {f.drawSize.x:0.00}x{f.drawSize.y:0.00}"));
        Trace($"summary: screen {Screen.width}x{Screen.height}, camera size {Find.CameraDriver.ZoomRootSize:0.0}, "
            + $"{quads.Count} cells in view, {quads.Count} quads per layer; {looks}");
        Trace($"summary: vsync off {(capLifted ? "asked for" : "could not be asked for")}, baseline median {cases[0].median:0.000} ms "
            + "(a frame of the display's refresh means the cap still holds)");

        SummariseKind("grid", c => !c.fill, GridLayers, quads.Count);
        SummariseKind("fill", c => c.fill && !c.ghost && !c.flat && !c.reversed, FillLayers, 1);
        if (ghosts.Count > 0)
            SummariseKind("ghost", c => c.ghost, GhostLayers, 1);
    }

    // Per layer count, what the toy material adds; then the two slopes over the counts run.
    private static void SummariseKind(string kind, Func<Case, bool> ofKind, int[] layerCounts, int quadsPerLayer)
    {
        var counts = new List<double>();
        var vanilla = new List<double>();
        var toy = new List<double>();
        foreach (int n in layerCounts)
        {
            double? v = cases.First(c => ofKind(c) && c.layers == n && !c.toy).median;
            double? t = cases.First(c => ofKind(c) && c.layers == n && c.toy).median;
            if (v == null || t == null)
                continue;
            counts.Add(n);
            vanilla.Add(v.Value);
            toy.Add(t.Value);
            Trace($"summary: {kind} x{n}: vanilla {v.Value:0.000} ms, toy {t.Value:0.000} ms, "
                + $"toy - vanilla {(t.Value - v.Value) / n:0.0000} ms per layer");
        }
        if (counts.Count < 2)
        {
            Trace($"summary: {kind}: too few layer counts for a slope");
            return;
        }
        double vanillaSlope = Slope(counts, vanilla);
        double toySlope = Slope(counts, toy);
        Trace($"summary: {kind} slope: vanilla {vanillaSlope:0.0000} ms/layer, toy {toySlope:0.0000} ms/layer, "
            + $"toy - vanilla {toySlope - vanillaSlope:0.0000} ms/layer of {quadsPerLayer} quad(s)");
    }

    // Least squares.
    private static double Slope(List<double> x, List<double> y)
    {
        double meanX = x.Average();
        double meanY = y.Average();
        return x.Select((v, i) => (v - meanX) * (y[i] - meanY)).Sum() / x.Sum(v => (v - meanX) * (v - meanX));
    }

    private static void LiftFrameCap()
    {
        previousFrameRate = Application.targetFrameRate;
        try
        {
            Type runtime = AccessTools.TypeByName("Waylith.UnityCompat.UnityRuntime");
            object instance = AccessTools.Property(runtime, "Current").GetValue(null);
            screen = AccessTools.Property(runtime, "Screen").GetValue(instance);
            previousVSync = AccessTools.Property(screen.GetType(), "VSyncMode").GetValue(screen);
            ApplyVSync(Enum.Parse(previousVSync.GetType(), "Off"));
            Application.targetFrameRate = 1000;
            capLifted = true;
            Trace($"asked for vsync off and no frame cap (was vsync {previousVSync}, target {previousFrameRate})");
        }
        catch (Exception ex)
        {
            Trace("could not ask for vsync off: " + ex.Message);
        }
    }

    private static void ApplyVSync(object mode) =>
        AccessTools.Method(screen.GetType(), "ApplyVSyncMode").Invoke(screen, new[] { mode });

    private static void Restore()
    {
        foreach ((Graphic_ToyFace _, Material vanilla, Material toy) in ghosts)
        {
            UnityEngine.Object.Destroy(vanilla);
            UnityEngine.Object.Destroy(toy);
        }
        ghosts.Clear();
        try
        {
            if (previousVSync != null)
                ApplyVSync(previousVSync);
        }
        catch (Exception ex)
        {
            Trace("could not restore vsync: " + ex.Message);
        }
        Application.targetFrameRate = previousFrameRate;
    }

    private static void Trace(string message) => VisualProbe.Trace("probe: shader cost: " + message);
}
#endif

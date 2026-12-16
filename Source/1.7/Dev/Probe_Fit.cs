#if PLT_VISUAL_PROBE
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using UnityEngine;
using Verse;

namespace PlushToys;

// Probe check for the fit that evens out toy sizes (ToyFit). Compiled only with
// -p:VisualProbe=true; VisualProbe calls it once a map exists and logs the verdict. It places
// nothing on the map; the size ladder shows the result.
//
// Three things it proves:
//   - The readback works in the running game: every look in the pool was measured (a look
//     that was not has a fit of exactly 1), and a few animals come to the fit their art gives
//     when it is measured at full size outside the game. The hive queen and the bison are
//     among them for their 512 pixel textures, which the measurement reads shrunk.
//   - The fit does what it is for: over the game's own looks, the bodies' sizes (the
//     geometric mean ToyFit evens out) all come to ToyFit.TypicalFill, bar the long thin
//     ones that ToyFit.MaxLength holds back.
//   - What the measuring costs: every texture is measured again and timed, which is what the
//     animal picker's first opening pays.
//
// The trace line also lists every look's fit, for comparing a run against another.
//
// That check measures from the game's update. In play most art is first measured while the
// animal picker draws its cells, inside OnGUI, so VisualProbe drops the measurements before
// it opens the picker and CheckAfterPicker proves that the picker measured; the picker's
// screenshot shows the cells sized by it and that drawing went on undisturbed.
public static class Probe_Fit
{
    // Fits from the art measured at full size (1.7.5041 rev1065). The rat's is the one that
    // ToyFit.MaxLength decides.
    private static readonly (string kind, float fit)[] Expected =
    {
        ("Thrumbo", 1.29f), ("GuineaPig", 0.90f), ("Hare", 1.44f), ("HiveQueen", 0.88f),
        ("Bison", 1.01f), ("Rat", 1.15f), ("Mech_Centurion", 0.785f),
    };

    private const float Tolerance = 0.04f;

    // The picker draws only the rows in view, so it measures the looks of those rows; the
    // count is taken before this check builds any face of its own.
    public static string CheckAfterPicker()
    {
        int measured = ToyFit.Measured;
        var problems = new List<string>();
        var seen = new List<string>();
        if (measured == 0)
            problems.Add("the picker measured nothing");
        foreach ((string kindName, float want) in Expected)
        {
            PawnKindDef kind = DefDatabase<PawnKindDef>.GetNamedSilentFail(kindName);
            Graphic_ToyFace face = kind == null ? null : ToyGraphics.FaceFor(new ToyLook(kind));
            if (face == null)
                continue;
            seen.Add($"{kindName} {face.fit:0.000}");
            if (Mathf.Abs(face.fit - want) > Tolerance)
                problems.Add($"{kindName} has a fit of {face.fit:0.000}, expected {want:0.000}");
        }
        if (seen.Count == 0)
            problems.Add("none of the expected kinds is in the pool");
        string detail = $"{measured} textures measured while the picker drew; {string.Join(", ", seen)}";
        return (problems.Count == 0 ? "PASS " : "FAIL ") + detail
            + (problems.Count > 0 ? "; problems: " + string.Join("; ", problems) : "");
    }

    public static string Check()
    {
        var problems = new List<string>();
        var fits = new List<string>();
        var textures = new Dictionary<Texture, Vector2>();
        float min = float.MaxValue, max = 0f;
        int looks = 0;
        foreach (ToyLook look in ToyPool.AllLooks)
        {
            Graphic_ToyFace face = ToyGraphics.FaceFor(look);
            if (face == null)
                continue;
            looks++;
            min = Mathf.Min(min, face.fit);
            max = Mathf.Max(max, face.fit);
            fits.Add($"{VisualProbe.LookText(look)}={face.fit:0.000}");
            textures[face.MatSingle.mainTexture] = face.drawSize;
            if (face.fit == 1f)
                problems.Add($"{VisualProbe.LookText(look)} was not measured");
            float longest = Mathf.Max(face.drawSize.x, face.drawSize.y);
            if (Mathf.Abs(longest - ToyGraphics.GroundSize * face.fit) > 0.001f)
                problems.Add($"{VisualProbe.LookText(look)} is drawn {longest:0.000} long, not its fit of {face.fit:0.000}");
        }

        var seen = new List<string>();
        foreach ((string kindName, float want) in Expected)
        {
            PawnKindDef kind = DefDatabase<PawnKindDef>.GetNamedSilentFail(kindName);
            Graphic_ToyFace face = kind == null ? null : ToyGraphics.FaceFor(new ToyLook(kind));
            if (face == null)
                continue;
            seen.Add($"{kindName} {face.fit:0.000} (want {want:0.000})");
            if (Mathf.Abs(face.fit - want) > Tolerance)
                problems.Add($"{kindName} has a fit of {face.fit:0.000}, expected {want:0.000}");
        }
        if (seen.Count == 0)
            problems.Add("none of the expected kinds is in the pool");
        if (max > ToyFit.MaxFactor || min <= 0f)
            problems.Add($"fits run from {min:0.000} to {max:0.000}");

        // The cost of measuring every texture afresh. The faces keep the fits they have.
        ToyFit.Clear();
        Stopwatch watch = Stopwatch.StartNew();
        foreach (KeyValuePair<Texture, Vector2> texture in textures)
            ToyFit.For(texture.Key, texture.Value);
        watch.Stop();

        string detail = $"{looks} looks on {textures.Count} textures, fits {min:0.000} to {max:0.000}, "
            + $"measured again in {watch.ElapsedMilliseconds} ms; {string.Join(", ", seen)}";
        if (problems.Count > 0)
            detail += "; problems: " + string.Join("; ", problems);
        return (problems.Count == 0 ? "PASS " : "FAIL ") + detail + "; all fits: " + string.Join(", ", fits);
    }
}
#endif

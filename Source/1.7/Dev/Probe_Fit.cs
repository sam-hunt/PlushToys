#if PLT_VISUAL_PROBE
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using UnityEngine;
using Verse;

namespace PlushToys;

// Probe checks for the fit that evens out toy sizes and the centre that places their bodies
// (ToyFit). Compiled only with -p:VisualProbe=true; VisualProbe calls them once a map exists
// and logs the verdicts. They place nothing on the map; the size ladder shows the result.
//
// Three things Check proves:
//   - The readback works in the running game: every look in the pool was measured (a look
//     that was not has a fit of exactly 1), and a few animals come to the fit their art gives
//     when it is measured at full size outside the game. The hive queen and the bison are
//     among them for their 512 pixel textures, which the measurement reads shrunk.
//   - The fit does what it is for: over the game's own looks, the bodies' sizes (the
//     geometric mean ToyFit evens out) all come to ToyFit.TypicalFill, bar the long thin
//     ones that ToyFit.MaxLength holds back.
//   - What the measuring costs: every texture is measured again as its face measured it (on
//     the art's own size, with its turn) and timed, which is what the animal picker's first
//     opening pays.
//
// The trace line also lists every look's fit, for comparing a run against another.
//
// CheckCentre proves the centre (ToyFit.CentreOf, handed to the toy shaders as _PLT_Centre) in
// two ways. A few animals come to the centre their art gives when it is measured at full size
// outside the game, which proves the readback's orientation and arithmetic: the thrumbo's
// body sits high and the goat's low, so a readback that came back upside down fails both.
// And over every look, the centre lies near the texture's middle, and a toy material carries
// the centre its face's measurement gives. Which way the art then moves on screen it cannot see: the
// ladder's last columns (VisualProbe.LadderKindNames) and the picker's cells show that.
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

    // Centres (UV, v up) from the art measured at full size (1.7.5041 rev1065).
    private static readonly (string kind, float x, float y)[] ExpectedCentres =
    {
        ("Thrumbo", 0.501f, 0.629f), ("Alpaca", 0.511f, 0.576f),
        ("Goat", 0.503f, 0.392f), ("SeaLion", 0.508f, 0.489f),
    };

    private const float CentreTolerance = 0.02f;

    // No centre is further from the middle than the largest shift of a body that stays on its
    // quad; one this far is a readback gone wrong.
    private const float MostOffMiddle = 0.25f;

    // A look this far off the middle is only counted, for comparing runs.
    private const float OffMiddle = 0.05f;

    private static readonly int CentreId = Shader.PropertyToID("_PLT_Centre");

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
        var textures = new Dictionary<Texture, (Vector2 size, float turn)>();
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
            textures[face.MatSingle.mainTexture] = (face.ArtSize, face.turn);
            if (face.fit == 1f)
                problems.Add($"{VisualProbe.LookText(look)} was not measured");
            float longest = Mathf.Max(face.drawSize.x, face.drawSize.y);
            if (Mathf.Abs(longest - ToyGraphics.GroundSize * face.fit * face.room) > 0.001f)
                problems.Add($"{VisualProbe.LookText(look)} is drawn {longest:0.000} long, not its fit of {face.fit:0.000} with a room of {face.room:0.000}");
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
        foreach (KeyValuePair<Texture, (Vector2 size, float turn)> texture in textures)
            ToyFit.For(texture.Key, texture.Value.size, texture.Value.turn);
        watch.Stop();

        string detail = $"{looks} looks on {textures.Count} textures, fits {min:0.000} to {max:0.000}, "
            + $"measured again in {watch.ElapsedMilliseconds} ms; {string.Join(", ", seen)}";
        if (problems.Count > 0)
            detail += "; problems: " + string.Join("; ", problems);
        return (problems.Count == 0 ? "PASS " : "FAIL ") + detail + "; all fits: " + string.Join(", ", fits);
    }

    public static string CheckCentre()
    {
        var problems = new List<string>();
        var seen = new List<string>();
        foreach ((string kindName, float wantX, float wantY) in ExpectedCentres)
        {
            PawnKindDef kind = DefDatabase<PawnKindDef>.GetNamedSilentFail(kindName);
            Graphic_ToyFace face = kind == null ? null : ToyGraphics.FaceFor(new ToyLook(kind));
            if (face == null)
                continue;
            Vector2 got = ToyFit.CentreOf(face.MatSingle.mainTexture);
            seen.Add($"{kindName} ({got.x:0.000}, {got.y:0.000}) (want ({wantX:0.000}, {wantY:0.000}))");
            if (Mathf.Abs(got.x - wantX) > CentreTolerance || Mathf.Abs(got.y - wantY) > CentreTolerance)
                problems.Add($"{kindName} has a centre of ({got.x:0.000}, {got.y:0.000}), expected ({wantX:0.000}, {wantY:0.000})");
        }
        if (seen.Count == 0)
            problems.Add("none of the expected kinds is in the pool");

        int looks = 0, offMiddle = 0;
        foreach (ToyLook look in ToyPool.AllLooks)
        {
            Graphic_ToyFace face = ToyGraphics.FaceFor(look);
            if (face == null)
                continue;
            looks++;
            Vector2 centre = ToyFit.CentreOf(face.MatSingle.mainTexture, face.ArtSize, face.turn);
            float off = Mathf.Max(Mathf.Abs(centre.x - 0.5f), Mathf.Abs(centre.y - 0.5f));
            if (off > MostOffMiddle)
                problems.Add($"{VisualProbe.LookText(look)} has a centre of ({centre.x:0.000}, {centre.y:0.000}), too far from the middle");
            if (off > OffMiddle)
                offMiddle++;
            if (face.ToyMat != null)
            {
                Vector4 carried = face.ToyMat.GetVector(CentreId);
                Vector4 want = ToyGraphics.ShaderCentre(face.MatSingle.mainTexture, face.ArtSize, face.turn);
                if (Mathf.Abs(carried.x - want.x) > 0.0001f || Mathf.Abs(carried.y - want.y) > 0.0001f)
                    problems.Add($"{VisualProbe.LookText(look)} carries a centre of ({carried.x:0.000}, {carried.y:0.000}), not its texture's ({want.x:0.000}, {want.y:0.000})");
            }
        }

        string detail = $"{looks} looks checked, {offMiddle} more than {OffMiddle:0.00} off the middle; {string.Join(", ", seen)}";
        if (problems.Count > 0)
            detail += "; problems: " + string.Join("; ", problems);
        return (problems.Count == 0 ? "PASS " : "FAIL ") + detail;
    }
}
#endif

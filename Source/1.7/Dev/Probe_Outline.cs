#if PLT_VISUAL_PROBE
using System.Collections.Generic;
using UnityEngine;
using Verse;

namespace PlushToys;

// Probe check for the outline every toy is brought up to (ToyOutline, ToyFit.OutlineOf,
// ToyGraphics.ToyMaterialFor). Compiled only with -p:VisualProbe=true; VisualProbe calls it
// once a map exists and logs the verdict. It places nothing on the map; the size ladder and
// the picker show the result.
//
// Four things it proves:
//   - The readback measures outlines in the running game: a few animals come to the outline
//     their art gives when it is measured at full size outside the game, whatever the sample
//     size shrinks it to.
//   - One texture drawn at one size gets one ink, whatever its def's draw size: a pig's first
//     two life stages share art and differ in draw size.
//   - No look is given more ink than takes it to the target.
//   - Few looks are left with art whose outline cannot be measured, which are the ones that
//     fall back on the assumption in ToyOutline.OwnOnToy.
//
// The trace line also lists every look's measured outline, the outline it comes out with on
// its toy and the width of ink it is given, for comparing a run against another.
public static class Probe_Outline
{
    // Outlines from the art measured at full size (1.7.5041 rev1065), as shares of the texture's
    // longer side.
    private static readonly (string kind, float outline)[] Expected =
    {
        ("Hare", 0.0140f), ("Rat", 0.0298f), ("Bluebird", 0.0397f), ("GuineaPig", 0.0268f),
        ("Pig", 0.0235f), ("Thrumbo", 0.0094f), ("HiveQueen", 0.0076f), ("Elephant", 0.0109f),
    };

    // How far a measured outline may be from the expected: this share of it or this much,
    // whichever is larger.
    private const float RelativeTolerance = 0.2f;
    private const float AbsoluteTolerance = 0.002f;

    // Ink wider than the target by more than this is a fault, not rounding.
    private const float Slack = 0.0005f;

    private static readonly int InkId = Shader.PropertyToID("_PLT_Ink");

    public static string Check()
    {
        var problems = new List<string>();

        var seen = new List<string>();
        foreach ((string kindName, float want) in Expected)
        {
            PawnKindDef kind = DefDatabase<PawnKindDef>.GetNamedSilentFail(kindName);
            Graphic_ToyFace face = kind == null ? null : ToyGraphics.FaceFor(new ToyLook(kind));
            if (face == null)
                continue;
            float got = ToyFit.OutlineOf(face.MatSingle.mainTexture);
            seen.Add($"{kindName} {got:0.0000} (want {want:0.0000})");
            if (Mathf.Abs(got - want) > Mathf.Max(want * RelativeTolerance, AbsoluteTolerance))
                problems.Add($"{kindName} has an outline of {got:0.0000}, expected {want:0.0000}");
        }
        if (seen.Count == 0)
            problems.Add("none of the expected kinds is in the pool");

        string pigs = "no Pig kind";
        PawnKindDef pig = DefDatabase<PawnKindDef>.GetNamedSilentFail("Pig");
        if (pig != null)
        {
            Graphic_ToyFace young = ToyGraphics.FaceFor(new ToyLook(pig));
            Graphic_ToyFace older = ToyGraphics.FaceFor(new ToyLook(pig, lifeStageIndex: 1));
            if (young == null || older == null)
                problems.Add("the Pig has no face for its first two life stages");
            else
            {
                bool shaded = young.WorldMat != young.MatSingle && older.WorldMat != older.MatSingle;
                Vector4 inkYoung = young.WorldMat.GetVector(InkId);
                Vector4 inkOlder = older.WorldMat.GetVector(InkId);
                pigs = $"stage 0 {inkYoung} and stage 1 {inkOlder}";
                if (!shaded)
                    problems.Add("a Pig stage is not under a toy shader");
                else if (young.MatSingle.mainTexture != older.MatSingle.mainTexture)
                    problems.Add("Pig stages 0 and 1 are not one texture");
                // The two reach the same ink through different draw sizes, so they may differ
                // in the last bit of a float; the stub Vector4 compares exactly.
                else if ((inkYoung - inkOlder).magnitude > 1e-6f)
                    problems.Add($"one Pig texture at one size has two inks: {pigs}");
            }
        }

        int looks = 0, unmeasured = 0, shadedLooks = 0;
        var unmeasuredNames = new List<string>();
        var all = new List<string>();
        foreach (ToyLook look in ToyPool.AllLooks)
        {
            Graphic_ToyFace face = ToyGraphics.FaceFor(look);
            if (face == null)
                continue;
            looks++;
            float outline = ToyFit.OutlineOf(face.MatSingle.mainTexture, face.ArtSize, face.turn);
            float longest = Mathf.Max(face.ArtSize.x, face.ArtSize.y);
            float own = outline > 0f ? outline * longest / ToyGraphics.GroundSize : 0f;
            float width = 0f;
            if (outline <= 0f)
            {
                unmeasured++;
                unmeasuredNames.Add(VisualProbe.LookText(look));
            }
            if (face.WorldMat != face.MatSingle)
            {
                shadedLooks++;
                width = face.WorldMat.GetVector(InkId).x * face.ArtSize.x / ToyGraphics.GroundSize;
                if (width > ToyOutline.Target + Slack)
                    problems.Add($"{VisualProbe.LookText(look)} is given an ink {width:0.0000} wide, over the target of {ToyOutline.Target:0.0000}");
            }
            all.Add($"{VisualProbe.LookText(look)}={outline:0.0000}/{own:0.0000}/{width:0.0000}");
        }
        if (unmeasured * 10 > looks)
            problems.Add($"{unmeasured} of {looks} looks have no measurable outline");

        string detail = $"{looks} looks, {shadedLooks} under a toy shader, {unmeasured} with no measurable outline "
            + $"[{string.Join(", ", unmeasuredNames)}]; {string.Join(", ", seen)}; pig inks {pigs}";
        if (problems.Count > 0)
            detail += "; problems: " + string.Join("; ", problems);
        return (problems.Count == 0 ? "PASS " : "FAIL ") + detail + "; all outlines: " + string.Join(", ", all);
    }
}
#endif

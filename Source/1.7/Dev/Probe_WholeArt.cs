#if PLT_VISUAL_PROBE
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Verse;

namespace PlushToys;

// Probe check for the toys of kinds drawn in parts (ToyPool.DrawnInParts, ToyPool.WholeArtOf).
// Compiled only with -p:VisualProbe=true; VisualProbe calls it once a map exists and logs the
// verdict. It places nothing on the map.
//
// Four things it proves:
//   - The kinds drawn in parts are exactly the seven Anomaly creatures whose race render tree
//     names art beyond the body (none without Anomaly), and the kinds that only look like them
//     are not among them: the devourer's tree has no art nodes and the centurion's turret
//     comes from a comp, not from the tree. A mismatch means a game update changed which
//     kinds are drawn in parts, and the verdict names the differences.
//   - None of the game's own kinds lacks its parts. The probe boots the game and its DLCs with
//     no other mod, so a hit means a drawn-in-parts kind ships no whole-creature icon and the
//     setting's default would drop it from new toys unnoticed.
//   - Each kind drawn in parts borrows its race's icon: it has one look, its face wears the
//     icon's texture (the same instance the content finder returns) and not the body art, is
//     not mirrored, and is drawn under a toy shader, which Cutout art gets. Any other look of
//     the kind is still valid and comes back as that one look from ToyPool.Canonical.
//   - A drawn-in-parts kind whose race has no icon keeps its body art and counts as
//     unsupported: the revenant stands in, with its icon path cleared. It is left out of the
//     enabled kinds while the skip setting is on and let in while it is off. No face is built
//     while the path is cleared, and the path, both settings and the pool are restored before
//     the check returns, so nothing later in the run sees the change.
//
// Engine facts relied on: the race's uiIconPath is a public field of its ThingDef, and
// ContentFinder<Texture2D>.Get caches by path, so the face's texture and the icon's are one
// object; a graphic's east material is the body art a toy of the plain kind would borrow
// (1.7.5041 rev1065).
public static class Probe_WholeArt
{
    private static readonly string[] ExpectedInParts =
    {
        "Revenant", "Nociosphere", "Bulbfreak", "Toughspike", "Trispike", "Fingerspike", "Dreadmeld",
    };

    private static readonly string[] NotInParts = { "Devourer", "Mech_Centurion", "Thrumbo" };

    private static string Verdict(bool pass, string detail) => (pass ? "PASS " : "FAIL ") + detail;

    public static string Check()
    {
        var problems = new List<string>();

        List<PawnKindDef> inParts = ToyPool.AllKinds.Where(ToyPool.DrawnInParts).ToList();
        var found = new HashSet<string>(inParts.Select(k => k.defName));
        var expected = new HashSet<string>(ModsConfig.AnomalyActive ? ExpectedInParts : new string[0]);
        foreach (string name in expected.Where(n => !found.Contains(n)))
            problems.Add($"{name} is not drawn in parts");
        foreach (string name in found.Where(n => !expected.Contains(n)))
            problems.Add($"{name} is drawn in parts and not expected to be");
        foreach (string name in NotInParts)
        {
            PawnKindDef kind = DefDatabase<PawnKindDef>.GetNamedSilentFail(name);
            if (kind != null && ToyPool.DrawnInParts(kind))
                problems.Add($"{name} is drawn in parts");
        }

        string lacking = string.Join(", ", ToyPool.AllKinds.Where(ToyPool.LacksParts).Select(k => k.defName));
        if (lacking.Length > 0)
            problems.Add($"kinds lacking their parts [{lacking}]");

        foreach (PawnKindDef kind in inParts)
            CheckWholeArt(kind, problems);

        string fallback = CheckFallback(problems);

        string listed = string.Join(", ", inParts.Select(k => k.defName).OrderBy(n => n));
        return Verdict(problems.Count == 0, $"{ToyPool.AllKinds.Count} kinds, drawn in parts [{listed}]; {fallback}"
            + (problems.Count == 0 ? "" : "; problems [" + string.Join("; ", problems) + "]"));
    }

    private static void CheckWholeArt(PawnKindDef kind, List<string> problems)
    {
        string path = ToyPool.WholeArtOf(kind);
        if (path == null)
        {
            problems.Add($"{kind.defName} has no whole art");
            return;
        }
        IReadOnlyList<ToyLook> looks = ToyPool.LooksOf(kind);
        if (looks.Count != 1)
            problems.Add($"{kind.defName} has {looks.Count} looks");
        else if (!ToyPool.Canonical(new ToyLook(kind, female: true)).Equals(looks[0]))
            problems.Add($"{kind.defName}'s female look does not come back as its one look");

        Graphic_ToyFace face = ToyGraphics.FaceFor(new ToyLook(kind));
        if (face == null)
        {
            problems.Add($"{kind.defName} has no face");
            return;
        }
        Texture2D whole = ContentFinder<Texture2D>.Get(path, false);
        Texture mainTexture = face.MatSingle.mainTexture;
        if (whole == null)
            problems.Add($"{kind.defName}'s whole art {path} does not load");
        else if (mainTexture != whole)
            problems.Add($"{kind.defName}'s face is not the whole art {path}");
        Graphic body = kind.lifeStages[0].bodyGraphicData?.Graphic;
        if (body != null && mainTexture == body.MatEast.mainTexture)
            problems.Add($"{kind.defName}'s face is its body art");
        if (face.mirrored)
            problems.Add($"{kind.defName}'s face is mirrored");
        if (face.ToyMat == null)
            problems.Add($"{kind.defName}'s face has no toy material");
    }

    // The revenant with no icon: a kind drawn in parts that has no whole art to borrow.
    private static string CheckFallback(List<string> problems)
    {
        PawnKindDef revenant = DefDatabase<PawnKindDef>.GetNamedSilentFail("Revenant");
        if (revenant == null)
            return "no Revenant kind for the fallback";

        PlushToysSettings settings = PlushToysMod.Settings;
        bool wasSkipping = settings.skipUnsupportedAnimals;
        bool wasEntities = settings.entities;
        string iconPath = revenant.race.uiIconPath;
        bool noArt, lacks, flagged, outWhenOn, inWhenOff;
        try
        {
            revenant.race.uiIconPath = null;
            settings.entities = true;
            settings.skipUnsupportedAnimals = true;
            ToyPool.Rebuild();
            noArt = ToyPool.WholeArtOf(revenant) == null;
            lacks = ToyPool.LacksParts(revenant);
            flagged = ToyPool.UnsupportedKinds.Contains(revenant);
            outWhenOn = !ToyPool.EnabledKinds.Contains(revenant);
            settings.skipUnsupportedAnimals = false;
            ToyPool.RefreshEnabled();
            inWhenOff = ToyPool.EnabledKinds.Contains(revenant);
        }
        finally
        {
            revenant.race.uiIconPath = iconPath;
            settings.skipUnsupportedAnimals = wasSkipping;
            settings.entities = wasEntities;
            ToyPool.Rebuild();
        }
        bool restored = ToyPool.WholeArtOf(revenant) != null;

        if (!noArt)
            problems.Add("the revenant keeps whole art with no icon path");
        if (!lacks)
            problems.Add("the revenant does not lack its parts with no icon path");
        if (!flagged)
            problems.Add("the revenant is not among the unsupported kinds with no icon path");
        if (!outWhenOn)
            problems.Add("the revenant is enabled while unsupported animals are skipped");
        if (!inWhenOff)
            problems.Add("the revenant is left out while unsupported animals are not skipped");
        if (!restored)
            problems.Add("the revenant has no whole art once its icon path is back");
        return $"revenant with no icon: no whole art {noArt}, lacks parts {lacks}, unsupported {flagged}, "
            + $"left out while skipping {outWhenOn}, let in while not {inWhenOff}, restored {restored}";
    }
}
#endif

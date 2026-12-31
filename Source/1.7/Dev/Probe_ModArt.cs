#if PLT_VISUAL_PROBE
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using UnityEngine;
using Verse;

namespace PlushToys;

// Probe check for two things another mod's art can bring and the game's own never does: a
// textured node on one of Core's render trees (ToyPool.DrawnInParts), and a toy lying on the
// ground whose face is mirrored, as art with only a west side is (Graphic_ToyOnGround.MeshAt).
// Compiled only with -p:VisualProbe=true;
// VisualProbe calls it once a map exists and logs the verdict. It places nothing on the map and
// dirties no pawn's graphics.
//
// Two things it proves, both on the husky:
//   - A node naming a texture, added under the root of the Core tree the husky's race uses,
//     as a mod's patch would add a collar, leaves the husky not drawn in parts and not lacking
//     them, adds no kind to the unsupported ones and none to those drawn in parts. The node is
//     first read by ToyPool's own node walk, which must find a part in it, so the tree's owner
//     is all that keeps it from counting. The root's child list is swapped for a copy holding
//     the node, and the original list (or null) and the pool are put back before the check
//     returns. Live animals on the map share the tree, but none can rebuild its render tree
//     from it meanwhile: the check runs from start to finish inside one call of
//     VisualProbe.GameComponentUpdate, on the main thread.
//   - A toy on the ground takes the flipped plane for a mirrored face and the plain plane for
//     one that is not. The two faces are copies of the husky toy's own, alike but for that,
//     so both cases are read whichever sides the husky's art ships.
//
// Engine facts relied on: MeshPool.GridPlane and GridPlaneFlip each keep one mesh per size, in
// a store of its own, so which of the two a graphic asked for is told by the instance; a
// render tree's nodes are read from PawnRenderNodeProperties.root and its children, which is
// null for a node with none (1.7.5041 rev1065).
public static class Probe_ModArt
{
    private const string Animal = "Husky";

    private static string Verdict(bool pass, string detail) => (pass ? "PASS " : "FAIL ") + detail;

    public static string Check()
    {
        var problems = new List<string>();

        PawnKindDef kind = DefDatabase<PawnKindDef>.GetNamedSilentFail(Animal);
        if (kind == null)
            return Verdict(false, $"no {Animal} kind");

        string patched = CheckPatchedTree(kind, problems);
        string mirrored = CheckMirroredOnGround(kind, problems);

        return Verdict(problems.Count == 0, $"{patched}; {mirrored}"
            + (problems.Count == 0 ? "" : "; problems [" + string.Join("; ", problems) + "]"));
    }

    // A textured node on a Core tree, as a mod's patch adds one.
    private static string CheckPatchedTree(PawnKindDef kind, List<string> problems)
    {
        PawnRenderTreeDef tree = kind.race.race.renderTree;
        if (tree?.root == null || tree.modContentPack?.IsCoreMod != true)
        {
            problems.Add($"{kind.defName}'s render tree {tree?.defName ?? "(none)"} is not one of Core's");
            return "patched tree not checked";
        }

        var unsupportedBefore = new HashSet<Def>(ToyPool.UnsupportedTypes);
        int inPartsBefore = ToyPool.AllKinds.Count(ToyPool.DrawnInParts);
        var drawsParts = AccessTools.Method(typeof(ToyPool), "DrawsParts");
        List<PawnRenderNodeProperties> children = tree.root.children;
        bool isPart, inParts, lacks;
        int inPartsAfter;
        string added;
        try
        {
            var patched = children == null
                ? new List<PawnRenderNodeProperties>()
                : new List<PawnRenderNodeProperties>(children);
            patched.Add(new PawnRenderNodeProperties { texPath = "PLT_probe_patched_node" });
            tree.root.children = patched;
            ToyPool.Rebuild();
            isPart = drawsParts != null && (bool)drawsParts.Invoke(null, new object[] { tree.root, false });
            inParts = ToyPool.DrawnInParts(kind);
            lacks = ToyPool.LacksParts(kind);
            inPartsAfter = ToyPool.AllKinds.Count(ToyPool.DrawnInParts);
            added = string.Join(", ", ToyPool.UnsupportedTypes.Where(k => !unsupportedBefore.Contains(k)).Select(k => k.defName));
        }
        finally
        {
            tree.root.children = children;
            ToyPool.Rebuild();
        }
        bool restored = !ToyPool.DrawnInParts(kind);

        if (!isPart)
            problems.Add("the added node is not read as a part of the animal");
        if (inParts)
            problems.Add($"{kind.defName} is drawn in parts with the node added");
        if (lacks)
            problems.Add($"{kind.defName} lacks its parts with the node added");
        if (added.Length > 0)
            problems.Add($"kinds made unsupported by the node [{added}]");
        if (inPartsAfter != inPartsBefore)
            problems.Add($"kinds drawn in parts went from {inPartsBefore} to {inPartsAfter} with the node added");
        if (!restored)
            problems.Add($"{kind.defName} is drawn in parts once the node is gone");
        return $"textured node on tree {tree.defName}: read as a part {isPart}, {kind.defName} drawn in parts {inParts}, "
            + $"lacking them {lacks}, kinds drawn in parts {inPartsBefore} then {inPartsAfter}, "
            + $"newly unsupported [{added}], drawn in parts once removed {!restored}";
    }

    // The mesh of a lying toy, for a mirrored face and for one that is not.
    private static string CheckMirroredOnGround(PawnKindDef kind, List<string> problems)
    {
        Graphic_ToyFace face = ToyGraphics.FaceFor(new ToyLook(kind));
        if (face == null)
        {
            problems.Add($"{kind.defName} has no face");
            return "mirrored ground toy not checked";
        }

        var found = new List<string>();
        foreach (bool mirrored in new[] { true, false })
        {
            var copy = new Graphic_ToyFace(face.MatSingle, face.ToyMat, face, face.color, face.drawSize, face.fit, mirrored,
                face.room, face.turn);
            var onGround = new Graphic_ToyOnGround(copy, null, 0f);
            Vector2 size = onGround.drawSize;
            Mesh plain = MeshPool.GridPlane(size);
            Mesh flipped = MeshPool.GridPlaneFlip(size);
            Mesh mesh = onGround.MeshAt(Rot4.North);
            string took = ReferenceEquals(mesh, flipped) ? "flipped" : ReferenceEquals(mesh, plain) ? "plain" : "another";
            string what = mirrored ? "a mirrored face" : "a face not mirrored";
            if (ReferenceEquals(plain, flipped))
                problems.Add($"the plain and flipped planes of {size} are one mesh");
            else if (took != (mirrored ? "flipped" : "plain"))
                problems.Add($"a lying toy with {what} takes the {took} mesh");
            found.Add($"{what} takes the {took} plane of {size.x:0.###} by {size.y:0.###}");
        }
        return $"lying {kind.defName} toy: {string.Join(", ", found)}";
    }
}
#endif

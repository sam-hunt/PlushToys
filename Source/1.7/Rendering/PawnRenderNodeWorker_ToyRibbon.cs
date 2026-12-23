using UnityEngine;
using Verse;

namespace PlushToys;

// Decides when the ribbon node (PawnRenderNode_ToyRibbon) draws, how large and where.
//
// When. The tree only asks the node while its parent, the held toy, is drawn, so the one
// rule of the ribbon's own is the "Show ribbons on held toys" setting. The toy's worker is
// asked here all the same, for a caller that is not the tree: Simple Baby Carry draws a
// carried baby's nodes itself and asks each node's worker alone, parent or not
// (SimpleBabyCarryCompat), which would leave a ribbon drawn with no toy under it. Asking the
// toy's worker a second time is harmless: what it writes it writes the same again
// (PawnRenderNodeWorker_HeldToy). Like "Show held toys" the setting does not apply
// to a statue, whose ribbon is part of the sculpture; the base worker's property block
// gives it the statue's colour, as it does the toy. The settings window redraws every
// holder when it closes (PlushToysSettings.Apply).
//
// Size. The parent's scale reaches the child, and for a toy that is the art's proportions
// and its fit (PawnRenderNodeWorker_HeldToy.ScaleFor): the face's drawSize over
// ToyGraphics.GroundSize. The ribbon is the same bow on every toy, so its own scale is its
// size over the face's drawSize, which leaves the ribbon's share of the def's node size,
// the proportion the ribbon has to a toy on the ground. The share is the "Size of ribbons"
// setting, or its default for a statue, which no setting resizes
// (PlushToysSettings.RibbonShare). A blank toy has no ribbon to size (PawnRenderNode_ToyRibbon).
//
// Place. The node's offset is applied inside the parent's matrix, after its tilt and its
// scale (PawnRenderTree.ComputeMatrix, 1.7.5041 rev1065), so an offset down z is down the
// toy as it is tilted, in units the parent's scale has stretched. A typical toy's quad is
// the node's mesh at the def's node size, and the mesh is as wide as the holder's body
// (PawnRenderNode.MeshSetFor with no overrideMeshSize, as PawnRenderNode_HeldToy leaves it),
// so ToyRibbon.Drop of a typical toy is Drop of that width with the toy's own share of the
// scale taken back out, as for the size.
//
// Shared singleton called from the parallel pre-draw, as the held toy's worker is: it reads
// two settings, a graphic's size and the holder's life stage and creates nothing.
public class PawnRenderNodeWorker_ToyRibbon : PawnRenderNodeWorker
{
    public override bool CanDrawNow(PawnRenderNode node, PawnDrawParms parms) =>
        base.CanDrawNow(node, parms) && (parms.Statue || ToyRibbon.OnHeldToys)
        && node.parent?.Worker?.CanDrawNow(node.parent, parms) != false;

    public override Vector3 OffsetFor(PawnRenderNode node, PawnDrawParms parms, out Vector3 pivot)
    {
        Vector3 offset = base.OffsetFor(node, parms, out pivot);
        float typicalToy = HumanlikeMeshPoolUtility.HumanlikeBodyWidthForPawn(parms.pawn);
        offset.z -= ToyRibbon.Drop * typicalToy * ToyGraphics.GroundSize / ToySize(node).y;
        return offset;
    }

    public override Vector3 ScaleFor(PawnRenderNode node, PawnDrawParms parms)
    {
        Vector3 scale = base.ScaleFor(node, parms);
        Vector2 toy = ToySize(node);
        float size = PlushToysMod.Settings.RibbonShare(parms.Statue) * ToyGraphics.GroundSize;
        scale.x *= size / toy.x;
        scale.z *= size / toy.y;
        return scale;
    }

    // The quad of the toy the ribbon is on, as its face holds it (in cells on the ground).
    private static Vector2 ToySize(PawnRenderNode node) =>
        node.parent?.PrimaryGraphic is Graphic_ToyFace face
            ? face.drawSize
            : new Vector2(ToyGraphics.GroundSize, ToyGraphics.GroundSize);
}

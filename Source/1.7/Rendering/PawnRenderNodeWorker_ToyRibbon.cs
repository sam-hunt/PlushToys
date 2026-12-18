using UnityEngine;
using Verse;

namespace PlushToys;

// Decides when the ribbon node (PawnRenderNode_ToyRibbon) draws, and how large.
//
// When. The node is only asked while its parent, the held toy, is drawn, so the one rule
// here is the "Show ribbons on held toys" setting. Like "Show held toys" it does not apply
// to a statue, whose ribbon is part of the sculpture (and nothing redraws a statue's fake
// pawn when a setting changes); the base worker's property block gives it the statue's
// colour, as it does the toy. The settings window redraws every holder when it closes
// (PlushToysSettings.Apply).
//
// Size. The parent's scale reaches the child, and for a toy that is the art's proportions
// and its fit (PawnRenderNodeWorker_HeldToy.ScaleFor): the face's drawSize over
// ToyGraphics.GroundSize. The ribbon is the same bow on every toy, so its own scale is its
// size over the face's drawSize, which leaves ToyRibbon.Size over GroundSize of the def's
// node size, the proportion the ribbon has to a toy on the ground. A blank toy's node has no
// face and no such scale.
//
// Shared singleton called from the parallel pre-draw, as the held toy's worker is: it reads
// a setting and a graphic's size and creates nothing.
public class PawnRenderNodeWorker_ToyRibbon : PawnRenderNodeWorker
{
    public override bool CanDrawNow(PawnRenderNode node, PawnDrawParms parms) =>
        base.CanDrawNow(node, parms) && (parms.Statue || ToyRibbon.OnHeldToys);

    public override Vector3 ScaleFor(PawnRenderNode node, PawnDrawParms parms)
    {
        Vector3 scale = base.ScaleFor(node, parms);
        Vector2 toy = node.parent?.PrimaryGraphic is Graphic_ToyFace face
            ? face.drawSize
            : new Vector2(ToyGraphics.GroundSize, ToyGraphics.GroundSize);
        scale.x *= ToyRibbon.Size / toy.x;
        scale.z *= ToyRibbon.Size / toy.y;
        return scale;
    }
}

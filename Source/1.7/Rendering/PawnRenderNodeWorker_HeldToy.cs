using UnityEngine;
using Verse;

namespace PlushToys;

// Decides when the held-toy node (PawnRenderNode_HeldToy) draws.
//
// The node hangs off the tree root (no parentTagDef), because a node is skipped whenever its
// parent cannot draw and the Body node does not draw in a bed that hides the sleeper
// (PawnRenderNodeWorker_Body, bed_showSleeperBody). So the toy shows in every bed, in its
// normal in-hand place. The one hide rule here mirrors the Body worker's other branch: outside
// portraits, nothing under the NoBody flag, which only swimming sets (PawnRenderer). The def
// adds a second through visibleFacing, which the base CanDrawNow reads: no toy on a holder
// facing north.
//
// A statue draws the toy like any holder: CompStatue rebuilds the worn apparel, the toy's look
// comes back through ToySnapshot (the CompStatue_*_HookForMods patches), and the node's graphic
// is the toy's StatueGraphic. The "Show held toys" setting hides the node only, and only on a
// pawn: a statue's toy is part of the sculpture (and nothing redraws a statue's fake pawn when
// the setting changes). The settings window redraws every holder when it closes
// (PlushToysSettings.Apply).
//
// The worker never chooses a material or a colour. A tainted toy is drawn rotten on any
// holder, a corpse at any rot stage included, because the node's graphic is then the toy's
// Tainted face (PlushToy.HandGraphic, ToyGraphics), and the base property block takes the
// colour from whatever material the node drew with.
//
// Workers are shared singletons called from the parallel pre-draw: no per-pawn state, no Unity
// asset creation, no GraphicDatabase, MaterialPool or Rand in here. CanDrawNow is only re-run
// when the draw parms change (PawnDrawParms.ShouldRecache), and a zoomed-out pawn is drawn from
// an atlas frame that only SetAllGraphicsDirty refreshes, so nothing here may depend on state
// that changes without a tree rebuild.
public class PawnRenderNodeWorker_HeldToy : PawnRenderNodeWorker
{
    public override bool CanDrawNow(PawnRenderNode node, PawnDrawParms parms)
    {
        if (!base.CanDrawNow(node, parms))
            return false;
        if (!parms.Statue && !PlushToysMod.Settings.showHeldToys)
            return false;
        return parms.Portrait || !parms.flags.FlagSet(PawnRenderFlags.NoBody);
    }

    // The base negates the angle whenever the node flips its graphic, which suits a node that
    // flips to mirror itself. This node flips only to turn mirrored art the right way round
    // (PawnRenderNode_HeldToy.FlipGraphic), in every facing alike, so the def's angles have to
    // stand as written: undo the negation.
    public override Quaternion RotationFor(PawnRenderNode node, PawnDrawParms parms)
    {
        Quaternion rotation = base.RotationFor(node, parms);
        return node.PrimaryGraphic is Graphic_ToyFace { mirrored: true } ? Quaternion.Inverse(rotation) : rotation;
    }

    // The node's mesh is the holder's square body mesh, so art that is not square (drawSize
    // 2 x 1, say) would be stretched over it. The toy graphic's drawSize already holds the
    // art's proportions with the longer side at ToyGraphics.GroundSize; apply them here.
    public override Vector3 ScaleFor(PawnRenderNode node, PawnDrawParms parms)
    {
        Vector3 scale = base.ScaleFor(node, parms);
        if (node.PrimaryGraphic is Graphic_ToyFace face)
        {
            scale.x *= face.drawSize.x / ToyGraphics.GroundSize;
            scale.z *= face.drawSize.y / ToyGraphics.GroundSize;
        }
        return scale;
    }
}

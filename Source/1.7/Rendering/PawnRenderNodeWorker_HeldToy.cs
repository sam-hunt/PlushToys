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
// Full hands hide the toy too, outside portraits: while the holder carries something (a
// hauled thing, a baby, another pawn) and while vanilla draws the holder's weapon
// (ToyUtility.WeaponDrawn). The carried thing is part of the draw parms, so the tree asks
// again when it changes, and a carrying pawn is never drawn from the atlas. The weapon is in
// neither: PlushToy.DrawWornExtras watches for it and has the tree ask again. A portrait
// keeps the toy whatever the hands hold, as vanilla leaves the weapon and the carried thing
// out of it and nothing redraws a portrait when they change.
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
// when the draw parms change (PawnDrawParms.ShouldRecache) or a node requests it, and a
// zoomed-out pawn is drawn from an atlas frame that stays as baked until it is marked dirty.
// So anything here that depends on state outside the draw parms needs something on the main
// thread to notice the change and call ToyUtility.RecacheHolder, as the weapon has.
public class PawnRenderNodeWorker_HeldToy : PawnRenderNodeWorker
{
    public override bool CanDrawNow(PawnRenderNode node, PawnDrawParms parms)
    {
        if (!base.CanDrawNow(node, parms))
            return false;
        if (!parms.Statue && !PlushToysMod.Settings.showHeldToys)
            return false;
        if (parms.Portrait)
            return true;
        if (parms.flags.FlagSet(PawnRenderFlags.NoBody))
            return false;
        return parms.carriedThing == null && !ToyUtility.WeaponDrawn(parms.pawn);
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
    // 2 x 1, say) would be stretched over it, and every animal would be drawn as large as
    // its texture. The toy graphic's drawSize holds the art's proportions and its fit, as a
    // multiple of ToyGraphics.GroundSize on the longer side (ToyFit); apply both here.
    //
    // The share of that mesh the toy takes is the worker's too: the def sets no drawSize,
    // and the "Size of toys held by ..." setting of the holder's age gives the share
    // (PlushToysSettings.HeldToyShare). A statue takes the setting's default, as "Show held
    // toys" leaves a statue alone. The toy grows and shrinks about the node's own place, so
    // the def's hand offsets stand, and the ribbon follows with no code of its own: a child
    // node is drawn inside its parent's scale, size and drop alike
    // (PawnRenderNodeWorker_ToyRibbon). The scale is read on every draw, so only the atlas
    // frame of a zoomed-out holder waits for the settings window to close
    // (PlushToysSettings.Apply).
    public override Vector3 ScaleFor(PawnRenderNode node, PawnDrawParms parms)
    {
        Vector3 scale = base.ScaleFor(node, parms);
        if (node.PrimaryGraphic is Graphic_ToyFace face)
        {
            scale.x *= face.drawSize.x / ToyGraphics.GroundSize;
            scale.z *= face.drawSize.y / ToyGraphics.GroundSize;
        }
        float share = PlushToysMod.Settings.HeldToyShare(parms.pawn, parms.Statue);
        scale.x *= share;
        scale.z *= share;
        return scale;
    }
}

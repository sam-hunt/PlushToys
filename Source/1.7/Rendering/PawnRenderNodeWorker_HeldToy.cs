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
// hauled thing, a baby, another pawn) and while vanilla draws the holder's weapon, Combat
// Extended or the Vanilla Expanded Framework draws the holder's shield or the holder has a
// baby in bare arms under Simple Baby Carry (ToyUtility.HandsFull). The carried thing is
// part of the draw parms, so the tree asks again when it changes, and a carrying pawn is
// never drawn from the atlas. The weapon, the shield and that baby are in neither:
// PlushToy.DrawWornExtras watches for them and has the tree ask again. A portrait
// keeps the toy whatever the hands hold, as vanilla leaves the weapon and the carried thing
// out of it and nothing redraws a portrait when they change.
//
// A holder that another pawn carries (a baby in an adult's arms, a downed pawn, a hauled
// corpse) keeps its toy unless the "Show toys held by carried people" setting is off
// (ToyUtility.HiddenAsCarried), outside portraits as the rules above. Being carried is not in
// the draw parms, and a pickup changes them only by chance (the bed, the lying facing), so
// CanDrawNow hands each answer's carried state to the toy before anything else, and the toy
// and the node watch for it going stale (PlushToy, "Carried holder").
//
// A baby in Simple Baby Carry's carry has no toy drawn, whatever that setting says: the mod
// draws such a baby itself and asks this worker only whether the node draws, then draws the
// node's graphic over the baby's body at the body's size (SimpleBabyCarryCompat.InCarry).
// It asks on every draw of its own, so nothing has to watch for the carry starting or ending.
//
// A statue draws the toy like any holder: CompStatue rebuilds the worn apparel, the toy's look
// comes back through ToySnapshot (the CompStatue_*_HookForMods patches), and the node's graphic
// is the toy's StatueGraphic. The "Show held toys" setting hides the node only, and only on a
// pawn: a statue's toy is part of the sculpture. The settings window redraws every holder
// when it closes (PlushToysSettings.Apply), and no statue, which no setting changes.
//
// The worker never chooses a material or a colour. A tainted toy is drawn rotten on any
// holder, a corpse at any rot stage included, because the node's graphic is then the toy's
// Tainted face (PlushToy.HandGraphic, ToyGraphics), and the base property block takes the
// colour from whatever material the node drew with.
//
// Workers are shared singletons called from the parallel pre-draw: no per-pawn state, no Unity
// asset creation, no GraphicDatabase, MaterialPool or Rand in here. The one thing written is
// the node's own toy (PlushToy.hiddenAsCarried), which no other pawn's tree touches and the
// main thread reads only outside the pre-draw. CanDrawNow is only re-run
// when the draw parms change (PawnDrawParms.ShouldRecache) or a node requests it, and a
// zoomed-out pawn is drawn from an atlas frame that stays as baked until it is marked dirty.
// So anything here that depends on state outside the draw parms needs something on the main
// thread to notice the change and call ToyUtility.RecacheHolder, as the weapon has, or a
// node whose RecacheRequested says so, as a carried holder has.
public class PawnRenderNodeWorker_HeldToy : PawnRenderNodeWorker
{
    public override bool CanDrawNow(PawnRenderNode node, PawnDrawParms parms)
    {
        // First, whatever the answer turns out to be: the watch compares against this. Not
        // from a portrait, which the carried rule does not touch: its answer says nothing of
        // what the world draw or a baked atlas frame last showed, and taking it would quiet
        // the watch for a holder picked up off screen.
        bool hiddenAsCarried = ToyUtility.HiddenAsCarried(parms.pawn);
        if (!parms.Portrait && node.apparel is PlushToy toy)
            toy.hiddenAsCarried = hiddenAsCarried;
        if (!base.CanDrawNow(node, parms))
            return false;
        if (!parms.Statue && !PlushToysMod.Settings.showHeldToys)
            return false;
        if (parms.Portrait)
            return true;
        if (parms.flags.FlagSet(PawnRenderFlags.NoBody) || hiddenAsCarried || SimpleBabyCarryCompat.InCarry(parms.pawn))
            return false;
        return parms.carriedThing == null && !ToyUtility.HandsFull(parms.pawn);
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

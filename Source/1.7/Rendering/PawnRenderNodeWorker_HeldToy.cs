using Verse;

namespace PlushToys;

// Decides when the held-toy node (PawnRenderNode_HeldToy) draws.
//
// The node hangs off the tree root (no parentTagDef), because a node is skipped whenever its
// parent cannot draw and the Body node does not draw in a bed that hides the sleeper
// (PawnRenderNodeWorker_Body, bed_showSleeperBody). So the toy shows in every bed, in its
// normal in-hand place. The one hide rule mirrors the Body worker's other branch: outside
// portraits, nothing under the NoBody flag, which only swimming sets (PawnRenderer). A statue
// shows no toy: CompStatue rebuilds worn apparel from the def alone, so the toy on it would be
// a different animal from the one the pawn held. The "Show held toys" setting hides the node
// only; the settings window redraws every holder when it closes (PlushToysSettings.Apply).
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
        if (parms.Statue || !PlushToysMod.Settings.showHeldToys)
            return false;
        return parms.Portrait || !parms.flags.FlagSet(PawnRenderFlags.NoBody);
    }
}

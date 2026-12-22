using Verse;

namespace PlushToys;

// The render node that draws a worn plush toy in its holder's hand, declared by the toy def's
// apparel.renderNodeProperties (Defs/ThingDefs/PlushToy.xml).
//
// Decompile-verified on 1.7.5028 rev893 (DynamicPawnRenderNodeSetup_Apparel.ProcessApparel):
// the node is built with Activator.CreateInstance(nodeClass, pawn, props, tree), which is why
// the constructor has exactly this shape, and node.apparel is assigned only afterwards. The
// base constructor calls the virtual MeshSetFor, so neither the constructor nor MeshSetFor may
// read apparel. GraphicFor runs later (PawnRenderNode.EnsureInitialized, main thread) with
// apparel set.
//
// MeshSetFor is left alone on purpose: with no overrideMeshSize the mesh is the holder's
// humanlike body set, whose width follows the life stage, so the toy shrinks with a child or a
// baby and the worker scales it down from there, to the share the settings give the holder's
// age (PawnRenderNodeWorker_HeldToy.ScaleFor). Neither the props' drawSize, which the def
// leaves unset, nor the graphic's own plays a part (PawnRenderNodeWorker.ScaleFor reads the
// graphic's only for animation graphic states).
//
// On a statue (the holder's renderer has a StatueColor) the graphic is the toy's StatueGraphic:
// the base worker's property block replaces the material colour with the statue's, so the art
// has to be white and whole in one colour for the stone colour to show as it does on the
// body. It is drawn under the Cutout toy shader, as a Plain face is (ToyGraphics).
//
// FOOTGUN: the graphic is chosen here, on the main thread, and is one material for every draw
// (Graphic_ToyFace). PawnRenderNode warms the invisible variant of exactly that material; a
// graphic that answered NodeGetMat with a second material by draw state would have the
// parallel pre-draw create its invisible variant (InvisibilityMatPool). A new look for the
// held toy is a new face picked here, never a branch at draw time.
public class PawnRenderNode_HeldToy : PawnRenderNode
{
    public PawnRenderNode_HeldToy(Pawn pawn, PawnRenderNodeProperties props, PawnRenderTree tree)
        : base(pawn, props, tree)
    {
    }

    public override Graphic GraphicFor(Pawn pawn)
    {
        if (apparel is PlushToy toy)
            return pawn.Drawer.renderer.StatueColor.HasValue ? toy.StatueGraphic : toy.HandGraphic;
        return apparel?.Graphic;
    }

    // The watch for a carried holder (PlushToy, "Carried holder"). The tree reads this on
    // every draw of its own, beside the draw parms (PawnRenderTree.ParallelPreDraw, 1.7.5041
    // rev1065), so a holder picked up or put down has the worker asked again in that same
    // frame. PawnRenderNode.EnsureInitialized reads it too, and takes this node's graphic
    // again while it is true, which is the toy's cached hand graphic.
    //
    // Read from the parallel pre-draw: field reads only.
    public override bool RecacheRequested =>
        base.RecacheRequested || (apparel is PlushToy toy && toy.CarriedAnswerStale(tree.pawn));

    // XOR with the art's own mirroring (ToyGraphics): a kind that ships only a west texture.
    // The def sets no flip for any facing, so this is the only thing that flips the node: the
    // mesh set already holds a mirrored mesh for west (GraphicMeshSet), and GetMesh flips
    // whatever mesh the facing gives.
    public override bool FlipGraphic(PawnDrawParms parms) =>
        base.FlipGraphic(parms) ^ (PrimaryGraphic is Graphic_ToyFace { mirrored: true });
}

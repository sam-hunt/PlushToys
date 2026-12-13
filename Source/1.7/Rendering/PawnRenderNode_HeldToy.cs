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
// baby and the props' drawSize scales it down from there. The graphic's own drawSize plays no
// part (PawnRenderNodeWorker.ScaleFor reads it only for animation graphic states).
public class PawnRenderNode_HeldToy : PawnRenderNode
{
    public PawnRenderNode_HeldToy(Pawn pawn, PawnRenderNodeProperties props, PawnRenderTree tree)
        : base(pawn, props, tree)
    {
    }

    public override Graphic GraphicFor(Pawn pawn) => (apparel as PlushToy)?.HandGraphic ?? apparel?.Graphic;

    // XOR with the art's own mirroring (ToyGraphics): a kind that ships only a west texture.
    public override bool FlipGraphic(PawnDrawParms parms) =>
        base.FlipGraphic(parms) ^ (PrimaryGraphic is Graphic_ToyFace { mirrored: true });
}

using Verse;

namespace PlushToys;

// The ribbon on a toy in a hand: a child of the held-toy node (PawnRenderNode_HeldToy),
// declared under it in the toy def's renderNodeProperties (Defs/ThingDefs/PlushToy.xml).
//
// Decompile-verified on 1.7.5041 rev1065. A node builds the nodes of its props' children in
// its own constructor (PawnRenderNode.Init) and names itself their parent, and only the
// node an apparel declares is handed that apparel, afterwards
// (DynamicPawnRenderNodeSetup_Apparel.ProcessApparel). So the toy is read from the parent,
// and only in GraphicFor, which runs later (EnsureInitialized, main thread).
//
// Being a child is what ties the ribbon to the toy with no rules of its own:
//   - it is asked to draw only when the parent drew (PawnRenderNode.AppendRequests), so the
//     held toy's hide rules are the ribbon's too;
//   - its matrix is the parent's offset, tilt and scale, then its own
//     (PawnRenderTree.TryGetMatrix), so it sits at the middle of the toy's quad whatever the
//     facing, and PawnRenderNodeWorker_ToyRibbon only has to take the toy's size back out;
//   - its layer is its own, one above the toy's.
//
// The graphic is the ribbon in the toy's colour. Nothing here watches the colour: a change
// goes through Apparel.Notify_ColorChanged, which dirties the wearer's whole tree, and that
// is also how the styling station's portraits preview one (ToyRibbon). One pooled material
// for every draw, as PawnRenderNode_HeldToy's footgun asks.
//
// A toy with no art of its animal (a blank toy, or an animal whose art could not be built;
// PlushToy.HasArt) gets none: it is drawn with the def's own texture, whose art already
// carries a bow (Defs/ThingDefs/PlushToy.xml).
public class PawnRenderNode_ToyRibbon : PawnRenderNode
{
    public PawnRenderNode_ToyRibbon(Pawn pawn, PawnRenderNodeProperties props, PawnRenderTree tree)
        : base(pawn, props, tree)
    {
    }

    public override Graphic GraphicFor(Pawn pawn) =>
        parent?.apparel is PlushToy toy && toy.HasArt ? ToyRibbon.GraphicFor(toy.RibbonColor) : null;
}

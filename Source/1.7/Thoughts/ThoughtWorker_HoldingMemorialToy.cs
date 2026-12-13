using RimWorld;
using Verse;

namespace PlushToys;

// The extra mood when the held toy is a memorial of an animal the holder was bonded to
// (Defs/ThoughtDefs/HoldingMemorialToy.xml; the memorial itself is Core/ToyMemorial.cs).
//
// Engine facts (1.7.5028 rev893):
// - The mourners are the colonists recorded on the toy when the memorial was made, not a live
//   reading of bonds: the toy keeps no reference to the dead animal, so the thought does not
//   depend on how long the game keeps that animal as a world pawn.
// - Pawn.Inhumanized() returns false unless Anomaly is active, so it is safe to call always.
//   Stage filter, despawned handling and the Psychopath nullifier are in the def, as for the
//   other holding thoughts (ThoughtUtility.CanGetThought runs them before this worker).
public class ThoughtWorker_HoldingMemorialToy : ThoughtWorker
{
    protected override ThoughtState CurrentStateInternal(Pawn p)
    {
        PlushToy toy = p.HeldToy();
        if (toy == null || !toy.IsMournedBy(p) || p.Inhumanized())
            return ThoughtState.Inactive;
        return ThoughtState.ActiveDefault;
    }
}

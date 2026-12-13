using Verse;

namespace PlushToys;

// The hediff a held toy puts on its holder (Defs/HediffDefs/HoldingToy.xml). The toy adds and
// removes it from its wear hooks; this class only makes a missed removal heal itself: the
// health tracker drops any hediff whose ShouldRemove is true on its next tick.
public class Hediff_HoldingToy : Hediff
{
    public override bool ShouldRemove => pawn.HeldToy() == null;
}

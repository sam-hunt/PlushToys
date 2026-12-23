using System.Collections.Generic;
using Verse;

namespace PlushToys;

// The hediff a held toy puts on its holder (Defs/HediffDefs/HoldingToy.xml). The toy adds and
// removes it from its wear hooks; this class makes a missed removal heal itself: the
// health tracker drops any hediff whose ShouldRemove is true on its next tick.
//
// It also hides the hediff while it does nothing. The Manipulation factor is a settings row
// (PlushToysSettings.Effects.cs), and at 100% a line in the health tab would name a cost
// that is not there. The hediff stays on the pawn either way, so a change of the row needs
// no hediff added or removed.
public class Hediff_HoldingToy : Hediff
{
    public override bool ShouldRemove => pawn.HeldToy() == null;

    public override bool Visible => base.Visible && ChangesACapacity;

    private bool ChangesACapacity
    {
        get
        {
            List<PawnCapacityModifier> mods = CapMods;
            if (mods == null)
                return false;
            for (int i = 0; i < mods.Count; i++)
            {
                if (mods[i].postFactor != 1f || mods[i].offset != 0f)
                    return true;
            }
            return false;
        }
    }
}

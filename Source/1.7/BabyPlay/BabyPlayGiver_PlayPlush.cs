using RimWorld;
using Verse;
using Verse.AI;

namespace PlushToys;

// The "play with a plush toy" baby play (Defs in 1.7/Mods/Biotech/Defs/BabyPlayDefs/).
//
// WorkGiver_PlayWithBaby walks every BabyPlayDef in random order and takes the first whose
// worker says CanDo, then asks that worker for the job (1.7.5028 rev893), so this def joins the
// random pick with no patch to the work giver. The base TryGiveJob (job on the baby, count 1)
// is what the vanilla static play uses too.
//
// CanDo is the static play's check (the adult is carrying the baby, or can reserve and reach
// it) plus one condition: the adult or the baby holds a toy. An adult is always required,
// because the work giver only offers babies to a pawn doing the work.
public class BabyPlayGiver_PlayPlush : BabyPlayGiver
{
    public override bool CanDo(Pawn pawn, Pawn baby)
    {
        if (pawn.HeldToy() == null && baby.HeldToy() == null)
            return false;
        return pawn.IsCarryingPawn(baby) || pawn.CanReserveAndReach(baby, PathEndMode.Touch, Danger.Some);
    }
}

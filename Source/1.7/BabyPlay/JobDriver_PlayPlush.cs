using System.Collections.Generic;
using RimWorld;
using Verse;
using PlushToys.Patches;
using Verse.AI;

namespace PlushToys;

// The baby play job for PLT_PlayPlush: vanilla's static play with the toy's bonus on the play
// rate.
//
// JobDriver_PlayStatic (1.7.5028 rev893) passes the cached roomPlayGainFactor to
// BabyPlayUtility.PlayTickCheckEnd as the play factor, and only computes it while it is still
// negative. So this driver fills the field first, with the room factor times the toy's own:
// 1 + 0.2 * quality factor (1.2 at normal quality). The field is saved with the job, so the
// bonus survives a reload. The toy is the baby's own if it holds one, else the adult's, read
// once as the play starts.
//
// The room factor is the one without the boost for a toy near the baby
// (BabyPlayUtility_GetRoomPlayGainFactors_Patch.WithoutToyBoost): this play's factor is
// already the toy's, and with both a held toy would count twice, past the toy box's 1.25.
//
// No playSource reaches PlayTickCheckEnd, as in the static play: a toy is worn, not a thing
// the play happens at, and a source would be read for the BabyPlayGainFactor and JoyGainFactor
// stats the toy does not have.
public class JobDriver_PlayPlush : JobDriver_PlayStatic
{
    private const float ToyBonusPerQuality = 0.2f;

    protected override IEnumerable<Toil> Play()
    {
        foreach (Toil toil in base.Play())
        {
            toil.AddPreInitAction(() =>
            {
                PlushToy toy = Baby.HeldToy() ?? pawn.HeldToy();
                float toyFactor = toy == null ? 1f : 1f + ToyBonusPerQuality * toy.QualityFactor();
                roomPlayGainFactor = BabyPlayUtility_GetRoomPlayGainFactors_Patch.WithoutToyBoost(Baby) * toyFactor;
            });
            yield return toil;
        }
    }
}

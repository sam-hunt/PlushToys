using RimWorld;
using Verse;

namespace PlushToys;

// "Show off a plush toy" (Defs/InteractionDefs/ShowOffToy.xml), part of the random social draw.
//
// Engine facts (1.7.5028 rev893): Pawn_InteractionsTracker picks an interaction by
// RandomSelectionWeight(initiator, recipient) among those CanInteractNowWith allows. Babies are
// already kept out as initiators by SocialInteractionUtility.CanInitiateRandomInteraction (the
// life stage's canInitiateSocialInteraction), so the baby check here only guards a forced call.
// The recipient's memory (recipientThought) is gained through TryGainMemory, which does not
// test Inhumanized, so an Inhumanized pawn on either side is refused here, as chitchat refuses
// its own.
//
// 0.02 against chitchat's 1 makes it rare enough to be a small surprise.
//
// The log entry is vanilla's own plain one, built from the def's rules: it says "plush toy"
// and names neither the animal nor the toy, so nothing is kept per show-off.
public class InteractionWorker_ShowOffToy : InteractionWorker
{
    private const float Weight = 0.02f;

    public override float RandomSelectionWeight(Pawn initiator, Pawn recipient)
    {
        if (initiator.DevelopmentalStage.Baby() || initiator.HeldToy() == null)
            return 0f;
        if (initiator.Inhumanized() || recipient.Inhumanized())
            return 0f;
        return Weight;
    }
}

using System.Collections.Generic;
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
// Interacted (virtual on InteractionWorker, same signature in 1.7.5028 rev893) records the
// toy's animal and nickname as pending for GameComponent_ShowOffLog. TryInteractWith calls it
// after the thoughts and skill gains and before it builds the log entry; between the two it
// only makes the interaction bubble mote and sets the last-interaction fields, none of which
// add to the play log, so the next PlayLog.Add is this interaction's own entry. Interacted is
// skipped when a social fight starts, and the entry then reads "plush toy".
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

    public override void Interacted(Pawn initiator, Pawn recipient, List<RulePackDef> extraSentencePacks,
        out string letterText, out string letterLabel, out LetterDef letterDef, out LookTargets lookTargets)
    {
        base.Interacted(initiator, recipient, extraSentencePacks, out letterText, out letterLabel, out letterDef,
            out lookTargets);
        PlushToy toy = initiator.HeldToy();
        GameComponent_ShowOffLog.SetPending(initiator, toy?.Kind, toy?.Nickname);
    }
}

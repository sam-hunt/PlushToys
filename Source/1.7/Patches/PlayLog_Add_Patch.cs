using HarmonyLib;
using RimWorld;
using Verse;

namespace PlushToys.Patches;

// Maps a show-off's log entry to the toy's animal and nickname in GameComponent_ShowOffLog.
//
// PlayLog.Add(LogEntry entry) (public, void, Verse.PlayLog, 1.7.5028 rev893) inserts the entry
// at the head of the play log. Pawn_InteractionsTracker.TryInteractWith calls it with the plain
// PlayLogEntry_Interaction it builds right after the worker's Interacted, which is where
// InteractionWorker_ShowOffToy records them as pending. The prefix hands the next added entry
// to the component, which maps it only when it is a plain show-off entry of the pending
// initiator in the same tick, and clears the pending record either way.
//
// A prefix that never skips the original, ahead of every other patch on the method: an entry
// has its id from its constructor, and its text is cached the first time it is read
// (LogEntry.ToGameStringFromPOV), so a mod that reads an entry as it is added (a speech
// bubble, say) must find the record already there or it would cache "plush toy".
//
// intDef and initiator are protected fields of PlayLogEntry_Interaction; they are read through
// field-ref delegates, and only while a record is pending, so every other Add costs one static
// read. LogEntry.LogID is the public id accessor.
[HarmonyPatch(typeof(PlayLog), nameof(PlayLog.Add))]
public static class PlayLog_Add_Patch
{
    private static readonly AccessTools.FieldRef<PlayLogEntry_Interaction, InteractionDef> IntDef =
        AccessTools.FieldRefAccess<PlayLogEntry_Interaction, InteractionDef>("intDef");

    private static readonly AccessTools.FieldRef<PlayLogEntry_Interaction, Pawn> Initiator =
        AccessTools.FieldRefAccess<PlayLogEntry_Interaction, Pawn>("initiator");

    [HarmonyPriority(Priority.First)]
    public static void Prefix(LogEntry entry)
    {
        if (!GameComponent_ShowOffLog.HasPending)
            return;
        if (entry != null && entry.GetType() == typeof(PlayLogEntry_Interaction))
        {
            var interaction = (PlayLogEntry_Interaction)entry;
            GameComponent_ShowOffLog.Notify_EntryAdded(entry, IntDef(interaction), Initiator(interaction));
        }
        else
        {
            GameComponent_ShowOffLog.Notify_EntryAdded(entry, null, null);
        }
    }
}

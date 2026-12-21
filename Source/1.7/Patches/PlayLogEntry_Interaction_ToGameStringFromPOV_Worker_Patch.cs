using System;
using System.Collections.Generic;
using HarmonyLib;
using RimWorld;
using Verse;

namespace PlushToys.Patches;

// Gives a show-off log entry its text with the toy's animal and nickname
// (GameComponent_ShowOffLog).
//
// PlayLogEntry_Interaction.ToGameStringFromPOV_Worker(Thing pov, bool forceLog) is protected
// override string (Verse, 1.7.5028 rev893), called virtually from LogEntry.ToGameStringFromPOV,
// which caches the result per point of view. Harmony patches it like any method with a body.
// The only vanilla subclass, PlayLogEntry_InteractionWithMany, overrides it without calling
// base, so the prefix sees only plain entries and their subclasses from mods; it skips anything
// but the exact vanilla type. The vanilla body calls base.GenerateGrammarRequest()
// non-virtually, which is why the text is built here rather than by adding rules there.
//
// The prefix lets vanilla run unless the entry's def is PLT_ShowOffToy, both pawns are set, the
// point of view is one of them, and the side table has a kind for the entry's id. The injected
// fields are PlayLogEntry_Interaction's own protected fields, with their declared types:
// intDef InteractionDef, initiator and recipient Pawn, extraSentencePacks List<RulePackDef>.
// A miss anywhere, or an exception while building, leaves the vanilla text, which the def's rules
// make read "plush toy".
[HarmonyPatch(typeof(PlayLogEntry_Interaction), "ToGameStringFromPOV_Worker")]
public static class PlayLogEntry_Interaction_ToGameStringFromPOV_Worker_Patch
{
    public static bool Prefix(PlayLogEntry_Interaction __instance, Thing pov, bool forceLog, ref string __result,
        InteractionDef ___intDef, Pawn ___initiator, Pawn ___recipient, List<RulePackDef> ___extraSentencePacks)
    {
        if (___intDef == null || ___intDef != PLT_DefOf.PLT_ShowOffToy || __instance.GetType() != typeof(PlayLogEntry_Interaction))
            return true;
        if (___initiator == null || ___recipient == null || (pov != ___initiator && pov != ___recipient))
            return true;
        GameComponent_ShowOffLog table = GameComponent_ShowOffLog.Instance;
        PawnKindDef kind = table?.KindFor(__instance.LogID);
        if (kind == null)
            return true;
        try
        {
            __result = GameComponent_ShowOffLog.BuildText(__instance.LogID, ___intDef, ___initiator, ___recipient,
                ___extraSentencePacks, kind, table.NameFor(__instance.LogID), pov, forceLog);
            return false;
        }
        catch (Exception e)
        {
            Log.ErrorOnce($"[Plush Toys] Could not build the show-off log text, using the plain one: {e}", 0x504C5402);
            return true;
        }
    }
}

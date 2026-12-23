using HarmonyLib;
using Verse;
using Verse.Grammar;

namespace PlushToys.Patches;

// Gives a show-off's log entry the grammar rules that name the toy's animal and nickname
// (GameComponent_ShowOffLog), so the sentence vanilla builds for it says them.
//
// LogEntry.GenerateGrammarRequest() (protected virtual, Verse, 1.7.5041 rev1065) returns an
// empty request, which each kind of entry goes on to fill. PlayLogEntry_Interaction does not
// override it: its ToGameStringFromPOV_Worker calls it as base.GenerateGrammarRequest(), adds
// the def's rule pack and both pawns' rules to what comes back, and resolves that. The toy's
// rules and constants (ToyGrammar) added to the request here therefore reach the def's rules
// (Defs/InteractionDefs/ShowOffToy.xml), and the sentence stays vanilla's own to build, with
// whatever another mod does to that method.
//
// The postfix acts on an entry of the exact vanilla type whose id the side table has a kind
// for, which only a show-off's entry has. Every other entry of any kind costs it a type test
// (the battle log's entries start from the same base method), and a text is built once per
// point of view and then cached (LogEntry.ToGameStringFromPOV). An entry without a record
// gets nothing, and the def's rules make it read "plush toy".
//
// The worker clears its request before each extra sentence pack, so such a sentence would not
// have the toy's rules. A show-off has none (InteractionWorker_ShowOffToy adds no pack).
//
// The patched body is a single return, the kind a JIT inlines into its callers: this relies
// on Harmony keeping a patched method from being inlined, as the CompStatue hook patches do,
// and the visual probe's show-off log check is the proof that it runs (Probe_QualityAndLog).
[HarmonyPatch(typeof(LogEntry), "GenerateGrammarRequest")]
public static class LogEntry_GenerateGrammarRequest_Patch
{
    public static void Postfix(LogEntry __instance, ref GrammarRequest __result)
    {
        if (__instance.GetType() != typeof(PlayLogEntry_Interaction))
            return;
        GameComponent_ShowOffLog table = GameComponent_ShowOffLog.Instance;
        PawnKindDef kind = table?.KindFor(__instance.LogID);
        if (kind == null)
            return;
        ToyGrammar.AddToyRules(ref __result, kind, table.NameFor(__instance.LogID));
    }
}

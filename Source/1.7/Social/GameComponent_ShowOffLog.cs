using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;
using Verse.Grammar;

namespace PlushToys;

// Remembers which animal a show-off's toy was and what it was called, so the social log can
// say "Ann showed off her husky plush toy Bella to Bob" and keep saying it after the toy
// changes, is renamed or is destroyed, and after a save and load.
//
// The play log itself only ever holds plain vanilla PlayLogEntry_Interaction objects. This
// component is a side table from a log entry's id (LogEntry.LogID) to the toy's PawnKindDef,
// with a second one to its nickname for a toy that had one:
//   - InteractionWorker_ShowOffToy.Interacted stashes the initiator, the kind and the nickname
//     as pending; the postfix on PlayLog.Add (Patches/PlayLog_Add_Patch.cs) maps the entry
//     TryInteractWith adds next to them and clears the pending record either way.
//   - The prefix on PlayLogEntry_Interaction.ToGameStringFromPOV_Worker
//     (Patches/PlayLogEntry_Interaction_ToGameStringFromPOV_Worker_Patch.cs) calls BuildText for
//     a show-off entry with a record, which resolves the def's rules with the ANIMAL_ rules of
//     the kind and the constant TOY_hasAnimal, and for a named toy the rule TOY_name and the
//     constant TOY_hasName. Any entry without a record falls through to vanilla, and the def's
//     rules read "plush toy" (Defs/InteractionDefs/ShowOffToy.xml).
//
// A nickname is only kept beside a kind: an entry has a name record only if it has a kind
// record. A relic has no nickname (PlushToy), so its show-off names the animal alone.
//
// Engine facts (1.7.5028 rev893, decompile-verified):
//   - Game.FillComponents creates every GameComponent subclass with Activator.CreateInstance(
//     type, game), so the (Game) constructor is required, and a save without this component
//     gets a fresh one.
//   - Game.ExposeData saves components with Scribe_Collections LookMode.Deep. If this mod is
//     removed, ScribeExtractor.SaveableFromNode cannot find the Class, logs "Could not find
//     class", falls back to the abstract GameComponent, fails to instantiate it and logs
//     "SaveableFromNode exception", and returns null; Game.FillComponents then drops nulls
//     from the list. Two logged errors on that one load, nothing left behind.
//   - Scribe_Collections.Look for a Dictionary with Value keys and Def values builds the
//     dictionary during LoadingVars. A value whose def is gone loads as null after
//     ScribeExtractor.DefFromNode logs "Could not load reference", and BuildDictionary keeps
//     the null, so PostLoadInit drops those entries. A dictionary whose node is missing from
//     the save loads as null.
//   - PlayLog.AllEntries is the live list (newest first, capped at 150 by ReduceToCapacity), so
//     ids no longer in it are pruned when saving.
//   - GrammarResolver: a rule's constant constraint reads a missing constant as "" (Rule.
//     ValidateConstraints), so "TOY_hasAnimal==true" fails and "!=true" passes with no constant.
//   - LogEntry.ToGameStringFromPOV seeds Rand with logID around the worker and caches the text
//     per point of view; BuildText seeds it again so the sentence is stable on every read.
//   - The resolver expands every [symbol] in a rule's output, a Rule_String made in code
//     included, so a nickname is recorded only if GrammarResolver.ContainsSpecialChars passes
//     it, the test vanilla's own naming windows refuse a faction or settlement name by. The
//     rename window cannot type such a name (CharacterCardUtility.ValidNameRegex); a namer
//     from a mod could make one.
public class GameComponent_ShowOffLog : GameComponent
{
    private const string HasAnimalConstant = "TOY_hasAnimal";
    private const string AnimalPrefix = "ANIMAL";
    private const string HasNameConstant = "TOY_hasName";
    private const string NameRule = "TOY_name";

    private Dictionary<int, PawnKindDef> kindsByLogId = new Dictionary<int, PawnKindDef>();
    private Dictionary<int, string> namesByLogId = new Dictionary<int, string>();

    // The show-off whose log entry has not been added yet. Static because the worker has no
    // game reference; the tick guards against a record from another game or an earlier tick.
    private static Pawn pendingInitiator;
    private static PawnKindDef pendingKind;
    private static string pendingName;
    private static int pendingTick = -1;

    public GameComponent_ShowOffLog(Game game)
    {
        ClearPending();
    }

    public static GameComponent_ShowOffLog Instance => Current.Game?.GetComponent<GameComponent_ShowOffLog>();

    public IReadOnlyDictionary<int, PawnKindDef> KindsByLogId => kindsByLogId;

    public PawnKindDef KindFor(int logId) => kindsByLogId.TryGetValue(logId, out PawnKindDef kind) ? kind : null;

    // The nickname the entry's toy had when it was shown, or null.
    public string NameFor(int logId) => namesByLogId.TryGetValue(logId, out string name) ? name : null;

    // Called from the worker's Interacted, inside TryInteractWith, before its log entry is made.
    // The name is the toy's nickname, or null.
    public static void SetPending(Pawn initiator, PawnKindDef kind, string name)
    {
        if (initiator == null || !HasLabel(kind) || Find.TickManager == null)
        {
            ClearPending();
            return;
        }
        pendingInitiator = initiator;
        pendingKind = kind;
        pendingName = Resolvable(name) ? name : null;
        pendingTick = Find.TickManager.TicksGame;
    }

    public static bool HasPending => pendingInitiator != null;

    // Called for every PlayLog.Add. Maps the entry to the pending kind and name when it is the
    // show-off of the pending initiator in the same tick, and clears the pending record in
    // every case.
    public static void Notify_EntryAdded(LogEntry entry, InteractionDef intDef, Pawn initiator)
    {
        if (pendingInitiator == null)
            return;
        try
        {
            if (intDef == PLT_DefOf.PLT_ShowOffToy && initiator == pendingInitiator
                && Find.TickManager != null && Find.TickManager.TicksGame == pendingTick)
            {
                Instance?.Record(entry.LogID, pendingKind, pendingName);
            }
        }
        finally
        {
            ClearPending();
        }
    }

    private void Record(int logId, PawnKindDef kind, string name)
    {
        kindsByLogId.SetOrAdd(logId, kind);
        if (name != null)
            namesByLogId.SetOrAdd(logId, name);
        else
            namesByLogId.Remove(logId);
    }

    private static void ClearPending()
    {
        pendingInitiator = null;
        pendingKind = null;
        pendingName = null;
        pendingTick = -1;
    }

    private static bool HasLabel(PawnKindDef kind) => kind != null && !kind.label.NullOrEmpty();

    // True for a name the grammar resolver would leave as it is.
    private static bool Resolvable(string name) =>
        !name.NullOrEmpty() && !GrammarResolver.ContainsSpecialChars(name);

    public override void ExposeData()
    {
        if (Scribe.mode == LoadSaveMode.Saving)
            Prune();
        Scribe_Collections.Look(ref kindsByLogId, "kindsByLogId", LookMode.Value, LookMode.Def);
        Scribe_Collections.Look(ref namesByLogId, "namesByLogId", LookMode.Value, LookMode.Value);
        if (Scribe.mode == LoadSaveMode.PostLoadInit)
        {
            kindsByLogId ??= new Dictionary<int, PawnKindDef>();
            namesByLogId ??= new Dictionary<int, string>();
            foreach (int id in kindsByLogId.Where(pair => pair.Value == null).Select(pair => pair.Key).ToList())
                kindsByLogId.Remove(id);
            foreach (int id in namesByLogId.Where(pair => !kindsByLogId.ContainsKey(pair.Key) || !Resolvable(pair.Value))
                         .Select(pair => pair.Key).ToList())
                namesByLogId.Remove(id);
        }
    }

    // Drops records whose entry has left the play log.
    private void Prune()
    {
        List<LogEntry> entries = Find.PlayLog?.AllEntries;
        if (entries == null || kindsByLogId.Count == 0)
            return;
        var live = new HashSet<int>();
        for (int i = 0; i < entries.Count; i++)
        {
            if (entries[i] != null)
                live.Add(entries[i].LogID);
        }
        foreach (int id in kindsByLogId.Keys.Where(id => !live.Contains(id)).ToList())
            kindsByLogId.Remove(id);
        foreach (int id in namesByLogId.Keys.Where(id => !live.Contains(id)).ToList())
            namesByLogId.Remove(id);
    }

    // The entry's sentence from the initiator's or the recipient's point of view, with the
    // toy's animal and, where name is not null, its nickname. The caller has checked the pawns
    // and the point of view.
    public static string BuildText(int logId, InteractionDef intDef, Pawn initiator, Pawn recipient,
        List<RulePackDef> extraSentencePacks, PawnKindDef kind, string name, Thing pov, bool forceLog)
    {
        Rand.PushState();
        try
        {
            Rand.Seed = logId;
            RulePack pack = pov == recipient && intDef.logRulesRecipient != null
                ? intDef.logRulesRecipient
                : intDef.logRulesInitiator;
            GrammarRequest request = default;
            request.IncludesBare.Add(pack);
            AddCommonRules(ref request, initiator, recipient, kind, name);
            string text = GrammarResolver.Resolve("r_logentry", request, "show off plush toy", forceLog);

            if (extraSentencePacks != null)
            {
                foreach (RulePackDef extra in extraSentencePacks)
                {
                    GrammarRequest extraRequest = default;
                    extraRequest.Includes.Add(extra);
                    AddCommonRules(ref extraRequest, initiator, recipient, kind, name);
                    text += " " + GrammarResolver.Resolve(extra.FirstRuleKeyword, extraRequest, "extraSentencePack",
                        forceLog, extra.FirstUntranslatedRuleKeyword);
                }
            }
            return text;
        }
        finally
        {
            Rand.PopState();
        }
    }

    private static void AddCommonRules(ref GrammarRequest request, Pawn initiator, Pawn recipient, PawnKindDef kind,
        string name)
    {
        request.Rules.AddRange(GrammarUtility.RulesForPawn("INITIATOR", initiator, request.Constants));
        request.Rules.AddRange(GrammarUtility.RulesForPawn("RECIPIENT", recipient, request.Constants));
        if (HasLabel(kind))
        {
            request.Rules.AddRange(GrammarUtility.RulesForDef(AnimalPrefix, kind));
            request.Constants[HasAnimalConstant] = "true";
        }
        if (Resolvable(name))
        {
            request.Rules.Add(new Rule_String(NameRule, name));
            request.Constants[HasNameConstant] = "true";
        }
    }
}

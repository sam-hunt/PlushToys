using HarmonyLib;
using RimWorld;
using Verse;
using Verse.Grammar;

namespace PlushToys.Patches;

// The description of a statue that holds a toy gains a sentence naming the toy: its animal
// and, for a toy that has one, its nickname.
//
// CompStatue.GenerateImageDescription (1.7.5041 rev1065) resolves the statue's description
// from its rule pack with the rules of its fake pawn alone, under its saved descriptionSeed,
// and returns null before the fake pawn exists. The Art tab shows the text (ITab_Art) and so
// does the letter for a masterwork or legendary statue (QualityUtility.SendCraftNotification).
// Nothing in it comes from the pawn's apparel, and a prop it gives the statue is a random one.
//
// The postfix resolves PLT_StatueToy (Defs/RulePackDefs/StatueToy.xml) with the fake pawn's
// SUBJECT rules and the rules of the toy the fake pawn holds (ToyGrammar), the copy that
// CompStatue_InitFakePawn_HookForMods_Patch gave the subject's look and nickname, so the
// sentence names the toy the statue draws. It is seeded as vanilla's text is, so it reads the
// same each time, and joined to it by a Keyed string a language can take the space out of. A
// toy with no animal, or whose animal has no label, adds nothing.
[HarmonyPatch(typeof(CompStatue), nameof(CompStatue.GenerateImageDescription))]
public static class CompStatue_GenerateImageDescription_Patch
{
    public static void Postfix(ref TaggedString __result, Pawn ___fakePawn, int ___descriptionSeed)
    {
        if (__result.NullOrEmpty())
            return;
        PlushToy toy = ___fakePawn.HeldToy();
        if (toy == null || !ToyGrammar.HasLabel(toy.Look.Source))
            return;
        GrammarRequest request = default;
        request.Includes.Add(PLT_DefOf.PLT_StatueToy);
        request.Rules.AddRange(GrammarUtility.RulesForPawn("SUBJECT", ___fakePawn, request.Constants));
        ToyGrammar.AddToyRules(ref request, toy.Look.Source, toy.Nickname);
        string sentence;
        Rand.PushState(___descriptionSeed);
        try
        {
            sentence = GrammarResolver.Resolve("r_statue_toy", request, "statue toy");
        }
        finally
        {
            Rand.PopState();
        }
        if (!sentence.NullOrEmpty())
            __result = "PLT_StatueDescriptionWithToy".Translate(__result, sentence);
    }
}

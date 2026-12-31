using Verse;
using Verse.Grammar;

namespace PlushToys;

// The grammar rules that name a toy in generated text: the sentence a statue's description
// gains (CompStatue_GenerateImageDescription_Patch). A rule pack reads them as:
//   - [ANIMAL_label], [ANIMAL_indefinite], [ANIMAL_labelPlural], ... for a toy type that
//     has a label, the look's kind or its fish (ToyLook.Source);
//   - [TOY_name] and the constant TOY_hasName set to true, for a nickname.
//
// Engine facts (1.7.5041 rev1065, decompile-verified):
//   - A rule's constant constraint reads a missing constant as "" (Rule.ValidateConstraints),
//     so "TOY_hasName==true" fails and "!=true" passes with no constant.
//   - The resolver expands every [symbol] in a rule's output, a Rule_String made in code
//     included, so a nickname is used only if GrammarResolver.ContainsSpecialChars passes it,
//     the test vanilla's own naming windows refuse a faction or settlement name by. The
//     rename window cannot type such a name (CharacterCardUtility.ValidNameRegex); a namer
//     from a mod could make one.
public static class ToyGrammar
{
    private const string AnimalPrefix = "ANIMAL";
    private const string NameRule = "TOY_name";
    private const string HasNameConstant = "TOY_hasName";

    public static bool HasLabel(Def type) => type != null && !type.label.NullOrEmpty();

    // True for a name the grammar resolver would leave as it is.
    private static bool Resolvable(string name) =>
        !name.NullOrEmpty() && !GrammarResolver.ContainsSpecialChars(name);

    // Adds the toy's rules and constant. The type and the name may each be null.
    public static void AddToyRules(ref GrammarRequest request, Def type, string name)
    {
        if (HasLabel(type))
            request.Rules.AddRange(GrammarUtility.RulesForDef(AnimalPrefix, type));
        if (Resolvable(name))
        {
            request.Rules.Add(new Rule_String(NameRule, name));
            request.Constants[HasNameConstant] = "true";
        }
    }
}

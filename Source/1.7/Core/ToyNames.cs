using System;
using RimWorld;
using Verse;

namespace PlushToys;

// The nicknames toys are made with: a toy is named as a tamed animal or a colony mechanoid of
// its kind would be.
//
// The namer is looked up the way PawnBioAndNameGenerator.GenerateFullPawnName looks it up for a
// non-human pawn (1.7.5028 rev893): the kind's own name maker (PawnKindDef.GetNameMaker), then
// its race's generator (RaceProperties.GetNameGenerator), each with a female pack that falls
// back to the general one. In the game's own defs that is the animal pair on AnimalThingBase
// (animals, insectoids and dryads) and NamerMech on mechanoids and drones, which exists only
// with Biotech. A kind with neither, as every Anomaly entity is, has no namer: its toys are
// made without a nickname and the rename window offers no Randomize.
//
// A toy has no gender. The female art is named from the female pack, the body art of a life
// stage that has female art from the male one (a bull, a stag), and any other look from
// either at random, so toys are not all given male names.
public static class ToyNames
{
    // Vanilla's limit on a nickname (Dialog_NamePawn).
    public const int MaxLength = 16;

    public static RulePackDef NamerFor(PawnKindDef kind, Gender gender) =>
        kind == null ? null : kind.GetNameMaker(gender) ?? kind.RaceProps.GetNameGenerator(gender);

    public static bool HasNamer(ToyLook look) =>
        NamerFor(look.kind, Gender.Male) != null || NamerFor(look.kind, Gender.Female) != null;

    // True when a toy changing from one look to the other calls for a different kind of name:
    // its kind's namer changes, or it moves to or from the female art.
    public static bool NamedDifferently(ToyLook from, ToyLook to) =>
        NamerFor(from.kind, Gender.Male) != NamerFor(to.kind, Gender.Male) || from.female != to.female;

    // A nickname for the look, or null when its kind has no namer or it is no look at all (a
    // blank toy). As vanilla does for a pawn, a name some pawn in the game already has is
    // rolled again.
    public static string Generate(ToyLook look)
    {
        if (!look.IsValid)
            return null;
        RulePackDef namer = NamerFor(look.kind, GenderFor(look));
        if (namer == null)
            return null;
        Predicate<string> unused = null;
        if (Current.Game?.World != null)
            unused = name => !new NameSingle(name).UsedThisGame;
        return NameGenerator.GenerateName(namer, unused);
    }

    private static Gender GenderFor(ToyLook look)
    {
        if (look.female)
            return Gender.Female;
        if (ToyPool.HasFemaleArt(look.kind, look.lifeStageIndex))
            return Gender.Male;
        return Rand.Bool ? Gender.Male : Gender.Female;
    }
}

using System;
using Verse;

namespace PlushToys;

// Which animal art a toy borrows: a pawn kind and, where the kind has them, one of its variant
// looks, or an item whose picture is the animal (a fish, which the game has as an item alone).
// A look has a kind or an item, never both. A value type so a toy, the picker and the graphic
// cache can pass and compare it freely.
public struct ToyLook : IEquatable<ToyLook>
{
    public PawnKindDef kind;

    // The item a toy borrows its art from where no pawn kind has it (ToyPool, "Fish"), or
    // null. Such a look is the item's one picture: the three fields below keep their
    // defaults.
    public ThingDef item;

    // Index into kind.lifeStages: the stage whose art the toy borrows. 0 is the youngest. An
    // older stage is a look of its own only where its art differs (ToyPool.LooksOf), and then
    // this is the youngest stage that has that art.
    public int lifeStageIndex;

    // Use the stage's female body texture where it has one. Ignored when altIndex is set:
    // vanilla lets an alternate skin take precedence over gender.
    public bool female;

    // Index into kind.alternateGraphics, or -1 for the normal skin.
    public int altIndex;

    public ToyLook(PawnKindDef kind, bool female = false, int altIndex = -1, int lifeStageIndex = 0)
    {
        this.kind = kind;
        item = null;
        this.lifeStageIndex = lifeStageIndex;
        this.female = female;
        this.altIndex = altIndex;
    }

    public ToyLook(ThingDef item)
    {
        kind = null;
        this.item = item;
        lifeStageIndex = 0;
        female = false;
        altIndex = -1;
    }

    public readonly bool IsValid => kind != null || item != null;

    // The def the look's art comes from, its kind or its item: what the look is named by,
    // sorted by and logged as. Null for no look.
    public readonly Def Source => (Def)kind ?? item;

    // Saves and loads a look among its owner's own fields. The kind and the item are def
    // references, so each comes back null when its mod is gone.
    public static void Expose(ref ToyLook look)
    {
        Scribe_Defs.Look(ref look.kind, "toyKind");
        Scribe_Defs.Look(ref look.item, "toyItem");
        Scribe_Values.Look(ref look.lifeStageIndex, "toyLifeStage", 0);
        Scribe_Values.Look(ref look.female, "toyFemale", false);
        Scribe_Values.Look(ref look.altIndex, "toyAlt", -1);
    }

    public readonly bool Equals(ToyLook other) =>
        kind == other.kind && item == other.item && lifeStageIndex == other.lifeStageIndex
        && female == other.female && altIndex == other.altIndex;

    public override readonly bool Equals(object obj) => obj is ToyLook other && Equals(other);

    public override readonly int GetHashCode() =>
        HashCode.Combine(kind, item, lifeStageIndex, female, altIndex);

    public static bool operator ==(ToyLook a, ToyLook b) => a.Equals(b);

    public static bool operator !=(ToyLook a, ToyLook b) => !a.Equals(b);
}

using System;
using Verse;

namespace PlushToys;

// Which animal art a toy borrows: a pawn kind and, where the kind has them, one of its variant
// looks. A value type so a toy, the picker and the graphic cache can pass and compare it freely.
public struct ToyLook : IEquatable<ToyLook>
{
    public PawnKindDef kind;

    // Index into kind.lifeStages. Always 0 (the youngest stage) for now; carried so a later
    // version can offer the other stages without a save migration.
    public int lifeStageIndex;

    // Use the stage's female body texture where it has one. Ignored when altIndex is set:
    // vanilla lets an alternate skin take precedence over gender.
    public bool female;

    // Index into kind.alternateGraphics, or -1 for the normal skin.
    public int altIndex;

    public ToyLook(PawnKindDef kind, bool female = false, int altIndex = -1)
    {
        this.kind = kind;
        lifeStageIndex = 0;
        this.female = female;
        this.altIndex = altIndex;
    }

    public readonly bool IsValid => kind != null;

    public readonly bool Equals(ToyLook other) =>
        kind == other.kind && lifeStageIndex == other.lifeStageIndex && female == other.female
        && altIndex == other.altIndex;

    public override readonly bool Equals(object obj) => obj is ToyLook other && Equals(other);

    public override readonly int GetHashCode() =>
        HashCode.Combine(kind, lifeStageIndex, female, altIndex);

    public static bool operator ==(ToyLook a, ToyLook b) => a.Equals(b);

    public static bool operator !=(ToyLook a, ToyLook b) => !a.Equals(b);
}

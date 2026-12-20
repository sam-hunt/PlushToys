using System;
using Verse;

namespace PlushToys;

// Which animal art a toy borrows: a pawn kind and, where the kind has them, one of its variant
// looks. A value type so a toy, the picker and the graphic cache can pass and compare it freely.
public struct ToyLook : IEquatable<ToyLook>
{
    public PawnKindDef kind;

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
        this.lifeStageIndex = lifeStageIndex;
        this.female = female;
        this.altIndex = altIndex;
    }

    public readonly bool IsValid => kind != null;

    // Saves and loads a look among its owner's own fields. The kind is a def reference, so
    // it comes back null when its mod is gone.
    public static void Expose(ref ToyLook look)
    {
        Scribe_Defs.Look(ref look.kind, "toyKind");
        Scribe_Values.Look(ref look.lifeStageIndex, "toyLifeStage", 0);
        Scribe_Values.Look(ref look.female, "toyFemale", false);
        Scribe_Values.Look(ref look.altIndex, "toyAlt", -1);
    }

    public readonly bool Equals(ToyLook other) =>
        kind == other.kind && lifeStageIndex == other.lifeStageIndex && female == other.female
        && altIndex == other.altIndex;

    public override readonly bool Equals(object obj) => obj is ToyLook other && Equals(other);

    public override readonly int GetHashCode() =>
        HashCode.Combine(kind, lifeStageIndex, female, altIndex);

    public static bool operator ==(ToyLook a, ToyLook b) => a.Equals(b);

    public static bool operator !=(ToyLook a, ToyLook b) => !a.Equals(b);
}

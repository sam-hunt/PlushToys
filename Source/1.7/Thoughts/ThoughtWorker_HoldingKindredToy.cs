using RimWorld;
using Verse;

namespace PlushToys;

// The extra mood when the held toy is modeled on an animal the holder is bonded to or
// venerates (Defs/ThoughtDefs/HoldingKindredToy.xml).
//
// Engine facts (1.7.5028 rev893):
// - Pawn.Ideo is null for a pawn without an ideo tracker (babies) and for any pawn when
//   Ideology is off; Ideo.IsVeneratedAnimal(ThingDef) also returns false without Ideology. No DLC
//   def is referenced here, so the class loads and runs without the DLC.
// - Bonds are direct relations (PawnRelationDefOf.Bond, a Core def). A relation's other pawn
//   can be a dead animal that is still referenced, so the match requires it to be alive.
// - Pawn.Inhumanized() returns false unless Anomaly is active.
//
// The match is on the race ThingDef, so a bonded dog counts for every dog toy.
public class ThoughtWorker_HoldingKindredToy : ThoughtWorker
{
    protected override ThoughtState CurrentStateInternal(Pawn p)
    {
        PlushToy toy = p.HeldToy();
        ThingDef race = toy?.Kind?.race;
        if (race == null || p.Inhumanized())
            return ThoughtState.Inactive;
        if (p.Ideo != null && p.Ideo.IsVeneratedAnimal(race))
            return ThoughtState.ActiveDefault;
        if (p.relations == null)
            return ThoughtState.Inactive;
        var relations = p.relations.DirectRelations;
        for (int i = 0; i < relations.Count; i++)
        {
            DirectPawnRelation relation = relations[i];
            if (relation.def == PawnRelationDefOf.Bond && relation.otherPawn is { Dead: false } other && other.def == race)
                return ThoughtState.ActiveDefault;
        }
        return ThoughtState.Inactive;
    }
}

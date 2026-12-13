using RimWorld;
using Verse;

namespace PlushToys;

// The situational mood for holding a toy (Defs/ThoughtDefs/HoldingToyMood.xml).
//
// Engine facts (1.7.5028 rev893):
// - ThoughtWorker.CurrentState runs ThoughtUtility.CanGetThought first (stage filter,
//   validWhileDespawned, nullifying traits), then CurrentStateInternal. The returned stage index
//   is clamped to the def's stage count (ThoughtState.StageIndexFor).
// - Thought.MoodOffset multiplies the stage's baseMoodEffect by Worker.MoodMultiplier, which is
//   where a toy's quality comes in.
// - Pawn.Inhumanized() returns false unless Anomaly is active, so it is safe to call always.
//
// Stage 0 is a baby, 1 a child, 2 anyone older.
public class ThoughtWorker_HoldingToy : ThoughtWorker
{
    protected override ThoughtState CurrentStateInternal(Pawn p)
    {
        if (p.HeldToy() == null || p.Inhumanized())
            return ThoughtState.Inactive;
        DevelopmentalStage stage = p.DevelopmentalStage;
        return ThoughtState.ActiveAtStage(stage.Baby() ? 0 : stage.Child() ? 1 : 2);
    }

    public override float MoodMultiplier(Pawn p)
    {
        PlushToy toy = p.HeldToy();
        return toy == null ? 1f : toy.QualityFactor();
    }
}

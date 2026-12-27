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
//   where a toy's quality comes in. The stages' own numbers are settings rows
//   (PlushToysSettings.Effects.cs), which can take one below zero, a bad thought, or to
//   zero, where the thought is not given: it would sit in the Needs tab as a mood of nothing.
// - Pawn.Inhumanized() returns false unless Anomaly is active, so it is safe to call always.
//
// Stage 0 is a baby, 1 a child, 2 anyone older. An adult with The Sims Traits' Childish trait
// takes the child's stage (SimsTraitsCompat has why).
public class ThoughtWorker_HoldingToy : ThoughtWorker
{
    protected override ThoughtState CurrentStateInternal(Pawn p)
    {
        if (p.HeldToy() == null || p.Inhumanized())
            return ThoughtState.Inactive;
        DevelopmentalStage stage = p.DevelopmentalStage;
        int index = stage.Baby() ? 0 : stage.Child() || SimsTraitsCompat.IsChildish(p) ? 1 : 2;
        if (index < def.stages.Count && def.stages[index].baseMoodEffect == 0f)
            return ThoughtState.Inactive;
        return ThoughtState.ActiveAtStage(index);
    }

    public override float MoodMultiplier(Pawn p)
    {
        PlushToy toy = p.HeldToy();
        return toy == null ? 1f : toy.QualityFactor();
    }
}

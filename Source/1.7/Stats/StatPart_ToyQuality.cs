using System.Collections.Generic;
using RimWorld;
using Verse;

namespace PlushToys;

// Scales a held toy's equippedStatOffsets by its quality (ToyUtility.QualityFactor). Installed
// from C# on every stat the toy's def offsets (Install, called from Startup.Run), so the
// Biotech LearningRateFactor needs no gated XML and any offset later added to the def is
// covered.
//
// Engine facts (1.7.5028 rev893, decompile-verified):
//   - StatWorker.StatOffsetFromGear(gear, stat) reads the def's offset and, when it is nonzero,
//     runs every part in stat.parts with StatRequest.For(gear). StatRequest.For(Thing) keeps the
//     thing as req.Thing and reads its quality. That one method feeds the holder's stat value
//     (StatWorker.GetValueUnfinalized), the holder's "Relevant gear" explanation line
//     (StatWorker.InfoTextLineFromGear) and the toy's own info card entry (the
//     equippedStatOffsets block of ThingDef.SpecialDisplayStats, which also lists each part's
//     ExplanationPart for the toy's request), so all three show the scaled value.
//   - The holder's own request (req.Thing is the pawn) runs the same parts list in
//     StatWorker.FinalizeValue and GetAdditionalOffsetsAndFactorsExplanation; this part ignores
//     it, so the factor applies once per toy. A request for the toy's own value of one of these
//     stats would also be scaled, but nothing asks for it: they are pawn stats, which
//     StatWorker.ShouldShowFor hides on items, and ForceShow stays false.
//   - StatDef.Worker sets parentStat on parts only when it first builds the worker, which has
//     already happened by StatDef.SetImmutability (PlayDataLoader.ResetStaticDataPost, before
//     StaticConstructorOnStartupUtility.CallAll), so Install sets it itself. Immutability is
//     decided in that same earlier pass; these stats were already mutable (every
//     equippedStatOffsets stat is in StatDef.mutableStats), so no stat cache goes stale.
//     Nothing copies a stat's parts list after PostLoad's priority sort, so appending later is
//     safe.
public class StatPart_ToyQuality : StatPart
{
    public override void TransformValue(StatRequest req, ref float val)
    {
        if (req.Thing is PlushToy toy)
            val *= toy.QualityFactor();
    }

    // Worded as vanilla's StatPart_Quality words its line.
    public override string ExplanationPart(StatRequest req)
    {
        if (req.Thing is not PlushToy toy || !toy.TryGetQuality(out _))
            return null;
        return "StatsReport_QualityMultiplier".Translate() + ": x" + toy.QualityFactor().ToStringPercent();
    }

    // Adds one instance of this part to each stat the toy offsets. Idempotent: a play-data
    // reload builds new StatDefs, and a second call on the same defs finds the part in place.
    public static void Install(ThingDef toyDef)
    {
        List<StatModifier> offsets = toyDef?.equippedStatOffsets;
        if (offsets == null)
            return;
        for (int i = 0; i < offsets.Count; i++)
        {
            StatDef stat = offsets[i].stat;
            if (stat == null)
                continue;
            stat.parts ??= new List<StatPart>();
            bool present = false;
            for (int j = 0; j < stat.parts.Count; j++)
            {
                if (stat.parts[j] is StatPart_ToyQuality)
                {
                    present = true;
                    break;
                }
            }
            if (!present)
                stat.parts.Add(new StatPart_ToyQuality { parentStat = stat });
        }
    }
}

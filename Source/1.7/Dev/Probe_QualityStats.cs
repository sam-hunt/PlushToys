#if PLT_VISUAL_PROBE
using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;

namespace PlushToys;

// Probe check for the quality-scaled stat offsets (Stats/StatPart_ToyQuality.cs). Compiled
// only with -p:VisualProbe=true; VisualProbe calls it once a map exists and logs the verdict.
// It places its pawn in the cleared rectangle x centre+16..+22, z centre-9..-6.
//
// Engine facts relied on (1.7.5028 rev893, decompile-verified):
//   - StatWorker.StatOffsetFromGear is public static and is what both the holder's stat and its
//     "Relevant gear" explanation line read. GetValue without cacheStaleAfterTicks reads no
//     cache, so a quality change shows on the next read.
//   - The toy's info card entry for an offset is a StatDrawEntry of category
//     EquippedStatOffsets from ThingDef.SpecialDisplayStats(StatRequest.For(toy)); its report
//     text lists each stat part's ExplanationPart.
public static class Probe_QualityStats
{
    private static string Verdict(bool pass, string detail) => (pass ? "PASS " : "FAIL ") + detail;

    private static IntVec3 Cell(Map map, int dx, int dz) => new IntVec3(map.Center.x + dx, 0, map.Center.z + dz);

    private static Pawn SpawnHolder(Map map, IntVec3 cell, DevelopmentalStage stage)
    {
        Pawn pawn = ToyLineup.MakePawn(stage, false);
        GenSpawn.Spawn(pawn, cell, map);
        if (pawn.drafter != null)
            pawn.drafter.Drafted = true;
        return pawn;
    }

    // A holder's stats and the gear explanation with a Legendary toy against a Normal one.
    public static string CheckQualityStats(Map map)
    {
        // A child where Biotech is on, so LearningRateFactor is a stat the holder really uses.
        DevelopmentalStage stage = ModsConfig.BiotechActive ? DevelopmentalStage.Child : DevelopmentalStage.Adult;
        Pawn pawn = SpawnHolder(map, Cell(map, 16, -6), stage);
        PlushToy toy = ToyLineup.GiveToy(pawn, ToyLineup.LookOf("Husky"));
        CompQuality quality = toy.TryGetComp<CompQuality>();
        if (quality == null)
            return "FAIL the toy has no CompQuality";

        List<StatModifier> offsets = PLT_DefOf.PLT_PlushToy.equippedStatOffsets ?? new List<StatModifier>();
        // Rest, and with Biotech the learning offset its patch adds.
        bool pass = offsets.Count >= (ModsConfig.BiotechActive ? 2 : 1);
        var details = new List<string> { $"{stage}, {offsets.Count} offsets" };
        foreach (StatModifier modifier in offsets)
        {
            StatDef stat = modifier.stat;
            int parts = stat.parts?.Count(p => p is StatPart_ToyQuality) ?? 0;

            quality.SetQuality(QualityCategory.Normal, null);
            float offNormal = StatWorker.StatOffsetFromGear(toy, stat);
            bool disabled = stat.Worker.IsDisabledFor(pawn);
            float valueNormal = disabled ? 0f : pawn.GetStatValue(stat);

            quality.SetQuality(QualityCategory.Legendary, null);
            float offLegendary = StatWorker.StatOffsetFromGear(toy, stat);
            float valueLegendary = disabled ? 0f : pawn.GetStatValue(stat);
            string explanation = disabled ? "" : stat.Worker.GetExplanationFull(StatRequest.For(pawn), stat.toStringNumberSense, valueLegendary);
            string gearLine = offLegendary.ToStringByStyle(stat.finalizeEquippedStatOffset ? stat.toStringStyle : stat.ToStringStyleUnfinalized,
                ToStringNumberSense.Offset);
            StatDrawEntry card = PLT_DefOf.PLT_PlushToy.SpecialDisplayStats(StatRequest.For(toy))
                .FirstOrDefault(e => e.category == StatCategoryDefOf.EquippedStatOffsets && e.stat == stat);
            string cardText = card?.GetExplanationText(StatRequest.For(toy)) ?? "";
            // The card entry is drawn unfinalized (forceUnfinalizedMode), so its string is built the
            // way StatDrawEntry.ValueString builds it.
            string cardExpected = stat.Worker.GetStatDrawEntryLabel(stat, offLegendary, ToStringNumberSense.Offset,
                StatRequest.ForEmpty(), finalized: false);

            bool offsetOk = parts == 1 && Math.Abs(offNormal - modifier.value) < 1e-5f
                && Math.Abs(offLegendary - 1.5f * modifier.value) < 1e-5f;
            float expectedSign = Math.Sign(offLegendary - offNormal);
            bool valueOk = disabled || Math.Sign(valueLegendary - valueNormal) == expectedSign;
            bool explanationOk = disabled || explanation.Contains(toy.LabelCap + ": " + gearLine);
            bool cardOk = card != null && cardText.Contains("x150%") && card.ValueString == cardExpected;
            pass &= offsetOk && valueOk && explanationOk && cardOk;
            details.Add($"{stat.defName}: parts {parts}, offset {offNormal:0.####} -> {offLegendary:0.####} ({(offsetOk ? "ok" : "BAD")}), "
                + (disabled ? "disabled for holder, " : $"holder {valueNormal:0.####} -> {valueLegendary:0.####} ({(valueOk ? "ok" : "BAD")}), ")
                + $"gear line '{gearLine}' {(explanationOk ? "found" : "MISSING")}, card value '{card?.ValueString ?? "none"}' (want '{cardExpected}') "
                + $"with x150% {(cardText.Contains("x150%") ? "yes" : "NO")} ({(cardOk ? "ok" : "BAD")})");
        }
        return Verdict(pass, string.Join("; ", details));
    }
}
#endif

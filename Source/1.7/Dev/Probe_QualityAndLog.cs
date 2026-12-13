#if PLT_VISUAL_PROBE
using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;

namespace PlushToys;

// Probe checks for the quality-scaled stat offsets (Stats/StatPart_ToyQuality.cs) and the
// show-off log text that names the toy's animal (Social/GameComponent_ShowOffLog.cs). Compiled
// only with -p:VisualProbe=true; VisualProbe calls each once a map exists and logs the verdict.
// Each check places its own pawns in the cleared rectangle x centre+16..+22, z centre-9..-6.
//
// Engine facts relied on (1.7.5028 rev893, decompile-verified):
//   - StatWorker.StatOffsetFromGear is public static and is what both the holder's stat and its
//     "Relevant gear" explanation line read. GetValue without cacheStaleAfterTicks reads no
//     cache, so a quality change shows on the next read.
//   - The toy's info card entry for an offset is a StatDrawEntry of category
//     EquippedStatOffsets from ThingDef.SpecialDisplayStats(StatRequest.For(toy)); its report
//     text lists each stat part's ExplanationPart.
//   - TryInteractWith needs both pawns awake, within 6 cells with line of sight, and the
//     initiator 120 ticks clear of its last interaction (a new pawn's is -9999). PlayLog.Add
//     inserts at index 0 and LogEntry.LogID is the entry's id. LogEntry caches its text per
//     point of view, so a reread after the toy changes returns the cache; the check reads the
//     side table instead.
public static class Probe_QualityAndLog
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

    // A holder's three stats and the gear explanation with a Legendary toy against a Normal one.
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
        bool pass = offsets.Count >= 2;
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

    // A forced show-off adds a plain vanilla entry, the side table maps its id to the toy's
    // kind, both points of view name the animal, an entry with no record reads "plush toy", and
    // the record outlives the toy changing look and being destroyed.
    public static string CheckShowOffLog(Map map)
    {
        Pawn initiator = SpawnHolder(map, Cell(map, 20, -8), DevelopmentalStage.Adult);
        Pawn recipient = SpawnHolder(map, Cell(map, 22, -8), DevelopmentalStage.Adult);
        PlushToy toy = ToyLineup.GiveToy(initiator, ToyLineup.LookOf("Husky"));
        PawnKindDef kind = toy.Kind;
        if (kind == null)
            return "SKIP the toy has no animal";
        GameComponent_ShowOffLog table = GameComponent_ShowOffLog.Instance;
        if (table == null)
            return "FAIL no GameComponent_ShowOffLog in the game";

        bool interacted = initiator.interactions.TryInteractWith(recipient, PLT_DefOf.PLT_ShowOffToy);
        LogEntry newest = Find.PlayLog.AllEntries.FirstOrDefault();
        bool exactType = newest != null && newest.GetType() == typeof(PlayLogEntry_Interaction);
        PawnKindDef recorded = newest == null ? null : table.KindFor(newest.LogID);
        string fromInitiator = newest?.ToGameStringFromPOV(initiator) ?? "";
        string fromRecipient = newest?.ToGameStringFromPOV(recipient) ?? "";

        // Built directly and never added, so the side table has no record for its id.
        var plain = new PlayLogEntry_Interaction(PLT_DefOf.PLT_ShowOffToy, initiator, recipient, null);
        bool plainUnrecorded = table.KindFor(plain.LogID) == null;
        string plainText = plain.ToGameStringFromPOV(initiator);

        PawnKindDef other = ToyPool.AllKinds.FirstOrDefault(k => k != kind);
        if (other != null)
            toy.SetLook(new ToyLook(other));
        toy.Destroy();
        bool kept = newest != null && table.KindFor(newest.LogID) == kind;
        bool pendingCleared = !GameComponent_ShowOffLog.HasPending;

        bool pass = interacted && exactType && recorded == kind && kept && pendingCleared && plainUnrecorded
            && Clean(fromInitiator) && Names(fromInitiator, kind)
            && Clean(fromRecipient) && Names(fromRecipient, kind)
            && Clean(plainText) && plainText.IndexOf("plush toy", StringComparison.OrdinalIgnoreCase) >= 0
            && !Names(plainText, kind);
        return Verdict(pass, $"interacted {interacted}, newest {newest?.GetType().Name ?? "none"} (exact vanilla type {exactType}), "
            + $"kind {kind.defName} ('{kind.label}'), recorded {recorded?.defName ?? "none"}, kept after change and destroy {kept}, "
            + $"pending cleared {pendingCleared}, plain unrecorded {plainUnrecorded}; initiator: \"{fromInitiator}\"; "
            + $"recipient: \"{fromRecipient}\"; plain: \"{plainText}\"");
    }

    private static bool Clean(string text) =>
        !text.NullOrEmpty() && !text.Contains("[") && text.IndexOf("error", StringComparison.OrdinalIgnoreCase) < 0
        && !text.StartsWith("ERR");

    private static bool Names(string text, PawnKindDef kind) =>
        text.IndexOf(kind.label, StringComparison.OrdinalIgnoreCase) >= 0;
}
#endif

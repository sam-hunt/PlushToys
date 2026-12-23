#if PLT_VISUAL_PROBE
using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;

namespace PlushToys;

// Probe check for the settings rows for what a held toy does
// (Settings/PlushToysSettings.Effects.cs). Compiled only with -p:VisualProbe=true; VisualProbe
// calls it and logs the verdict. It places one holder at centre+17, z centre-8, inside the
// rectangle Probe_QualityAndLog's checks use and on a cell none of them takes, and destroys it.
//
// What Check proves, on a holder of a normal-quality toy (a child with Biotech, else an adult):
//   - With every row unset the toy def's offsets are what the holder's gear gives.
//   - With values on both sides of zero and Apply run, the three gear offsets and the holder's
//     rest rate and break threshold follow, Manipulation follows without the check dirtying
//     the capacity cache, the holding hediff at 100% is not Visible, the mood of the
//     holder's age is the row's, below zero, and the toy's description is rebuilt.
//   - A mood of zero leaves no holding thought, and a Manipulation over 100% shows the hediff.
//   - Putting the rows back leaves the seven def fields bit for bit as an unset row does.
//
// Engine facts relied on (1.7.5041 rev1065, decompile-verified):
//   - StatWorker.StatOffsetFromGear reads the def's list on every call, and GetStatValue
//     without cacheStaleAfterTicks reads no cache.
//   - PawnCapacityUtility.CalculateCapacityLevel multiplies by each postFactor and rounds the
//     level to a hundredth, so a level predicted from another level is only good to the two
//     roundings.
//   - SituationalThoughtHandler works out which thoughts are active on an interval of ticks,
//     and the check runs inside one frame, so it dirties the handler before each read. A
//     Thought's MoodOffset reads its stage's baseMoodEffect and asks its worker on every call.
//
// The settings are changed in memory only and put back, never saved. A Tunable keeps its
// value private, so the check writes the field: -1 is the Tunable's "unset", which reads as
// the default. The signed rows store 100 over the mood or the percentage.
public static class Probe_EffectSettings
{
    private const float Unset = -1f;
    private const float Close = 0.0001f;

    private static readonly AccessTools.FieldRef<Tunable, float> Value =
        AccessTools.FieldRefAccess<Tunable, float>("value");

    public static string Check(Map map)
    {
        var problems = new List<string>();
        var notes = new List<string>();
        PlushToysSettings settings = PlushToysMod.Settings;
        Tunable[] rows =
        {
            settings.toyMoodAdult, settings.toyMoodChild, settings.toyMoodBaby, settings.toyRest,
            settings.toyBreakThreshold, settings.toyLearning, settings.toyManipulation,
        };
        float[] was = rows.Select(row => Value(row)).ToArray();
        bool allWereUnset = was.All(v => v == Unset);
        float[] unsetFields = null;
        Pawn pawn = null;
        PlushToy toy = null;
        try
        {
            foreach (Tunable row in rows)
                Value(row) = Unset;
            settings.Apply();
            unsetFields = DefFields();

            DevelopmentalStage stage = ModsConfig.BiotechActive ? DevelopmentalStage.Child : DevelopmentalStage.Adult;
            Tunable moodRow = stage == DevelopmentalStage.Child ? settings.toyMoodChild : settings.toyMoodAdult;
            pawn = ToyLineup.MakePawn(stage, false);
            Trait psychopath = pawn.story.traits.GetTrait(TraitDefOf.Psychopath);
            if (psychopath != null)
                pawn.story.traits.RemoveTrait(psychopath);
            GenSpawn.Spawn(pawn, new IntVec3(map.Center.x + 17, 0, map.Center.z - 8), map);
            if (pawn.drafter != null)
                pawn.drafter.Drafted = true;
            toy = ToyLineup.GiveToy(pawn, ToyLineup.LookOf("Husky"));
            CompQuality quality = toy.TryGetComp<CompQuality>();
            if (quality == null)
                return "FAIL the toy has no CompQuality";
            quality.SetQuality(QualityCategory.Normal, null);

            var offsetStats = new List<(StatDef stat, float set)>
            {
                (StatDefOf.RestRateMultiplier, 0.2f),
                (StatDefOf.MentalBreakThreshold, 0.05f),
            };
            if (ModsConfig.BiotechActive)
                offsetStats.Add((StatDefOf.LearningRateFactor, -0.1f));

            // Unset rows.
            foreach ((StatDef stat, float _) in offsetStats)
            {
                StatModifier onDef = PLT_DefOf.PLT_PlushToy.equippedStatOffsets?.Find(m => m.stat == stat);
                float fromGear = StatWorker.StatOffsetFromGear(toy, stat);
                notes.Add($"{stat.defName} unset: gear {fromGear:0.####}, def {onDef?.value.ToString("0.####") ?? "none"}");
                if (onDef == null || Mathf.Abs(fromGear - onDef.value) >= Close)
                    problems.Add($"{stat.defName}: the gear offset is not the def's");
            }
            PawnCapacityModifier manipulation = PLT_DefOf.PLT_HoldingToy.stages
                .SelectMany(s => s.capMods ?? new List<PawnCapacityModifier>())
                .FirstOrDefault(m => m.capacity == PawnCapacityDefOf.Manipulation);
            if (manipulation == null)
                return "FAIL the holding hediff has no Manipulation capMod";
            float factor = manipulation.postFactor;
            float level = pawn.health.capacities.GetLevel(PawnCapacityDefOf.Manipulation);
            float rest = pawn.GetStatValue(StatDefOf.RestRateMultiplier);
            float breakAt = pawn.GetStatValue(StatDefOf.MentalBreakThreshold);
            Hediff holding = pawn.health.hediffSet.GetFirstHediffOfDef(PLT_DefOf.PLT_HoldingToy);
            if (holding == null)
                return "FAIL the holder has no PLT_HoldingToy hediff";
            bool visible = holding.Visible;
            float? mood = HoldingMood(pawn);
            string description = toy.DescriptionDetailed;
            notes.Add($"unset: factor {factor:0.####}, manipulation {level:0.####}, rest {rest:0.####}, break {breakAt:0.####}, "
                + $"hediff visible {visible}, mood {mood?.ToString("0.##") ?? "absent"}");
            if (!visible)
                problems.Add("unset: the hediff is not visible");
            if (mood is null or 0f)
                problems.Add("unset: no holding mood");

            // Both sides of zero.
            Value(settings.toyRest) = 120f;
            Value(settings.toyBreakThreshold) = 105f;
            Value(settings.toyLearning) = 90f;
            Value(settings.toyManipulation) = 100f;
            Value(moodRow) = 97f;
            settings.Apply();

            foreach ((StatDef stat, float set) in offsetStats)
            {
                float fromGear = StatWorker.StatOffsetFromGear(toy, stat);
                notes.Add($"{stat.defName} set: gear {fromGear:0.####}");
                if (Mathf.Abs(fromGear - set) >= Close)
                    problems.Add($"{stat.defName}: the gear offset is not {set}");
            }
            float restSet = pawn.GetStatValue(StatDefOf.RestRateMultiplier);
            float breakSet = pawn.GetStatValue(StatDefOf.MentalBreakThreshold);
            float levelFree = pawn.health.capacities.GetLevel(PawnCapacityDefOf.Manipulation);
            float? moodSet = HoldingMood(pawn);
            notes.Add($"set: rest {restSet:0.####}, break {breakSet:0.####}, manipulation {levelFree:0.####}, "
                + $"hediff visible {holding.Visible}, mood {moodSet?.ToString("0.##") ?? "absent"}");
            if (restSet <= rest + Close)
                problems.Add("the holder's rest rate did not go up");
            // A holder already at the stat's ceiling has no room to show it.
            if (breakAt < StatDefOf.MentalBreakThreshold.maxValue - Close && breakSet <= breakAt + Close)
                problems.Add("the holder's break threshold did not go up");
            CheckLevel(problems, "at 100%", levelFree, level, factor, 1f);
            if (holding.Visible)
                problems.Add("at 100% the hediff is visible");
            if (moodSet == null || Mathf.Abs(moodSet.Value + 3f) >= Close)
                problems.Add("the mood is not the row's -3");
            if (toy.DescriptionDetailed == description)
                problems.Add("the toy's description did not change");

            // No mood, and a toy that adds to Manipulation.
            Value(moodRow) = 100f;
            settings.Apply();
            float? moodNone = HoldingMood(pawn);
            notes.Add($"mood 0: {moodNone?.ToString("0.##") ?? "absent"}");
            if (moodNone != null)
                problems.Add("at a mood of zero the holding thought is still active");

            Value(settings.toyManipulation) = 110f;
            settings.Apply();
            float levelOver = pawn.health.capacities.GetLevel(PawnCapacityDefOf.Manipulation);
            notes.Add($"manipulation 110%: {levelOver:0.####}, hediff visible {holding.Visible}");
            CheckLevel(problems, "at 110%", levelOver, level, factor, 1.1f);
            if (!holding.Visible)
                problems.Add("at 110% the hediff is not visible");
        }
        finally
        {
            for (int i = 0; i < rows.Length; i++)
                Value(rows[i]) = was[i];
            settings.Apply();
            toy?.Destroy();
            pawn?.Destroy();
        }

        if (!allWereUnset)
            notes.Add("rows were set before the check, so the def fields are not compared as loaded");
        else
        {
            float[] restored = DefFields();
            bool same = restored.Select(BitConverter.SingleToInt32Bits)
                .SequenceEqual(unsetFields.Select(BitConverter.SingleToInt32Bits));
            notes.Add($"def fields restored {same} ({string.Join(", ", restored)})");
            if (!same)
                problems.Add($"the def fields were ({string.Join(", ", unsetFields)}) before the check");
        }
        return (problems.Count == 0 ? "PASS " : "FAIL ") + string.Join("; ", notes)
            + (problems.Count > 0 ? "; problems: " + string.Join("; ", problems) : "");
    }

    // The def fields the rows write: the thought's moods, the toy's offsets, then the
    // hediff's factor.
    private static float[] DefFields() =>
        PLT_DefOf.PLT_HoldingToyMood.stages.Select(s => s.baseMoodEffect)
            .Concat(PLT_DefOf.PLT_PlushToy.equippedStatOffsets.Select(m => m.value))
            .Concat(PLT_DefOf.PLT_HoldingToy.stages
                .SelectMany(s => s.capMods ?? new List<PawnCapacityModifier>())
                .Select(m => m.postFactor))
            .ToArray();

    // The holding thought's mood, or null when it is not among the pawn's active thoughts.
    private static float? HoldingMood(Pawn pawn)
    {
        ThoughtHandler handler = pawn.needs.mood.thoughts;
        handler.situational.Notify_SituationalThoughtsDirty();
        var thoughts = new List<Thought>();
        handler.GetAllMoodThoughts(thoughts);
        return thoughts.FirstOrDefault(t => t.def == PLT_DefOf.PLT_HoldingToyMood)?.MoodOffset();
    }

    // A level under the factor set, predicted from the level under the factor before. Each of
    // the two is rounded to a hundredth.
    private static void CheckLevel(List<string> problems, string what, float level, float before, float factor, float set)
    {
        float expected = before / factor * set;
        float slack = 0.005f * (set / factor) + 0.005f + Close;
        if (Mathf.Abs(level - expected) > slack)
            problems.Add($"{what}: manipulation {level:0.####} is not about {expected:0.####}");
    }
}
#endif

using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;

namespace PlushToys;

// What a held toy does to its holder, as the player tunes it (Design.md sections 6, 7 and 12):
// the mood for each age of holder, the three stat offsets and the Manipulation factor, one
// slider each, in the units the game shows the player. The fields the rows override are where
// the family's Tunables keep theirs: on the defs, which stay the record of the shipped tuning.
//
//   row                 def field                                             stored as
//   toyMoodAdult        PLT_HoldingToyMood stage 2 baseMoodEffect             mood + SignedBias
//   toyMoodChild        PLT_HoldingToyMood stage 1 baseMoodEffect             mood + SignedBias
//   toyMoodBaby         PLT_HoldingToyMood stage 0 baseMoodEffect             mood + SignedBias
//   toyRest             PLT_PlushToy equippedStatOffsets RestRateMultiplier   offset x 100 + SignedBias
//   toyBreakThreshold   PLT_PlushToy equippedStatOffsets MentalBreakThreshold offset x 100 + SignedBias
//   toyLearning         the same list's LearningRateFactor (Biotech's patch)  offset x 100 + SignedBias
//   toyManipulation     PLT_HoldingToy capMods Manipulation postFactor        factor x 100
//
// The thought's stages are a baby's, a child's and anyone older's, in that order
// (ThoughtWorker_HoldingToy), and the rows run from the oldest down as the held size rows do.
//
// Signed rows. Each row reaches a little past zero, onto the side the toy was not designed
// for (a toy that distracts a child, a toy that upsets its holder). The family's Tunable
// keeps -1 for "not moved" and reads any negative as that, and its file is shared, so a row
// that can go below zero stores its value SignedBias higher and its format takes the bias
// off again. The bias is a constant and not the row's minimum, so a saved value means the
// same if a range is ever moved.
//
// Lifecycle, as the family's def-backed settings run it (DeadlifeWarcasket for the stat and
// capacity fields, PersonaWarcasketWeapons for the guard). Startup.Run calls
// LoadDefaultsFromDefs and then ApplyToDefs on every play-data load; Apply calls ApplyToDefs
// again when the settings window closes. A play-data reload builds every def anew from XML,
// so the defaults are read off unwritten fields; a second read of defs that were already
// read would take what ApplyToDefs wrote for a default, so the toy def read last is
// remembered and skipped. A row at its default writes the number that was read, not one that
// went through the slider's units, so an untouched row leaves its def exactly as loaded.
//
// What a write reaches (1.7.5041 rev1065, decompile-verified):
//   - StatWorker.StatOffsetFromGear reads the def's list on every call. Need_Rest and
//     LearningUtility ask for their stat uncached and MentalBreaker caches its threshold for
//     5 ticks, so the three offsets are live at once.
//   - ThingDef.DescriptionDetailed lists each equippedStatOffsets value of an apparel def and
//     keeps the text in the private descriptionDetailedCached, which nothing clears. It is
//     the toy's description in the inspect pane, in trade rows and in filter tooltips, so
//     ApplyToDefs clears it by reflection.
//   - PawnCapacitiesHandler caches each capacity until Notify_CapacityLevelsDirty, so a new
//     factor only shows once every holder is dirtied (ToyUtility.DirtyAllHolders, from Apply).
//   - Thought.MoodOffset reads its stage's baseMoodEffect on every call, so a mood is live at
//     once. A stage of zero gives no thought at all (ThoughtWorker_HoldingToy), and which
//     situational thoughts are active is cached, so DirtyAllHolders dirties that too.
//   - A zero offset is still listed on the toy's info card and in its description, as +0%.
//     The entry stays in the list: StatPart_ToyQuality and the probe find the stats there.
//
// A field another mod's patch has removed leaves its row out of the window, with one warning
// in the log. The learning row is different: without Biotech its field was never there, and
// the window shows the row locked (Settings/CLAUDE.md rule 1), as it does the child's and the
// baby's mood, whose fields are there but whose holders are not.
public partial class PlushToysSettings
{
    // What a row that can go below zero stores above its value.
    private const float SignedBias = 100f;

    // What the learning row's tooltip gives as its default while Biotech is missing and there
    // is no def field to read: the value of the Biotech root's patch as a percentage, which
    // Tests/1.7/SettingsTargetTests.cs holds it to.
    public const float LearningDefaultWithoutBiotech = 10f;

    // The mood a held toy gives at normal quality, one row for each stage of the thought, in
    // mood points. At zero the thought is not given at all.
    public readonly Tunable toyMoodAdult = new("ToyMoodAdult", SignedBias - 5f, SignedBias + 10f, 1f, Mood);
    public readonly Tunable toyMoodChild = new("ToyMoodChild", SignedBias - 5f, SignedBias + 10f, 1f, Mood);
    public readonly Tunable toyMoodBaby = new("ToyMoodBaby", SignedBias - 5f, SignedBias + 10f, 1f, Mood);

    // The three stat offsets at normal quality, as percentages in the stat's own sense. A
    // lower mental break threshold is the good side of that row, so its range runs the
    // other way, and its value keeps its sign as the game shows the offset.
    public readonly Tunable toyRest = new("ToyRest", SignedBias - 10f, SignedBias + 25f, 1f, Signed);
    public readonly Tunable toyBreakThreshold = new("ToyBreakThreshold", SignedBias - 10f, SignedBias + 5f, 1f, SignedOffset);
    public readonly Tunable toyLearning = new("ToyLearning", SignedBias - 10f, SignedBias + 30f, 5f, Signed);

    // The share of Manipulation a holder keeps. Over 100 the toy adds to it.
    public readonly Tunable toyManipulation = new("ToyManipulation", 50f, 110f, 5f, Percent);

    // The toy def the defaults were last read from, and the fields found on it, on the
    // thought and on the hediff, with each one's value as loaded.
    private ThingDef effectsReadFrom;
    private ThoughtStage moodAdultStage;
    private ThoughtStage moodChildStage;
    private ThoughtStage moodBabyStage;
    private float moodAdultAsLoaded;
    private float moodChildAsLoaded;
    private float moodBabyAsLoaded;
    private StatModifier restOffset;
    private StatModifier breakOffset;
    private StatModifier learningOffset;
    private PawnCapacityModifier manipulationMod;
    private float restAsLoaded;
    private float breakAsLoaded;
    private float learningAsLoaded;
    private float manipulationAsLoaded;

    private static FieldInfo descriptionCache;
    private static bool descriptionCacheSought;

    // Whether each row has a field to write, which is whether the window draws it. The three
    // mood rows stand or fall together.
    public bool MoodTunable => moodAdultStage != null;
    public bool RestTunable => restOffset != null;
    public bool BreakThresholdTunable => breakOffset != null;
    public bool LearningTunable => learningOffset != null;
    public bool ManipulationTunable => manipulationMod != null;

    // Reads each def-backed row's default off its def field, before the first ApplyToDefs
    // on those defs overwrites it. Defs must be loaded, so Startup.Run calls this and never
    // the Mod constructor.
    public void LoadDefaultsFromDefs()
    {
        ThingDef toyDef = PLT_DefOf.PLT_PlushToy;
        if (toyDef == null || toyDef == effectsReadFrom)
            return;
        effectsReadFrom = toyDef;
        var missing = new List<string>();

        restOffset = FindOffset(toyDef, StatDefOf.RestRateMultiplier);
        if (restOffset != null)
            toyRest.DefaultValue = SignedBias + (restAsLoaded = restOffset.value) * 100f;
        else
            missing.Add("the toy's RestRateMultiplier offset");

        breakOffset = FindOffset(toyDef, StatDefOf.MentalBreakThreshold);
        if (breakOffset != null)
            toyBreakThreshold.DefaultValue = SignedBias + (breakAsLoaded = breakOffset.value) * 100f;
        else
            missing.Add("the toy's MentalBreakThreshold offset");

        // The stat is null without Biotech, and so is no finding.
        learningOffset = FindOffset(toyDef, StatDefOf.LearningRateFactor);
        if (learningOffset != null)
            toyLearning.DefaultValue = SignedBias + (learningAsLoaded = learningOffset.value) * 100f;
        else
        {
            toyLearning.DefaultValue = SignedBias + LearningDefaultWithoutBiotech;
            if (StatDefOf.LearningRateFactor != null)
                missing.Add("the toy's LearningRateFactor offset");
        }

        manipulationMod = FindManipulation(PLT_DefOf.PLT_HoldingToy);
        if (manipulationMod != null)
            toyManipulation.DefaultValue = (manipulationAsLoaded = manipulationMod.postFactor) * 100f;
        else
            missing.Add("the holding hediff's Manipulation factor");

        List<ThoughtStage> stages = PLT_DefOf.PLT_HoldingToyMood?.stages;
        if (stages != null && stages.Count >= 3)
        {
            moodBabyStage = stages[0];
            moodChildStage = stages[1];
            moodAdultStage = stages[2];
            toyMoodBaby.DefaultValue = SignedBias + (moodBabyAsLoaded = moodBabyStage.baseMoodEffect);
            toyMoodChild.DefaultValue = SignedBias + (moodChildAsLoaded = moodChildStage.baseMoodEffect);
            toyMoodAdult.DefaultValue = SignedBias + (moodAdultAsLoaded = moodAdultStage.baseMoodEffect);
        }
        else
        {
            moodBabyStage = moodChildStage = moodAdultStage = null;
            missing.Add("the holding thought's three stages");
        }

        if (missing.Count > 0)
        {
            Log.Warning("[Plush Toys] The settings found no " + string.Join(", no ", missing)
                + ". Another mod's patch has probably removed it, and its row is left out of the settings window.");
        }
    }

    // Writes each def-backed row onto its def field. Nothing before the defaults are read.
    public void ApplyToDefs()
    {
        if (effectsReadFrom == null)
            return;
        if (moodAdultStage != null)
        {
            moodAdultStage.baseMoodEffect = MoodOf(toyMoodAdult, moodAdultAsLoaded);
            moodChildStage.baseMoodEffect = MoodOf(toyMoodChild, moodChildAsLoaded);
            moodBabyStage.baseMoodEffect = MoodOf(toyMoodBaby, moodBabyAsLoaded);
        }
        if (restOffset != null)
            restOffset.value = OffsetOf(toyRest, restAsLoaded);
        if (breakOffset != null)
            breakOffset.value = OffsetOf(toyBreakThreshold, breakAsLoaded);
        if (learningOffset != null)
            learningOffset.value = OffsetOf(toyLearning, learningAsLoaded);
        if (manipulationMod != null)
        {
            manipulationMod.postFactor = toyManipulation.Value == toyManipulation.DefaultValue
                ? manipulationAsLoaded
                : toyManipulation.Value / 100f;
        }
        ClearDescriptionCache(effectsReadFrom);
    }

    private void ExposeEffects()
    {
        toyMoodAdult.ExposeData();
        toyMoodChild.ExposeData();
        toyMoodBaby.ExposeData();
        toyRest.ExposeData();
        toyBreakThreshold.ExposeData();
        toyLearning.ExposeData();
        toyManipulation.ExposeData();
    }

    private void ResetEffects()
    {
        toyMoodAdult.Reset();
        toyMoodChild.Reset();
        toyMoodBaby.Reset();
        toyRest.Reset();
        toyBreakThreshold.Reset();
        toyLearning.Reset();
        toyManipulation.Reset();
    }

    // The stat offset a signed row stands for: the value as loaded while the row is at its
    // default, and the row's percentage otherwise.
    private static float OffsetOf(Tunable row, float asLoaded) =>
        row.Value == row.DefaultValue ? asLoaded : (row.Value - SignedBias) / 100f;

    // The mood a mood row stands for, by the same rule.
    private static float MoodOf(Tunable row, float asLoaded) =>
        row.Value == row.DefaultValue ? asLoaded : row.Value - SignedBias;

    private static StatModifier FindOffset(ThingDef def, StatDef stat) =>
        stat == null ? null : def.equippedStatOffsets?.Find(m => m.stat == stat);

    private static PawnCapacityModifier FindManipulation(HediffDef hediff)
    {
        if (hediff?.stages == null)
            return null;
        foreach (HediffStage stage in hediff.stages)
        {
            PawnCapacityModifier found = stage.capMods?.Find(m => m.capacity == PawnCapacityDefOf.Manipulation);
            if (found != null)
                return found;
        }
        return null;
    }

    private static void ClearDescriptionCache(ThingDef def)
    {
        if (!descriptionCacheSought)
        {
            descriptionCacheSought = true;
            descriptionCache = AccessTools.Field(typeof(ThingDef), "descriptionDetailedCached");
            if (descriptionCache == null)
            {
                Log.Warning("[Plush Toys] ThingDef.descriptionDetailedCached was not found, so a toy's description "
                    + "will keep the stat offsets it was first shown with until the game is restarted.");
            }
        }
        descriptionCache?.SetValue(def, null);
    }

    // A mood row's value as the game writes a mood, the bias taken off: "+4", "-2", "0".
    private static string Mood(float v) => Mathf.RoundToInt(v - SignedBias).ToStringWithSign();

    // A signed row's value as a percentage, the bias taken off: "5%", "-10%".
    private static string Signed(float v) => Mathf.RoundToInt(v - SignedBias) + "%";

    // The same with a plus on a value over zero, as the game writes a stat offset: "-2%",
    // "+5%". Only for a row whose values over zero are one digit, since the value column is
    // measured for three digits and a percent sign (Tunable.WidestValues) and a plus is a
    // little wider than a digit.
    private static string SignedOffset(float v)
    {
        int percent = Mathf.RoundToInt(v - SignedBias);
        return (percent > 0 ? "+" : "") + percent + "%";
    }
}

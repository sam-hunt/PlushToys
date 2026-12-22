#if PLT_VISUAL_PROBE
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using RimWorld;
using Verse;

namespace PlushToys;

// Probe checks for Toddlers (ToddlersCompat): a toy stays wearable by a baby whatever the
// "Baby apparel" setting is, and toddlers hold one. Compiled only with -p:VisualProbe=true;
// VisualProbe calls them and logs the verdicts.
//
// Without Toddlers there are no toddlers and every check is skipped; run with
// visual-probe.py --extra-mod cyanobot.toddlers to exercise them.
//
// Three two-year-olds with a toy each, standing still left of the lineup and facing south,
// east and west, so the lineup shot shows an upright toddler holding a toy from every side a
// toy is drawn on.
public static class Probe_Toddlers
{
    private const string ToddlerLifeStageName = "HumanlikeToddler";
    private const string SettingsTypeName = "Toddlers.Toddlers_Settings";
    private const string SettingFieldName = "apparelSetting";
    private const string SettingThatWritesFiles = "AnyChildApparel";

    private static readonly Rot4[] Facings = { Rot4.South, Rot4.East, Rot4.West };

    // The toddlers, one per cell, or none without Toddlers.
    public static List<Pawn> SetUp(Map map, IntVec3[] cells, ToyLook look)
    {
        var toddlers = new List<Pawn>();
        if (!ModDetection.IsActive(ToddlersCompat.PackageId))
            return toddlers;
        foreach (IntVec3 cell in cells.Take(Facings.Length))
        {
            Pawn pawn = ToyLineup.MakePawn(DevelopmentalStage.Baby, false, 2f);
            GenSpawn.Spawn(pawn, cell, map);
            ToyLineup.GiveToy(pawn, look);
            ToyLineup.HoldStill(pawn);
            toddlers.Add(pawn);
        }
        Face(toddlers);
        VisualProbe.Trace("probe: toddlers " + string.Join(", ", toddlers.Select(p => $"{p.LabelShort} at {p.Position}")));
        return toddlers;
    }

    public static void Face(List<Pawn> toddlers)
    {
        for (int i = 0; i < toddlers.Count; i++)
            toddlers[i].Rotation = Facings[i];
    }

    // Runs Toddlers' rewrite of the stage filters under each of its settings, then puts the
    // player's setting back. "Babies Wear Child Apparel" is left out: under it Toddlers also
    // copies child apparel textures into its own mod folder and reloads its textures, which a
    // test run must not do to the player's install, and it is the one setting that gives
    // every child's apparel the Baby stage itself.
    public static string CheckStageFilter()
    {
        if (!ModDetection.IsActive(ToddlersCompat.PackageId))
            return "SKIP no Toddlers";
        Type settings = GenTypes.GetTypeInAnyAssembly(SettingsTypeName);
        if (settings == null)
            return $"FAIL no type {SettingsTypeName}";
        FieldInfo field = AccessTools.Field(settings, SettingFieldName);
        if (field == null || !field.FieldType.IsEnum)
            return $"FAIL no enum field {SettingsTypeName}.{SettingFieldName}";
        MethodInfo apply = ToddlersCompat.ApplyApparelSettingsMethod();
        if (apply == null)
            return "FAIL Toddlers' ApplyApparelSettings method was not found";

        var notes = new List<string>();
        bool pass = true;
        void Record(string label)
        {
            DevelopmentalStage filter = PLT_DefOf.PLT_PlushToy.apparel.developmentalStageFilter;
            bool baby = (filter & DevelopmentalStage.Baby) != 0;
            bool child = (filter & DevelopmentalStage.Child) != 0;
            bool adult = (filter & DevelopmentalStage.Adult) != 0;
            pass &= baby && child && adult;
            notes.Add($"{label}: baby {baby}, child {child}, adult {adult}");
        }

        Record("as loaded");
        object was = field.GetValue(null);
        try
        {
            foreach (object value in Enum.GetValues(field.FieldType))
            {
                if (value.ToString() == SettingThatWritesFiles)
                    continue;
                field.SetValue(null, value);
                apply.Invoke(null, null);
                Record(value.ToString());
            }
        }
        finally
        {
            field.SetValue(null, was);
            if (was.ToString() != SettingThatWritesFiles)
                apply.Invoke(null, null);
        }
        return (pass ? "PASS " : "FAIL ") + string.Join("; ", notes);
    }

    // Each toddler holds its toy and could be given another; a baby under a year old is no
    // toddler and can wear one too.
    public static string CheckHolding(List<Pawn> toddlers, Func<Pawn, bool> toyRequested)
    {
        if (!ModDetection.IsActive(ToddlersCompat.PackageId))
            return "SKIP no Toddlers";
        var notes = new List<string>();
        bool pass = toddlers.Count == Facings.Length;
        if (!pass)
            notes.Add($"{toddlers.Count} toddlers set up, want {Facings.Length}");

        foreach (Pawn pawn in toddlers)
        {
            string lifeStage = pawn.ageTracker.CurLifeStage.defName;
            bool held = pawn.HeldToy() != null;
            bool hediff = pawn.health.hediffSet.HasHediff(PLT_DefOf.PLT_HoldingToy);
            float manipulation = pawn.health.capacities.GetLevel(PawnCapacityDefOf.Manipulation);
            var spare = (Apparel)ThingMaker.MakeThing(PLT_DefOf.PLT_PlushToy);
            bool canEquip = EquipmentUtility.CanEquip(spare, pawn, out string reason);
            spare.Destroy();
            bool requested = toyRequested(pawn);
            pass &= lifeStage == ToddlerLifeStageName && pawn.DevelopmentalStage == DevelopmentalStage.Baby
                && !pawn.Downed && held && hediff && manipulation > 0f && canEquip && requested;
            notes.Add($"{pawn.LabelShort}: life stage {lifeStage}, {pawn.DevelopmentalStage}, downed {pawn.Downed}, "
                + $"holds a toy {held}, hediff {hediff}, manipulation {manipulation:0.00}, "
                + $"can equip {canEquip}{(canEquip ? "" : $" ({reason})")}, toy requested {requested}");
        }

        Pawn baby = ToyLineup.MakePawn(DevelopmentalStage.Baby, false);
        string babyStage = baby.ageTracker.CurLifeStage.defName;
        bool canWear = PLT_DefOf.PLT_PlushToy.apparel.PawnCanWear(baby, ignoreGender: true);
        baby.Destroy();
        pass &= babyStage != ToddlerLifeStageName && canWear;
        notes.Add($"a baby: life stage {babyStage}, can wear {canWear}");

        return (pass ? "PASS " : "FAIL ") + string.Join("; ", notes);
    }
}
#endif

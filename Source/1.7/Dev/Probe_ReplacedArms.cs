#if PLT_VISUAL_PROBE
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using RimWorld;
using Verse;

namespace PlushToys;

// Probe check for a holder whose arms are artificial (ApparelUtility_HasPartsToWear_Patch).
// Compiled only with -p:VisualProbe=true; VisualProbe calls it and logs the verdict.
//
// One adult holder, and the check passes only when all three steps hold:
//   - Every kind of arm the loaded game can install, on both shoulders, one kind after
//     another: no not-missing part is in the toy's body part groups any more (the premise,
//     so the rest proves something), yet the toy is still held and the holding-toy hediff is
//     still there. Installing an added part adds missing-part hediffs for the parts below
//     it, and the lost-part check that follows runs our drop prefix. The kinds are read
//     from the recipes, so a DLC's or another mod's arms are tried with Core's.
//   - Under the last kind, taken off and put on again through Pawn_ApparelTracker.TryDrop
//     and Wear: the toy is held again. Wear is vanilla code that calls HasPartsToWear and
//     refuses with a warning when it is false, so this reaches the patch from a vanilla call
//     site.
//   - A missing-part hediff on each shoulder: the toy is no longer held, not destroyed, lies
//     at the holder's cell, and the hediff is gone, as for a holder that loses both hands.
//
// The verdict also names every Harmony postfix on HasPartsToWear by its owner, ours among
// them, so a run with another mod that patches the method (visual-probe.py --extra-mod) shows
// both were in place. Prosthetic No Missing Body Parts answers for the arms on its own list
// and leaves the rest, Royalty's drill arm among them, to our postfix.
//
// Engine facts relied on (1.7.5041 rev1065, decompile-verified):
//   - Hediff_AddedPart.PostAdd adds a Hediff_MissingPart for each child of its part, and
//     Hediff_MissingPart.PostAdd does the same down the tree.
//   - Hediff_MissingPart.PostAdd calls Pawn_HealthTracker.RestorePart, which removes the added
//     part on the same part, and HediffSet.AddDirect calls Pawn_ApparelTracker.Notify_LostBodyPart
//     after PostAdd.
//   - RestorePart on a shoulder removes the added part and the missing-part hediffs below
//     it, which leaves the natural arm: the step from one kind of arm to the next.
//   - RecipeDef.appliedOnFixedBodyParts is never null (an empty list by default).
public static class Probe_ReplacedArms
{
    private const string OurHarmonyId = "shunter.plushtoys";

    private static string Verdict(List<string> problems, List<string> notes) =>
        (problems.Count == 0 ? "PASS " : "FAIL ") + string.Join("; ", notes)
        + (problems.Count > 0 ? "; problems: " + string.Join("; ", problems) : "");

    private static int HandParts(Pawn pawn)
    {
        List<BodyPartGroupDef> groups = PLT_DefOf.PLT_PlushToy.apparel.bodyPartGroups;
        return pawn.health.hediffSet.GetNotMissingParts().Count(part => groups.Any(part.IsInGroup));
    }

    // Every added part a recipe installs on the shoulder, Core's bionic arm last so the later
    // steps run under an arm every load has.
    private static List<HediffDef> ArmKinds() =>
        DefDatabase<RecipeDef>.AllDefs
            .Where(recipe => recipe.addsHediff != null
                && typeof(Hediff_AddedPart).IsAssignableFrom(recipe.addsHediff.hediffClass)
                && recipe.appliedOnFixedBodyParts.Contains(BodyPartDefOf.Shoulder))
            .Select(recipe => recipe.addsHediff)
            .Distinct()
            .OrderBy(def => def.defName == "BionicArm")
            .ThenBy(def => def.defName)
            .ToList();

    // cell is where the holder stands; the toy dropped at the end lies there too.
    public static string Check(Map map, IntVec3 cell, ToyLook look)
    {
        var problems = new List<string>();
        var notes = new List<string>();
        Pawn pawn = ToyLineup.MakePawn(DevelopmentalStage.Adult, false);
        GenSpawn.Spawn(pawn, cell, map);
        PlushToy toy = ToyLineup.GiveToy(pawn, look);

        List<string> postfixes = Harmony.GetPatchInfo(AccessTools.Method(typeof(ApparelUtility), nameof(ApparelUtility.HasPartsToWear)))
            ?.Postfixes.Select(patch => patch.owner).ToList() ?? new List<string>();
        notes.Add($"postfixes on HasPartsToWear in run order: {(postfixes.Count > 0 ? string.Join(", ", postfixes) : "none")}");
        if (!postfixes.Contains(OurHarmonyId))
            problems.Add("our postfix is not on HasPartsToWear");

        // a. both arms replaced, by every kind of arm in turn
        List<BodyPartRecord> shoulders = pawn.health.hediffSet.GetNotMissingParts()
            .Where(part => part.def == BodyPartDefOf.Shoulder).ToList();
        if (shoulders.Count != 2)
            problems.Add($"the pawn has {shoulders.Count} shoulder(s), not two");
        List<HediffDef> arms = ArmKinds();
        if (arms.Count == 0 || arms[arms.Count - 1].defName != "BionicArm")
            problems.Add("no recipe installs a bionic arm on the shoulder");
        var kept = new List<string>();
        foreach (HediffDef arm in arms)
        {
            foreach (BodyPartRecord shoulder in shoulders)
            {
                pawn.health.RestorePart(shoulder);
                pawn.health.AddHediff(arm, shoulder);
            }
            int hands = HandParts(pawn);
            bool held = pawn.HeldToy() == toy;
            bool hediff = pawn.health.hediffSet.HasHediff(PLT_DefOf.PLT_HoldingToy);
            if (hands == 0 && held && hediff)
            {
                kept.Add(arm.defName);
                continue;
            }
            problems.Add($"{arm.defName}: {hands} not-missing hand part(s), toy held {held}, hediff {hediff}");
            if (!held)
                break;
        }
        notes.Add($"shoulders {shoulders.Count}, toy kept under {kept.Count} of {arms.Count} kind(s) of arm ({string.Join(", ", kept)})");
        if (pawn.HeldToy() != toy)
            return Verdict(problems, notes);

        // b. off and on again through vanilla's own wear path
        pawn.apparel.TryDrop(toy, out _, pawn.Position, forbid: false);
        bool heldAfterDrop = pawn.HeldToy() == toy;
        pawn.apparel.Wear(toy, dropReplacedApparel: false);
        bool heldAfterWear = pawn.HeldToy() == toy;
        notes.Add($"held after drop {heldAfterDrop}, held after wear {heldAfterWear}, "
            + $"hediff after wear {pawn.health.hediffSet.HasHediff(PLT_DefOf.PLT_HoldingToy)}");
        if (heldAfterDrop)
            problems.Add("the toy was still held after TryDrop");
        if (!heldAfterWear)
            problems.Add("Wear refused the toy for a holder with artificial arms");

        // c. the limbs lost, the added parts going with them
        foreach (BodyPartRecord shoulder in shoulders)
            pawn.health.AddHediff(HediffDefOf.MissingBodyPart, shoulder);
        bool heldAfterLoss = pawn.HeldToy() == toy;
        // The drop leaves the hediff for the health tracker's next pass (PlushToy.Notify_Unequipped).
        pawn.health.HealthTick();
        bool hediffAfterLoss = pawn.health.hediffSet.HasHediff(PLT_DefOf.PLT_HoldingToy);
        bool atPawn = toy.Spawned && toy.Position == pawn.Position;
        notes.Add($"held after the arms were lost {heldAfterLoss}, toy destroyed {toy.Destroyed}, spawned {toy.Spawned} "
            + $"at {(toy.Spawned ? toy.Position.ToString() : "-")} (pawn {pawn.Position}), hediff a health tick after the loss {hediffAfterLoss}");
        if (heldAfterLoss)
            problems.Add("the toy is still held after both arms were lost");
        if (toy.Destroyed)
            problems.Add("the toy was destroyed");
        else if (!atPawn)
            problems.Add("the toy does not lie at the holder's cell");
        if (hediffAfterLoss)
            problems.Add("the holding-toy hediff is still there a health tick after both arms were lost");
        return Verdict(problems, notes);
    }
}
#endif

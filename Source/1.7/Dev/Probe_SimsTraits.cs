#if PLT_VISUAL_PROBE
using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;
using Verse.AI;

namespace PlushToys;

// Probe checks for The Sims Traits (SimsTraitsCompat): an adult with its Childish trait gets
// the child's stage of the holding mood, at the child's number, and takes its toy back to
// storage when its toy play ends. Compiled only with -p:VisualProbe=true; VisualProbe calls
// them and logs the verdicts.
//
// Without the mod, or without Biotech, there is no Childish trait and every check is
// skipped; run with visual-probe.py --extra-mod Goji.TheSimsTraits to exercise them.
//
// The mood verdict's notes also say whether the pawn has the Learning need and whether toy
// play would be given to it, which is the mod's doing and not ours, so neither is part of
// the verdict (toy play also waits on the pawn's food and rest).
//
// Putting the toy away is read off the job the pawn takes when a toy play ends: vanilla's
// job for taking apparel off and storing it, aimed at the toy, under the setting and for a
// toy the pawn was not made to wear, and anything else for a forced toy, with the setting
// off, for a child with the trait, and for a play cut short by a draft, an order or a job
// it resumes after. The play is started and ended in one go, so nothing here waits on a
// need; the pawns are destroyed afterwards.
public static class Probe_SimsTraits
{
    private const string ChildishDefName = "ST_Childish";
    private const int ChildStage = 1;

    // Why there is nothing to check, or null when the trait is there.
    private static string Unavailable(out TraitDef childish)
    {
        childish = null;
        if (!ModDetection.IsActive(SimsTraitsCompat.PackageId))
            return "SKIP no The Sims Traits";
        if (!ModsConfig.BiotechActive)
            return "SKIP no Biotech, so no Childish trait";
        childish = DefDatabase<TraitDef>.GetNamedSilentFail(ChildishDefName);
        if (childish == null || !SimsTraitsCompat.HasChildishTrait)
            return $"FAIL no trait {ChildishDefName} (in the database {childish != null}, found at startup {SimsTraitsCompat.HasChildishTrait})";
        return null;
    }

    // A pawn of the given stage with the trait, and without any trait that conflicts with
    // it or switches the holding mood off. Not yet placed on the map.
    private static Pawn MakeChildish(TraitDef childish, DevelopmentalStage stage)
    {
        Pawn pawn = ToyLineup.MakePawn(stage, false);
        TraitSet traits = pawn.story.traits;
        foreach (Trait trait in traits.allTraits.ToList())
        {
            if (trait.def != childish && (PLT_DefOf.PLT_HoldingToyMood.nullifyingTraits.Contains(trait.def) || childish.ConflictsWith(trait)))
                traits.RemoveTrait(trait);
        }
        if (!traits.HasTrait(childish))
            traits.GainTrait(new Trait(childish, 0, true));
        return pawn;
    }

    public static string CheckChildishMood(Map map, IntVec3 cell, ToyLook look)
    {
        string unavailable = Unavailable(out TraitDef childish);
        if (unavailable != null)
            return unavailable;

        ThoughtDef def = PLT_DefOf.PLT_HoldingToyMood;
        Pawn pawn = MakeChildish(childish, DevelopmentalStage.Adult);
        GenSpawn.Spawn(pawn, cell, map);
        PlushToy toy = ToyLineup.GiveToy(pawn, look);
        toy.TryGetComp<CompQuality>()?.SetQuality(QualityCategory.Normal, null);
        pawn.drafter.Drafted = true;

        pawn.needs.mood.thoughts.situational.Notify_SituationalThoughtsDirty();
        var thoughts = new List<Thought>();
        pawn.needs.mood.thoughts.GetAllMoodThoughts(thoughts);
        Thought thought = thoughts.FirstOrDefault(t => t.def == def);
        float expected = def.stages[ChildStage].baseMoodEffect * toy.QualityFactor();
        float offset = thought?.MoodOffset() ?? 0f;
        bool pass = pawn.DevelopmentalStage == DevelopmentalStage.Adult && SimsTraitsCompat.IsChildish(pawn)
            && thought != null && thought.CurStageIndex == ChildStage && Math.Abs(offset - expected) < 0.001f;

        LearningDesireDef toyPlay = DefDatabase<LearningDesireDef>.GetNamedSilentFail("PLT_ToyPlay");
        return (pass ? "PASS " : "FAIL ")
            + $"{pawn.LabelShort}: {pawn.DevelopmentalStage}, childish {SimsTraitsCompat.IsChildish(pawn)}, "
            + $"stage {thought?.CurStageIndex.ToString() ?? "absent"}, offset {offset:0.##} (expected {expected:0.##}), "
            + $"learning need {pawn.needs.learning != null}, recreation need {pawn.needs.joy != null}, "
            + $"toy play can do {toyPlay?.Worker.CanDo(pawn).ToString() ?? "no def"}";
    }

    public static string CheckPutsToyAway(Map map, IntVec3 adultCell, IntVec3 childCell, ToyLook look)
    {
        string unavailable = Unavailable(out TraitDef childish);
        if (unavailable != null)
            return unavailable;
        LearningDesireDef toyPlay = DefDatabase<LearningDesireDef>.GetNamedSilentFail("PLT_ToyPlay");
        if (toyPlay == null)
            return "FAIL no PLT_ToyPlay";

        Pawn adult = MakeChildish(childish, DevelopmentalStage.Adult);
        GenSpawn.Spawn(adult, adultCell, map);
        PlushToy adultToy = ToyLineup.GiveToy(adult, look);
        Pawn child = MakeChildish(childish, DevelopmentalStage.Child);
        GenSpawn.Spawn(child, childCell, map);
        PlushToy childToy = ToyLineup.GiveToy(child, look);

        var notes = new List<string>();
        bool pass = true;
        // The play ends by `end`, or by succeeding where there is none.
        void Record(string label, Pawn pawn, PlushToy toy, bool wantPutAway, Action<Pawn> end = null)
        {
            Job play = toyPlay.Worker.TryGiveJob(pawn);
            if (play != null)
                pawn.jobs.StartJob(play, JobCondition.InterruptForced);
            bool played = play != null && pawn.CurJob == play;
            if (played && end != null)
                end(pawn);
            else if (played)
                pawn.jobs.EndCurrentJob(JobCondition.Succeeded);
            // A job that succeeds while its pawn stands still is followed by a wait of one
            // tick before the pawn looks for the next (Pawn_JobTracker.EndCurrentJob,
            // 1.7.5041 rev1065), and the game is paused here.
            if (pawn.CurJobDef == JobDefOf.Wait_MaintainPosture)
                pawn.jobs.EndCurrentJob(JobCondition.Succeeded);
            Job next = pawn.CurJob;
            bool putsAway = next != null && next.def == JobDefOf.RemoveApparel && next.targetA.Thing == toy
                && next.haulDroppedApparel;
            bool queued = pawn.jobs.jobQueue.Any(q => q.job.def == JobDefOf.RemoveApparel);
            pass &= played && putsAway == wantPutAway && !queued && pawn.HeldToy() == toy;
            notes.Add($"{label}: played {played}, then {next?.def.defName ?? "no job"}, puts the toy away {putsAway} "
                + $"(want {wantPutAway}), left in the queue {queued}");
        }

        PlushToysSettings settings = PlushToysMod.Settings;
        bool was = settings.childishAdultsPutToysAway;
        try
        {
            settings.childishAdultsPutToysAway = true;
            Record("adult", adult, adultToy, true);
            // The three ways the game cuts a play short by force, each of which clears the
            // queue before the play's finish action runs (Pawn_DraftController.Drafted,
            // Pawn_JobTracker.TryTakeOrderedJob and SuspendCurrentJob, 1.7.5041 rev1065):
            // the toy stays in hand and nothing is queued ahead of what the game does next.
            Record("adult, drafted", adult, adultToy, false, p => p.drafter.Drafted = true);
            adult.drafter.Drafted = false;
            Job order = JobMaker.MakeJob(JobDefOf.Wait);
            order.expiryInterval = 600;
            Record("adult, ordered", adult, adultToy, false, p => p.jobs.TryTakeOrderedJob(order));
            notes.Add($"the order is the job {adult.CurJob == order}");
            pass &= adult.CurJob == order;
            Record("adult, play to be resumed", adult, adultToy, false, p => p.jobs.StartJob(
                JobMaker.MakeJob(JobDefOf.Vomit), JobCondition.InterruptForced, null, resumeCurJobAfterwards: true));
            adult.jobs.ClearQueuedJobs();
            adult.outfits.forcedHandler.SetForced(adultToy, true);
            Record("adult, toy forced", adult, adultToy, false);
            adult.outfits.forcedHandler.SetForced(adultToy, false);
            Record("child", child, childToy, false);
            settings.childishAdultsPutToysAway = false;
            Record("adult, setting off", adult, adultToy, false);
        }
        finally
        {
            settings.childishAdultsPutToysAway = was;
            adult.Destroy();
            child.Destroy();
        }
        return (pass ? "PASS " : "FAIL ") + string.Join("; ", notes);
    }
}
#endif

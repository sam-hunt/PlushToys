#if PLT_VISUAL_PROBE
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace PlushToys;

// Probe check for the memorial plush (Core/ToyMemorial.cs), compiled only with
// -p:VisualProbe=true. VisualProbe calls Check once the map is cleared; it returns
// "PASS detail", "FAIL detail" or "SKIP reason".
//
// It sets up its own pawns in the strip from map centre +17 to +21 on x at centre -2 on z,
// inside the probe's cleared and floored area: a colonist holding a toy, bonded to a named
// animal that is then killed, and a second toy holder with no bond. The steps, each reported
// in the detail:
//   1. the animal is a candidate exactly once, with the colonist as its mourner;
//   2. it stays one after its corpse is destroyed and a full world pawn GC has run
//      (WorldPawns.gc.RunGC; the bond to a colonist is what keeps it, see ToyMemorial);
//   3. applying it to the colonist's toy gives the animal's kind, gender art, alternate skin
//      and name, and marks the toy a memorial;
//   4. PLT_HoldingMemorialToy is active on the colonist at +4 and inactive on the second
//      holder, whose toy is a memorial of the same animal;
//   5. the inspect string carries the memorial line, and a rename keeps the memorial;
//   6. choosing another look through PlushToy.ChooseLook (the picker's accept path) ends the
//      memorial and keeps the name.
//
// Engine facts (1.7.5028 rev893): Pawn.Kill on a spawned pawn leaves a spawned Corpse holding
// it (Pawn.Corpse); ThoughtHandler.GetMoodThoughtsFor creates an active situational thought on
// demand, after Notify_SituationalThoughtsDirty drops the cache. A generated colonist may be a
// Psychopath, whose trait nullifies the thought, so the trait is removed first.
public static class Probe_Memorial
{
    private const string AnimalName = "Biscuit";

    public static string Check(Map map)
    {
        PawnKindDef kind = new[] { "Horse", "Husky", "YorkshireTerrier", "Cat" }
            .Select(n => DefDatabase<PawnKindDef>.GetNamedSilentFail(n))
            .FirstOrDefault(k => k != null && ToyPool.Contains(k));
        if (kind == null)
            return "SKIP no test animal in the toy pool";
        ThoughtDef thought = DefDatabase<ThoughtDef>.GetNamedSilentFail("PLT_HoldingMemorialToy");
        if (thought == null)
            return "FAIL PLT_HoldingMemorialToy not loaded";

        IntVec3 c = map.Center;
        var notes = new List<string>();
        bool pass = true;
        void Expect(bool ok, string note)
        {
            notes.Add((ok ? "" : "BAD ") + note);
            pass &= ok;
        }

        Pawn colonist = ToyLineup.MakePawn(DevelopmentalStage.Adult, false);
        Trait psychopath = colonist.story?.traits?.GetTrait(TraitDefOf.Psychopath);
        if (psychopath != null)
            colonist.story.traits.RemoveTrait(psychopath);
        GenSpawn.Spawn(colonist, new IntVec3(c.x + 17, 0, c.z - 2), map);
        PlushToy toy = ToyLineup.GiveToy(colonist, ToyLineup.LookOf("Thrumbo"));
        colonist.drafter.Drafted = true;

        Pawn other = ToyLineup.MakePawn(DevelopmentalStage.Adult, false);
        Trait otherPsychopath = other.story?.traits?.GetTrait(TraitDefOf.Psychopath);
        if (otherPsychopath != null)
            other.story.traits.RemoveTrait(otherPsychopath);
        GenSpawn.Spawn(other, new IntVec3(c.x + 21, 0, c.z - 2), map);
        PlushToy otherToy = ToyLineup.GiveToy(other, ToyLineup.LookOf("Thrumbo"));
        other.drafter.Drafted = true;

        Pawn animal = PawnGenerator.GeneratePawn(new PawnGenerationRequest(kind, Faction.OfPlayer,
            PawnGenerationContext.NonPlayer, forceGenerateNewPawn: true, canGeneratePawnRelations: false));
        animal.Name = new NameSingle(AnimalName);
        GenSpawn.Spawn(animal, new IntVec3(c.x + 19, 0, c.z - 2), map);
        colonist.relations.AddDirectRelation(PawnRelationDefOf.Bond, animal);
        animal.Kill(null);
        notes.Add($"animal {kind.defName} {animal.gender} alt {animal.GetGraphicIndex()}");

        // 1. Candidate once.
        List<MemorialCandidate> found = ToyMemorial.FindCandidates().Where(x => x.animal == animal).ToList();
        Expect(found.Count == 1 && found[0].mourners.Count == 1 && found[0].mourners[0] == colonist,
            $"candidate entries {found.Count}, mourners {(found.Count > 0 ? found[0].mourners.Count : 0)}");
        ToyMemorial.Invalidate();
        Expect(ToyMemorial.AnyCandidate(), "gizmo would show");

        // 2. After the corpse and a GC.
        Corpse corpse = animal.Corpse;
        corpse?.Destroy();
        Find.WorldPawns.gc.RunGC();
        found = ToyMemorial.FindCandidates().Where(x => x.animal == animal).ToList();
        Expect(corpse != null && !animal.Discarded && found.Count == 1,
            $"after corpse destroyed and GC: corpse was {(corpse != null ? "there" : "missing")}, "
            + $"world pawn {animal.IsWorldPawn()}, discarded {animal.Discarded}, candidate entries {found.Count}");
        if (found.Count != 1)
            return "FAIL " + string.Join("; ", notes);
        MemorialCandidate candidate = found[0];

        // 3. Apply.
        ToyMemorial.Apply(toy, candidate);
        bool femaleArt = kind.lifeStages[0].femaleGraphicData != null;
        int alt = kind.alternateGraphics.NullOrEmpty() ? -1 : animal.GetGraphicIndex();
        Expect(toy.Kind == kind && toy.Look.lifeStageIndex == 0
            && toy.Look.female == (femaleArt && animal.gender == Gender.Female) && toy.Look.altIndex == alt,
            $"toy look {toy.Kind?.defName} female {toy.Look.female} (art {femaleArt}) alt {toy.Look.altIndex} (want {alt})");
        Expect(toy.CustomName == AnimalName && toy.IsMemorial && toy.MemorialName == AnimalName,
            $"name '{toy.CustomName}', memorial {toy.IsMemorial} of '{toy.MemorialName}', label '{toy.LabelCap}'");

        // 4. The thought.
        ToyMemorial.Apply(otherToy, candidate);
        float mine = MoodFrom(colonist, thought);
        float theirs = MoodFrom(other, thought);
        Expect(mine == 4f && theirs == 0f, $"memorial mood colonist {mine}, other holder {theirs}");

        // 5. Inspect line and rename.
        string inspect = toy.GetInspectString();
        string line = "PLT_MemorialInspect".Translate(AnimalName);
        Expect(inspect.Contains(line) && !inspect.StartsWith("\n") && !inspect.Contains("\n\n"),
            $"inspect '{inspect.Replace("\n", " | ")}'");
        toy.CustomName = "Renamed";
        Expect(toy.IsMemorial && toy.MemorialName == AnimalName && MoodFrom(colonist, thought) == 4f,
            $"after rename memorial {toy.IsMemorial} of '{toy.MemorialName}'");

        // 6. Picker path.
        toy.ChooseLook(ToyLineup.LookOf("Thrumbo"));
        float after = MoodFrom(colonist, thought);
        Expect(!toy.IsMemorial && toy.MemorialName == null && toy.CustomName == "Renamed" && after == 0f,
            $"after ChooseLook memorial {toy.IsMemorial}, name '{toy.CustomName}', mood {after}");

        return (pass ? "PASS " : "FAIL ") + string.Join("; ", notes);
    }

    private static float MoodFrom(Pawn pawn, ThoughtDef def)
    {
        var thoughts = new List<Thought>();
        pawn.needs.mood.thoughts.situational.Notify_SituationalThoughtsDirty();
        pawn.needs.mood.thoughts.GetMoodThoughtsFor(def, thoughts);
        return thoughts.Sum(t => t.MoodOffset());
    }
}
#endif

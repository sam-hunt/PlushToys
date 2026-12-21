#if PLT_VISUAL_PROBE
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;

namespace PlushToys;

// Probe check for hits to a holder's hands: the toy is worn by them and stops none of them
// (Design.md section 3.2). Compiled only with -p:VisualProbe=true; VisualProbe calls it and
// logs the verdict.
//
// It passes in a plain game and is the proof of the Combat Extended patch when run with
// visual-probe.py --extra-mod CETeam.CombatExtended (1.7/Mods/Combat Extended/): CE swaps
// vanilla's armour maths for its own, which logs an error for hard armour rated zero and
// never damages it, so the toy has to reach it marked as soft armour.
//
// Two holders, each hit on the hands by an attacker (a hit with no instigator and no weapon
// skips CE's armour maths altogether):
//   - Sharp (Cut): the toy must lose hit points and still be held. Vanilla takes a quarter
//     of each hit off every apparel covering the part (ArmorUtility.ApplyArmor), CE a fifth
//     of a sharp hit off soft armour (ArmorUtilityCE.TryPenetrateArmor), so at the hit size
//     used here each hit costs the toy at least 1 either way.
//   - Blunt: logged only. Vanilla wears the toy as for a sharp hit; CE leaves soft armour
//     alone.
// Neither may log CE's zero-armour error for the toy, and the holder must have been hurt.
// With CE loaded the check also needs the patch to be in place on the def: CE's
// ApparelDefExtension and a Bulk of 1.
public static class Probe_HandHits
{
    private const int Hits = 4;
    private const float HitSize = 5f;
    private const string ZeroArmourError = "penAmount or armorAmount are zero";

    private static int ZeroArmourErrors() =>
        Log.Messages.Count(m => m.type == LogMessageType.Error && m.text != null
            && m.text.Contains(ZeroArmourError) && m.text.Contains(PLT_DefOf.PLT_PlushToy.defName));

    // Hits the holder's hands in turn; returns the toy's hit points lost and the damage the
    // holder took.
    private static (int toyLost, float dealt, bool held) Hit(Map map, IntVec3 cell, ToyLook look, Pawn attacker, DamageDef damage)
    {
        Pawn pawn = ToyLineup.MakePawn(DevelopmentalStage.Adult, false);
        GenSpawn.Spawn(pawn, cell, map);
        PlushToy toy = ToyLineup.GiveToy(pawn, look);
        int before = toy.HitPoints;
        float dealt = 0f;
        for (int i = 0; i < Hits && !toy.Destroyed && !pawn.Dead; i++)
        {
            List<BodyPartRecord> hands = pawn.health.hediffSet.GetNotMissingParts().Where(part => part.def == BodyPartDefOf.Hand).ToList();
            if (hands.Count == 0)
                break;
            dealt += pawn.TakeDamage(new DamageInfo(damage, HitSize, 0f, -1f, attacker, hands[i % hands.Count]))?.totalDamageDealt ?? 0f;
        }
        int lost = before - (toy.Destroyed ? 0 : toy.HitPoints);
        bool held = !toy.Destroyed && pawn.HeldToy() == toy;
        if (!pawn.Destroyed)
            pawn.Destroy();
        return (lost, dealt, held);
    }

    public static string Check(Map map, IntVec3 cell, ToyLook look)
    {
        var problems = new List<string>();
        var notes = new List<string>();
        int errorsBefore = ZeroArmourErrors();
        Pawn attacker = ToyLineup.MakePawn(DevelopmentalStage.Adult, false);
        GenSpawn.Spawn(attacker, cell + new IntVec3(2, 0, 0), map);

        (int sharpLost, float sharpDealt, bool sharpHeld) = Hit(map, cell, look, attacker, DamageDefOf.Cut);
        notes.Add($"{Hits} cuts of {HitSize:0}: toy lost {sharpLost}, holder took {sharpDealt:0.#}, still held {sharpHeld}");
        if (sharpLost < Hits - 1)
            problems.Add($"the toy lost {sharpLost} to {Hits} cuts, expected at least {Hits - 1}");
        if (!sharpHeld)
            problems.Add("the toy was not held after the cuts");
        if (sharpDealt <= 0f)
            problems.Add("the cuts did not hurt the holder");

        (int bluntLost, float bluntDealt, bool bluntHeld) = Hit(map, cell, look, attacker, DamageDefOf.Blunt);
        notes.Add($"{Hits} blunt hits of {HitSize:0}: toy lost {bluntLost}, holder took {bluntDealt:0.#}, still held {bluntHeld}");
        if (bluntDealt <= 0f)
            problems.Add("the blunt hits did not hurt the holder");
        attacker.Destroy();

        int errors = ZeroArmourErrors() - errorsBefore;
        notes.Add($"zero-armour errors {errors}");
        if (errors > 0)
            problems.Add("Combat Extended logged its zero-armour error for the toy");

        bool ce = ModDetection.IsActive(CombatExtendedCompat.PackageId);
        notes.Add($"Combat Extended loaded {ce}");
        if (ce)
        {
            ThingDef def = PLT_DefOf.PLT_PlushToy;
            bool soft = def.modExtensions?.Any(e => e.GetType().FullName == "CombatExtended.ApparelDefExtension") == true;
            StatDef bulk = DefDatabase<StatDef>.GetNamedSilentFail("Bulk");
            float bulkValue = bulk == null ? -1f : def.GetStatValueAbstract(bulk);
            notes.Add($"soft armour extension {soft}, Bulk {bulkValue:0.##}");
            if (!soft)
                problems.Add("the toy def has no CombatExtended.ApparelDefExtension");
            if (bulkValue != 1f)
                problems.Add("the toy's Bulk is not 1");
        }
        return (problems.Count == 0 ? "PASS " : "FAIL ") + string.Join("; ", notes)
            + (problems.Count > 0 ? "; problems: " + string.Join("; ", problems) : "");
    }
}
#endif

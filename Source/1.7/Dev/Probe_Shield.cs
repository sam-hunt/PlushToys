#if PLT_VISUAL_PROBE
using System;
using System.Linq;
using RimWorld;
using Verse;

namespace PlushToys;

// Probe checks for a toy holder with a Combat Extended shield: the toy is not drawn while
// the shield is (CombatExtendedCompat.ShieldDrawn, ToyUtility.HandsFull). Compiled only with
// -p:VisualProbe=true; VisualProbe calls them and logs the verdicts.
//
// Without CE there is no shield to wear and every check is skipped; run with
// visual-probe.py --extra-mod CETeam.CombatExtended to exercise them.
//
// One adult with no weapon, a toy and CE's melee shield, drafted and facing south beside
// the lineup, so the lineup shot shows the shield with no toy over it. VisualProbe undrafts
// and drafts the holder alongside the rifle pawn and asks after each step:
//   - drafted: CE draws the shield, the tree holds no request for the toy
//   - undrafted: no shield, and the toy is back
// Neither step changes the draw parms, so each also proves that the watch in
// PlushToy.DrawWornExtras saw the change and had the tree ask again. No weapon is drawn at
// any step, so the answer is the shield's alone.
public static class Probe_Shield
{
    private const string ShieldDefName = "CE_Apparel_MeleeShield";

    // The holder, or null without Combat Extended.
    public static Pawn SetUp(Map map, IntVec3 cell, ToyLook look)
    {
        if (!ModDetection.IsActive(CombatExtendedCompat.PackageId))
            return null;
        ThingDef def = DefDatabase<ThingDef>.GetNamedSilentFail(ShieldDefName);
        if (def == null)
            return null;
        Pawn pawn = ToyLineup.MakePawn(DevelopmentalStage.Adult, false);
        GenSpawn.Spawn(pawn, cell, map);
        ToyLineup.GiveToy(pawn, look);
        pawn.apparel.Wear((Apparel)ThingMaker.MakeThing(def, GenStuff.DefaultStuffFor(def)), dropReplacedApparel: false);
        Draft(pawn, true);
        return pawn;
    }

    public static void Draft(Pawn holder, bool drafted)
    {
        if (holder == null)
            return;
        holder.drafter.Drafted = drafted;
        if (drafted)
            holder.Rotation = Rot4.South;
    }

    public static string Check(Pawn holder, bool drafted, Func<Pawn, bool> toyRequested)
    {
        if (holder == null)
            return ModDetection.IsActive(CombatExtendedCompat.PackageId)
                ? $"FAIL no shield holder was set up (is there a {ShieldDefName} def?)"
                : "SKIP no Combat Extended, no shield";
        bool wearsShield = holder.apparel.WornApparel.Any(CombatExtendedCompat.IsShield);
        bool shieldDrawn = CombatExtendedCompat.ShieldDrawn(holder);
        bool weaponDrawn = ToyUtility.WeaponDrawn(holder);
        bool requested = toyRequested(holder);
        bool pass = wearsShield && holder.HeldToy() != null && !weaponDrawn && holder.Drafted == drafted
            && shieldDrawn == drafted && requested == !drafted;
        return (pass ? "PASS " : "FAIL ") + $"{holder.LabelShort} drafted {holder.Drafted} (want {drafted}), job {holder.CurJobDef?.defName ?? "none"}, "
            + $"wears a shield {wearsShield}, holds a toy {holder.HeldToy() != null}, weapon drawn {weaponDrawn}, "
            + $"shield drawn {shieldDrawn}, toy requested {requested}";
    }
}
#endif

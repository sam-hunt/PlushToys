#if PLT_VISUAL_PROBE
using System;
using System.Linq;
using RimWorld;
using Verse;

namespace PlushToys;

// Probe checks for a toy holder with another mod's shield: the toy is not drawn while the
// shield is (ToyUtility.HandsFull). Compiled only with -p:VisualProbe=true; VisualProbe calls
// them and logs the verdicts.
//
// There is a case for each mod that draws a shield in the hand, each with a holder of its
// own:
//   - CombatExtended: its melee shield (CombatExtendedCompat.ShieldDrawn). Run with
//     visual-probe.py --extra-mod CETeam.CombatExtended.
//   - VanillaExpanded: the Vanilla Expanded Framework's shield class
//     (VanillaExpandedFrameworkCompat.ShieldDrawn). The framework ships no shield def, so
//     the shield is Vanilla Armour Expanded's riot shield, from a mod that is defs and art
//     alone. Run with --extra-mod OskarPotocki.VanillaFactionsExpanded.Core
//     --extra-mod VanillaExpanded.VARME.
// A case is skipped when its mods are not all loaded, or when its def is not a shield of its
// class there: Combat Extended turns the riot shield into one of its own.
//
// One adult with no weapon, a toy and the shield, drafted and facing south beside the
// lineup, so the lineup shot shows the shield with no toy over it. VisualProbe undrafts
// and drafts the holder alongside the rifle pawn and asks after each step:
//   - drafted: the mod draws the shield, the tree holds no request for the toy
//   - undrafted: no shield, and the toy is back
// Neither step changes the draw parms, so each also proves that the watch in
// PlushToy.DrawWornExtras saw the change and had the tree ask again. No weapon is drawn at
// any step, so the answer is the shield's alone.
public sealed class Probe_Shield
{
    public static readonly Probe_Shield CombatExtended = new(
        "Combat Extended", new[] { CombatExtendedCompat.PackageId }, "CE_Apparel_MeleeShield",
        CombatExtendedCompat.IsShield, CombatExtendedCompat.ShieldDrawn);

    public static readonly Probe_Shield VanillaExpanded = new(
        "the Vanilla Expanded Framework and Vanilla Armour Expanded",
        new[] { VanillaExpandedFrameworkCompat.PackageId, "VanillaExpanded.VARME" }, "VAE_Apparel_Shield_Riot",
        VanillaExpandedFrameworkCompat.IsShield, VanillaExpandedFrameworkCompat.ShieldDrawn);

    private readonly string mods;
    private readonly string[] packageIds;
    private readonly string shieldDefName;
    private readonly Func<Apparel, bool> isShield;
    private readonly Func<Pawn, bool> shieldDrawn;

    private Pawn holder;
    private string skipped;

    private Probe_Shield(string mods, string[] packageIds, string shieldDefName, Func<Apparel, bool> isShield, Func<Pawn, bool> shieldDrawn)
    {
        this.mods = mods;
        this.packageIds = packageIds;
        this.shieldDefName = shieldDefName;
        this.isShield = isShield;
        this.shieldDrawn = shieldDrawn;
    }

    public void SetUp(Map map, IntVec3 cell, ToyLook look)
    {
        holder = null;
        skipped = null;
        if (!packageIds.All(ModDetection.IsActive))
        {
            skipped = $"SKIP no {mods}, no shield";
            return;
        }
        ThingDef def = DefDatabase<ThingDef>.GetNamedSilentFail(shieldDefName);
        if (def == null)
            return;
        var shield = (Apparel)ThingMaker.MakeThing(def, GenStuff.DefaultStuffFor(def));
        if (!isShield(shield))
        {
            skipped = $"SKIP {shieldDefName} is a {shield.GetType().FullName} in this mod list";
            shield.Destroy();
            return;
        }
        holder = ToyLineup.MakePawn(DevelopmentalStage.Adult, false);
        GenSpawn.Spawn(holder, cell, map);
        ToyLineup.GiveToy(holder, look);
        holder.apparel.Wear(shield, dropReplacedApparel: false);
        Draft(true);
    }

    public void Draft(bool drafted)
    {
        if (holder == null)
            return;
        holder.drafter.Drafted = drafted;
        if (drafted)
            holder.Rotation = Rot4.South;
    }

    public string Check(bool drafted, Func<Pawn, bool> toyRequested)
    {
        if (holder == null)
            return skipped ?? $"FAIL no shield holder was set up (is there a {shieldDefName} def?)";
        bool wearsShield = holder.apparel.WornApparel.Any(isShield);
        bool drawn = shieldDrawn(holder);
        bool weaponDrawn = ToyUtility.WeaponDrawn(holder);
        bool requested = toyRequested(holder);
        bool pass = wearsShield && holder.HeldToy() != null && !weaponDrawn && holder.Drafted == drafted
            && drawn == drafted && requested == !drafted;
        return (pass ? "PASS " : "FAIL ") + $"{holder.LabelShort} drafted {holder.Drafted} (want {drafted}), job {holder.CurJobDef?.defName ?? "none"}, "
            + $"wears a shield {wearsShield}, holds a toy {holder.HeldToy() != null}, weapon drawn {weaponDrawn}, "
            + $"shield drawn {drawn}, toy requested {requested}";
    }
}
#endif

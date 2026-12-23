using System;
using System.Collections.Generic;
using RimWorld;
using Verse;
using Verse.AI.Group;

namespace PlushToys;

// What the code needs to know about the Vanilla Expanded Framework
// (OskarPotocki.VanillaFactionsExpanded.Core), with no reference to its assembly and no load
// root: it needs no def of ours and we need none of its.
//
// Read on the framework's 1.7 build (VEF.dll 1.1.7.0 and MVCF.dll 2.0.0.1, the Workshop copy
// of 2026-12-13), against RimWorld 1.7.5041 rev1065.
//
// The one thing that clashes. The framework's shield is apparel of the class
// VEF.Apparels.Apparel_Shield, which draws itself from DrawWornExtras with no render node,
// over the wearer's lower body in every facing and by each def's own offsets. In the mods
// read (Vanilla Armour Expanded, VFE Classical, VFE Medieval 2) the picture is a cell and a
// half across, in front of the wearer facing south and west and behind it facing east.
// That is where the toy is in all three, so the toy is not drawn while the shield is
// (ToyUtility.HandsFull), as with a weapon.
//
// When the shield is on the wearer is the framework's copy of vanilla's rule for a weapon,
// with the shield in the weapon's place: the wearer is alive, spawned and not on a job that
// never shows a weapon, and either aims at a target or carries nothing and is drafted or on
// a job, duty or lord that always shows the weapon. At any other time it places the shield
// at the map's origin, off the wearer. ShieldDrawn is that test. A wearer whose weapon is
// drawn passes vanilla's own test already (ToyUtility.WeaponDrawn), so what this adds is a
// shield with no weapon drawn beside it, and an undrafted wearer keeps its toy.
//
// One part of the framework's test is left out: its CompShield.UsableNow, which is false for
// a wearer with fewer than two hands or with a weapon that cannot be used beside a shield.
// With such a weapon the weapon rule hides the toy anyway. The hand count is not copied, and
// the framework's own property is not called, since it can fill in defs on its first use and
// HandsFull is read in the parallel pre-draw: a one-handed wearer with no weapon loses the
// drawn toy while drafted though the shield is not drawn either.
//
// A shield is told by its class, looked up by name once per load (Startup.Run) and null
// without the framework, which makes ShieldDrawn a single null check there. With the
// framework active and no such class, Resolve says so in the log and the rule is off. With
// Combat Extended as well, a shield that mod's patches turn into its own class is a
// CombatExtendedCompat shield and none of this one's.
//
// What needs nothing, for whoever reads this next:
//   - A shield and a toy are worn together: the shields sit on the framework's own layer
//     (VFEC_OuterShell) and the toy on ours. The framework counts hands from body parts and
//     hediffs alone, so a toy never stops a shield being used, as it stops no weapon
//     (Design.md section 3.6).
//   - The shields of the mods read set no developmentalStageFilter, so only an adult wears
//     one.
//   - The framework's armour pass for a shield runs before vanilla's and only for the shield;
//     a hit to a hand then reaches the toy as it does without the framework.
//   - Its patches on every worn apparel or every render node act on its own classes, comps
//     and def extensions, or on the head and body nodes; the toy's node hangs off the root.
//   - Its verb framework (MVCF.dll, a second assembly) draws a verb's picture on the pawn
//     from a postfix on PawnRenderUtility.DrawEquipmentAndApparelExtras, outside the render
//     tree, once a mod turns its Drawing feature on. The postfix runs after the loop over
//     worn apparel that the toy's watch lives in (PlushToy.DrawWornExtras), and the
//     framework leaves vanilla's weapon test alone (ToyUtility.WeaponDrawn). In the mods
//     read (Vanilla Apparel Expanded Accessories, Eventide Warcasket) the picture is a
//     turret placed by the def's own offsets, at a shoulder facing south and behind the
//     wearer side-on: not in a hand, so the toy stays drawn.
//   - One mode of that drawing would clash, and has no rule here: drawAsEquipment puts the
//     picture where a carried weapon goes, with no weapon needed, which facing south is
//     over the toy. No mod found sets it. A rule for it would have to read the framework's
//     per-pawn verb manager by reflection, in the parallel pre-draw.
//   - The animals whose art its node classes choose are in Design.md section 4.1.
public static class VanillaExpandedFrameworkCompat
{
    public const string PackageId = "OskarPotocki.VanillaFactionsExpanded.Core";

    private const string ShieldTypeName = "VEF.Apparels.Apparel_Shield";

    private static Type shieldType;

    // Run on every play-data load (Startup.Run).
    public static void Resolve() =>
        shieldType = ModDetection.ModType(PackageId, "Vanilla Expanded Framework", ShieldTypeName,
            "A plush toy stays drawn in the hand of a pawn whose shield from that framework is drawn.");

    public static bool IsShield(Apparel apparel) => shieldType != null && shieldType.IsInstanceOfType(apparel);

    // True while the framework draws a shield on the pawn. Reads pawn state only, so it is
    // safe in the parallel pre-draw.
    public static bool ShieldDrawn(Pawn pawn)
    {
        if (shieldType == null || pawn.Dead || !pawn.Spawned || pawn.CurJob?.def.neverShowWeapon == true)
            return false;
        if (!WearsShield(pawn))
            return false;
        if (pawn.stances?.curStance is Stance_Busy { neverAimWeapon: false } busy && busy.focusTarg.IsValid)
            return true;
        return CarriedOpenly(pawn);
    }

    private static bool WearsShield(Pawn pawn)
    {
        List<Apparel> worn = pawn.apparel?.WornApparel;
        if (worn == null)
            return false;
        for (int i = 0; i < worn.Count; i++)
            if (shieldType.IsInstanceOfType(worn[i]))
                return true;
        return false;
    }

    // The framework's own list, which is PawnRenderUtility.CarryWeaponOpenly without the
    // comps that want a weapon held.
    private static bool CarriedOpenly(Pawn pawn)
    {
        if (pawn.carryTracker?.CarriedThing != null)
            return false;
        if (pawn.Drafted)
            return true;
        if (pawn.CurJob?.def.alwaysShowWeapon == true || pawn.mindState?.duty?.def.alwaysShowWeapon == true)
            return true;
        return pawn.GetLord()?.LordJob?.AlwaysShowWeapon == true;
    }
}

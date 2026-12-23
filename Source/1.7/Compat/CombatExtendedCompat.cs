using System;
using System.Collections.Generic;
using RimWorld;
using Verse;

namespace PlushToys;

// What the code needs to know about Combat Extended, with no reference to its assembly. The
// def side of the compat is 1.7/Mods/Combat Extended/.
//
// A CE shield is apparel held on the off-hand side, and CE draws it only while the wearer is
// spawned and either drafted or on a job or duty that always shows the weapon: the same test
// in both of its draw paths, the render node worker of its own shields
// (PawnRenderNodeWorker_Drafted.CanDrawNow) and Apparel_Shield.DrawWornExtras for a shield
// from another mod that names no render node. Facing south and west the shield is drawn
// where the toy is, so the toy is not drawn while the shield is (ToyUtility.HandsFull), as
// with a weapon. An undrafted wearer keeps its toy, and a shield does not need a weapon to be
// drawn, so this is a rule beside ToyUtility.WeaponDrawn and not part of it.
//
// A shield is told by its class: every CE shield, and every other mod's built on CE, is a
// CombatExtended.Apparel_Shield. The type is looked up by name once per load
// (Startup.Run) and is null without CE, which makes ShieldDrawn a single null check there.
// With CE active and no such class, Resolve says so in the log and the rule is off.
//
// Read on Combat Extended 16.7.4.0; its 1.7 branch has the same class and test.
public static class CombatExtendedCompat
{
    public const string PackageId = "CETeam.CombatExtended";

    private const string ShieldTypeName = "CombatExtended.Apparel_Shield";

    private static Type shieldType;

    public static bool Active => shieldType != null;

    // Run on every play-data load (Startup.Run).
    public static void Resolve() =>
        shieldType = ModDetection.ModType(PackageId, "Combat Extended", ShieldTypeName,
            "A plush toy stays drawn in the hand of a pawn whose Combat Extended shield is drawn.");

    public static bool IsShield(Apparel apparel) => shieldType != null && shieldType.IsInstanceOfType(apparel);

    // True while CE draws a shield on the pawn. Reads pawn state only, so it is safe in the
    // parallel pre-draw.
    public static bool ShieldDrawn(Pawn pawn)
    {
        if (shieldType == null || !pawn.Spawned)
            return false;
        if (!pawn.Drafted && pawn.CurJob?.def.alwaysShowWeapon != true && pawn.mindState?.duty?.def.alwaysShowWeapon != true)
            return false;
        List<Apparel> worn = pawn.apparel?.WornApparel;
        if (worn == null)
            return false;
        for (int i = 0; i < worn.Count; i++)
            if (shieldType.IsInstanceOfType(worn[i]))
                return true;
        return false;
    }
}

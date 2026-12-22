using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using RimWorld;
using Verse;

namespace PlushToys;

// What the code needs to know about Simple Baby Carry (b4ttl3m3ds.simplebabycarry), with no
// reference to its assembly and no load root: it needs no def of ours and we need none of
// its. No method of it is patched.
//
// Read on Simple Baby Carry 7.2.0, against RimWorld 1.7.5041 rev1065.
//
// Its carry. A colonist carries a baby through whatever else it does, in a sling or carrier
// it wears or in bare arms. Either way the baby sits in the carrier's own
// Pawn_CarryTracker, and two things are done to it that the toy's drawing leans on:
//   - The baby is drawn by the mod and not by the game. Its CompHiddenWhileCarried.IsHidden is
//     set, a prefix stops the baby's own draw, and the carrier's draw is followed by the mod
//     drawing the baby piece by piece (CarriedBabyOverlayDrawer): every node of the baby's
//     tree but the body, head, apparel and swaddle ones has its worker asked CanDrawNow, by
//     itself, and its graphic is then drawn at the middle of the baby's body at the body's
//     size. The node's offset, tilt, scale and layer are not read and a child node is asked
//     whatever its parent answered. A toy drawn that way covers the baby, so the held toy's
//     worker answers no for a baby in the carry (InCarry), and the ribbon's worker asks the
//     toy's (PawnRenderNodeWorker_ToyRibbon). In a sling the mod draws only the baby's head
//     nodes, so no toy showed there to begin with. A portrait is the game's own draw and
//     keeps the toy.
//   - The baby is hidden from Pawn_CarryTracker.CarriedThing (a prefix on the getter), so
//     that the carrier's weapon is still drawn. The draw parms take their carried thing
//     from that getter, so the held toy's own rule for full hands never sees the baby. In a
//     sling that is right: the hands are free and the carrier keeps its toy. In bare arms
//     they are not, so that is a third way the hands are full (BabyInBareArms, through
//     ToyUtility.HandsFull), and PlushToy.DrawWornExtras watches it as it watches the weapon,
//     since nothing in the draw parms changes when the baby is picked up.
//
// A baby in the mod's pod is drawn through its own render tree (PodBabyRenderTreeDrawer),
// toy and all, and is not in a carry tracker, so nothing here applies to it.
//
// What is read, all of it by name once per load (Resolve) and null without the mod:
//   - CompHiddenWhileCarried and its public IsHidden field, on the baby.
//   - Which apparel is a sling or carrier. That is the mod's own rule, a def extension or a
//     def name (CarryApparelUtility.IsSupportedSlingDef), and its test fills a cache as it
//     answers, which rules out calling it from the parallel pre-draw. So Resolve asks it once
//     for every apparel def and keeps the answers: slingDefs is only read after that.
// With the mod active and either missing, Resolve says so in the log and the rule that needs
// it is off: the toy is then drawn as it is without this class.
//
// What needs nothing, for whoever reads this next:
//   - A sling and a toy share no layer, so a pawn wears both. The mod drops and destroys
//     only apparel that is a sling or carrier, so a baby keeps its toy through a pickup, a
//     hand-over and the pod.
//   - Baby play with a toy is offered to a carrier for the baby it carries: the mod asks
//     vanilla's WorkGiver_PlayWithBaby, which walks every BabyPlayDef. The baby is put down
//     for it, as for vanilla's static play. What does not follow is the mod's care after a
//     play (the carer keeping the baby, a feed chained on, the walk back to a baby that was
//     put down to play with another), which it gives to the play jobs it names by defName
//     (SCBJobSets.IsColonistPlayJob). Left alone: the fix would be a patch on that internal
//     test.
//   - Putting on a toy has a carrier set the baby down and take it up again, as putting on
//     any apparel does (the mod's postfix on JobDriver_Wear.MakeNewToils).
//   - It gates a carry on Manipulation being zero, never on its level, so the toy's cost
//     does not stop one. Its work speed penalty for a carry in bare arms and the toy's cost
//     are both paid by a carrier with both.
public static class SimpleBabyCarryCompat
{
    public const string PackageId = "b4ttl3m3ds.simplebabycarry";

    private const string HiddenCompTypeName = "b4ttl3m3ds.simplebabycarry.DataModels.CompHiddenWhileCarried";
    private const string HiddenFieldName = "IsHidden";
    private const string ApparelUtilityTypeName = "b4ttl3m3ds.simplebabycarry.Helper.CarryApparelUtility";
    private const string SlingTestName = "IsSupportedSlingDef";

    // The comp that marks a baby the mod draws itself, and its flag. Both null without the
    // mod, or with a build of it that has moved either.
    private static Type hiddenCompType;
    private static AccessTools.FieldRef<object, bool> isHidden;

    // Every apparel def the mod counts as a sling or carrier, or null when it could not be
    // asked. Built whole in Resolve and never written afterwards.
    private static HashSet<ThingDef> slingDefs;

    // Run on every play-data load (Startup.Run).
    public static void Resolve()
    {
        hiddenCompType = null;
        isHidden = null;
        slingDefs = null;
        if (!ModDetection.IsActive(PackageId))
            return;

        Type comp = GenTypes.GetTypeInAnyAssembly(HiddenCompTypeName);
        FieldInfo field = comp == null ? null : AccessTools.Field(comp, HiddenFieldName);
        if (field == null || field.FieldType != typeof(bool) || field.IsStatic)
        {
            Log.Warning($"[Plush Toys] Simple Baby Carry is active but {HiddenCompTypeName}.{HiddenFieldName} was not found. "
                + "A carried baby's plush toy may be drawn over the baby.");
            return;
        }
        isHidden = AccessTools.FieldRefAccess<object, bool>(field);
        hiddenCompType = comp;

        Type utility = GenTypes.GetTypeInAnyAssembly(ApparelUtilityTypeName);
        MethodInfo test = utility == null ? null : AccessTools.Method(utility, SlingTestName, new[] { typeof(ThingDef) });
        if (test == null || !test.IsStatic || test.ReturnType != typeof(bool))
        {
            Log.Warning($"[Plush Toys] Simple Baby Carry is active but {ApparelUtilityTypeName}.{SlingTestName} was not found. "
                + "A plush toy stays drawn in the hand of a colonist who carries a baby in bare arms.");
            return;
        }
        Func<ThingDef, bool> isSling = AccessTools.MethodDelegate<Func<ThingDef, bool>>(test);
        var found = new HashSet<ThingDef>();
        foreach (ThingDef def in DefDatabase<ThingDef>.AllDefsListForReading)
        {
            if (def.IsApparel && isSling(def))
                found.Add(def);
        }
        slingDefs = found;
    }

    // True for apparel the mod carries a baby in. False for everything when it could not be
    // asked.
    public static bool IsSling(ThingDef def) => slingDefs != null && slingDefs.Contains(def);

    // True while the mod holds this baby in a carrier's sling or arms and draws it itself.
    //
    // Reads the holder and one field of a comp, so it is safe in the parallel pre-draw.
    public static bool InCarry(Pawn pawn) =>
        hiddenCompType != null && pawn.ParentHolder is Pawn_CarryTracker && Hidden(pawn);

    // True while the pawn carries a baby in the mod's carry and wears no sling or carrier:
    // the baby is in its arms. The container is read, not CarriedThing, which the mod
    // answers without the baby.
    //
    // Reads pawn state and a set nothing writes, so it is safe in the parallel pre-draw.
    public static bool BabyInBareArms(Pawn carrier)
    {
        if (slingDefs == null)
            return false;
        ThingOwner<Thing> held = carrier.carryTracker?.innerContainer;
        if (held == null || held.Count == 0 || !HoldsHiddenBaby(held))
            return false;
        List<Apparel> worn = carrier.apparel?.WornApparel;
        if (worn == null)
            return true;
        for (int i = 0; i < worn.Count; i++)
        {
            if (slingDefs.Contains(worn[i].def))
                return false;
        }
        return true;
    }

    private static bool HoldsHiddenBaby(ThingOwner<Thing> held)
    {
        for (int i = 0; i < held.Count; i++)
        {
            if (held[i] is Pawn baby && Hidden(baby))
                return true;
        }
        return false;
    }

    private static bool Hidden(Pawn pawn)
    {
        List<ThingComp> comps = pawn.AllComps;
        for (int i = 0; i < comps.Count; i++)
        {
            if (hiddenCompType.IsInstanceOfType(comps[i]))
                return isHidden(comps[i]);
        }
        return false;
    }
}

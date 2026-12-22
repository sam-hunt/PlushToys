#if PLT_VISUAL_PROBE
using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;

namespace PlushToys;

// Probe checks for Simple Baby Carry (SimpleBabyCarryCompat): the baby in its carry has no toy
// drawn over it, and its carrier's own toy goes in bare arms and stays with a sling.
// Compiled only with -p:VisualProbe=true; VisualProbe calls them and logs the verdicts.
//
// Without Simple Baby Carry every check is skipped; run with
// visual-probe.py --extra-mod b4ttl3m3ds.simplebabycarry to exercise them.
//
// The case uses the adult of the beds frame and the baby it carries (VisualProbe.SetUpBeds),
// which the mod takes into its own carry in bare arms:
//   - carried baby: the mod draws the baby itself, so the baby's render tree says nothing
//     about what is seen. The toy node's and the ribbon node's workers are asked instead, each
//     alone, the way the mod asks: neither draws, facing south, east or west, and the toy
//     node's still draws in a portrait. Asked with the carried toys setting both on and off.
//   - sling: with a sling on, the carrier's hands are free and its tree asks for its toy. A
//     shot follows as PLT_probe_sbc_sling.
//   - sling off: the baby is in bare arms again and the carrier's tree has dropped the toy.
// The mod sets the baby down at each change of sling, so the adult takes it up again each
// time (TakeUpAgain).
//
// Facts relied on (Simple Baby Carry 7.2.0, RimWorld 1.7.5041 rev1065):
//   - The mod draws the carried baby's nodes by asking each node's worker CanDrawNow with
//     PawnDrawParms.DefaultFor(baby), standing, with headgear and clothes, no carried thing
//     and no bed, whatever a node's parent answered.
//   - PawnDrawParms.Portrait is the Portrait flag and nothing else.
public static class Probe_SimpleBabyCarry
{
    private const string SlingDefName = "SBC_ClothBabySling";

    private static readonly Rot4[] Facings = { Rot4.South, Rot4.East, Rot4.West };

    public static string CheckCarriedBaby(Pawn adult, Pawn baby)
    {
        if (!ModDetection.IsActive(SimpleBabyCarryCompat.PackageId))
            return "SKIP no Simple Baby Carry";
        if (adult == null || baby == null)
            return $"FAIL no carrying setup: adult {adult != null}, baby {baby != null}";
        if (baby.HeldToy() == null)
            return $"FAIL the baby {baby.LabelShort} holds no toy";
        if (!SimpleBabyCarryCompat.InCarry(baby))
            return $"FAIL the baby {baby.LabelShort} is not in Simple Baby Carry's carry";

        baby.Drawer.renderer.EnsureGraphicsInitialized();
        PawnRenderNode toyNode = FindNode<PawnRenderNode_HeldToy>(baby.Drawer.renderer.renderTree.rootNode);
        PawnRenderNode ribbonNode = toyNode?.children?.FirstOrDefault(n => n is PawnRenderNode_ToyRibbon);
        if (toyNode == null || ribbonNode == null)
            return $"FAIL the baby's tree has a toy node {toyNode != null}, a ribbon node {ribbonNode != null}";

        PawnDrawParms parms = PawnDrawParms.DefaultFor(baby);
        parms.posture = PawnPosture.Standing;
        parms.flags = PawnRenderFlags.Headgear | PawnRenderFlags.Clothes;
        parms.carriedThing = null;
        parms.bed = null;

        bool pass = true;
        var answers = new List<string>();
        foreach (Rot4 facing in Facings)
        {
            parms.facing = facing;
            bool toy = toyNode.Worker.CanDrawNow(toyNode, parms);
            bool ribbon = ribbonNode.Worker.CanDrawNow(ribbonNode, parms);
            pass &= !toy && !ribbon;
            answers.Add($"{facing.ToStringHuman()} toy {toy} ribbon {ribbon}");
        }
        parms.facing = Rot4.South;
        parms.flags |= PawnRenderFlags.Portrait;
        bool portrait = toyNode.Worker.CanDrawNow(toyNode, parms);
        pass &= portrait;

        return (pass ? "PASS " : "FAIL ") + $"baby {baby.LabelShort} draws (all wanted False): {string.Join(", ", answers)}; "
            + $"portrait toy {portrait} (wanted True); setting {PlushToysMod.Settings.showToysOfCarriedPawns}, "
            + $"carried {ToyUtility.Carried(baby)}, adult's CarriedThing {adult.carryTracker.CarriedThing?.LabelShort ?? "nothing"}";
    }

    public static void WearSling(Pawn adult, Pawn baby)
    {
        if (adult == null || !ModDetection.IsActive(SimpleBabyCarryCompat.PackageId))
            return;
        ThingDef def = DefDatabase<ThingDef>.GetNamedSilentFail(SlingDefName)
            ?? DefDatabase<ThingDef>.AllDefsListForReading.FirstOrDefault(d => SimpleBabyCarryCompat.IsSling(d)
                && (d.apparel.developmentalStageFilter & DevelopmentalStage.Adult) != 0);
        if (def == null)
        {
            VisualProbe.Trace("probe: simple baby carry: no sling def for an adult");
            return;
        }
        adult.apparel.Wear((Apparel)ThingMaker.MakeThing(def, GenStuff.DefaultStuffFor(def)), dropReplacedApparel: false);
        VisualProbe.Trace($"probe: simple baby carry: {adult.LabelShort} put on {def.defName}");
        TakeUpAgain(adult, baby);
    }

    public static void RemoveSling(Pawn adult, Pawn baby)
    {
        if (adult == null || !ModDetection.IsActive(SimpleBabyCarryCompat.PackageId))
            return;
        foreach (Apparel sling in adult.apparel.WornApparel.Where(a => SimpleBabyCarryCompat.IsSling(a.def)).ToList())
        {
            adult.apparel.Remove(sling);
            sling.Destroy();
            VisualProbe.Trace($"probe: simple baby carry: took {sling.def.defName} off {adult.LabelShort}");
        }
        TakeUpAgain(adult, baby);
    }

    // The mod sets a carried baby down when its carrier puts a sling on or takes one off, and
    // queues a job to take it up again, which a paused game never runs. So the adult takes it
    // up here, as the probe first did, and the mod makes that its own carry again.
    private static void TakeUpAgain(Pawn adult, Pawn baby)
    {
        if (baby == null || SimpleBabyCarryCompat.InCarry(baby))
            return;
        int carried = baby.Spawned ? adult.carryTracker.TryStartCarry(baby, 1, false) : 0;
        VisualProbe.Trace($"probe: simple baby carry: {adult.LabelShort} took {baby.LabelShort} up again: {carried}, "
            + $"in carry {SimpleBabyCarryCompat.InCarry(baby)}");
    }

    public static string CheckSling(Pawn adult, Pawn baby, bool worn, Func<Pawn, bool> toyRequested)
    {
        if (!ModDetection.IsActive(SimpleBabyCarryCompat.PackageId))
            return "SKIP no Simple Baby Carry";
        if (adult == null || baby == null)
            return $"FAIL no carrying setup: adult {adult != null}, baby {baby != null}";
        bool wearsSling = adult.apparel.WornApparel.Any(a => SimpleBabyCarryCompat.IsSling(a.def));
        bool inCarry = SimpleBabyCarryCompat.InCarry(baby);
        bool bareArms = SimpleBabyCarryCompat.BabyInBareArms(adult);
        bool handsFull = ToyUtility.HandsFull(adult);
        bool requested = toyRequested(adult);
        bool pass = wearsSling == worn && inCarry && bareArms == !worn && requested == worn && (!worn || !handsFull);
        return (pass ? "PASS " : "FAIL ") + $"{adult.LabelShort} wears a sling {wearsSling} (want {worn}), "
            + $"baby {baby.LabelShort} in carry {inCarry}, baby in bare arms {bareArms}, holds a toy {adult.HeldToy() != null}, "
            + $"hands full {handsFull}, toy requested {requested}";
    }

    private static PawnRenderNode FindNode<T>(PawnRenderNode node) where T : PawnRenderNode
    {
        if (node == null || node is T)
            return node;
        if (node.children == null)
            return null;
        foreach (PawnRenderNode child in node.children)
        {
            PawnRenderNode found = FindNode<T>(child);
            if (found != null)
                return found;
        }
        return null;
    }
}
#endif

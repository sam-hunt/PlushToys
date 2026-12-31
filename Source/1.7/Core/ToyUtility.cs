using System.Collections.Generic;
using RimWorld;
using Verse;

namespace PlushToys;

// Shared lookups and numbers for held toys.
public static class ToyUtility
{
    // A toy type's name as the player reads it: an animal kind's, or a fish's (ToyPool). A
    // kind takes no label from its race, so a mod's kind may have none, and its race's then
    // stands in, or failing that its def name.
    public static string LabelOf(Def type)
    {
        if (!type.label.NullOrEmpty())
            return type.label;
        string race = (type as PawnKindDef)?.race?.label;
        return race.NullOrEmpty() ? type.defName : race;
    }

    // The same for a look, which must be valid.
    public static string LabelOf(ToyLook look) => LabelOf(look.Source);

    // The def whose info card tells of a look's animal: the kind's race, since a kind has no
    // card, or the fish itself. Null for no look.
    public static ThingDef InfoCardDefOf(ToyLook look) => look.kind != null ? look.kind.race : look.item;

    // The plush toy a pawn holds, or null. One toy per pawn: two toys share a layer and a body
    // part group, so they can never be worn together.
    public static PlushToy HeldToy(this Pawn pawn)
    {
        List<Apparel> worn = pawn?.apparel?.WornApparel;
        if (worn == null)
            return null;
        for (int i = 0; i < worn.Count; i++)
        {
            if (worn[i] is PlushToy toy)
                return toy;
        }
        return null;
    }

    // True for a child in a later child life stage of its race than the first: a human
    // preteen, whose body is drawn as a younger child's is with the head set higher on it
    // (LifeStageDef.bodySizeFactor, through PawnRenderer.BaseHeadOffsetAt; 1.7.5041
    // rev1065), so a held toy has more body to sit on and its own size setting
    // (PlushToysSettings.HeldToyShare). Told by the stage before it being a child's too,
    // which holds for any race that splits childhood. Reads cached life stage data only,
    // so it is safe in the parallel pre-draw.
    public static bool IsOlderChild(this Pawn pawn)
    {
        int index = pawn.ageTracker.CurLifeStageIndex;
        List<LifeStageAge> ages = pawn.RaceProps.lifeStageAges;
        return index > 0 && index < ages.Count
            && ages[index].def.developmentalStage.Child()
            && ages[index - 1].def.developmentalStage.Child();
    }

    // How much a toy's quality scales its mood thought and its toy play bonus. Normal is 1;
    // the spread is kept narrow so a legendary toy is a treat and an awful one still a toy.
    // The stat offsets are the def's own whatever the quality.
    public static float QualityFactor(this PlushToy toy)
    {
        if (!toy.TryGetQuality(out QualityCategory quality))
            return 1f;
        return quality switch
        {
            QualityCategory.Awful => 0.6f,
            QualityCategory.Poor => 0.8f,
            QualityCategory.Normal => 1f,
            QualityCategory.Good => 1.1f,
            QualityCategory.Excellent => 1.2f,
            QualityCategory.Masterwork => 1.35f,
            QualityCategory.Legendary => 1.5f,
            _ => 1f,
        };
    }

    // Whether a toy its holder lets go of lands forbidden: only when the holder's faction is
    // hostile to the player. It is vanilla's test for apparel a pawn swaps for another piece
    // (Pawn_ApparelTracker.Wear) and for a thing dropped from a pawn's hands
    // (Pawn_CarryTracker.TryDropCarriedThing; 1.7.5041 rev1065), and a toy is both. So a
    // colonist's toy is free to be hauled and taken up again, as is a visitor's or a
    // holder's of no faction, and a raider's lies forbidden like the weapon beside it.
    // Vanilla's rule for a weapon, forbidden whoever dropped it, is not the model: it leans
    // on the pawn fetching that weapon again once it is up (JobGiver_PickupDroppedWeapon,
    // which can ignore the flag), and nothing fetches a toy (Design.md section 3.3).
    // Faction.HostileTo is false for no faction and for the player's own.
    public static bool ForbiddenWhenDropped(Pawn holder) =>
        holder.Faction.HostileTo(Faction.OfPlayer);

    // Tells the toy def whether a holder's death taints the toy, from the "Taint toys on
    // death" setting. ApparelProperties.careIfWornByCorpse is vanilla's own switch for it,
    // and both places that taint read it per death (1.7.5041 rev1065: Apparel.Notify_PawnKilled
    // and, for a holder rising as a corpse-like mutant, Pawn_MutantTracker.HandleEquipment),
    // so no patch is needed and a change takes hold at the next death. A toy already tainted
    // stays so: the flag is the toy's own, and everything that acts on a tainted toy reads
    // that. With the switch off the def drops out of what vanilla offers for tainted
    // apparel only (the bill window's tainted option, a filter's list of defs it can match).
    // Run on every play-data load, which replaces the def, and whenever the settings change.
    public static void ApplyTaintSetting() =>
        PLT_DefOf.PLT_PlushToy.apparel.careIfWornByCorpse = PlushToysMod.Settings.taintOnDeath;

    // True while vanilla draws the pawn's weapon, held at the side or aimed, which is one of
    // the two ways the hands are full (HandsFull). This is vanilla's own test, read on
    // 1.7.5028 rev893: PawnRenderNodeWorker_Carried.CanDrawNow (a living, spawned pawn) and
    // PawnRenderUtility.DrawEquipmentAndApparelExtras (a primary, a job that shows weapons,
    // and either a stance aiming at a target or CarryWeaponOpenly: drafted, or a job, duty or
    // lord that shows the weapon). The NeverAimWeapon flag is left out: only buildings that
    // hold a pawn pass it, and a held pawn is not spawned.
    //
    // Reads pawn state only, so it is safe in the parallel pre-draw.
    public static bool WeaponDrawn(Pawn pawn)
    {
        if (pawn.Dead || !pawn.Spawned || pawn.equipment?.Primary == null)
            return false;
        if (pawn.CurJob?.def is not { neverShowWeapon: false })
            return false;
        if (pawn.stances?.curStance is Stance_Busy { neverAimWeapon: false } busy && busy.focusTarg.IsValid)
            return true;
        return PawnRenderUtility.CarryWeaponOpenly(pawn);
    }

    // True while the holder's hands are taken by something drawn where the toy would be: the
    // weapon vanilla draws, the shield Combat Extended does (CombatExtendedCompat) or the
    // Vanilla Expanded Framework does (VanillaExpandedFrameworkCompat), or a baby carried in
    // bare arms under Simple Baby Carry, which keeps that baby out of the draw parms
    // (SimpleBabyCarryCompat). The toy is not drawn then (PawnRenderNodeWorker_HeldToy), and
    // PlushToy.DrawWornExtras watches for the answer changing.
    //
    // Reads pawn state only, so it is safe in the parallel pre-draw.
    public static bool HandsFull(Pawn pawn) =>
        WeaponDrawn(pawn) || CombatExtendedCompat.ShieldDrawn(pawn) || VanillaExpandedFrameworkCompat.ShieldDrawn(pawn)
        || SimpleBabyCarryCompat.BabyInBareArms(pawn);

    // True while another pawn carries this one: in its arms (Pawn.CarriedBy: a baby, a downed
    // pawn being rescued or captured), or as a corpse being hauled, whose pawn is held by the
    // Corpse and the Corpse by the carrier (1.7.5041 rev1065).
    //
    // Reads holder fields only, so it is safe in the parallel pre-draw.
    public static bool Carried(Pawn pawn) => pawn.ParentHolder switch
    {
        Pawn_CarryTracker => true,
        Corpse corpse => corpse.ParentHolder is Pawn_CarryTracker,
        _ => false,
    };

    // True while the "Show toys held by carried people" setting keeps this holder's toy from
    // being drawn (PawnRenderNodeWorker_HeldToy). The setting is part of the answer so that
    // the watches that follow it (PlushToy, "Carried holder") see the setting change as they
    // see a pickup, and do nothing at all while the setting shows the toy.
    public static bool HiddenAsCarried(Pawn pawn) =>
        !PlushToysMod.Settings.showToysOfCarriedPawns && Carried(pawn);

    // Makes the holder's render tree ask every node again whether it draws, and the atlas
    // frame a zoomed-out holder is drawn from bake again. For a change the draw parms do not
    // carry (PawnDrawParms.ShouldRecache): the weapon appearing or going, and a zoomed-out
    // holder being picked up or put down. requestRecache on
    // the root is the flag the tree itself checks (PawnRenderTree.ParallelPreDraw) and clears
    // once it has rebuilt its draw requests; no node is rebuilt. Main thread only.
    public static void RecacheHolder(Pawn pawn)
    {
        PawnRenderNode root = pawn.Drawer?.renderer?.renderTree?.rootNode;
        if (root != null)
            root.requestRecache = true;
        GlobalTextureAtlasManager.TryMarkPawnFrameSetDirty(pawn);
    }

    private static readonly List<Corpse> tmpCorpses = new List<Corpse>();

    private static readonly List<Thing> tmpArt = new List<Thing>();

    // Redraws every pawn that holds a toy, after a setting that changes how held toys look,
    // and has its capacities and situational thoughts worked out again (DirtyIfHolder).
    // SetAllGraphicsDirty is the only thing that refreshes the atlas frame a zoomed-out pawn
    // is drawn from, and the only thing that makes a render node take a new graphic.
    //
    // FOOTGUN: PawnsFinder's "alive or dead" lists hold the world's dead and no corpse on a
    // map, so corpses are swept here by hand, the ones inside a grave or being carried too.
    //
    // A statue is in neither sweep and needs none: the show and size settings leave a statue
    // alone (PawnRenderNodeWorker_HeldToy, PawnRenderNodeWorker_ToyRibbon), and the face its
    // node holds outlives a settings change with its material (ToyGraphics). The one setting
    // that changes a statue's toy has a sweep of its own (RedrawStatues).
    public static void DirtyAllHolders()
    {
        if (Current.ProgramState != ProgramState.Playing)
            return;
        foreach (Pawn pawn in PawnsFinder.AllMapsWorldAndTemporary_AliveOrDead)
            DirtyIfHolder(pawn);
        foreach (Map map in Find.Maps)
        {
            ThingOwnerUtility.GetAllThingsRecursively(map, ThingRequest.ForGroup(ThingRequestGroup.Corpse), tmpCorpses);
            foreach (Corpse corpse in tmpCorpses)
                DirtyIfHolder(corpse.InnerPawn);
        }
        tmpCorpses.Clear();
    }

    // Redraws every statue on a map, the stored and the carried too, as the game redraws
    // one that is painted (CompStatue.Notify_ColorChanged dirties the fake pawn's render
    // tree, 1.7.5041 rev1065), so the node of a statue's toy and its ribbon's take their
    // graphics again. For the "Use plain shaders" setting, which swaps a toy's face
    // (ToyGraphics.PlainShaders); a statue with no toy is redrawn as it was.
    public static void RedrawStatues()
    {
        if (Current.ProgramState != ProgramState.Playing)
            return;
        foreach (Map map in Find.Maps)
        {
            ThingOwnerUtility.GetAllThingsRecursively(map, ThingRequest.ForGroup(ThingRequestGroup.Art), tmpArt);
            foreach (Thing art in tmpArt)
                art.TryGetComp<CompStatue>()?.Notify_ColorChanged();
        }
        tmpArt.Clear();
    }

    // The capacities and the situational thoughts too: the holding hediff's Manipulation
    // factor and the holding mood are settings rows (PlushToysSettings.Effects.cs). A pawn's
    // capacity levels are cached until they are dirtied, and which situational thoughts are
    // active is otherwise worked out again only on an interval, so a mood row at zero would
    // leave its thought listed a while longer (PawnCapacitiesHandler,
    // SituationalThoughtHandler, 1.7.5041 rev1065).
    private static void DirtyIfHolder(Pawn pawn)
    {
        if (pawn.HeldToy() == null)
            return;
        pawn.Drawer?.renderer?.SetAllGraphicsDirty();
        pawn.health?.capacities?.Notify_CapacityLevelsDirty();
        pawn.needs?.mood?.thoughts?.situational?.Notify_SituationalThoughtsDirty();
    }
}

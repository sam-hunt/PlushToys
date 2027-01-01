using UnityEngine;
using Verse;

namespace PlushToys;

// When the player may choose a toy's animal (Design.md section 8).
public enum AnimalChange
{
    // The roll is final: no toy has the Choose animal gizmo and no bill names an animal.
    Never,
    // A bill can name the animal its toys are started as (Bill_PlushToy), the unfinished toy
    // a crafter is still working on has the gizmo (UnfinishedPlushToy), and a finished toy
    // keeps the animal it came off the bench with.
    WhileUnfinished,
    // A finished toy has it too.
    AnyTime,
}

// The mod's settings: the stored values and their defaults. The window that edits them is the
// other half of this partial class (PlushToysSettings.Window.cs).
//
// Defaults follow Design.md section 12: animals, dryads, insectoids and fish are in the pool,
// the categories a colony would not sew a cuddly toy of are out. Each default is one constant
// here, which the field, the scribe, the reset and the row's tooltip all read. The scribe
// writes only a value that differs from its default, so changing a default also changes it
// for every player who had left the setting there.
//
// The sliders are the warcasket family's Tunable, which saves a value only once the player
// has moved it off the default and resets by forgetting it, so each one's constant is read
// once, as the Tunable's DefaultValue. That is set here for the rows below; the rows for what
// holding a toy does (PlushToysSettings.Effects.cs) and for what a toy takes to make
// (PlushToysSettings.Crafting.cs) read theirs from the defs they write, as the family's do. Never build a second instance of this class: each Tunable adds its label
// to a static list the rows' shared label column is measured from.
public partial class PlushToysSettings : ModSettings
{
    private const bool ShowHeldToysDefault = true;
    private const bool RibbonOnHeldToysDefault = true;
    private const bool ShowToysOfCarriedPawnsDefault = true;
    private const bool RibbonOnLooseToysDefault = true;
    private const bool PastelRibbonColorsDefault = true;
    private const bool ShowToysOnStandsDefault = true;
    private const float RibbonSizeDefault = 40f;
    private const AnimalChange AnimalChangeDefault = AnimalChange.WhileUnfinished;
    private const float ChildToyChanceDefault = 25f;
    private const float HeldToySizeAdultDefault = 50f;
    private const float HeldToySizePreteenDefault = 60f;
    private const float HeldToySizeChildDefault = 60f;
    private const float HeldToySizeBabyDefault = 55f;
    private const bool AnimalsDefault = true;
    private const bool DryadsDefault = true;
    private const bool InsectoidsDefault = true;
    private const bool MechanoidsDefault = false;
    private const bool DronesDefault = false;
    private const bool EntitiesDefault = false;
    private const bool FishDefault = true;
    private const bool HideUndiscoveredEntitiesDefault = true;
    private const bool TaintOnDeathDefault = true;
    private const bool DropOnDownedDefault = false;
    private const bool DropOnDeathDefault = false;
    private const bool SkipUnsupportedAnimalsDefault = true;
    private const bool PlainShadersDefault = false;
    private const bool ChildishAdultsPutToysAwayDefault = true;

    public bool showHeldToys = ShowHeldToysDefault;

    // How large a toy is drawn in a hand (Design.md section 5), one slider for each age of
    // holder that is drawn differently: an adult, a preteen, a younger child and a baby.
    // Each is the typical toy's longer side as a percentage of the holder's body mesh,
    // stored and shown in steps of five. The mesh is a square the width of the life stage
    // (PawnRenderNode_HeldToy), wider than the body drawn on it, and narrower for a child
    // and a baby, so a child's default is the largest share and still a smaller toy than an
    // adult's. A preteen has a child's mesh and body with the head set higher
    // (ToyUtility.IsOlderChild), so the same share is the same toy on more visible body.
    // The four sit under "Show held toys" in the window, further in by ChildIndent, and do
    // nothing while that is off, but for the adult's and the child's while a toy on an
    // outfit stand is shown, which they size too (HeldToyShareOnStand).
    public readonly Tunable heldToySizeAdult = new("HeldToySizeAdult", 20f, 80f, 5f, Percent)
    {
        DefaultValue = HeldToySizeAdultDefault,
        Indent = ChildIndent,
    };
    public readonly Tunable heldToySizePreteen = new("HeldToySizePreteen", 20f, 80f, 5f, Percent)
    {
        DefaultValue = HeldToySizePreteenDefault,
        Indent = ChildIndent,
    };
    public readonly Tunable heldToySizeChild = new("HeldToySizeChild", 20f, 80f, 5f, Percent)
    {
        DefaultValue = HeldToySizeChildDefault,
        Indent = ChildIndent,
    };
    public readonly Tunable heldToySizeBaby = new("HeldToySizeBaby", 20f, 80f, 5f, Percent)
    {
        DefaultValue = HeldToySizeBabyDefault,
        Indent = ChildIndent,
    };

    // How large a toy is drawn anywhere else in the world (Design.md section 4.4,
    // Graphic_ToyOnGround): the typical toy's longer side in cells, in steps of a twentieth.
    // The default is ToyGraphics.GroundSize itself, the size every face is built at.
    public readonly Tunable groundToySize = new("GroundToySize", 0.5f, 1.5f, 0.05f, Cells)
    {
        DefaultValue = ToyGraphics.GroundSize,
    };

    // Where a toy's ribbon is drawn (ToyRibbon): on a toy in a hand, and on a toy anywhere
    // else, which takes the icons this mod draws with it. The first sits under "Show held
    // toys" in the window, as the held sizes do, and does nothing while that is off and no
    // toy on an outfit stand is shown: a stand's toy is drawn as a held one is.
    public bool ribbonOnHeldToys = RibbonOnHeldToysDefault;
    public bool ribbonOnLooseToys = RibbonOnLooseToysDefault;

    // While true the styling station offers a toy's ribbon the pastels a new toy's is rolled
    // from, after its own colours (Widgets_ColorSelector_Patch). Does nothing without
    // Ideology, whose station it is, and the window locks its row then.
    public bool pastelRibbonColors = PastelRibbonColorsDefault;

    // While true a toy on an outfit stand is drawn on it (Building_OutfitStand_DrawAt_Patch),
    // whatever "Show held toys" says: a stand is there to show what is on it, and this is
    // also the way out where that drawing goes wrong on another mod's stand. Does nothing
    // without Odyssey, whose stands they are, and the window locks its row then.
    public bool showToysOnStands = ShowToysOnStandsDefault;

    // How large a toy's ribbon is drawn (Design.md section 4.8, ToyRibbon): the side of its
    // quad as a percentage of a typical toy's, in steps of five, the same in the hand, on
    // the ground and in an icon. The bow's outline is part of its art and thins with it:
    // two fifths of the weight a toy's own is brought up to (ToyOutline.Target) at the low
    // end, a little over half at the default and five sixths at the high end. The range
    // stops where it does at the low end because a bow much smaller has an outline of a
    // third of that weight, which reads as a darker shade of the ribbon's colour and not as
    // a line. A plain row, whatever the two boxes above say: the styling station's colour
    // row always shows the ribbon.
    public readonly Tunable ribbonSize = new("RibbonSize", 30f, 60f, 5f, Percent)
    {
        DefaultValue = RibbonSizeDefault,
    };

    // While false a holder that another pawn is carrying is drawn without its toy: a baby in
    // an adult's arms, a downed pawn being rescued, a corpse being hauled
    // (ToyUtility.HiddenAsCarried). Sits under "Show held toys" in the window, beside the held
    // ribbon's row, and does nothing while that is off.
    public bool showToysOfCarriedPawns = ShowToysOfCarriedPawnsDefault;

    // When the player may change a toy's animal with a gizmo (Design.md section 8).
    public AnimalChange animalChange = AnimalChangeDefault;

    // The chance that a generated child or baby arrives holding a toy, stored and shown as a
    // percentage in steps of five.
    public readonly Tunable childToyChance = new("ChildToyChance", 0f, 100f, 5f, Percent)
    {
        DefaultValue = ChildToyChanceDefault,
    };

    public bool animals = AnimalsDefault;
    public bool dryads = DryadsDefault;
    public bool insectoids = InsectoidsDefault;
    public bool mechanoids = MechanoidsDefault;
    public bool drones = DronesDefault;
    public bool entities = EntitiesDefault;
    public bool fish = FishDefault;

    // While true an Anomaly entity the player has not discovered in the game being played is
    // kept out of new toys and out of the animal picker (ToyPool.Undiscovered). Per game,
    // where every other row of the pool is the same in each.
    public bool hideUndiscoveredEntities = HideUndiscoveredEntitiesDefault;

    // What becomes of a toy whose holder is downed or dies (Design.md section 3.3): tainted
    // by a death as clothes are (ToyUtility.ApplyTaintSetting), and dropped beside the holder
    // (Pawn_DropAndForbidEverything_Patch).
    public bool taintOnDeath = TaintOnDeathDefault;
    public bool dropOnDowned = DropOnDownedDefault;
    public bool dropOnDeath = DropOnDeathDefault;

    // Keeps a look whose toy would be faint or missing parts of its animal (ToyPool.Unsupported)
    // out of new toys.
    public bool skipUnsupportedAnimals = SkipUnsupportedAnimalsDefault;

    // While true every toy is drawn without the toy shaders (ToyGraphics.PlainShaders).
    public bool plainShaders = PlainShadersDefault;

    // While true an adult with The Sims Traits' Childish trait takes its toy back to storage
    // when its toy play ends (JobDriver_ToyPlay), where a child keeps the toy it fetched. A
    // toy the player had it wear is kept either way.
    public bool childishAdultsPutToysAway = ChildishAdultsPutToysAwayDefault;

    // What plainShaders was when the statues were last redrawn for it (Apply).
    private bool plainShadersOnStatues = PlainShadersDefault;

    // The slider's value as the chance it stands for.
    public float ChildToyChance => childToyChance.Value / 100f;

    // The share of the holder's body mesh a held toy is drawn at: the slider of the holder's
    // age, or that slider's default for a statue, which no setting resizes. A teenager is
    // an adult here, as its mesh is, and a child past its race's first child stage is a
    // preteen. Read from the parallel pre-draw (PawnRenderNodeWorker_HeldToy): the stage is
    // a cached life stage's field, and a Tunable's Value and DefaultValue only read.
    public float HeldToyShare(Pawn holder, bool statue)
    {
        DevelopmentalStage stage = holder.DevelopmentalStage;
        Tunable size = stage.Child() ? (holder.IsOlderChild() ? heldToySizePreteen : heldToySizeChild)
            : stage.Baby() || stage.Newborn() ? heldToySizeBaby
            : heldToySizeAdult;
        return (statue ? size.DefaultValue : size.Value) / 100f;
    }

    // The same share for a toy on an outfit stand, which holds it as a person of its size
    // would: the adult's slider, or the child's on a kid stand
    // (Building_OutfitStand_DrawAt_Patch).
    public float HeldToyShareOnStand(bool kid) => (kid ? heldToySizeChild : heldToySizeAdult).Value / 100f;

    // The side of a ribbon's quad as a share of a typical toy's: the slider's value, or its
    // default for a statue, which no setting resizes. Read from the parallel pre-draw
    // (PawnRenderNodeWorker_ToyRibbon), as HeldToyShare is.
    public float RibbonShare(bool statue) => (statue ? ribbonSize.DefaultValue : ribbonSize.Value) / 100f;

    // The ground slider's value as the factor on a face's own size, which is built for
    // ToyGraphics.GroundSize.
    public float GroundToyScale => groundToySize.Value / ToyGraphics.GroundSize;

    private static string Percent(float v) => Mathf.RoundToInt(v) + "%";

    // A size in cells, to the hundredth the slider steps by, with the game's own short form
    // of the unit (a move speed reads "c/s").
    private static string Cells(float v) => "PLT_CellsValue".Translate(v.ToString("0.##"));

    public bool CategoryEnabled(ToyCategory category) => category switch
    {
        ToyCategory.Animal => animals,
        ToyCategory.Dryad => dryads,
        ToyCategory.Insectoid => insectoids,
        ToyCategory.Mechanoid => mechanoids,
        ToyCategory.Drone => drones,
        ToyCategory.Entity => entities,
        ToyCategory.Fish => fish,
        _ => false,
    };

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Values.Look(ref showHeldToys, "showHeldToys", ShowHeldToysDefault);
        heldToySizeAdult.ExposeData();
        heldToySizePreteen.ExposeData();
        heldToySizeChild.ExposeData();
        heldToySizeBaby.ExposeData();
        groundToySize.ExposeData();
        Scribe_Values.Look(ref ribbonOnHeldToys, "ribbonOnHeldToys", RibbonOnHeldToysDefault);
        Scribe_Values.Look(ref ribbonOnLooseToys, "ribbonOnLooseToys", RibbonOnLooseToysDefault);
        Scribe_Values.Look(ref pastelRibbonColors, "pastelRibbonColors", PastelRibbonColorsDefault);
        Scribe_Values.Look(ref showToysOnStands, "showToysOnStands", ShowToysOnStandsDefault);
        ribbonSize.ExposeData();
        Scribe_Values.Look(ref showToysOfCarriedPawns, "showToysOfCarriedPawns", ShowToysOfCarriedPawnsDefault);
        Scribe_Values.Look(ref animalChange, "animalChange", AnimalChangeDefault);
        childToyChance.ExposeData();
        ExposeEffects();
        ExposeCrafting();
        Scribe_Values.Look(ref animals, "animals", AnimalsDefault);
        Scribe_Values.Look(ref dryads, "dryads", DryadsDefault);
        Scribe_Values.Look(ref insectoids, "insectoids", InsectoidsDefault);
        Scribe_Values.Look(ref mechanoids, "mechanoids", MechanoidsDefault);
        Scribe_Values.Look(ref drones, "drones", DronesDefault);
        Scribe_Values.Look(ref entities, "entities", EntitiesDefault);
        Scribe_Values.Look(ref fish, "fish", FishDefault);
        Scribe_Values.Look(ref hideUndiscoveredEntities, "hideUndiscoveredEntities", HideUndiscoveredEntitiesDefault);
        Scribe_Values.Look(ref taintOnDeath, "taintOnDeath", TaintOnDeathDefault);
        Scribe_Values.Look(ref dropOnDowned, "dropOnDowned", DropOnDownedDefault);
        Scribe_Values.Look(ref dropOnDeath, "dropOnDeath", DropOnDeathDefault);
        Scribe_Values.Look(ref skipUnsupportedAnimals, "skipUnsupportedAnimals", SkipUnsupportedAnimalsDefault);
        Scribe_Values.Look(ref plainShaders, "plainShaders", PlainShadersDefault);
        Scribe_Values.Look(ref childishAdultsPutToysAway, "childishAdultsPutToysAway", ChildishAdultsPutToysAwayDefault);
    }

    public void ResetToDefaults()
    {
        showHeldToys = ShowHeldToysDefault;
        heldToySizeAdult.Reset();
        heldToySizePreteen.Reset();
        heldToySizeChild.Reset();
        heldToySizeBaby.Reset();
        groundToySize.Reset();
        ribbonOnHeldToys = RibbonOnHeldToysDefault;
        ribbonOnLooseToys = RibbonOnLooseToysDefault;
        pastelRibbonColors = PastelRibbonColorsDefault;
        showToysOnStands = ShowToysOnStandsDefault;
        ribbonSize.Reset();
        showToysOfCarriedPawns = ShowToysOfCarriedPawnsDefault;
        animalChange = AnimalChangeDefault;
        childToyChance.Reset();
        ResetEffects();
        ResetCrafting();
        animals = AnimalsDefault;
        dryads = DryadsDefault;
        insectoids = InsectoidsDefault;
        mechanoids = MechanoidsDefault;
        drones = DronesDefault;
        entities = EntitiesDefault;
        fish = FishDefault;
        hideUndiscoveredEntities = HideUndiscoveredEntitiesDefault;
        taintOnDeath = TaintOnDeathDefault;
        dropOnDowned = DropOnDownedDefault;
        dropOnDeath = DropOnDeathDefault;
        skipUnsupportedAnimals = SkipUnsupportedAnimalsDefault;
        plainShaders = PlainShadersDefault;
        childishAdultsPutToysAway = ChildishAdultsPutToysAwayDefault;
    }

    // Makes the game match the stored values after they change: the pool is re-filtered, every
    // toy takes its ground graphic again, with its size and its ribbon (the faces stay, since
    // no setting changes one: the plain shaders box picks between two), every holder is redrawn (the "Show held toys" toggle, the held ribbon's, the
    // carried holders', the held sizes and the ribbon's size are read by the render workers)
    // and has its capacities worked out again, the toy def is told whether a death taints,
    // and the defs take what holding a toy does and what a toy takes to make (ApplyToDefs). Cheap enough to run
    // unconditionally when the settings window closes. The statues alone are redrawn only
    // when their one setting changed, the plain shaders box, since no other reaches them.
    public void Apply()
    {
        ApplyToDefs();
        ToyUtility.ApplyTaintSetting();
        ToyPool.RefreshEnabled();
        ToyGraphics.NotifySettingsChanged();
        ToyUtility.DirtyAllHolders();
        if (plainShadersOnStatues != plainShaders)
        {
            plainShadersOnStatues = plainShaders;
            ToyUtility.RedrawStatues();
        }
    }
}

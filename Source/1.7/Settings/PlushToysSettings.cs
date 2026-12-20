using UnityEngine;
using Verse;

namespace PlushToys;

// The mod's settings: the stored values and their defaults. The window that edits them is the
// other half of this partial class (PlushToysSettings.Window.cs).
//
// Defaults follow Design.md section 12: animals and dryads are in the pool, the categories a
// colony would not sew a cuddly toy of are out. Each default is one constant here, which the
// field, the scribe, the reset and the row's tooltip all read.
//
// The sliders are the warcasket family's Tunable, which saves a value only once the player
// has moved it off the default and resets by forgetting it, so each one's constant is read
// once, as the Tunable's DefaultValue. That is set here, not read from a def as the family's
// are. Never build a second instance of this class: each Tunable adds its label to a static
// list the rows' shared label column is measured from.
public partial class PlushToysSettings : ModSettings
{
    private const bool ShowHeldToysDefault = true;
    private const bool RibbonOnHeldToysDefault = true;
    private const bool RibbonOnLooseToysDefault = true;
    private const bool EditableAnimalsDefault = true;
    private const float ChildToyChanceDefault = 25f;
    private const float ToySizeDefault = 100f;
    private const bool AnimalsDefault = true;
    private const bool DryadsDefault = true;
    private const bool InsectoidsDefault = false;
    private const bool MechanoidsDefault = false;
    private const bool DronesDefault = false;
    private const bool EntitiesDefault = false;
    private const bool TaintOnDeathDefault = true;
    private const bool DropOnDownedDefault = false;
    private const bool DropOnDeathDefault = false;
    private const bool SkipUnsupportedAnimalsDefault = true;

    public bool showHeldToys = ShowHeldToysDefault;

    // How large a toy is drawn against the size the mod gives it (Design.md sections 4.4 and
    // 5), each stored and shown as a percentage in steps of five: in a hand
    // (PawnRenderNodeWorker_HeldToy.ScaleFor), and anywhere else in the world
    // (Graphic_ToyOnGround). The first sits under "Show held toys" in the window, further in
    // by ChildIndent, and does nothing while that is off.
    public readonly Tunable heldToySize = new("HeldToySize", 50f, 150f, 5f, Percent)
    {
        DefaultValue = ToySizeDefault,
        Indent = ChildIndent,
    };
    public readonly Tunable groundToySize = new("GroundToySize", 50f, 150f, 5f, Percent)
    {
        DefaultValue = ToySizeDefault,
    };

    // Where a toy's ribbon is drawn (ToyRibbon): on a toy in a hand, and on a toy anywhere
    // else, which takes the icons this mod draws with it. The first sits under "Show held
    // toys" in the window, as the held size does, and does nothing while that is off.
    public bool ribbonOnHeldToys = RibbonOnHeldToysDefault;
    public bool ribbonOnLooseToys = RibbonOnLooseToysDefault;

    // While true the player may change a toy's animal with a gizmo (Design.md section 8).
    // While false the roll at creation is final.
    public bool editableAnimals = EditableAnimalsDefault;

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

    // What becomes of a toy whose holder is downed or dies (Design.md section 3.3): tainted
    // by a death as clothes are (ToyUtility.ApplyTaintSetting), and dropped beside the holder
    // (Pawn_DropAndForbidEverything_Patch).
    public bool taintOnDeath = TaintOnDeathDefault;
    public bool dropOnDowned = DropOnDownedDefault;
    public bool dropOnDeath = DropOnDeathDefault;

    // Keeps a look whose toy would be drawn faint (ToyPool.DrawsUnstyled) out of new toys.
    public bool skipUnsupportedAnimals = SkipUnsupportedAnimalsDefault;

    // The slider's value as the chance it stands for.
    public float ChildToyChance => childToyChance.Value / 100f;

    // The size sliders' values as the factors they stand for. HeldToyScale is read from the
    // parallel pre-draw (PawnRenderNodeWorker_HeldToy): a Tunable's Value only reads.
    public float HeldToyScale => heldToySize.Value / 100f;
    public float GroundToyScale => groundToySize.Value / 100f;

    private static string Percent(float v) => Mathf.RoundToInt(v) + "%";

    public bool CategoryEnabled(ToyCategory category) => category switch
    {
        ToyCategory.Animal => animals,
        ToyCategory.Dryad => dryads,
        ToyCategory.Insectoid => insectoids,
        ToyCategory.Mechanoid => mechanoids,
        ToyCategory.Drone => drones,
        ToyCategory.Entity => entities,
        _ => false,
    };

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Values.Look(ref showHeldToys, "showHeldToys", ShowHeldToysDefault);
        heldToySize.ExposeData();
        groundToySize.ExposeData();
        Scribe_Values.Look(ref ribbonOnHeldToys, "ribbonOnHeldToys", RibbonOnHeldToysDefault);
        Scribe_Values.Look(ref ribbonOnLooseToys, "ribbonOnLooseToys", RibbonOnLooseToysDefault);
        Scribe_Values.Look(ref editableAnimals, "editableAnimals", EditableAnimalsDefault);
        childToyChance.ExposeData();
        Scribe_Values.Look(ref animals, "animals", AnimalsDefault);
        Scribe_Values.Look(ref dryads, "dryads", DryadsDefault);
        Scribe_Values.Look(ref insectoids, "insectoids", InsectoidsDefault);
        Scribe_Values.Look(ref mechanoids, "mechanoids", MechanoidsDefault);
        Scribe_Values.Look(ref drones, "drones", DronesDefault);
        Scribe_Values.Look(ref entities, "entities", EntitiesDefault);
        Scribe_Values.Look(ref taintOnDeath, "taintOnDeath", TaintOnDeathDefault);
        Scribe_Values.Look(ref dropOnDowned, "dropOnDowned", DropOnDownedDefault);
        Scribe_Values.Look(ref dropOnDeath, "dropOnDeath", DropOnDeathDefault);
        Scribe_Values.Look(ref skipUnsupportedAnimals, "skipUnsupportedAnimals", SkipUnsupportedAnimalsDefault);
    }

    public void ResetToDefaults()
    {
        showHeldToys = ShowHeldToysDefault;
        heldToySize.Reset();
        groundToySize.Reset();
        ribbonOnHeldToys = RibbonOnHeldToysDefault;
        ribbonOnLooseToys = RibbonOnLooseToysDefault;
        editableAnimals = EditableAnimalsDefault;
        childToyChance.Reset();
        animals = AnimalsDefault;
        dryads = DryadsDefault;
        insectoids = InsectoidsDefault;
        mechanoids = MechanoidsDefault;
        drones = DronesDefault;
        entities = EntitiesDefault;
        taintOnDeath = TaintOnDeathDefault;
        dropOnDowned = DropOnDownedDefault;
        dropOnDeath = DropOnDeathDefault;
        skipUnsupportedAnimals = SkipUnsupportedAnimalsDefault;
    }

    // Makes the game match the stored values after they change: the pool is re-filtered, every
    // cached toy graphic is dropped, the ground graphic with its size and its ribbon
    // included, every holder is redrawn (the "Show held toys" toggle, the held ribbon's and
    // the held size are read by the render workers), and the toy def is told whether a death
    // taints. Cheap enough to run
    // unconditionally when the settings window closes.
    public void Apply()
    {
        ToyUtility.ApplyTaintSetting();
        ToyPool.RefreshEnabled();
        ToyGraphics.Invalidate();
        ToyUtility.DirtyAllHolders();
    }
}

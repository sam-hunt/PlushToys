using Verse;

namespace PlushToys;

public enum ToyPose
{
    // The animal's side view (its east-facing sprite), mirrored when the holder faces west.
    Side,
    // The animal's front view (its south-facing sprite).
    Front,
}

public enum AnimalChoice
{
    // The player may change a toy's animal with a gizmo.
    Editable,
    // The roll at creation is final.
    Random,
}

// The mod's settings: the stored values and their defaults. The window that edits them is the
// other half of this partial class (PlushToysSettings.Window.cs).
//
// Defaults follow Design.md section 12: animals and dryads are in the pool, the categories a
// colony would not sew a cuddly toy of are out.
public partial class PlushToysSettings : ModSettings
{
    public bool showHeldToys = true;
    public ToyPose pose = ToyPose.Side;
    public AnimalChoice animalChoice = AnimalChoice.Editable;

    // The chance that a generated child or baby arrives holding a toy.
    public const float DefaultChildToyChance = 0.25f;
    public float childToyChance = DefaultChildToyChance;

    public bool animals = true;
    public bool dryads = true;
    public bool insectoids;
    public bool mechanoids;
    public bool drones;
    public bool entities;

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
        Scribe_Values.Look(ref showHeldToys, "showHeldToys", true);
        Scribe_Values.Look(ref pose, "pose", ToyPose.Side);
        Scribe_Values.Look(ref animalChoice, "animalChoice", AnimalChoice.Editable);
        Scribe_Values.Look(ref childToyChance, "childToyChance", DefaultChildToyChance);
        Scribe_Values.Look(ref animals, "animals", true);
        Scribe_Values.Look(ref dryads, "dryads", true);
        Scribe_Values.Look(ref insectoids, "insectoids", false);
        Scribe_Values.Look(ref mechanoids, "mechanoids", false);
        Scribe_Values.Look(ref drones, "drones", false);
        Scribe_Values.Look(ref entities, "entities", false);
    }

    // Makes the game match the stored values after they change: the pool is re-filtered, every
    // cached toy graphic is dropped (the pose may have changed) and every holder is redrawn
    // (pose, and the "Show held toys" toggle, which the render worker reads). Cheap enough to
    // run unconditionally when the settings window closes.
    public void Apply()
    {
        ToyPool.RefreshEnabled();
        ToyGraphics.Invalidate();
        ToyUtility.DirtyAllHolders();
    }
}

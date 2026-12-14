using Verse;

namespace PlushToys;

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

    // Keeps a kind whose toy would be drawn faint (ToyPool.DrawsUnstyled) out of new toys.
    public bool skipUnsupportedAnimals = true;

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
        Scribe_Values.Look(ref animalChoice, "animalChoice", AnimalChoice.Editable);
        Scribe_Values.Look(ref childToyChance, "childToyChance", DefaultChildToyChance);
        Scribe_Values.Look(ref animals, "animals", true);
        Scribe_Values.Look(ref dryads, "dryads", true);
        Scribe_Values.Look(ref insectoids, "insectoids", false);
        Scribe_Values.Look(ref mechanoids, "mechanoids", false);
        Scribe_Values.Look(ref drones, "drones", false);
        Scribe_Values.Look(ref entities, "entities", false);
        Scribe_Values.Look(ref skipUnsupportedAnimals, "skipUnsupportedAnimals", true);
    }

    // Makes the game match the stored values after they change: the pool is re-filtered, every
    // cached toy graphic is dropped and every holder is redrawn (the "Show held toys" toggle
    // is read by the render worker). Cheap enough to run unconditionally when the settings
    // window closes.
    public void Apply()
    {
        ToyPool.RefreshEnabled();
        ToyGraphics.Invalidate();
        ToyUtility.DirtyAllHolders();
    }
}

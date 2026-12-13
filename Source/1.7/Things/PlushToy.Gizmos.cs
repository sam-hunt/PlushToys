using System.Collections.Generic;
using RimWorld;
using Verse;

namespace PlushToys;

// The toy's gizmos and its rename support (the gizmo-bearing half of PlushToy).
//
// Where the gizmos come from (1.7.5028 rev893): Thing.GetGizmos for a toy lying on the ground
// (it is selectable then), and Apparel.GetWornGizmos for a held one, which
// Pawn_ApparelTracker.GetGizmos yields for every selected pawn that wears it, whoever owns the
// pawn; so the worn path checks for a player-controlled wearer itself. A toy in a pawn's
// inventory or a stockpile stack has no hook. Both paths hide under a multi-selection:
// identical gizmos from several things merge into one button that acts on an arbitrary one.
//
// Relics never show any of the gizmos: the precept names and fixes them. Rename works whatever
// the Animal choice setting says; Choose animal only when it is Editable. Make memorial ignores
// the setting too (remembering an animal is not re-rolling a look) and shows only while
// ToyMemorial has a candidate, an answer it caches because gizmos are asked every frame.
//
// IRenameable (Verse): Dialog_Rename<T> seeds its text field from RenamableLabel and writes the
// result back to it, and InspectPaneUtility shows InspectLabel as the inspector title. The
// editable name is the custom name alone, so an unnamed toy opens an empty field and an empty
// result clears the name.
public partial class PlushToy : IRenameable
{
    public string RenamableLabel
    {
        get => CustomName ?? "";
        set => CustomName = value?.Trim();
    }

    // The unnamed label, "Deer plush toy".
    public string BaseLabel
    {
        get
        {
            string plain = Look.IsValid ? (string)"PLT_ToyLabel".Translate(Look.kind.label) : def.label;
            return plain.CapitalizeFirst();
        }
    }

    // The inspector title: the same text the thing's label shows everywhere else, with the
    // custom name, quality and hit points.
    public string InspectLabel => LabelCap;

    public override IEnumerable<Gizmo> GetGizmos()
    {
        foreach (Gizmo gizmo in base.GetGizmos())
            yield return gizmo;
        if (!Spawned)
            yield break;
        foreach (Gizmo gizmo in ToyGizmos())
            yield return gizmo;
    }

    public override IEnumerable<Gizmo> GetWornGizmos()
    {
        foreach (Gizmo gizmo in base.GetWornGizmos())
            yield return gizmo;
        Pawn wearer = Wearer;
        if (wearer == null || !wearer.IsColonistPlayerControlled)
            yield break;
        foreach (Gizmo gizmo in ToyGizmos())
            yield return gizmo;
    }

    private IEnumerable<Gizmo> ToyGizmos()
    {
        if (IsRelic || Find.Selector.NumSelected > 1)
            yield break;

        if (PlushToysMod.Settings.animalChoice == AnimalChoice.Editable)
        {
            yield return new Command_Action
            {
                defaultLabel = "PLT_ChooseAnimal".Translate(),
                defaultDesc = "PLT_ChooseAnimalDesc".Translate(),
                icon = PLT_Textures.ChooseAnimal,
                action = () => Find.WindowStack.Add(new Dialog_ChooseAnimal(this)),
            };
        }

        yield return new Command_Action
        {
            defaultLabel = "PLT_RenameToy".Translate(),
            defaultDesc = "PLT_RenameToyDesc".Translate(),
            icon = PLT_Textures.Rename,
            action = () => Find.WindowStack.Add(new Dialog_RenamePlushToy(this)),
        };

        if (ToyMemorial.AnyCandidate())
        {
            yield return new Command_Action
            {
                defaultLabel = "PLT_MakeMemorial".Translate(),
                defaultDesc = "PLT_MakeMemorialDesc".Translate(),
                icon = PLT_Textures.Memorial,
                action = () => ToyMemorial.OpenMenu(this),
            };
        }
    }
}

// The rename window. Unlike the default, an empty name is accepted: it removes the custom name.
public class Dialog_RenamePlushToy : Dialog_Rename<PlushToy>
{
    public Dialog_RenamePlushToy(PlushToy toy) : base(toy)
    {
    }

    protected override AcceptanceReport NameIsValid(string name) => true;
}

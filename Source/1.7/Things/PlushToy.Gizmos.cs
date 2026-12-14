using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;

namespace PlushToys;

// The toy's gizmos and its rename support (the gizmo-bearing half of PlushToy).
//
// The gizmos belong to the toy, not to its holder (1.7.5028 rev893). They come from
// Thing.GetGizmos, which GizmoGridDrawer calls for every selected object, so they show whenever
// the toy itself is the selection:
//   - on the ground or a shelf, where it is spawned and clicked like any item;
//   - inside a container whose tab selects its contents, as ITab_ContentsOutfitStand does for
//     the apparel on an outfit stand (Selector.Select takes a thing that is not spawned).
// Apparel.GetWornGizmos is deliberately not overridden: its gizmos land on the bar of every
// selected pawn wearing the thing, and a holder's bar carries nothing of the toy's. Vanilla
// offers no way to select a worn thing, so a toy in a hand is dropped to be renamed or
// changed. The gizmos hide under a multi-selection: identical gizmos from several things merge
// into one button that acts on an arbitrary one.
//
// Relics never show either gizmo: the precept names and fixes them. Rename works whatever the
// Animal choice setting says; Choose animal only when it is Editable.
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
        if (IsRelic || Find.Selector.NumSelected > 1)
            yield break;

        if (PlushToysMod.Settings.animalChoice == AnimalChoice.Editable)
        {
            yield return new Command_ChooseAnimal(this)
            {
                defaultLabel = "PLT_ChooseAnimal".Translate(),
                defaultDesc = "PLT_ChooseAnimalDesc".Translate(),
                action = () => Find.WindowStack.Add(new Dialog_ChooseAnimal(this)),
            };
        }

        yield return new Command_Action
        {
            defaultLabel = "PLT_RenameToy".Translate(),
            defaultDesc = "PLT_RenameToyDesc".Translate(),
            icon = TexButton.Rename,
            action = () => Find.WindowStack.Add(new Dialog_RenamePlushToy(this)),
        };
    }
}

// The Choose animal button, with the toy as its icon: the animal it is now, drawn as the toy's
// icon is everywhere else (rotten for a tainted toy, the def's own icon for a blank one). It
// follows Verse.Command_VerbTarget.DrawIcon, which draws a weapon on its attack button through
// Widgets.ThingIcon (1.7.5028 rev893). ThingIcon shrinks an icon by the def's draw size
// (GenUI.IconDrawScale), which suits a list row and leaves a button mostly empty, so the scale
// passed in divides that back out and the art fills the button as a texture icon would.
public class Command_ChooseAnimal : Command_Action
{
    private readonly PlushToy toy;

    public Command_ChooseAnimal(PlushToy toy)
    {
        this.toy = toy;
    }

    public override void DrawIcon(Rect rect, Material buttonMat, GizmoRenderParms parms)
    {
        float defScale = GenUI.IconDrawScale(toy.def);
        float scale = iconDrawScale * 0.85f / (defScale > 0f ? defScale : 1f);
        Widgets.ThingIcon(rect, toy, 1f, null, stackOfOne: false, scale, parms.lowLight);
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

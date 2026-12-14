using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;

namespace PlushToys;

// The toy's Choose animal gizmo and its rename support.
//
// The gizmo belongs to the toy, not to its holder (1.7.5028 rev893). It comes from
// Thing.GetGizmos, which GizmoGridDrawer calls for every selected object, so it shows whenever
// the toy itself is the selection:
//   - on the ground or a shelf, where it is spawned and clicked like any item;
//   - inside a container whose tab selects its contents, as ITab_ContentsOutfitStand does for
//     the apparel on an outfit stand (Selector.Select takes a thing that is not spawned).
// Apparel.GetWornGizmos is deliberately not overridden: its gizmos land on the bar of every
// selected pawn wearing the thing, and a holder's bar carries nothing of the toy's. Vanilla
// offers no way to select a worn thing, so a toy in a hand is dropped to be renamed or
// changed. The gizmo hides under a multi-selection: identical gizmos from several things merge
// into one button that acts on an arbitrary one. It shows only while the Animal choice
// setting is Editable, and never on a relic, whose precept fixes it.
//
// Rename has no gizmo. A toy is renamed as a colony animal or mechanoid is, from the button in
// the inspect pane's header: MainTabWindow_Inspect.DoInspectPaneButtons draws one for any
// single selected thing that is IRenameable, which is why the toy implements it, and
// RenameUIUtility_DrawRenameButton_Patch points that button at Dialog_RenameToy. The
// interface's other use here is InspectPaneUtility, which shows InspectLabel as the
// inspector title and BaseLabel for several selected toys of one animal. RenamableLabel is
// what vanilla's own rename window would read and write; nothing opens that window on a toy.
public partial class PlushToy : IRenameable
{
    public string RenamableLabel
    {
        get => Nickname ?? "";
        set => SetNickname(value, typed: true);
    }

    public string BaseLabel => PlainLabel.CapitalizeFirst();

    // The inspector title: the same text the thing's label shows everywhere else, with the
    // nickname, quality and hit points.
    public string InspectLabel => LabelCap;

    public override IEnumerable<Gizmo> GetGizmos()
    {
        foreach (Gizmo gizmo in base.GetGizmos())
            yield return gizmo;
        if (IsRelic || Find.Selector.NumSelected > 1 || PlushToysMod.Settings.animalChoice != AnimalChoice.Editable)
            yield break;
        yield return new Command_ChooseAnimal(this)
        {
            defaultLabel = "PLT_ChooseAnimal".Translate(),
            defaultDesc = "PLT_ChooseAnimalDesc".Translate(),
            action = () => Find.WindowStack.Add(new Dialog_ChooseAnimal(this)),
        };
    }
}

// The Choose animal button, with the toy as its icon: the animal it is now, drawn as the toy's
// icon is everywhere else (rotten for a tainted toy, the def's own icon for a blank one). It
// follows Verse.Command_VerbTarget.DrawIcon, which draws a weapon on its attack button through
// Widgets.ThingIcon (1.7.5028 rev893).
public class Command_ChooseAnimal : Command_Action
{
    private readonly PlushToy toy;

    public Command_ChooseAnimal(PlushToy toy)
    {
        this.toy = toy;
    }

    public override void DrawIcon(Rect rect, Material buttonMat, GizmoRenderParms parms) =>
        ToyGraphics.DrawIcon(rect, toy, iconDrawScale * 0.85f, parms.lowLight);
}

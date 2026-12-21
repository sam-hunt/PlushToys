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
// into one button that acts on an arbitrary one. It shows only while the animal can be chosen
// (CanChooseAnimal): the "Allow changing a toy's animal" setting is Any time, and the toy is
// not a relic, whose precept fixes it. At the setting's default, While unfinished, a finished
// toy has no gizmo and the unfinished one on the bench has (UnfinishedPlushToy). In god mode
// it shows whatever the setting says, labelled as vanilla labels its own dev gizmos
// (DebugSettings.ShowDevGizmos and a "DEV: " prefix, left untranslated as vanilla's are), and
// the picker it opens then offers the whole pool (Dialog_ChooseAnimal). The toy's art in the
// rename window is a second way to the same picker (Dialog_RenameToy).
//
// Rename has no gizmo. A toy is renamed as a colony animal or mechanoid is, from the button in
// the inspect pane's header: MainTabWindow_Inspect.DoInspectPaneButtons draws one for any
// single selected thing that is IRenameable, which is why the toy implements it, and
// RenameUIUtility_DrawRenameButton_Patch points that button at Dialog_RenameToy. The
// interface's other use here is InspectPaneUtility, which shows InspectLabel as the
// inspector title and BaseLabel for several selected toys of one animal. RenamableLabel is
// what vanilla's own rename window would read and write; nothing opens that window on a toy.
public partial class PlushToy : IRenameable, IToyDesignThing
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

    // True while the settings let the player change a finished toy's animal. Never for a
    // relic.
    public bool AnimalChangeAllowed =>
        !IsRelic && PlushToysMod.Settings.animalChange == AnimalChange.AnyTime;

    // True while the player may change the toy's animal: the setting allows it, or god mode
    // does. Never for a relic.
    public bool CanChooseAnimal => !IsRelic && (AnimalChangeAllowed || DebugSettings.ShowDevGizmos);

    public void DrawDesignIcon(Rect rect, float scale, bool grayscale) =>
        ToyGraphics.DrawIcon(rect, this, scale, grayscale);

    public override IEnumerable<Gizmo> GetGizmos()
    {
        foreach (Gizmo gizmo in base.GetGizmos())
            yield return gizmo;
        if (Command_ChooseAnimal.ShownFor(this))
            yield return Command_ChooseAnimal.For(this);
    }
}

// The Choose animal button of a toy or an unfinished toy, with the toy as its icon: the
// animal it is now, drawn as the toy is in the world (rotten for a tainted toy, the def's own
// icon for a blank one). It follows Verse.Command_VerbTarget.DrawIcon, which draws a weapon
// on its attack button through Widgets.ThingIcon (1.7.5028 rev893); ToyGraphics.DrawIcon
// stands in for that call and falls back to it.
public class Command_ChooseAnimal : Command_Action
{
    private readonly IToyDesignThing design;

    private Command_ChooseAnimal(IToyDesignThing design)
    {
        this.design = design;
    }

    // True while the thing shows the button: its animal can be chosen and it is the only
    // thing selected.
    public static bool ShownFor(IToyDesignThing design) =>
        design.CanChooseAnimal && Find.Selector.NumSelected <= 1;

    public static Command_ChooseAnimal For(IToyDesignThing design)
    {
        string label = "PLT_ChooseAnimal".Translate();
        return new Command_ChooseAnimal(design)
        {
            defaultLabel = design.AnimalChangeAllowed ? label : "DEV: " + label,
            defaultDesc = "PLT_ChooseAnimalDesc".Translate(),
            action = () => Find.WindowStack.Add(new Dialog_ChooseAnimal(design)),
        };
    }

    public override void DrawIcon(Rect rect, Material buttonMat, GizmoRenderParms parms) =>
        design.DrawDesignIcon(rect, iconDrawScale * 0.85f, parms.lowLight);
}

using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;

namespace PlushToys;

// The half-made toy a crafter leaves at the bench (Defs/ThingDefs/UnfinishedPlushToy.xml),
// which already has its animal: a toy's design is settled while it is being made and can
// still be changed until it is finished (Design.md section 8).
//
// Look. PostMake rolls the animal and the ribbon's colour as a toy's own PostMake does, when
// the crafter starts the toy (Toils_Recipe.MakeUnfinishedThingIfNeeded makes the thing through
// ThingMaker; 1.7.5041 rev1065). A bill that names an animal then gives it that one, as work
// on it first starts (TakeBillDesign, Bill_PlushToy). The finished toy takes both from here
// (GenRecipe_PostProcessProduct_Patch), so what the player sees on the bench is what comes
// off it. A toy made any other way never had an unfinished thing and keeps its own roll.
//
// Label. Vanilla's is "unfinished" and the product def's label (UnfinishedThing.LabelNoCount);
// this one names the animal as the toy will, "unfinished deer plush toy", so the bench shows
// what is being made without a click on the gizmo. It is the mod's own Keyed string, not
// vanilla's UnfinishedItem: German's and French's switch on the gender of the label they are
// given (GrammarResolverSimple's string branch, 1.7.5041 rev1065), which
// LanguageWordInfo.TryResolveGender looks up by the whole label, so a label composed at
// runtime always reads masculine there ("unfertiger" before a neuter toy).
//
// Gizmo. Choose animal, beside vanilla's Cancel, as on a toy (PlushToy.Gizmos.cs): shown
// while the "Allow changing a toy's animal" setting is anything but Never, in god mode
// whatever it says, and never under a multi-selection. The thing itself is drawn as the def's
// cloth; the gizmo's icon is the toy to come.
//
// The cloth has no CompColorable to hold the ribbon's colour (UnfinishedBase carries none,
// and vanilla would set one to the dominant ingredient's colour), so it is a field.
public class UnfinishedPlushToy : UnfinishedThing, IToyDesignThing
{
    private ToyLook look;
    private Color ribbonColor = Color.white;
    private bool billDesignTaken;

    public ToyLook Look => look;

    public Color RibbonColor => ribbonColor;

    public bool AnimalChangeAllowed => PlushToysMod.Settings.animalChange != AnimalChange.Never;

    public bool CanChooseAnimal => AnimalChangeAllowed || DebugSettings.ShowDevGizmos;

    public override string LabelNoCount =>
        Recipe == null || !look.IsValid
            ? base.LabelNoCount
            : (string)"PLT_UnfinishedToyLabel".Translate(PlushToy.PlainLabelFor(look, Recipe.products[0].thingDef));

    public void SetLook(ToyLook newLook) => look = ToyPool.Sanitized(newLook);

    // Takes the animal the toy's bill names, once, when work on the toy first starts
    // (Bill_PlushToy.Notify_BillWorkStarted, which comes again every time a crafter returns
    // to it). After that the toy's design is its own: the gizmo changes it and the bill does
    // not, whether the bill named an animal or not.
    public void TakeBillDesign(Bill_PlushToy bill)
    {
        if (billDesignTaken)
            return;
        billDesignTaken = true;
        if (bill.NamesAnimal)
            SetLook(bill.Look);
    }

    public void DrawDesignIcon(Rect rect, float scale, bool grayscale)
    {
        if (look.IsValid && !grayscale)
            ToyGraphics.DrawIcon(rect, look, ToyRibbon.OnLooseToys ? ribbonColor : (Color?)null, scale);
        else
            Widgets.ThingIcon(rect, this, 1f, null, stackOfOne: false, scale, grayscale);
    }

    public override void PostMake()
    {
        base.PostMake();
        look = ToyPool.RandomLook();
        ribbonColor = ToyRibbon.RandomColor();
    }

    public override IEnumerable<Gizmo> GetGizmos()
    {
        foreach (Gizmo gizmo in base.GetGizmos())
            yield return gizmo;
        if (Command_ChooseAnimal.ShownFor(this))
            yield return Command_ChooseAnimal.For(this);
    }

    public override void ExposeData()
    {
        base.ExposeData();
        ToyLook.Expose(ref look);
        Scribe_Values.Look(ref ribbonColor, "toyRibbon", Color.white);
        Scribe_Values.Look(ref billDesignTaken, "toyBillDesignTaken", false);
        if (Scribe.mode == LoadSaveMode.PostLoadInit)
            look = look.kind == null ? ToyPool.RandomLook() : ToyPool.Sanitized(look);
    }
}

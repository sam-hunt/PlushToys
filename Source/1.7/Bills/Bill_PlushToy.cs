using RimWorld;
using UnityEngine;
using Verse;

namespace PlushToys;

// The toy's bill, which can name the animal every toy it makes is started as (Design.md
// section 8). With none named ("Any animal", the default) each toy rolls its own.
//
// How it reaches the toy. The bill is not read when the toy is finished. The unfinished toy
// is the one place a toy's design lives while it is made (UnfinishedPlushToy), so the bill
// hands its animal to the unfinished toy once, when work on it first starts
// (Notify_BillWorkStarted: Toils_Recipe.DoRecipeWork calls it as the work toil begins, after
// MakeUnfinishedThingIfNeeded has made the thing and bound it to this bill; 1.7.5041
// rev1065). The call comes again each time a crafter returns to the toy, so the unfinished
// toy remembers that it was asked (TakeBillDesign), and a change the player then makes with
// its gizmo, or a later change to the bill, leaves it alone.
//
// How it becomes the toy's bill. Vanilla picks a bill's class from the recipe's shape in
// BillUtility.MakeNewBill and no def can name one, so BillUtility_MakeNewBill_Patch swaps
// this in. Bill.Clone builds the copy through the parameterless constructor and copies
// vanilla's own fields, so Clone carries the animal over (copy and paste), and ExposeData
// saves it.
//
// Where it is set. The Details window (GetBillDialog, Dialog_PlushToyBillConfig), where
// vanilla has a bill's style. The bill's label names the animal, so its row shows the choice.
//
// The setting. With "Allow changing a toy's animal" at Never the roll is final: the window
// has no Animal section, the label is the recipe's own and the animal is not handed over
// (NamesAnimal). The stored animal is kept and counts again once the setting is changed.
//
// What it is made of. The toy's recipe takes any textile (ToyRecipe.cs), and the bill's
// filter, cloth alone on a new bill, says which. A bill saved while the recipe's ingredient
// was a fixed one has an empty filter, since the recipe then had none to copy, and would
// never find anything to work with. A loaded bill with an empty filter therefore takes the
// recipe's default, as a new one does. A filter the player has emptied by hand goes the
// same way, and that bill could not be done either.
//
// It is an IToyDesign so the animal picker can edit it. A bill has no ribbon colour, as each
// toy rolls its own, so wherever the bill's toy is drawn its ribbon is white: the ribbon's
// art with no tint, which is none of the colours a toy rolls.
public class Bill_PlushToy : Bill_ProductionWithUft, IToyDesign
{
    private ToyLook look;

    public Bill_PlushToy()
    {
    }

    public Bill_PlushToy(RecipeDef recipe, Precept_ThingStyle precept = null)
        : base(recipe, precept)
    {
    }

    // The animal named, or an invalid look for any animal.
    public ToyLook Look => look;

    public Color RibbonColor => Color.white;

    public bool Destroyed => DeletedOrDereferenced;

    // True while the settings let a bill name an animal.
    public static bool AnimalChoiceAllowed => PlushToysMod.Settings.animalChange != AnimalChange.Never;

    // True while the bill's toys are started as its animal: one is named and the settings
    // allow it.
    public bool NamesAnimal => look.IsValid && AnimalChoiceAllowed;

    public override string Label =>
        NamesAnimal
            ? GenText.UncapitalizeFirst("RecipeMake".Translate(PlushToy.PlainLabelFor(look, recipe.ProducedThingDef)))
            : base.Label;

    public void SetLook(ToyLook newLook) => look = ToyPool.Sanitized(newLook);

    public void ClearLook() => look = default;

    // Draws the toy the bill makes: its animal, or the toy def's own icon for any animal.
    public void DrawIcon(Rect rect)
    {
        if (NamesAnimal)
            ToyGraphics.DrawIcon(rect, look, ToyRibbon.OnLooseToys ? RibbonColor : (Color?)null);
        else
            Widgets.DefIcon(rect, recipe.ProducedThingDef);
    }

    public override void Notify_BillWorkStarted(Pawn billDoer)
    {
        base.Notify_BillWorkStarted(billDoer);
        if (BoundUft is UnfinishedPlushToy unfinished)
            unfinished.TakeBillDesign(this);
    }

    public override Bill Clone()
    {
        var clone = (Bill_PlushToy)base.Clone();
        clone.look = look;
        return clone;
    }

    public override void ExposeData()
    {
        base.ExposeData();
        ToyLook.Expose(ref look);
        if (Scribe.mode != LoadSaveMode.PostLoadInit)
            return;
        if (look.IsValid)
            look = ToyPool.Sanitized(look);
        FillEmptyFilter();
    }

    // Gives a bill whose filter allows nothing the recipe's default filter (the header says
    // which bills those are).
    public void FillEmptyFilter()
    {
        if (ingredientFilter != null && ingredientFilter.AllowedDefCount == 0 && recipe?.defaultIngredientFilter != null)
            ingredientFilter.CopyAllowancesFrom(recipe.defaultIngredientFilter);
    }

    protected override Window GetBillDialog() =>
        new Dialog_PlushToyBillConfig(this, ((Thing)billStack.billGiver).Position);
}

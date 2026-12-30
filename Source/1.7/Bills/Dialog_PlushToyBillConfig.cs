using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;

namespace PlushToys;

// The Details window of the toy's bill (Bill_PlushToy): vanilla's own with an Animal section
// added (Design.md section 8).
//
// Where the section goes. Dialog_BillConfig.DoWindowContents lays its three columns out in
// locals and offers one seam, DoIngredientConfigPane, the right column, which
// Dialog_MechBillConfig overrides to draw under vanilla's pane (1.7.5041 rev1065). Vanilla
// fills that column with the list of textiles the bill may take (ToyRecipe.cs) and the
// search radius slider under it, and sizes the list from the height it is handed, so the
// override hands it the column less the section's height and the section sits under the
// slider. Vanilla's own style button is at the foot of the left column, drawn inline, with
// no seam; in an Ideology classic mode game that spot says the toy has no styles.
//
// What it holds. A heading, a button naming the animal the bill makes ("Any animal" for
// none), which opens a menu as vanilla's style button does: "Any animal", and "Choose
// animal..." for the animal picker (Dialog_ChooseAnimal). Under it the toy as the bill will
// start it, or the def's own icon for any animal. A click on the picture opens the picker
// too. With "Allow changing a toy's animal" at Never the section is not drawn.
//
// The window's own icon. Vanilla draws the product def's icon beside the title in
// LateWindowOnGUI, with the bill's style where it has one; here it is the bill's toy while
// the bill names an animal, in the same rect.
public class Dialog_PlushToyBillConfig : Dialog_BillConfig
{
    private const float SectionGap = 12f;
    private const float ButtonHeight = 30f;
    private const float PreviewSize = 128f;
    private const float TitleIconSize = 34f;

    // What the Animal section takes of the right column: the gap, the heading, the button,
    // the gap and the picture, as DoIngredientConfigPane lays them out.
    private static float SectionHeight => SectionGap + Text.LineHeight + 2f + ButtonHeight + SectionGap + PreviewSize;

    private readonly Bill_PlushToy toyBill;

    public Dialog_PlushToyBillConfig(Bill_PlushToy bill, IntVec3 billGiverPos)
        : base(bill, billGiverPos)
    {
        toyBill = bill;
    }

    protected override void LateWindowOnGUI(Rect inRect)
    {
        if (toyBill.NamesAnimal)
            toyBill.DrawIcon(new Rect(inRect.x, inRect.y, TitleIconSize, TitleIconSize));
        else
            base.LateWindowOnGUI(inRect);
    }

    protected override void DoIngredientConfigPane(float x, ref float y, float width, float height)
    {
        if (!Bill_PlushToy.AnimalChoiceAllowed)
        {
            base.DoIngredientConfigPane(x, ref y, width, height);
            return;
        }
        base.DoIngredientConfigPane(x, ref y, width, height - SectionHeight);

        y += SectionGap;
        var heading = new Rect(x, y, width, Text.LineHeight);
        Widgets.Label(heading, "PLT_BillAnimal".Translate());
        y += heading.height + 2f;

        var button = new Rect(x, y, width, ButtonHeight);
        ToyLook look = toyBill.Look;
        string current = look.IsValid ? Dialog_ChooseAnimal.LabelFor(look) : (string)"PLT_BillAnyAnimal".Translate();
        TooltipHandler.TipRegion(new Rect(x, heading.y, width, heading.height + 2f + ButtonHeight), "PLT_BillAnimalDesc".Translate());
        if (Widgets.ButtonText(button, current.Truncate(button.width - 20f)))
        {
            Find.WindowStack.Add(new FloatMenu(new List<FloatMenuOption>
            {
                new FloatMenuOption("PLT_BillAnyAnimal".Translate(), toyBill.ClearLook),
                new FloatMenuOption("PLT_BillChooseAnimal".Translate(), OpenPicker),
            }));
        }
        y += ButtonHeight + SectionGap;

        var preview = new Rect(x + (width - PreviewSize) / 2f, y, PreviewSize, PreviewSize);
        Widgets.DrawHighlightIfMouseover(preview);
        toyBill.DrawIcon(preview);
        if (Widgets.ButtonInvisible(preview))
            OpenPicker();
        y += PreviewSize;
    }

    private void OpenPicker() => Find.WindowStack.Add(new Dialog_ChooseAnimal(toyBill));
}

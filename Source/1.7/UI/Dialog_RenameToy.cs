using RimWorld;
using UnityEngine;
using Verse;
using Verse.Sound;

namespace PlushToys;

// The rename window for a toy: its art, "Rename toy" over "A husky plush toy", a nickname field
// with a Randomize button, then Cancel and Accept.
//
// It is vanilla's window for renaming a colony animal or mechanoid, Verse.Dialog_NamePawn
// (1.7.5028 rev893), rebuilt for a thing: that class takes a Pawn for its portrait, its Name
// and its gender, so it cannot be opened on a toy. Layout, margins, text keys, the sixteen
// character nickname and the way the window sizes itself to its rows all follow it. Four
// things differ:
//   - no gender icon, since a toy has none;
//   - Randomize asks the toy's own namer (ToyNames) and is left out when its animal has none;
//   - an empty nickname is accepted and removes the name, where a pawn must keep one;
//   - the art is a button that opens the animal picker, wherever the toy's gizmo would
//     (PlushToy.CanChooseAnimal). It is highlighted under the mouse, with a tooltip naming
//     what the click does. Vanilla's xenotype editor keeps a highlight under the icon that
//     opens its icon picker at all times (GeneCreationDialogBase.DrawIconSelector, 1.7.5028
//     rev893); here that is left out on purpose, since a box behind the toy at rest looks
//     heavier than the art alone and the gizmo is the main way to the picker.
//
// The picker commits to the toy while this window stays open under it, so the window
// follows the toy: each frame it compares the toy's look with the one it last showed and,
// on a change, takes the new description and namer. A nickname the change rolled again
// (PlushToy.SetLook) replaces the field's text only while the player has not edited it.
//
// Accept records whether the nickname is still the namer's work (untouched, or the last
// Randomize result) or the player's own, which decides whether a later change of animal may
// roll it again (PlushToy). The text is measured on the first draw, not in the constructor,
// so the window can be opened from outside a GUI event.
public class Dialog_RenameToy : Window
{
    private const float PortraitSize = 64f;
    private const float RowGap = 17f;
    private const float NameRowHeight = 30f;
    private const float ButtonHeight = 35f;
    private const int ContextHash = 136098329;
    private const string FieldName = "PLT_ToyNickname";

    private readonly PlushToy toy;
    private ToyLook shownLook;
    private string initial;
    private bool canRandomize;
    private string current;
    private string lastRandomized;

    private bool measured;
    private bool focused;
    private Vector2 size = new Vector2(500f, 200f);
    private TaggedString titleText;
    private TaggedString descriptionText;
    private TaggedString nameLabel;
    private TaggedString randomizeText;
    private float titleHeight;
    private float labelWidth;
    private float textboxWidth;
    private float randomizeWidth;

    public override Vector2 InitialSize => size;

    public Dialog_RenameToy(PlushToy toy)
    {
        this.toy = toy;
        shownLook = toy.Look;
        initial = toy.Nickname ?? "";
        current = initial;
        canRandomize = ToyNames.HasNamer(toy.Look);
        forcePause = true;
        absorbInputAroundWindow = true;
        closeOnClickedOutside = true;
        closeOnAccept = false;
    }

    public override void OnAcceptKeyPressed()
    {
        Accept();
        Event.current.Use();
    }

    public override void DoWindowContents(Rect inRect)
    {
        Measure();
        FollowToy();
        var rows = new RectAggregator(new Rect(inRect.x, inRect.y, inRect.width, 0f), ContextHash, new Vector2(RowGap, 4f));

        float descriptionHeight = Mathf.Ceil(Text.CalcHeight(descriptionText, inRect.width - PortraitSize - RowGap));
        RectDivider head = rows.NewRow(Mathf.Max(PortraitSize, titleHeight + 4f + descriptionHeight));
        Rect portrait = head.NewCol(PortraitSize);
        portrait.height = PortraitSize;
        bool opensPicker = toy.CanChooseAnimal;
        if (opensPicker)
            Widgets.DrawHighlightIfMouseover(portrait);
        ToyGraphics.DrawIcon(portrait, toy);
        if (opensPicker)
        {
            TooltipHandler.TipRegionByKey(portrait, "PLT_ChooseAnimal");
            if (Widgets.ButtonInvisible(portrait))
                Find.WindowStack.Add(new Dialog_ChooseAnimal(toy));
        }
        Text.Font = GameFont.Medium;
        Widgets.Label(head.NewRow(titleHeight), titleText);
        Text.Font = GameFont.Small;
        Widgets.Label(head.NewRow(descriptionHeight), descriptionText);

        Text.Anchor = TextAnchor.MiddleLeft;
        RectDivider nameRow = rows.NewRow(NameRowHeight);
        Widgets.Label(nameRow.NewCol(labelWidth), nameLabel);
        GUI.SetNextControlName(FieldName);
        CharacterCardUtility.DoNameInputRect(nameRow.NewCol(textboxWidth), ref current, ToyNames.MaxLength);
        if (canRandomize && Widgets.ButtonText(nameRow.NewCol(randomizeWidth), randomizeText))
        {
            SoundDefOf.Tick_Tiny.PlayOneShotOnCamera();
            string rolled = ToyNames.Generate(toy.Look);
            if (rolled != null)
            {
                current = rolled;
                lastRandomized = rolled;
            }
        }
        Text.Anchor = TextAnchor.UpperLeft;

        rows.NewRow(RowGap + 0.5f);
        RectDivider buttons = rows.NewRow(ButtonHeight);
        float buttonWidth = Mathf.Floor((buttons.Rect.width - RowGap) / 2f);
        if (Widgets.ButtonText(buttons.NewCol(buttonWidth), "Cancel".Translate().CapitalizeFirst()))
            Close();
        if (Widgets.ButtonText(buttons.NewCol(buttonWidth), "Accept".Translate().CapitalizeFirst()))
            Accept();

        // The rows decide the height: grow or shrink the window to what they took.
        size = new Vector2(size.x, Mathf.Ceil(size.y + (rows.Rect.height - inRect.height)));
        SetInitialSizeAndPosition();
        if (!focused)
        {
            UI.FocusControl(FieldName, this);
            focused = true;
        }
    }

    // Catches up with an animal chosen in the picker while this window was open.
    private void FollowToy()
    {
        if (toy.Look == shownLook)
            return;
        shownLook = toy.Look;
        descriptionText = DescriptionOf(toy);
        canRandomize = ToyNames.HasNamer(toy.Look);
        string nickname = toy.Nickname ?? "";
        if (current == initial)
            current = nickname;
        initial = nickname;
    }

    private static TaggedString DescriptionOf(PlushToy toy) =>
        Find.ActiveLanguageWorker.WithIndefiniteArticlePostProcessed(toy.PlainLabel).CapitalizeFirst();

    private void Measure()
    {
        if (measured)
            return;
        measured = true;
        titleText = "PLT_RenameToy".Translate();
        descriptionText = DescriptionOf(toy);
        nameLabel = "NickName".Translate().CapitalizeFirst() + ":";
        randomizeText = "Randomize".Translate().CapitalizeFirst();
        Text.Font = GameFont.Medium;
        titleHeight = Mathf.Ceil(Text.CalcHeight(titleText, 9999f));
        Text.Font = GameFont.Small;
        labelWidth = Mathf.Ceil(Text.CalcSize(nameLabel).x);
        textboxWidth = Mathf.Ceil(Text.CalcSize(new string('W', ToyNames.MaxLength + 2)).x);
        randomizeWidth = Mathf.Max(114f, Text.CalcSize(randomizeText).x + 35f);
        size = new Vector2(2f * Margin + labelWidth + textboxWidth + randomizeWidth + 2f * RowGap, size.y);
    }

    private void Accept()
    {
        string name = current?.Trim() ?? "";
        if (!toy.Destroyed && name != initial)
            toy.SetNickname(name, typed: name != lastRandomized);
        Close();
    }
}

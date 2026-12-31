using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;

namespace PlushToys;

// The animal picker for a toy, finished or not, or for a toy's bill (IToyDesign): a
// searchable, scrollable grid with one cell per look, so an animal with several (female art,
// older life stages, alternate skins) takes a run of cells side by side and nothing is
// tucked behind a second step. Under the grid, between Cancel and Accept, is the name of the
// look that Accept would apply, and after the name a button for the animal's info card.
// Accept commits through IToyDesign.SetLook; Cancel, Escape and the close X discard.
//
// What is offered is ToyPool.LooksToOffer: the looks the settings allow, plus the toy's own
// when the settings have since filtered it out. The toy's look is taken as ToyPool.Canonical
// gives it, so a toy holding a look the pool lists under another (the same art) opens on
// that one, and accepting it unchanged changes nothing. In god mode (DebugSettings.ShowDevGizmos, as
// the gizmo that opens it there) it is every look in the pool, whatever the category rows and
// the unsupported-animals row say.
//
// The cells follow RimWorld.Dialog_SelectXenotypeIcon (1.7.5028 rev893): a highlighted cell
// per entry in a scroll view, the selected one outlined. That window is sized for a handful
// of 35 px glyphs; this one holds a few hundred animals of every shape, so:
//   - the cells are large enough to tell one animal's looks apart, and the window is sized
//     from them, a whole number of columns and rows with the same gap on every side, so
//     nothing is cut off before the player scrolls. It comes out about as large as vanilla's
//     own large picker (Dialog_StylingStation, 950 by 750), a little taller;
//   - that many cells close together need room around them, so the window's margin is the
//     wider one of vanilla's mods page (Page_ModsConfig) and the grid stands as far from the
//     search box and the buttons;
//   - it opens scrolled to the toy's own look, on whole rows;
//   - every cell carries the toy's own ribbon, where loose toys show one (ToyRibbon), so a
//     cell is the toy as it would look (a bill's toys each roll theirs, so its cells carry
//     a stand-in colour);
//   - only the rows in view are drawn (each cell builds its graphic once, in ToyGraphics,
//     then reuses it), and the labels and the filtered list are built once and on a change
//     of the search text, not per frame;
//   - it has a search box, which matches the whole label, so "female" or "adult" finds every
//     such look. The box is as wide as the cells' part of the panel, short of the scrollbar;
//   - the title says whose animal is chosen;
//   - it pauses the game and takes Cancel and Accept at vanilla's button size, as vanilla's
//     larger editing windows do (Dialog_StylingStation), where the xenotype picker commits on
//     any close.
// The info card (1.7.5041 rev1065). The button is vanilla's own (Widgets.InfoCardButton, its
// icon and tooltip), and the card is the one for the look's race, as vanilla's links from a
// pawn kind to its animal are (the mech charger's, a Gauranlen mode's): a kind has no card of
// its own, so every look of an animal opens the same one. A fish's look opens the fish's
// own card, the item's. The name and the button are centred
// as a pair, and a long name is cut short to leave the button room. The card opens over this
// window, as it does over vanilla's bill details (Dialog_BillConfig), and is the top window
// while it is open, so Enter, Escape and a click outside it close the card alone.
// An Anomaly entity's race is hidden until the colony has met it (ThingDef
// .hiddenWhileUndiscovered, HiddenItemsManager), and vanilla's links to a hidden def are dead
// (Dialog_InfoCard.Hyperlink.IsHidden). So is this one: such a look has no button, except in
// god mode (InfoCardDefFor).
//
// Enter accepts: OnAcceptKeyPressed is overridden, where the base would close and discard.
// Window.closeOnAccept stays on, since the window stack sends Enter only to a window that has
// it (WindowStack.Notify_PressedAccept, 1.7.5041 rev1065).
public class Dialog_ChooseAnimal : Window
{
    private const int Columns = 9;
    private const int Rows = 6;
    private const float Cell = 88f;
    private const float Gap = 10f;
    private const float Pitch = Cell + Gap;
    private const float IconInset = 4f;
    private const float ScrollbarWidth = 16f;
    private const float TitleHeight = 39f;
    private const float SearchHeight = QuickSearchWidget.WidgetHeight;
    private const float SectionGap = 25f;
    private const float InfoGap = 6f;

    private const float GridWidth = Gap + Columns * Pitch + ScrollbarWidth;
    private const float GridHeight = Gap + Rows * Pitch;

    private static readonly Color SelectedOutline = new Color(1f, 1f, 0.7f, 1f);
    private static readonly Color UnselectedOutline = new Color(1f, 1f, 1f, 0.1f);

    private readonly IToyDesign toy;
    private readonly ToyLook current;
    private readonly List<Entry> entries = new List<Entry>();
    private readonly QuickSearchWidget search = new QuickSearchWidget();
    private List<Entry> filtered;
    private Entry selected;
    private Vector2 scroll;
    private bool scrolledToSelection;

    protected override float Margin => 25f;

    private readonly struct Entry
    {
        public readonly ToyLook look;
        public readonly string label;

        public Entry(ToyLook look)
        {
            this.look = look;
            label = LabelFor(look);
        }
    }

    // The grid decides the size. On a screen too short for it the grid gives up rows.
    public override Vector2 InitialSize => new Vector2(
        GridWidth + Margin * 2f,
        Mathf.Min(TitleHeight + SearchHeight + SectionGap + GridHeight + SectionGap + CloseButSize.y + Margin * 2f,
            UI.screenHeight));

    public Dialog_ChooseAnimal(IToyDesign toy)
    {
        this.toy = toy;
        current = ToyPool.Canonical(toy.Look);
        foreach (ToyLook look in ToyPool.LooksToOffer(current, DebugSettings.ShowDevGizmos))
        {
            var entry = new Entry(look);
            entries.Add(entry);
            if (look == current)
                selected = entry;
        }
        filtered = entries;
        forcePause = true;
        absorbInputAroundWindow = true;
        doCloseX = true;
        closeOnClickedOutside = false;
    }

    public override void OnAcceptKeyPressed()
    {
        Accept();
        Event.current.Use();
    }

    public override void DoWindowContents(Rect inRect)
    {
        Text.Font = GameFont.Medium;
        Widgets.Label(new Rect(inRect.x, inRect.y, inRect.width, TitleHeight), "PLT_ChooseToyAnimal".Translate());
        Text.Font = GameFont.Small;

        float y = inRect.y + TitleHeight;
        search.OnGUI(new Rect(inRect.x, y, inRect.width - ScrollbarWidth, SearchHeight), RebuildFiltered);
        y += SearchHeight + SectionGap;

        Rect buttons = new Rect(inRect.x, inRect.yMax - CloseButSize.y, inRect.width, CloseButSize.y);
        DoGrid(new Rect(inRect.x, y, inRect.width, buttons.y - SectionGap - y));

        if (Widgets.ButtonText(new Rect(buttons.x, buttons.y, CloseButSize.x, buttons.height), "CancelButton".Translate()))
            Close();
        if (Widgets.ButtonText(new Rect(buttons.xMax - CloseButSize.x, buttons.y, CloseButSize.x, buttons.height), "Accept".Translate()))
            Accept();
        if (selected.look.IsValid)
        {
            Rect between = new Rect(buttons.x + CloseButSize.x + Gap, buttons.y, buttons.width - 2f * (CloseButSize.x + Gap), buttons.height);
            DoSelectedName(between, selected, InfoCardDefFor(selected.look, DebugSettings.ShowDevGizmos));
        }
    }

    // The selected look's name and, where it has one, its info card button, centred as a
    // pair. The label's rect runs on to the end of the space, so a width that only just holds
    // the name cannot wrap it.
    private static void DoSelectedName(Rect rect, Entry entry, ThingDef infoCard)
    {
        float buttonRoom = infoCard == null ? 0f : InfoGap + Widgets.InfoCardButtonSize;
        string name = entry.label.Truncate(rect.width - buttonRoom);
        float nameWidth = Text.CalcSize(name).x;
        float x = Mathf.Round(rect.x + (rect.width - nameWidth - buttonRoom) / 2f);
        Text.Anchor = TextAnchor.MiddleLeft;
        Widgets.Label(new Rect(x, rect.y, rect.xMax - x, rect.height), name);
        Text.Anchor = TextAnchor.UpperLeft;
        if (infoCard != null)
        {
            Widgets.InfoCardButton(new Rect(x + nameWidth + InfoGap, rect.y + (rect.height - Widgets.InfoCardButtonSize) / 2f,
                Widgets.InfoCardButtonSize, Widgets.InfoCardButtonSize), infoCard);
        }
    }

    // The def whose info card a look's button opens, its animal's race or its fish, or null
    // for a look that gets no button: one whose def is still hidden from the player, unless
    // in god mode.
    public static ThingDef InfoCardDefFor(ToyLook look, bool godMode)
    {
        ThingDef animal = ToyUtility.InfoCardDefOf(look);
        if (animal == null)
            return null;
        return godMode || !Find.HiddenItemsManager.Hidden(animal) ? animal : null;
    }

    private void RebuildFiltered()
    {
        filtered = entries.FindAll(e => search.filter.Matches(e.label));
        search.noResultsMatched = filtered.Count == 0;
        scroll = Vector2.zero;
    }

    private void DoGrid(Rect outRect)
    {
        Widgets.DrawMenuSection(outRect);
        int rows = Mathf.CeilToInt(filtered.Count / (float)Columns);
        Rect viewRect = new Rect(0f, 0f, outRect.width - ScrollbarWidth, Gap + rows * Pitch);
        if (!scrolledToSelection)
        {
            scrolledToSelection = true;
            int at = filtered.FindIndex(e => e.look == selected.look);
            if (at >= 0)
            {
                // A scroll of whole rows keeps whole rows in view; the selected one goes in
                // the middle of them.
                int inView = Mathf.Max(1, Mathf.FloorToInt((outRect.height - Gap) / Pitch));
                float middle = (at / Columns - (inView - 1) / 2) * Pitch;
                scroll.y = Mathf.Clamp(middle, 0f, Mathf.Max(0f, viewRect.height - outRect.height));
            }
        }

        Widgets.BeginScrollView(outRect, ref scroll, viewRect);
        Color? ribbon = ToyRibbon.OnLooseToys ? toy.RibbonColor : null;
        int firstRow = Mathf.Max(0, Mathf.FloorToInt(scroll.y / Pitch));
        int lastRow = Mathf.Min(rows - 1, Mathf.FloorToInt((scroll.y + outRect.height - Gap) / Pitch));
        for (int row = firstRow; row <= lastRow; row++)
        {
            for (int col = 0; col < Columns; col++)
            {
                int index = row * Columns + col;
                if (index >= filtered.Count)
                    break;
                Entry entry = filtered[index];
                Rect rect = new Rect(Gap + col * Pitch, Gap + row * Pitch, Cell, Cell);
                if (DoCell(rect, entry, entry.look == selected.look, ribbon))
                    selected = entry;
            }
        }
        Widgets.EndScrollView();
    }

    private static bool DoCell(Rect rect, Entry entry, bool isSelected, Color? ribbon)
    {
        Widgets.DrawHighlight(rect);
        if (isSelected)
        {
            GUI.color = SelectedOutline;
            Widgets.DrawHighlight(rect);
            Widgets.DrawBox(rect.ExpandedBy(2f), 2);
        }
        else
        {
            GUI.color = UnselectedOutline;
            Widgets.DrawBox(rect);
        }
        GUI.color = Color.white;
        Widgets.DrawHighlightIfMouseover(rect);
        ToyGraphics.DrawIcon(rect.ContractedBy(IconInset), entry.look, ribbon);
        TooltipHandler.TipRegion(rect, entry.label);
        return Widgets.ButtonInvisible(rect);
    }

    // A look's name in the picker: the animal, and in parentheses what sets this look apart
    // from the animal's first. The first look (the youngest stage's normal art) is the
    // animal's name alone, as a fish's one look is.
    public static string LabelFor(ToyLook look)
    {
        string animal = ToyUtility.LabelOf(look).CapitalizeFirst();
        string qualifier = look.kind == null ? null : QualifierFor(look);
        return qualifier == null ? animal : (string)"PLT_LookQualified".Translate(animal, qualifier);
    }

    private static string QualifierFor(ToyLook look)
    {
        if (look.altIndex >= 0)
            return "PLT_LookAlternate".Translate(AlternateNumber(look));
        string stage = look.lifeStageIndex > 0 ? StageLabel(look) : null;
        string gender = null;
        if (look.female)
            gender = Gender.Female.GetLabel(animal: true);
        else if (look.lifeStageIndex > 0 && ToyPool.HasFemaleArt(look.kind, look.lifeStageIndex))
            gender = Gender.Male.GetLabel(animal: true);
        if (stage != null && gender != null)
            return "PLT_LookStageAndGender".Translate(stage, gender);
        return stage ?? gender;
    }

    // An alternate skin's number among the ones the picker lists for its animal, from 1.
    private static int AlternateNumber(ToyLook look)
    {
        int number = 1;
        foreach (ToyLook listed in ToyPool.LooksOf(look.kind))
        {
            if (listed == look)
                break;
            if (listed.altIndex >= 0)
                number++;
        }
        return number;
    }

    // The name of the oldest life stage that wears the look's art ("adult" for an elk's
    // antlers, which the juvenile already has). A stage named as the youngest one is, such as
    // a mechanoid's second "fully-formed", or one the race does not name, is just "older".
    private static string StageLabel(ToyLook look)
    {
        List<LifeStageAge> ages = look.kind.RaceProps.lifeStageAges;
        int oldest = ToyPool.OldestStageOf(look);
        if (ages == null || oldest >= ages.Count)
            return "PLT_LookOlder".Translate();
        LifeStageDef stage = ages[oldest].def;
        return stage == null || stage == ages[0].def || stage.label.NullOrEmpty() ? "PLT_LookOlder".Translate() : stage.label;
    }

    private void Accept()
    {
        if (!toy.Destroyed && selected.look.IsValid && selected.look != current)
            toy.SetLook(selected.look);
        Close();
    }
}

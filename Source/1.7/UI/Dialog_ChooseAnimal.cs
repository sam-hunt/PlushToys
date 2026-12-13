using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;

namespace PlushToys;

// The animal picker for a toy: a searchable, scrollable grid with one cell per kind in
// ToyPool.EnabledKinds (plus the toy's own kind when the settings have since filtered it out),
// and a strip of variant looks below it when the selected kind has more than one. Accept
// commits through PlushToy.ChooseLook, which also ends a memorial (the toy no longer looks like
// the animal it remembers) and keeps the custom name; accepting the toy's current look changes
// nothing. Cancel and the close button discard.
//
// The layout follows RimWorld.Dialog_SelectXenotypeIcon (1.7.5028 rev893): a highlighted cell
// per entry in a scroll view, the selected one outlined. Differences: only the rows in view
// are drawn, so a pool of several hundred kinds stays cheap (each cell builds its graphic once,
// in ToyGraphics, then reuses it), and the filtered list is cached and rebuilt only when the
// search text changes. Window.closeOnAccept is off because the default Enter handling would
// close and discard; Enter accepts instead.
public class Dialog_ChooseAnimal : Window
{
    private const float Cell = 48f;
    private const float Gap = 6f;
    private const float SearchHeight = QuickSearchWidget.WidgetHeight;
    private const float ButtonHeight = 35f;
    private const float TitleHeight = 35f;
    private const float VariantStripHeight = Cell + Gap * 2f + 16f;

    private static readonly Color SelectedOutline = new Color(1f, 1f, 0.7f, 1f);
    private static readonly Color UnselectedOutline = new Color(1f, 1f, 1f, 0.1f);

    private readonly PlushToy toy;
    private readonly List<PawnKindDef> kinds;
    private readonly QuickSearchWidget search = new QuickSearchWidget();
    private List<PawnKindDef> filtered;
    private ToyLook selected;
    private List<ToyLook> variants;
    private PawnKindDef variantsKind;
    private Vector2 gridScroll;
    private Vector2 variantScroll;

    public override Vector2 InitialSize => new Vector2(520f, 600f);

    public Dialog_ChooseAnimal(PlushToy toy)
    {
        this.toy = toy;
        selected = toy.Look;
        kinds = new List<PawnKindDef>(ToyPool.EnabledKinds);
        if (toy.Kind != null && !kinds.Contains(toy.Kind))
        {
            kinds.Add(toy.Kind);
            kinds.SortBy(k => k.label ?? k.defName, k => k.defName);
        }
        filtered = kinds;
        doCloseX = true;
        closeOnAccept = false;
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
        Widgets.Label(new Rect(inRect.x, inRect.y, inRect.width, TitleHeight), "PLT_ChooseAnimal".Translate());
        Text.Font = GameFont.Small;

        float y = inRect.y + TitleHeight;
        search.OnGUI(new Rect(inRect.x, y, inRect.width, SearchHeight), RebuildFiltered);
        y += SearchHeight + Gap;

        float bottom = inRect.yMax - ButtonHeight - Gap;
        PawnKindDef selectedKind = selected.kind;
        EnsureVariants(selectedKind);
        bool showVariants = variants.Count > 1;
        if (showVariants)
            bottom -= VariantStripHeight + Gap;

        DoGrid(new Rect(inRect.x, y, inRect.width, bottom - y));
        if (showVariants)
            DoVariantStrip(new Rect(inRect.x, bottom + Gap, inRect.width, VariantStripHeight));

        float buttonWidth = (inRect.width - Gap) / 2f;
        if (Widgets.ButtonText(new Rect(inRect.x, inRect.yMax - ButtonHeight, buttonWidth, ButtonHeight), "CancelButton".Translate()))
            Close();
        if (Widgets.ButtonText(new Rect(inRect.x + buttonWidth + Gap, inRect.yMax - ButtonHeight, buttonWidth, ButtonHeight), "Accept".Translate()))
            Accept();
    }

    private void RebuildFiltered()
    {
        filtered = kinds.FindAll(k => search.filter.Matches(k.label ?? k.defName));
        search.noResultsMatched = filtered.Count == 0;
        gridScroll = Vector2.zero;
    }

    private void DoGrid(Rect outRect)
    {
        Widgets.DrawMenuSection(outRect);
        Rect area = outRect.ContractedBy(2f);
        float scrollbar = 16f;
        float width = area.width - scrollbar;
        int columns = Mathf.Max(1, Mathf.FloorToInt((width - Gap) / (Cell + Gap)));
        int rows = Mathf.CeilToInt(filtered.Count / (float)columns);
        float rowHeight = Cell + Gap;
        Rect viewRect = new Rect(0f, 0f, width, rows * rowHeight + Gap);

        Widgets.BeginScrollView(area, ref gridScroll, viewRect);
        int firstRow = Mathf.Max(0, Mathf.FloorToInt((gridScroll.y - Gap) / rowHeight));
        int lastRow = Mathf.Min(rows - 1, Mathf.FloorToInt((gridScroll.y + area.height) / rowHeight));
        for (int row = firstRow; row <= lastRow; row++)
        {
            for (int col = 0; col < columns; col++)
            {
                int index = row * columns + col;
                if (index >= filtered.Count)
                    break;
                PawnKindDef kind = filtered[index];
                Rect rect = new Rect(Gap + col * (Cell + Gap), Gap + row * rowHeight, Cell, Cell);
                if (DoCell(rect, new ToyLook(kind), kind == selected.kind, kind.LabelCap))
                    selected = kind == toy.Kind ? toy.Look : new ToyLook(kind);
            }
        }
        Widgets.EndScrollView();
    }

    private void DoVariantStrip(Rect rect)
    {
        Widgets.DrawMenuSection(rect);
        Rect area = rect.ContractedBy(2f);
        float rowHeight = Cell + Gap;
        Rect viewRect = new Rect(0f, 0f, variants.Count * rowHeight + Gap, area.height - 16f);
        Widgets.BeginScrollView(area, ref variantScroll, viewRect, showScrollbars: true);
        for (int i = 0; i < variants.Count; i++)
        {
            ToyLook look = variants[i];
            Rect cell = new Rect(Gap + i * rowHeight, Gap, Cell, Cell);
            if (DoCell(cell, look, look == selected, VariantLabel(look)))
                selected = look;
        }
        Widgets.EndScrollView();
    }

    private static bool DoCell(Rect rect, ToyLook look, bool isSelected, string tooltip)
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
        ToyGraphics.DrawIcon(rect.ContractedBy(3f), look);
        TooltipHandler.TipRegion(rect, tooltip);
        return Widgets.ButtonInvisible(rect);
    }

    private static string VariantLabel(ToyLook look)
    {
        if (look.altIndex >= 0)
            return "PLT_VariantAlternate".Translate(look.altIndex + 1);
        return look.female ? "PLT_VariantFemale".Translate() : "PLT_VariantNormal".Translate();
    }

    private void EnsureVariants(PawnKindDef kind)
    {
        if (variants != null && variantsKind == kind)
            return;
        variantsKind = kind;
        variants = kind == null ? new List<ToyLook>() : ToyPool.VariantsOf(kind);
        variantScroll = Vector2.zero;
    }

    private void Accept()
    {
        if (!toy.Destroyed && selected.IsValid && selected != toy.Look)
            toy.ChooseLook(selected);
        Close();
    }
}

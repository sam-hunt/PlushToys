using System;
using RimWorld;
using UnityEngine;
using Verse;

namespace PlushToys;

// The settings window (Design.md section 12), following Settings/CLAUDE.md and laid out as the
// warcasket family's windows are (the reference is PersonaWarcasketWeapons, the family's 1.7
// window, and ToxinWarcasket for the gated rows).
//
// Layout. Sections are set apart by whitespace and a medium-font header, and their rows sit
// indented under it with a gap between them, each as tall as a Tunable row and SectionIndent
// further in than the family's rows are (BeginSection moves the listing in, so the shared
// Tunable row follows without its file changing). The list scrolls once it outgrows the
// window's height, sized from the previous frame's listing height; the scrollbar only takes
// its width once it is needed.
// maxOneColumn keeps the listing growing downward: past its rect's height it would start a new
// column off to the right, outside the window, and never report the height the scroll view
// needs. The reset button sits below the list. The headers carry no icon, where the family's
// carry an ability's.
//
// Defaults. Every row names its default. A slider's value and the default radio option carry
// "(default)", and the tooltip of a slider or a box says "Default:" with the value, which for
// a box is StateWord. The radio group's own tooltip names none, since its option does.
//
// Toy types. The categories are a grid of cells, three to a row, each with its box before its
// label as the cells of XenogermTraderStock's xenotype grid are (its XenotypeGridUI), and
// like them one click-and-paint target. A cell's label ends on how many toy types its
// category offers (ToyPool.KindsOffered), so the ticked cells add up to the summary's count.
// An unticked cell keeps its label at full brightness, where that grid dims it: grey here
// means locked. The categories of the game alone come first, then those a DLC brings, in
// the order the DLCs were released.
//
// The three categories that need a DLC (Dryads: Ideology, Entities: Anomaly, Drones:
// Odyssey) stay visible when it is missing: disabled, greyed, drawn unticked, with
// "(requires <DLC>)" in the label in place of the count, which it outranks. The stored field
// is never written while the cell is locked, so the player's choice returns with the DLC.
// While the DLC is active the label still ends on its bare coloured name, after the count
// ("Entities (14) (Anomaly)"). That is the maintainer's exception to Settings/CLAUDE.md's
// rule 4, which names a DLC only while it is missing: the name says where the category comes
// from, which "Entities" alone would not, and it is the word "requires" that shows only
// while unmet.
//
// A DLC's localized name comes from its ExpansionDef, which Core ships whether or not the DLC
// is owned; the lookup compares linkedMod case-insensitively because
// ModLister.GetExpansionWithIdentifier compares exactly and the ids differ in case (verified in
// ModLister and ModContentPack, 1.7.5028 rev893). The name is coloured and handed to the
// translation as an argument, so translators never touch the markup.
//
// Labels and tooltips are Resolve()d, never converted to string, wherever they carry a colour:
// TaggedString's implicit string conversion strips the tags.
public partial class PlushToysSettings
{
    // The whitespace above every section header but the first, and below the last row.
    private const float SectionGap = 28f;

    // How much further in a section's rows start than the family's, which sit one
    // Tunable.RowIndent under their header.
    private const float SectionIndent = 12f;

    // The toy type grid: cells to a row, and the space around a cell's box.
    private const int ToyTypeColumns = 3;
    private const float CellPad = 4f;

    // Anomaly's name colour (Settings/CLAUDE.md table): the pale yellow-green of its DLC icon.
    // ColorLibrary has no such colour, so it is the hue of the DLC's own badge fill,
    // ExpansionDef.primaryColor (58, 62, 41), lifted to a pale tint.
    private static readonly Color AnomalyColor = GenColor.FromHex("d6e685");

    // A box's state as its tooltip's default names it, "enabled" or "disabled", in the colours
    // of the box's states: pure green for the tick, vanilla's readable red for the cross.
    private static readonly Color EnabledColor = Color.green;
    private static readonly Color DisabledColor = ColorLibrary.RedReadable;

    private Vector2 scrollPosition;
    private float contentHeight;

    // The rows the pool's enabled lists were last filtered by (PoolRows), or -1 before the
    // first draw.
    private int pooledRows = -1;

    public void DoWindowContents(Rect inRect)
    {
        const float buttonHeight = 30f;
        const float buttonWidth = 200f;
        const float scrollbarWidth = 16f;

        // The pool follows the rows as they are ticked, so the summary counts what the window
        // shows. Only the filter runs here; the graphics and the holders wait for the window
        // to close (Apply).
        int rows = PoolRows();
        if (rows != pooledRows)
        {
            pooledRows = rows;
            ToyPool.RefreshEnabled();
        }

        var outRect = new Rect(inRect.x, inRect.y, inRect.width, inRect.height - buttonHeight - Listing.DefaultGap);
        float viewWidth = contentHeight > outRect.height ? outRect.width - scrollbarWidth : outRect.width;
        var viewRect = new Rect(0f, 0f, viewWidth, Mathf.Max(contentHeight, outRect.height));
        Widgets.BeginScrollView(outRect, ref scrollPosition, viewRect);
        var listing = new Listing_Standard { maxOneColumn = true };
        listing.Begin(viewRect);
        DrawGeneralSection(listing);
        DrawDownedOrDeadSection(listing);
        DrawToyTypesSection(listing);
        DrawCompatibilitySection(listing);
        listing.Gap(SectionGap);
        contentHeight = listing.CurHeight;
        listing.End();
        Widgets.EndScrollView();

        if (Widgets.ButtonText(new Rect(inRect.x, inRect.yMax - buttonHeight, buttonWidth, buttonHeight),
                "RestoreToDefaultSettings".Translate()))
        {
            ResetToDefaults();
        }
    }

    private void DrawGeneralSection(Listing_Standard listing)
    {
        BeginSection(listing, "PLT_SectionGeneral", null, first: true);
        childToyChance.DoRow(listing);
        ToggleRow(listing, "PLT_ShowHeldToys".Translate(), ToggleTip("PLT_ShowHeldToysDesc", ShowHeldToysDefault), ref showHeldToys);
        ToggleRow(listing, "PLT_RibbonOnHeldToys".Translate(), ToggleTip("PLT_RibbonOnHeldToysDesc", RibbonOnHeldToysDefault), ref ribbonOnHeldToys);
        ToggleRow(listing, "PLT_RibbonOnLooseToys".Translate(), ToggleTip("PLT_RibbonOnLooseToysDesc", RibbonOnLooseToysDefault), ref ribbonOnLooseToys);
        DoAnimalChoiceRows(listing);
        EndSection(listing);
    }

    // What becomes of a toy whose holder is downed or dies.
    private void DrawDownedOrDeadSection(Listing_Standard listing)
    {
        BeginSection(listing, "PLT_SectionDownedOrDead", null);
        ToggleRow(listing, "PLT_DropOnDowned".Translate(), ToggleTip("PLT_DropOnDownedDesc", DropOnDownedDefault), ref dropOnDowned);
        ToggleRow(listing, "PLT_DropOnDeath".Translate(), ToggleTip("PLT_DropOnDeathDesc", DropOnDeathDefault), ref dropOnDeath);
        ToggleRow(listing, "PLT_TaintOnDeath".Translate(), ToggleTip("PLT_TaintOnDeathDesc", TaintOnDeathDefault), ref taintOnDeath);
        EndSection(listing);
    }

    private void DrawToyTypesSection(Listing_Standard listing)
    {
        BeginSection(listing, "PLT_ToyTypes", "PLT_ToyTypesDesc");
        SummaryRow(listing, ToyTypesSummary());

        int cells = 0;
        Rect row = default;
        Rect NextCell()
        {
            int column = cells++ % ToyTypeColumns;
            if (column == 0)
            {
                row = listing.GetRect(Tunable.RowHeight);
                row.xMin += Tunable.RowIndent;
                row.xMax -= Tunable.RowEndPad;
            }
            float width = row.width / ToyTypeColumns;
            return new Rect(row.x + column * width, row.y, width, row.height);
        }

        ToyTypeCell(NextCell(), "PLT_ToyTypeAnimals", ToyCategory.Animal, AnimalsDefault, ref animals);
        ToyTypeCell(NextCell(), "PLT_ToyTypeInsectoids", ToyCategory.Insectoid, InsectoidsDefault, ref insectoids);
        ToyTypeCell(NextCell(), "PLT_ToyTypeMechanoids", ToyCategory.Mechanoid, MechanoidsDefault, ref mechanoids);
        ToyTypeCell(NextCell(), "PLT_ToyTypeDryads", ToyCategory.Dryad, DryadsDefault, ref dryads,
            ModContentPack.IdeologyModPackageId, ColorLibrary.Salmon);
        ToyTypeCell(NextCell(), "PLT_ToyTypeEntities", ToyCategory.Entity, EntitiesDefault, ref entities,
            ModContentPack.AnomalyModPackageId, AnomalyColor);
        ToyTypeCell(NextCell(), "PLT_ToyTypeDrones", ToyCategory.Drone, DronesDefault, ref drones,
            ModContentPack.OdysseyModPackageId, ColorLibrary.LightPurple);
        listing.Gap(Tunable.RowGap);
        EndSection(listing);
    }

    // Options that do nothing without other mods sit apart, so a player on the game alone can
    // pass over them. The tooltip's count is of the whole pool, whatever the toy type cells
    // say, and tells the player whether the row does anything for them.
    private void DrawCompatibilitySection(Listing_Standard listing)
    {
        BeginSection(listing, "PLT_Compatibility", null);
        string tooltip = "PLT_SkipUnsupportedAnimalsDesc".Translate(StateWord(SkipUnsupportedAnimalsDefault),
            ToyPool.UnstyledKinds.Count, ToyPool.AllKinds.Count).Resolve();
        ToggleRow(listing, "PLT_SkipUnsupportedAnimals".Translate(), tooltip, ref skipUnsupportedAnimals);
        EndSection(listing);
    }

    // Every row the pool's filter reads (ToyPool.RefreshEnabled), packed so a change shows.
    private int PoolRows() =>
        (animals ? 1 : 0) | (dryads ? 2 : 0) | (insectoids ? 4 : 0) | (mechanoids ? 8 : 0)
        | (drones ? 16 : 0) | (entities ? 32 : 0) | (skipUnsupportedAnimals ? 64 : 0);

    // What the toy type cells and the unsupported-animals row amount to: how many of the
    // game's toy types a new toy can be. With none left the roll takes the whole pool
    // (ToyPool.RandomLook), and the line says that instead.
    private static string ToyTypesSummary()
    {
        int enabled = ToyPool.EnabledKinds.Count;
        int all = ToyPool.AllKinds.Count;
        return enabled > 0
            ? "PLT_ToyTypesSummary".Translate(enabled, all)
            : "PLT_ToyTypesSummaryNone".Translate(all);
    }

    // Opens a section: its header's text in the medium font, as tall as the family's headers,
    // with the gap that sets a section apart above every one but the first. The tooltip,
    // "<tooltipKey>" under the header's name, covers the text only, not the empty width after
    // it. The listing is then moved in by SectionIndent for the section's rows, and narrowed
    // by as much so they still end where the header does (Listing.Indent alone moves the
    // cursor and leaves the width), until EndSection.
    private static void BeginSection(Listing_Standard listing, string key, string tooltipKey, bool first = false)
    {
        const float headerGap = 4f;
        const float headerHeight = 48f;
        if (!first)
            listing.Gap(SectionGap);
        Rect rect = listing.GetRect(headerHeight);
        GameFont font = Text.Font;
        TextAnchor anchor = Text.Anchor;
        Text.Font = GameFont.Medium;
        Text.Anchor = TextAnchor.MiddleLeft;
        string label = key.Translate();
        Widgets.Label(rect, label);
        if (tooltipKey != null)
        {
            rect.width = Mathf.Min(rect.width, Text.CalcSize(label).x);
            TooltipHandler.TipRegion(rect, HeaderTip(label, tooltipKey.Translate()));
        }
        Text.Anchor = anchor;
        Text.Font = font;
        listing.Gap(headerGap);
        listing.Indent(SectionIndent);
        listing.ColumnWidth -= SectionIndent;
    }

    private static void EndSection(Listing_Standard listing)
    {
        listing.Outdent(SectionIndent);
        listing.ColumnWidth += SectionIndent;
    }

    // A section's tooltip as vanilla opens a thing's: its name in the tip title colour over its
    // description.
    private static string HeaderTip(string label, string description) =>
        label.Colorize(ColoredText.TipSectionTitleColor) + "\n\n" + description;

    // A muted line in a section, indented and padded as its rows are, as tall as its text, with
    // a row's gap below it.
    private static void SummaryRow(Listing_Standard listing, string text)
    {
        float width = listing.ColumnWidth - Tunable.RowIndent - Tunable.RowEndPad;
        Rect rect = listing.GetRect(Text.CalcHeight(text, width));
        rect.xMin += Tunable.RowIndent;
        rect.xMax -= Tunable.RowEndPad;
        GUI.color = ColoredText.SubtleGrayColor;
        Widgets.Label(rect, text);
        GUI.color = Color.white;
        listing.Gap(Tunable.RowGap);
    }

    private static string StateWord(bool enabled) => enabled
        ? "PLT_Enabled".Translate().Colorize(EnabledColor)
        : "PLT_Disabled".Translate().Colorize(DisabledColor);

    // A box's tooltip, whose one argument is its default's word.
    private static string ToggleTip(string key, bool defaultValue) => key.Translate(StateWord(defaultValue)).Resolve();

    // A checkbox row laid out as a Tunable row is, the box at the row's end; a click anywhere
    // on the row flips it.
    private static void ToggleRow(Listing_Standard listing, string label, string tooltip, ref bool value)
    {
        Rect row = listing.GetRect(Tunable.RowHeight);
        row.xMin += Tunable.RowIndent;
        row.xMax -= Tunable.RowEndPad;
        Widgets.DrawHighlightIfMouseover(row);
        TooltipHandler.TipRegion(row, tooltip);
        Widgets.CheckboxLabeled(row, label, ref value);
        listing.Gap(Tunable.RowGap);
    }

    // A toy type category's cell: its box, then "<key>" with the count of toy types the
    // category offers, and "<key>Desc" as the tooltip. A click anywhere on the cell flips it,
    // and a drag carries the first cell's new state over every cell it crosses (vanilla's
    // checkbox painting).
    // packageId: the DLC the category needs, or null. Its coloured name closes the label,
    // bare after the count while the DLC is active. While it is missing the cell is locked:
    // disabled, greyed label and box alike, showing unticked whatever is saved so it cannot
    // read as on while it is not, with no count and the name as a requirement. The stored
    // field is never written while locked.
    // A label wider than its cell (a long requirement, or a long translation) drops to the
    // tiny font before it would wrap out of the row.
    private static void ToyTypeCell(Rect rect, string key, ToyCategory category, bool defaultValue,
        ref bool value, string packageId = null, Color nameColor = default)
    {
        bool locked = packageId != null && !ModDetection.IsActive(packageId);
        string label = key.Translate().Resolve();
        if (!locked)
            label += "PLT_CountSuffix".Translate(ToyPool.KindsOffered(category)).Resolve();
        if (packageId != null)
        {
            label += (locked ? "PLT_RequiresSuffix" : "PLT_DlcSuffix")
                .Translate(ExpansionName(packageId, nameColor)).Resolve();
        }

        var boxRect = new Rect(rect.x + CellPad, rect.y + (rect.height - Widgets.CheckboxSize) / 2f,
            Widgets.CheckboxSize, Widgets.CheckboxSize);
        var labelRect = new Rect(boxRect.xMax + CellPad, rect.y, rect.xMax - boxRect.xMax - 2f * CellPad, rect.height);

        Widgets.DrawHighlightIfMouseover(rect);
        TooltipHandler.TipRegion(rect, ToggleTip(key + "Desc", defaultValue));
        bool shown = !locked && value;
        if (!locked)
        {
            Widgets.ToggleInvisibleDraggable(rect, ref shown, doMouseoverSound: true, paintable: true);
            value = shown;
        }
        Widgets.CheckboxDraw(boxRect.x, boxRect.y, shown, locked);

        GameFont font = Text.Font;
        TextAnchor anchor = Text.Anchor;
        Text.Anchor = TextAnchor.MiddleLeft;
        if (Text.CalcSize(label.StripTags()).x > labelRect.width)
            Text.Font = GameFont.Tiny;
        if (locked)
            GUI.color = Widgets.InactiveColor;
        Widgets.Label(labelRect, label);
        GUI.color = Color.white;
        Text.Anchor = anchor;
        Text.Font = font;
    }

    // The animal choice, a radio group laid out as the family's are: a label row, indented as
    // a Tunable row is and carrying the group's tooltip, then one radio row per option tabbed
    // in under it, the default one carrying the "(default)" suffix.
    private void DoAnimalChoiceRows(Listing_Standard listing)
    {
        const float labelGap = 4f;
        Rect rect = listing.GetRect(Text.LineHeight);
        rect.xMin += Tunable.RowIndent;
        rect.xMax -= Tunable.RowEndPad;
        Widgets.Label(rect, "PLT_AnimalChoice".Translate());
        TooltipHandler.TipRegion(rect, "PLT_AnimalChoiceDesc".Translate());
        listing.Gap(labelGap);
        DoAnimalChoiceOption(listing, AnimalChoice.Editable, "PLT_ChoiceEditable");
        DoAnimalChoiceOption(listing, AnimalChoice.Random, "PLT_ChoiceRandom");
        listing.Gap(Tunable.RowGap);
    }

    private void DoAnimalChoiceOption(Listing_Standard listing, AnimalChoice option, string key)
    {
        const float optionIndent = 24f;
        string label = key.Translate();
        if (option == AnimalChoiceDefault)
            label += "PLT_DefaultSuffix".Translate();
        if (listing.RadioButton(label, animalChoice == option, Tunable.RowIndent + optionIndent, Tunable.RowEndPad,
                (key + "Desc").Translate(), null, false))
        {
            animalChoice = option;
        }
    }

    // The DLC's localized name from its ExpansionDef, coloured, or the package id's last segment
    // when no ExpansionDef matches.
    private static string ExpansionName(string packageId, Color color)
    {
        string name = null;
        foreach (ExpansionDef expansion in ModLister.AllExpansions)
        {
            if (string.Equals(expansion.linkedMod, packageId, StringComparison.OrdinalIgnoreCase))
            {
                name = expansion.label;
                break;
            }
        }
        name ??= packageId.Substring(packageId.LastIndexOf('.') + 1).CapitalizeFirst();
        return name.Colorize(color);
    }
}

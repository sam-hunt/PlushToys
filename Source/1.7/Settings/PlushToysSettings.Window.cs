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
// indented under it with a gap between them, each as tall and as far in as a Tunable row
// (Tunable's constants). The list scrolls once it outgrows the window's height, sized from the
// previous frame's listing height; the scrollbar only takes its width once it is needed.
// maxOneColumn keeps the listing growing downward: past its rect's height it would start a new
// column off to the right, outside the window, and never report the height the scroll view
// needs. The reset button sits below the list. The headers carry no icon, where the family's
// carry an ability's.
//
// Defaults. Every row names its default. A slider's value and the default radio option carry
// "(default)", and the tooltip of a slider or a box says "Default:" with the value, which for
// a box is StateWord. The radio group's own tooltip names none, since its option does.
//
// The three creature rows that need a DLC (Dryads: Ideology, Drones: Odyssey, Anomaly
// entities: Anomaly) stay visible when it is missing: disabled, greyed, drawn unticked, with the
// requirement in the label. The stored field is never written while the row is locked, so the
// player's choice returns with the DLC. The requirement suffix shows only while unmet.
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
        DrawCreaturesSection(listing);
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

#if PLT_VISUAL_PROBE
    // For the visual probe's second shot of the window: the list's end.
    internal void ScrollToEnd() => scrollPosition.y = contentHeight;
#endif

    private void DrawGeneralSection(Listing_Standard listing)
    {
        SectionHeader(listing, "PLT_SectionGeneral", null, first: true);
        ToggleRow(listing, "PLT_ShowHeldToys".Translate(), ToggleTip("PLT_ShowHeldToysDesc", ShowHeldToysDefault), ref showHeldToys);
        DoAnimalChoiceRows(listing);
        childToyChance.DoRow(listing);
    }

    private void DrawCreaturesSection(Listing_Standard listing)
    {
        SectionHeader(listing, "PLT_Creatures", "PLT_CreaturesDesc");
        SummaryRow(listing, CreaturesSummary());
        ToggleRow(listing, "PLT_CreatureAnimals".Translate(), ToggleTip("PLT_CreatureAnimalsDesc", AnimalsDefault), ref animals);
        GatedToggleRow(listing, "PLT_CreatureDryads", DryadsDefault, ref dryads,
            ModContentPack.IdeologyModPackageId, ColorLibrary.Salmon);
        ToggleRow(listing, "PLT_CreatureInsectoids".Translate(), ToggleTip("PLT_CreatureInsectoidsDesc", InsectoidsDefault), ref insectoids);
        ToggleRow(listing, "PLT_CreatureMechanoids".Translate(), ToggleTip("PLT_CreatureMechanoidsDesc", MechanoidsDefault), ref mechanoids);
        GatedToggleRow(listing, "PLT_CreatureDrones", DronesDefault, ref drones,
            ModContentPack.OdysseyModPackageId, ColorLibrary.LightPurple);
        GatedToggleRow(listing, "PLT_CreatureEntities", EntitiesDefault, ref entities,
            ModContentPack.AnomalyModPackageId, AnomalyColor);
    }

    // Options that do nothing without other mods sit apart, so a player on the game alone can
    // pass over them. The tooltip's count is of the whole pool, whatever the creature rows say,
    // and tells the player whether the row does anything for them.
    private void DrawCompatibilitySection(Listing_Standard listing)
    {
        SectionHeader(listing, "PLT_Compatibility", null);
        string tooltip = "PLT_SkipUnsupportedAnimalsDesc".Translate(StateWord(SkipUnsupportedAnimalsDefault),
            ToyPool.UnstyledKinds.Count, ToyPool.AllKinds.Count).Resolve();
        ToggleRow(listing, "PLT_SkipUnsupportedAnimals".Translate(), tooltip, ref skipUnsupportedAnimals);
    }

    // Every row the pool's filter reads (ToyPool.RefreshEnabled), packed so a change shows.
    private int PoolRows() =>
        (animals ? 1 : 0) | (dryads ? 2 : 0) | (insectoids ? 4 : 0) | (mechanoids ? 8 : 0)
        | (drones ? 16 : 0) | (entities ? 32 : 0) | (skipUnsupportedAnimals ? 64 : 0);

    // What the creature rows and the unsupported-animals row amount to: how many of the game's
    // creatures a new toy can look like. With none left the roll takes the whole pool
    // (ToyPool.RandomLook), and the line says that instead.
    private static string CreaturesSummary()
    {
        int enabled = ToyPool.EnabledKinds.Count;
        int all = ToyPool.AllKinds.Count;
        return enabled > 0
            ? "PLT_CreaturesSummary".Translate(enabled, all)
            : "PLT_CreaturesSummaryNone".Translate(all);
    }

    // The header's text in the medium font, as tall as the family's headers, with the gap that
    // sets a section apart above every one but the first. The tooltip, "<tooltipKey>" under the
    // header's name, covers the text only, not the empty width after it.
    private static void SectionHeader(Listing_Standard listing, string key, string tooltipKey, bool first = false)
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
    // forced: null for a live row, false for one a missing mod or DLC locks. A locked row is
    // disabled and shows that value, never the saved one, so it cannot read as on while it is
    // not; the stored field is never written while forced. It draws its label in the greyed
    // box's colour too, since CheckboxLabeled only greys the box.
    private static void ToggleRow(Listing_Standard listing, string label, string tooltip, ref bool value, bool? forced = null)
    {
        Rect row = listing.GetRect(Tunable.RowHeight);
        row.xMin += Tunable.RowIndent;
        row.xMax -= Tunable.RowEndPad;
        Widgets.DrawHighlightIfMouseover(row);
        TooltipHandler.TipRegion(row, tooltip);
        if (forced is bool shown)
        {
            GUI.color = Widgets.InactiveColor;
            Widgets.CheckboxLabeled(row, label, ref shown, disabled: true);
        }
        else
        {
            Widgets.CheckboxLabeled(row, label, ref value);
        }
        GUI.color = Color.white;
        listing.Gap(Tunable.RowGap);
    }

    // A creature row that needs a DLC: labelled "<key>", with the requirement while it is
    // unmet, and "<key>Desc" as its tooltip.
    private static void GatedToggleRow(Listing_Standard listing, string key, bool defaultValue,
        ref bool value, string packageId, Color nameColor)
    {
        bool active = ModDetection.IsActive(packageId);
        string label = key.Translate().Resolve();
        if (!active)
            label += "PLT_RequiresSuffix".Translate(ExpansionName(packageId, nameColor)).Resolve();
        ToggleRow(listing, label, ToggleTip(key + "Desc", defaultValue), ref value, active ? null : false);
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
        const float optionIndent = 20f;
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

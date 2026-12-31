using System;
using System.Collections.Generic;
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
// Defaults. Every row names its default, once. A slider's value carries "(default)" while it
// is at it, so its tooltip says nothing more. A box and the choice row show no such mark, so
// their tooltips say "Default:" with the value, which for a box is StateWord and for the
// choice row the option's name.
//
// Order. Within a section the boxes that default to enabled come before those that default
// to disabled. Display leads, with how toys are drawn and whether their animal can be
// changed. Toy types sits above the balance rows, what holding a toy does and then what a
// toy takes to make, and the downed-or-dead section, whose defaults fewer players are
// expected to change, then the rows that need other mods, and Misc, the rows no other
// section takes, comes last.
//
// Held toy effects. Six sliders for what a held toy does to its holder
// (PlushToysSettings.Effects.cs). The rows that need nothing but the game come first, the
// Manipulation kept, the rest stat and the adult's mood, and the rows that need Biotech
// follow as one run: the child's and the baby's mood, the ages from the oldest down as the
// held sizes run, and the learning stat.
//
// Crafting. Two sliders for what a toy takes to make, its work and its textiles
// (PlushToysSettings.Crafting.cs), in the game's own numbers for them.
//
// Rows that need Biotech. Those three, and in the Display section the held sizes of a
// preteen, a child and a baby: Biotech brings every holder younger than an adult. They stay
// visible without it (Settings/CLAUDE.md rule 1), each as a greyed label with the
// requirement and no slider (LockedSliderRow): Tunable draws its own label from a plain
// string, which would strip the DLC name's colour, and the learning row has no def field
// for a slider to stand on.
//
// The row that needs Ideology. "Pastel ribbon colors at styling stations" closes the Display
// section, after the rows that need nothing but the game: the styling station is
// Ideology's. Without it the row stays visible (Settings/CLAUDE.md rule 1), greyed and
// unticked with the requirement in its label, and its stored value is left alone
// (ToggleRow's forced).
//
// The row that needs Odyssey. "Show toys on outfit stands" follows it, the DLCs in the order
// they were released: the outfit stand is Odyssey's. Without it the row is locked the same
// way.
//
// Choice row. "Allow changing a toy's animal" picks one of three and is the one row with a
// button (ChoiceRow). It leads the Display section, above the boxes. Its tooltip has a
// paragraph for each option, opening on the option's name in OptionColor.
//
// Child rows. A row that does nothing while the toggle above it is off sits under that
// toggle, ChildIndent further in, and is greyed and dead to the mouse while it is off, its
// stored value kept. A slider still shows that value (ChildSliderRow): vanilla greys a
// slider under its toggle the same way (the fixed wealth mode's in StorytellerUI, 1.7.5041
// rev1065), and BetterTradersGuild and OverlordWarcasket do in the family. A box shows
// unticked instead (ChildToggleRow), as a locked box does under Settings/CLAUDE.md's rule 2
// and as HemophageWarcasket's and BetterTradersGuild's child boxes do: a greyed tick would
// read as something still drawn. A toggle's child boxes come before its child sliders.
// Three of the rows under "Show held toys" also shape a toy on an outfit stand, which is
// drawn as a held one is: the held ribbon's box and the adults' and the children's sizes.
// They stay live while either toggle shows a toy, so no greyed row is still at work.
//
// Toy types. The categories are a grid of cells, three to a row, each with its box before its
// label as the cells of XenogermTraderStock's xenotype grid are (its XenotypeGridUI), and
// like them one click-and-paint target. A cell's label ends on how many toy types its
// category offers (ToyPool.TypesOffered), so the ticked cells add up to the summary's count.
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
// Fish follows Drones, the other category Odyssey brings, and is the one a mod can bring
// without its DLC: a fishing mod that has fish of its own where Odyssey is missing
// (ToyPool, "Fish"). With Odyssey the cell is as the three above, the mod's fish counted
// with the DLC's as a mod's animals are with Animals. Without it the cell is locked on
// Odyssey only while the game has no fish at all; where a mod has brought some it is a cell
// of the game alone, with its count and no name after it. The label never names the mod: a
// cell has no room for a second name beside the DLC's, in any language.
//
// Under the grid is the one row of the section, "Hide undiscovered entities", an ordinary
// box and not a child of the Entities cell, which a row inside the grid would break up. It
// is not drawn without Anomaly. The cells' counts and the summary say what the settings
// allow and never follow it: what it hides differs from one game to the next, and the window
// also opens with no game loaded.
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

    // How much further in than its section's rows a child row starts, as the grouped rows
    // of HemophageWarcasket's window do.
    private const float ChildIndent = 2f * Listing.DefaultIndent;

    // How far a child slider row is faded towards the window's fill while its toggle is off.
    // A quarter of white over the fill is what Widgets.InactiveColor (grey 0.37 at 0.8
    // alpha) leaves of a locked label over the same fill, so the row's label matches a
    // locked child box's beside it (ChildToggleRow).
    private const float ChildFade = 0.75f;

    // The toy type grid: cells to a row, and the space around a cell's box.
    private const int ToyTypeColumns = 3;
    private const float CellPad = 4f;

    // Anomaly's name colour (Settings/CLAUDE.md table): the pale yellow-green of its DLC icon.
    // ColorLibrary has no such colour, so it is the hue of the DLC's own badge fill,
    // ExpansionDef.primaryColor (58, 62, 41), lifted to a pale tint.
    private static readonly Color AnomalyColor = GenColor.FromHex("d6e685");

    // Biotech's name colour (Settings/CLAUDE.md table): the soft blue of its DLC icon, in
    // the nearest pastel blue ColorLibrary has.
    private static readonly Color BiotechColor = ColorLibrary.BabyBlue;

    // The Sims Traits' name colour (Settings/CLAUDE.md table).
    private static readonly Color SimsTraitsColor = ColorLibrary.LimeGreen;

    // A box's state as its tooltip's default names it, "enabled" or "disabled", in the colours
    // of the box's states: pure green for the tick, vanilla's readable red for the cross.
    private static readonly Color EnabledColor = Color.green;
    private static readonly Color DisabledColor = ColorLibrary.RedReadable;

    // An option of the choice row as its tooltip names it.
    private static readonly Color OptionColor = ColorLibrary.Cyan;

    private Vector2 scrollPosition;
    private float contentHeight;

    // The width of the list's own rect, scrollbar included, which is the window's: the
    // previews are centred in it (PreviewRow).
    private float listWidth;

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
        listWidth = outRect.width;
        float viewWidth = contentHeight > outRect.height ? outRect.width - scrollbarWidth : outRect.width;
        var viewRect = new Rect(0f, 0f, viewWidth, Mathf.Max(contentHeight, outRect.height));
        Widgets.BeginScrollView(outRect, ref scrollPosition, viewRect);
        var listing = new Listing_Standard { maxOneColumn = true };
        listing.Begin(viewRect);
        DrawDisplaySection(listing);
        DrawToyTypesSection(listing);
        DrawHoldingSection(listing);
        DrawCraftingSection(listing);
        DrawDownedOrDeadSection(listing);
        DrawCompatibilitySection(listing);
        DrawMiscSection(listing);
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

    // How toys are drawn, and whether their animal can be changed. The held ribbon, the toys
    // of carried pawns and the held sizes, one for each age of holder from the oldest down,
    // are children of "Show held toys": a hidden toy has none of them. The two boxes come
    // first, so the four sliders stay one run. The ground size
    // and the ribbon off the hand are not, since a toy on the ground is drawn whatever that
    // toggle says, and nor is the ribbon's size, which is the same for a ribbon anywhere.
    // The previews sit under every row for a held toy, the ribbon's size included, and the
    // two rows for toys not being held come after them, right under the previews' last
    // tile, which is the one that shows them: with those two above, the previews would
    // open below the window's foot. The two rows that need a DLC come last, and no tile
    // shows either: the styling station's pastels (Ideology), then the toys on outfit stands
    // (Odyssey).
    private void DrawDisplaySection(Listing_Standard listing)
    {
        bool biotech = ModDetection.IsActive(ModContentPack.BiotechModPackageId);
        bool ideology = ModDetection.IsActive(ModContentPack.IdeologyModPackageId);
        bool odyssey = ModDetection.IsActive(ModContentPack.OdysseyModPackageId);
        // What a stand's toy is drawn with as well as a held one's (the header's child rows).
        bool heldOrOnStand = showHeldToys || (odyssey && showToysOnStands);
        BeginSection(listing, "PLT_SectionDisplay", null, first: true);
        ChoiceRow(listing, "PLT_AnimalChange".Translate(), AnimalChangeTip(),
            animalChange, AnimalChangeLabel, chosen => animalChange = chosen);
        ToggleRow(listing, "PLT_ShowHeldToys".Translate(), ToggleTip("PLT_ShowHeldToysDesc", ShowHeldToysDefault), ref showHeldToys);
        ChildToggleRow(listing, "PLT_RibbonOnHeldToys".Translate(), ToggleTip("PLT_RibbonOnHeldToysDesc", RibbonOnHeldToysDefault),
            ref ribbonOnHeldToys, heldOrOnStand);
        ChildToggleRow(listing, "PLT_ShowToysOfCarriedPawns".Translate(),
            ToggleTip("PLT_ShowToysOfCarriedPawnsDesc", ShowToysOfCarriedPawnsDefault), ref showToysOfCarriedPawns, showHeldToys);
        ChildSliderRow(listing, heldToySizeAdult, heldOrOnStand);
        BiotechChildSliderRow(listing, heldToySizePreteen, "HeldToySizePreteen", biotech, showHeldToys);
        BiotechChildSliderRow(listing, heldToySizeChild, "HeldToySizeChild", biotech, heldOrOnStand);
        BiotechChildSliderRow(listing, heldToySizeBaby, "HeldToySizeBaby", biotech, showHeldToys);
        ribbonSize.DoRow(listing);
        PreviewRow(listing);
        groundToySize.DoRow(listing);
        ToggleRow(listing, "PLT_RibbonOnLooseToys".Translate(), ToggleTip("PLT_RibbonOnLooseToysDesc", RibbonOnLooseToysDefault), ref ribbonOnLooseToys);
        string pastels = "PLT_PastelRibbonColors".Translate().Resolve();
        if (!ideology)
            pastels += "PLT_RequiresSuffix".Translate(ExpansionName(ModContentPack.IdeologyModPackageId, ColorLibrary.Salmon)).Resolve();
        ToggleRow(listing, pastels, ToggleTip("PLT_PastelRibbonColorsDesc", PastelRibbonColorsDefault), ref pastelRibbonColors,
            ideology ? null : false);
        string onStands = "PLT_ShowToysOnStands".Translate().Resolve();
        if (!odyssey)
            onStands += "PLT_RequiresSuffix".Translate(ExpansionName(ModContentPack.OdysseyModPackageId, ColorLibrary.LightPurple)).Resolve();
        ToggleRow(listing, onStands, ToggleTip("PLT_ShowToysOnStandsDesc", ShowToysOnStandsDefault), ref showToysOnStands,
            odyssey ? null : false);
        EndSection(listing);
    }

    // The toy previews (HeldToyPreview), under the Display section's held rows: a row of
    // tiles centred in the window, not in the section's indented rows nor in what the
    // scrollbar leaves of the list, so the row sits on the window's centre line however
    // many tiles it has. With no colony loaded there is nothing to draw the holders with:
    // a muted line says so, and the toy that is not being held is the only tile under it.
    // Where the holders could not be built that toy is the only tile too.
    private void PreviewRow(Listing_Standard listing)
    {
        // The line ends in a gap of its own.
        if (!HeldToyPreview.InColony)
            SummaryRow(listing, "PLT_HeldToyPreviewNeedsColony".Translate());
        if (!HeldToyPreview.Prepare())
            return;
        if (HeldToyPreview.InColony)
            listing.Gap(Tunable.RowGap);
        Rect row = listing.GetRect(HeldToyPreview.TileSize);
        HeldToyPreview.Draw(new Rect(0f, row.y, listWidth, row.height));
        listing.Gap(Tunable.RowGap);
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
        // Odyssey's cell with the DLC, and without it while the game has no fish to offer
        // (the header's "Fish").
        bool fishOfOdyssey = ModDetection.IsActive(ModContentPack.OdysseyModPackageId) || !ToyPool.HasAny(ToyCategory.Fish);
        ToyTypeCell(NextCell(), "PLT_ToyTypeFish", ToyCategory.Fish, FishDefault, ref fish,
            fishOfOdyssey ? ModContentPack.OdysseyModPackageId : null, ColorLibrary.LightPurple);
        listing.Gap(Tunable.RowGap);
        // Hidden without Anomaly, where Settings/CLAUDE.md rule 1 would show a gated row
        // locked: it offers nothing a player without the DLC could want, only a change to how
        // the Entities cell's toys are handed out, and that cell is what advertises them.
        if (ModDetection.IsActive(ModContentPack.AnomalyModPackageId))
        {
            ToggleRow(listing, "PLT_HideUndiscoveredEntities".Translate(),
                ToggleTip("PLT_HideUndiscoveredEntitiesDesc", HideUndiscoveredEntitiesDefault), ref hideUndiscoveredEntities);
        }
        EndSection(listing);
    }

    // What a held toy does to its holder: the share of Manipulation kept, the two stat
    // offsets and the mood by age, the rows that need Biotech last. A row whose def field is
    // gone (another mod's patch took it out) is left out, since it would write nothing; that
    // is no gated row under Settings/CLAUDE.md. The rows that need Biotech are: without it
    // they show locked.
    private void DrawHoldingSection(Listing_Standard listing)
    {
        bool biotech = ModDetection.IsActive(ModContentPack.BiotechModPackageId);
        BeginSection(listing, "PLT_SectionHolding", "PLT_SectionHoldingDesc");
        if (ManipulationTunable)
            toyManipulation.DoRow(listing);
        if (RestTunable)
            toyRest.DoRow(listing);
        if (MoodTunable)
        {
            toyMoodAdult.DoRow(listing);
            BiotechSliderRow(listing, toyMoodChild, "ToyMoodChild", biotech);
            BiotechSliderRow(listing, toyMoodBaby, "ToyMoodBaby", biotech);
        }
        if (LearningTunable || !biotech)
            BiotechSliderRow(listing, toyLearning, "ToyLearning", biotech);
        EndSection(listing);
    }

    // A slider row that needs Biotech: the Tunable's own row with it, and without it the
    // locked row.
    private static void BiotechSliderRow(Listing_Standard listing, Tunable slider, string key, bool biotech)
    {
        if (biotech)
            slider.DoRow(listing);
        else
            LockedSliderRow(listing, key);
    }

    // The same for a slider under a toggle (ChildSliderRow): locked by Biotech it is the
    // locked row at the child rows' indent, whatever the toggle says.
    private static void BiotechChildSliderRow(Listing_Standard listing, Tunable slider, string key, bool biotech, bool live)
    {
        if (biotech)
            ChildSliderRow(listing, slider, live);
        else
            LockedSliderRow(listing, key, ChildIndent);
    }

    // What a toy takes to make (PlushToysSettings.Crafting.cs). A row whose def field is gone
    // is left out, as a held toy effect's is, and so is the section when both are.
    private void DrawCraftingSection(Listing_Standard listing)
    {
        if (!WorkTunable && !ClothTunable)
            return;
        BeginSection(listing, "PLT_SectionCrafting", "PLT_SectionCraftingDesc");
        if (WorkTunable)
            toyWork.DoRow(listing);
        if (ClothTunable)
            toyCloth.DoRow(listing);
        EndSection(listing);
    }

    // What becomes of a toy whose holder is downed or dies.
    private void DrawDownedOrDeadSection(Listing_Standard listing)
    {
        BeginSection(listing, "PLT_SectionDownedOrDead", null);
        ToggleRow(listing, "PLT_TaintOnDeath".Translate(), ToggleTip("PLT_TaintOnDeathDesc", TaintOnDeathDefault), ref taintOnDeath);
        ToggleRow(listing, "PLT_DropOnDowned".Translate(), ToggleTip("PLT_DropOnDownedDesc", DropOnDownedDefault), ref dropOnDowned);
        ToggleRow(listing, "PLT_DropOnDeath".Translate(), ToggleTip("PLT_DropOnDeathDesc", DropOnDeathDefault), ref dropOnDeath);
        EndSection(listing);
    }

    // Options the game alone never needs sit apart, so most players can pass over them: one
    // that does nothing without other mods, and the way out where the toy shaders draw
    // wrongly (ToyGraphics.PlainShaders). The first tooltip's count is of the whole pool,
    // whatever the toy type cells say, and tells the player whether the row does anything
    // for them. The second box shows in the previews above with the click, as a toy lying
    // behind the window does; the holders and the statues there follow when the window
    // closes (Apply). While the game cannot draw with a toy shader the toys are drawn
    // plain whatever the box says (ToyShaders), so the row is locked and shown ticked, with
    // the reason in its label (Settings/CLAUDE.md rules 2 and 5). The last row is for The
    // Sims Traits' Childish adults, with that mod's name closing its label as a DLC's
    // closes a toy type's.
    private void DrawCompatibilitySection(Listing_Standard listing)
    {
        BeginSection(listing, "PLT_Compatibility", null);
        string tooltip = "PLT_SkipUnsupportedAnimalsDesc".Translate(StateWord(SkipUnsupportedAnimalsDefault),
            ToyPool.UnsupportedTypes.Count, ToyPool.AllTypes.Count).Resolve();
        ToggleRow(listing, "PLT_SkipUnsupportedAnimals".Translate(), tooltip, ref skipUnsupportedAnimals);
        string plain = "PLT_PlainShaders".Translate();
        if (ToyShaders.AnyBroken)
            plain += "PLT_PlainShadersForcedSuffix".Translate();
        ToggleRow(listing, plain, ToggleTip("PLT_PlainShadersDesc", PlainShadersDefault), ref plainShaders,
            ToyShaders.AnyBroken ? true : null);
        // Hidden without The Sims Traits' Childish trait (the mod, and Biotech for the trait),
        // where Settings/CLAUDE.md rule 1 would show a gated row locked: it offers nothing a
        // player without the mod could want, only a change to what that mod's own trait
        // has an adult do with a toy.
        if (SimsTraitsCompat.HasChildishTrait)
        {
            string simsTraits = ModName(SimsTraitsCompat.PackageId, SimsTraitsColor);
            string putAway = "PLT_ChildishAdultsPutToysAway".Translate().Resolve()
                + "PLT_DlcSuffix".Translate(simsTraits).Resolve();
            string putAwayTip = "PLT_ChildishAdultsPutToysAwayDesc"
                .Translate(StateWord(ChildishAdultsPutToysAwayDefault), simsTraits).Resolve();
            ToggleRow(listing, putAway, putAwayTip, ref childishAdultsPutToysAway);
        }
        EndSection(listing);
    }

    // The rows no other section takes: how toys are handed out. The chance row needs Biotech,
    // since no child or baby is generated without it.
    private void DrawMiscSection(Listing_Standard listing)
    {
        BeginSection(listing, "PLT_SectionMisc", null);
        BiotechSliderRow(listing, childToyChance, "ChildToyChance",
            ModDetection.IsActive(ModContentPack.BiotechModPackageId));
        EndSection(listing);
    }

    // Every row the pool's filter reads (ToyPool.RefreshEnabled), packed so a change shows.
    private int PoolRows() =>
        (animals ? 1 : 0) | (dryads ? 2 : 0) | (insectoids ? 4 : 0) | (mechanoids ? 8 : 0)
        | (drones ? 16 : 0) | (entities ? 32 : 0) | (skipUnsupportedAnimals ? 64 : 0) | (fish ? 128 : 0);

    // What the toy type cells and the unsupported-animals row amount to: how many of the
    // game's toy types a new toy can be. With none left the roll takes the whole pool
    // (ToyPool.RandomLook), and the line says that instead.
    private static string ToyTypesSummary()
    {
        int enabled = ToyPool.EnabledTypes.Count;
        int all = ToyPool.AllTypes.Count;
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
    // forced: null for a live row, or the value a locked row shows whatever is stored (false
    // for one a missing DLC locks, Settings/CLAUDE.md rule 2). A locked row is drawn in
    // vanilla's inactive grey, label and box alike, and takes no click, so the stored value
    // is never written and comes back with the DLC. Its tooltip still reads.
    private static void ToggleRow(Listing_Standard listing, string label, string tooltip, ref bool value, bool? forced = null)
    {
        Rect row = listing.GetRect(Tunable.RowHeight);
        row.xMin += Tunable.RowIndent;
        row.xMax -= Tunable.RowEndPad;
        TooltipHandler.TipRegion(row, tooltip);
        if (forced is bool shown)
        {
            GUI.color = Widgets.InactiveColor;
            Widgets.CheckboxLabeled(row, label, ref shown, disabled: true);
            GUI.color = Color.white;
        }
        else
        {
            Widgets.DrawHighlightIfMouseover(row);
            Widgets.CheckboxLabeled(row, label, ref value);
        }
        listing.Gap(Tunable.RowGap);
    }

    private static string AnimalChangeLabel(AnimalChange option) => ("PLT_AnimalChange" + option).Translate();

    // The choice row's tooltip: what the row decides with its default, then a paragraph for
    // each option. Every option's name is the menu's own label, coloured and handed to the
    // translation as an argument, so the tooltip cannot name an option the menu does not and
    // translators never touch the markup.
    private static string AnimalChangeTip() =>
        "PLT_AnimalChangeDesc".Translate(OptionName(AnimalChangeDefault), OptionName(AnimalChange.Never),
            OptionName(AnimalChange.WhileUnfinished), OptionName(AnimalChange.AnyTime)).Resolve();

    private static string OptionName(AnimalChange option) => AnimalChangeLabel(option).Colorize(OptionColor);

    // A row that picks one of an enum's options, laid out as a Tunable row is: its label, and
    // at the row's end a button naming the option in force, which opens a menu of them all,
    // as the rows of vanilla's options window that pick from a list do
    // (Listing_Standard.ButtonTextLabeledPct, the autosave interval's in Dialog_Options;
    // 1.7.5041 rev1065). The button is as wide as its widest option, so it does not change
    // size with the choice. The tooltip explains the options, so it stands aside once the
    // player is choosing one: it is not shown while the mouse is on the button, nor while
    // a menu is open (WindowStack.FloatMenu, any float menu: only this row opens one here),
    // where it would cover the options it describes.
    private static void ChoiceRow<T>(Listing_Standard listing, string label, string tooltip, T value,
        Func<T, string> optionLabel, Action<T> choose) where T : struct, Enum
    {
        const float buttonPad = 16f;
        const float buttonInset = 2f;
        Rect row = listing.GetRect(Tunable.RowHeight);
        row.xMin += Tunable.RowIndent;
        row.xMax -= Tunable.RowEndPad;
        Widgets.DrawHighlightIfMouseover(row);

        T[] options = Enum.GetValues<T>();
        float buttonWidth = 0f;
        foreach (T option in options)
            buttonWidth = Mathf.Max(buttonWidth, Text.CalcSize(optionLabel(option)).x);
        buttonWidth += 2f * buttonPad;
        var button = new Rect(row.xMax - buttonWidth, row.y + buttonInset, buttonWidth, row.height - 2f * buttonInset);
        if (!Mouse.IsOver(button) && Find.WindowStack.FloatMenu == null)
            TooltipHandler.TipRegion(row, tooltip);

        TextAnchor anchor = Text.Anchor;
        Text.Anchor = TextAnchor.MiddleLeft;
        Widgets.Label(new Rect(row.x, row.y, button.x - row.x, row.height), label);
        Text.Anchor = anchor;
        if (Widgets.ButtonText(button, optionLabel(value)))
        {
            var menu = new List<FloatMenuOption>();
            foreach (T option in options)
            {
                T chosen = option;
                menu.Add(new FloatMenuOption(optionLabel(option), () => choose(chosen)));
            }
            Find.WindowStack.Add(new FloatMenu(menu));
        }
        listing.Gap(Tunable.RowGap);
    }

    // A checkbox row under the toggle that decides whether it does anything (live), its label
    // and its highlight ChildIndent further in, the box where every row's is. While the
    // toggle is off the row is drawn unticked in vanilla's inactive grey, label and box
    // alike, and takes no click (Widgets.CheckboxLabeled skips its button when disabled,
    // 1.7.5041 rev1065), so the stored value is never written and shows again with the
    // toggle. Its tooltip still reads.
    private static void ChildToggleRow(Listing_Standard listing, string label, string tooltip, ref bool value, bool live)
    {
        Rect row = listing.GetRect(Tunable.RowHeight);
        row.xMin += Tunable.RowIndent + ChildIndent;
        row.xMax -= Tunable.RowEndPad;
        TooltipHandler.TipRegion(row, tooltip);
        if (live)
        {
            Widgets.DrawHighlightIfMouseover(row);
            Widgets.CheckboxLabeled(row, label, ref value);
        }
        else
        {
            bool shown = false;
            GUI.color = Widgets.InactiveColor;
            Widgets.CheckboxLabeled(row, label, ref shown, disabled: true);
            GUI.color = Color.white;
        }
        listing.Gap(Tunable.RowGap);
    }

    // A slider row under the toggle that decides whether it does anything (live). Its
    // Tunable carries the indent (Tunable.Indent, ChildIndent). While the toggle is off the
    // row is drawn as it stands, stored value and tooltip included, and then faded towards
    // the window's fill, and a press on it is used up before the slider sees it: a slider
    // only starts a drag on a press of its own (Widgets.HorizontalSlider, 1.7.5041
    // rev1065), so the stored value cannot move and comes back as it was with the toggle.
    // The fade is drawn over the row because nothing set before it reaches the slider:
    // HorizontalSlider puts GUI.color back to white for its handle, and on 1.7 GUI.enabled
    // dims text alone (GUI.Dimmed in UnityStubs). Tunable.cs is the family's shared file and
    // has no disabled row of its own.
    private static void ChildSliderRow(Listing_Standard listing, Tunable slider, bool live)
    {
        // Where DoRow is about to lay the row out: GetRect of no height reads the cursor.
        Rect row = listing.GetRect(0f);
        row.height = Tunable.RowHeight;
        row.xMin += Tunable.RowIndent;
        row.xMax -= Tunable.RowEndPad;
        if (!live && Event.current.type == EventType.MouseDown && Mouse.IsOver(row))
            Event.current.Use();
        slider.DoRow(listing);
        if (!live && Event.current.type == EventType.Repaint)
        {
            Color fill = Widgets.WindowBGFillColor;
            Widgets.DrawBoxSolid(row, new Color(fill.r, fill.g, fill.b, ChildFade));
        }
    }

    // A slider row that missing Biotech locks, laid out as a Tunable row is but for the
    // slider and the value, which it has none of: its label with the requirement, in
    // vanilla's inactive grey, and its tooltip, both built here from the row's key since
    // Tunable builds them only inside its own row. The DLC's name keeps its colour, since on
    // 1.7 a colour tag replaces the draw colour. indent is a child row's (Tunable.Indent).
    private static void LockedSliderRow(Listing_Standard listing, string key, float indent = 0f)
    {
        string label = ("PLT_" + key).Translate().Resolve()
            + "PLT_RequiresSuffix".Translate(ExpansionName(ModContentPack.BiotechModPackageId, BiotechColor)).Resolve();
        string tooltip = ("PLT_" + key + "Desc").Translate();
        Rect row = listing.GetRect(Tunable.RowHeight);
        row.xMin += Tunable.RowIndent + indent;
        row.xMax -= Tunable.RowEndPad;
        TooltipHandler.TipRegion(row, tooltip);
        TextAnchor anchor = Text.Anchor;
        Text.Anchor = TextAnchor.MiddleLeft;
        GUI.color = Widgets.InactiveColor;
        Widgets.Label(row, label);
        GUI.color = Color.white;
        Text.Anchor = anchor;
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
            label += "PLT_CountSuffix".Translate(ToyPool.TypesOffered(category)).Resolve();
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

    // An active mod's name as its About file has it, coloured, or the package id's last
    // segment when the mod is not active.
    private static string ModName(string packageId, Color color)
    {
        string name = ModLister.GetActiveModWithIdentifier(packageId, ignorePostfix: true)?.Name
            ?? packageId.Substring(packageId.LastIndexOf('.') + 1).CapitalizeFirst();
        return name.Colorize(color);
    }
}

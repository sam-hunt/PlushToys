using System;
using RimWorld;
using UnityEngine;
using Verse;

namespace PlushToys;

// The settings window (Design.md section 12), following Settings/CLAUDE.md.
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
public partial class PlushToysSettings
{
    private const float SectionGap = 12f;

    // Anomaly's name colour (Settings/CLAUDE.md table): the pale yellow-green of its DLC icon.
    // ColorLibrary has no such colour, so it is the hue of the DLC's own badge fill,
    // ExpansionDef.primaryColor (58, 62, 41), lifted to a pale tint.
    private static readonly Color AnomalyColor = GenColor.FromHex("d6e685");
    private const float Indent = 24f;

    public void ResetToDefaults()
    {
        showHeldToys = true;
        animalChoice = AnimalChoice.Editable;
        childToyChance = DefaultChildToyChance;
        animals = true;
        dryads = true;
        insectoids = false;
        mechanoids = false;
        drones = false;
        entities = false;
        skipUnsupportedAnimals = true;
    }

    public void DoWindowContents(Rect inRect)
    {
        const float buttonHeight = 30f;
        const float buttonWidth = 200f;

        Listing_Standard listing = new Listing_Standard();
        listing.Begin(new Rect(inRect.x, inRect.y, inRect.width, inRect.height - buttonHeight - 10f));

        ToggleRow(listing, "PLT_ShowHeldToys".Translate(), "PLT_ShowHeldToysDesc".Translate(), ref showHeldToys);

        listing.Gap(SectionGap);
        ChoiceRow(listing, "PLT_AnimalChoice".Translate(), "PLT_AnimalChoiceDesc".Translate(), ref animalChoice,
            (AnimalChoice.Editable, "PLT_ChoiceEditable".Translate(), "PLT_ChoiceEditableDesc".Translate()),
            (AnimalChoice.Random, "PLT_ChoiceRandom".Translate(), "PLT_ChoiceRandomDesc".Translate()));

        listing.Gap(SectionGap);
        PercentSliderRow(listing, "PLT_ChildToyChance", "PLT_ChildToyChanceDesc", ref childToyChance);

        SectionHeader(listing, "PLT_Creatures".Translate(), "PLT_CreaturesDesc".Translate());

        ToggleRow(listing, "PLT_CreatureAnimals".Translate(), "PLT_CreatureAnimalsDesc".Translate(), ref animals);
        GatedToggleRow(listing, "PLT_CreatureDryads", "PLT_CreatureDryadsDesc", ref dryads,
            ModContentPack.IdeologyModPackageId, ColorLibrary.Salmon);
        ToggleRow(listing, "PLT_CreatureInsectoids".Translate(), "PLT_CreatureInsectoidsDesc".Translate(), ref insectoids);
        ToggleRow(listing, "PLT_CreatureMechanoids".Translate(), "PLT_CreatureMechanoidsDesc".Translate(), ref mechanoids);
        GatedToggleRow(listing, "PLT_CreatureDrones", "PLT_CreatureDronesDesc", ref drones,
            ModContentPack.OdysseyModPackageId, ColorLibrary.LightPurple);
        GatedToggleRow(listing, "PLT_CreatureEntities", "PLT_CreatureEntitiesDesc", ref entities,
            ModContentPack.AnomalyModPackageId, AnomalyColor);

        // Options that do nothing without other mods sit apart, so a player on the game
        // alone can pass over them. The tooltip's count is of the whole pool, whatever the
        // creature rows say, and tells the player whether the row does anything for them.
        SectionHeader(listing, "PLT_Compatibility".Translate());
        ToggleRow(listing, "PLT_SkipUnsupportedAnimals".Translate(),
            "PLT_SkipUnsupportedAnimalsDesc".Translate(ToyPool.UnstyledKinds.Count, ToyPool.AllKinds.Count),
            ref skipUnsupportedAnimals);

        listing.End();

        if (Widgets.ButtonText(new Rect(inRect.x, inRect.yMax - buttonHeight, buttonWidth, buttonHeight),
                "RestoreToDefaultSettings".Translate()))
            ResetToDefaults();
    }

    // A section's title in the larger font, with a gap above it.
    private static void SectionHeader(Listing_Standard listing, string label, string tooltip = null)
    {
        listing.Gap(SectionGap);
        Text.Font = GameFont.Medium;
        Rect header = listing.GetRect(Text.LineHeight);
        Widgets.Label(header, label);
        if (tooltip != null)
            TooltipHandler.TipRegion(header, tooltip);
        Text.Font = GameFont.Small;
        listing.Gap(4f);
    }

    // forced: null for a live row, false for one a missing mod or DLC locks. The stored field is
    // never written while forced.
    private static void ToggleRow(Listing_Standard listing, string label, string tooltip, ref bool value, bool? forced = null)
    {
        Rect row = listing.GetRect(Text.LineHeight);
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
    }

    // A slider from 0% to 100% in 5% steps; the label carries the current value as {0}.
    private static void PercentSliderRow(Listing_Standard listing, string labelKey, string tooltipKey, ref float value)
    {
        Rect row = listing.GetRect(Text.LineHeight);
        Widgets.DrawHighlightIfMouseover(row);
        TooltipHandler.TipRegion(row, tooltipKey.Translate());
        Rect labelRect = row.LeftPart(0.6f);
        Rect sliderRect = row.RightPart(0.4f);
        Widgets.Label(labelRect, labelKey.Translate(value.ToStringPercent()));
        // The slider's own rect sits a little inside the row so it centres on the label's line.
        value = Widgets.HorizontalSlider(sliderRect.ContractedBy(0f, 2f), value, 0f, 1f, roundTo: 0.05f);
    }

    private static void GatedToggleRow(Listing_Standard listing, string labelKey, string tooltipKey,
        ref bool value, string packageId, Color? nameColor)
    {
        bool active = ModDetection.IsActive(packageId);
        // Resolve() keeps the colour tags; the implicit string conversion would strip them.
        string label = labelKey.Translate().Resolve();
        if (!active)
            label += "PLT_RequiresSuffix".Translate(ExpansionName(packageId, nameColor)).Resolve();
        ToggleRow(listing, label, tooltipKey.Translate(), ref value, active ? null : false);
    }

    // A label, then one radio row per option, indented.
    private static void ChoiceRow<T>(Listing_Standard listing, string label, string tooltip, ref T value,
        params (T option, string label, string tooltip)[] options) where T : struct, Enum
    {
        Rect row = listing.GetRect(Text.LineHeight);
        Widgets.Label(row, label);
        TooltipHandler.TipRegion(row, tooltip);
        foreach (var (option, optionLabel, optionTooltip) in options)
        {
            if (listing.RadioButton(optionLabel, value.Equals(option), Indent, optionTooltip))
                value = option;
        }
    }

    // The DLC's localized name from its ExpansionDef, coloured, or the package id's last segment
    // when no ExpansionDef matches.
    private static string ExpansionName(string packageId, Color? color)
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
        return color is Color c ? name.Colorize(c) : name;
    }
}

# Mod settings window rules

Family-wide rules for every settings row, settled by the maintainer. Code that draws a settings
window follows them; a deviation needs the maintainer's sign-off and a comment saying why.

## Rows gated on another mod or DLC

1. **Never hide a gated row that offers content.** A setting whose mod or DLC is missing stays
   visible, disabled, with the requirement in its label, so players can see what the integration
   would offer. The test is whether a player without the mod would learn of something they could
   want. Three kinds of row fail it and hide with their gate instead, each with a comment at the hide
   site naming this exception: a row that only tunes a compat shim for that mod's own content (a
   pose fix for a retexture), a row derived from data that is absent (a per-def row, or a
   trader row whose precondition no loaded def meets, which no single mod name could label), and a
   row that only changes how gated content behaves, where the row, cell or header that switches
   that content on is itself shown locked for the same mod or DLC (Plush Toys' "Hide undiscovered
   entities" under its locked Entities cell). Two modifiers of the same content do not excuse each
   other, and this third kind covers a missing mod or DLC only, never a row's own parent toggle,
   whose child rows stay greyed. Def
   rows an optional mod or DLC owns go under a grouped header that carries the requirement for
   them (Grouped def rows below).
2. **A locked row shows a forced value, never the saved one.** A row a missing mod or DLC locks
   shows unticked; a row another setting holds on shows ticked. Either way the stored field is
   left untouched, so the player's choice comes back once the row unlocks. A greyed box showing a
   saved "on" reads as if the integration were running.
3. **Grey the whole row.** `Widgets.CheckboxLabeled(disabled: true)` greys only the box; draw the
   label in `Widgets.InactiveColor` too (vanilla's disabled-box colour), and reset `GUI.color`
   after.
4. **Name a requirement only while it is unmet.** No "(requires X)" in a label or tooltip while
   X is active.
5. **One suffix, the highest blocker first.** A missing mod or DLC outranks "(requires restart)";
   a row shows only the first that applies. A setting another setting overrides says so
   ("(included by ...)") in place of the restart suffix.
6. **Colour mod and DLC names** in settings text, passing mentions included. The colour is the
   maintainer's choice per name, recorded in the table below; ask about a name not listed, don't
   pick. Pass the coloured name in as a Keyed argument so translators never touch the markup, and
   phrase the English around the placeholder rather than inflecting it ("the EMP pulser from
   {0}", never "{0}'s EMP pulser"), since an injected name cannot take a possessive in most
   languages.

Detect the mod as the root CLAUDE.md says (`ModDetection.IsActive`, never `ModsConfig.IsActive`).

## Mod and DLC colours

Settled per name. Add a line when the maintainer colours a new name.

| Name | Colour | Notes |
|---|---|---|
| Core (the base game, as a group header) | none (default text colour) | Not an optional integration. LightBrown was tried; with the DLC and mod colours beside it the window read as too many colours. |
| Royalty | `ColorLibrary.Gold` | Hand-picked over the badge fill in its `ExpansionDef.primaryColor`, (179, 179, 125), which reads dull. |
| Odyssey | `ColorLibrary.LightPurple` | Its `primaryColor` is white, so it is hand-picked (ToxinWarcasket's precedent). |
| Vanilla Textures Expanded | `ColorLibrary.LightOrange` | No colour identity of its own; warm orange was the pick. |
| Vanilla Factions Expanded - Pirates | `ColorLibrary.Rose` | Muted red, a first cut. |
| Vanilla Races Expanded - Waster | `ColorLibrary.LightGreen` | ToxinWarcasket. |
| Unique Melee Weapons (the mod itself, as a group header) | none (default text colour) | Same reason as Core; the preview art's yellow was tried and dropped. |
| Ideology | `ColorLibrary.Salmon` | A readable red-orange over its badge fill, (179, 125, 125), which is too muted for text. First used by Unique Weapons Unbound. |
| Vanilla Skills Expanded | `ColorLibrary.Yellow` | The yellow of its preview art. Unique Weapons Unbound. |
| Anomaly | `GenColor.FromHex("d6e685")` | The pale yellow-green of its DLC icon. `ColorLibrary` has none, so it is the hue of the badge fill, (58, 62, 41), lifted to a pale tint. First used by Plush Toys. |
| Biotech | `ColorLibrary.BabyBlue` | The soft blue of its DLC icon. Its badge fill, (125, 179, 179), is too muted for text, and `ColorLibrary` has no soft or pastel blue by name, so it is the palest blue there that still reads as blue. First used by Plush Toys. |
| The Sims Traits | `ColorLibrary.LimeGreen` | Lime green, the maintainer's pick. First used by Plush Toys. |

A DLC's localized name does
come from its ExpansionDef, which Core ships whether or not the DLC is owned, but look it up by
comparing `linkedMod` case-insensitively: `ModLister.GetExpansionWithIdentifier` compares exactly,
and `linkedMod` is `Ludeon.RimWorld.Royalty` while `ModContentPack.RoyaltyModPackageId` is
lowercase, so the vanilla lookup silently returns null for every DLC.

## Grouped def rows

A section whose rows come from defs (one checkbox per weapon, per trait, per xenotype) cannot
label a row for a def that is not loaded. Group the rows an optional mod or DLC owns under a
header for that mod, labelled with the mod's bare coloured name (the section header above already
says what the rows are, so no "X weapons"), drawn as a tri-state checkbox derived from its members
(on when every member is enabled, off when none, partial otherwise, as XenogermTraderStock's
category rows do). Indent in two steps: the header one step under the section, the member rows
one step further, so the groups read as sub-blocks. The header is never separate state: a click
writes every member. While the mod is missing the header has no members, so it shows off, which
is rule 2's forced value for free; draw it disabled and greyed with a "(not active)" suffix (the
label already names the requirement, so rule 1's "(requires X)" would repeat X), and nothing
beneath it. `Widgets.CheckboxMulti` has no disabled parameter, so the header draws its own label
and box and skips the click handling when locked. The group membership is a static table of
defNames in C#, keyed by packageId (the defs cannot say which load root shipped them, and the
table must exist with the mod absent); it is one more place package ids must agree.

Member rows pass `paintable: true` to `Widgets.CheckboxLabeled` (vanilla's click-and-drag
painting, the Animals tab's behaviour: a drag sets every paintable row it crosses to the first
row's new value until the button is released). The header is not paintable: a drag crossing it
on the way down a list would otherwise switch the whole group, including rows the drag never
reached. A def row's tooltip leads with the def itself (label, description, and for a trait the
same effect and stat lines its info-card block shows) before the setting's own explanation, so
the player can judge what they are switching off; build it lazily through a `Func<string>`
`TipSignal` rather than rendering every row's text every frame.

The reference implementation is UniqueMeleeWeapons (`Source/1.6/Core/ModIntegrations.cs` for the
table and the name/colour/active lookups, `Core/Settings/Settings_Weapons.cs` and
`Settings_Traits.cs` for the sections, the group header helper in the frame file).

## Engine traps

- **`TaggedString` to `string` strips colour.** The implicit conversion is
  `RawText.StripTags()`, and `string + TaggedString` is a `TaggedString`, so both
  `string s = "Key".Translate(name.Colorize(c));` and `label += "Key".Translate();` lose every
  `<color>` tag. Call `.Resolve()` on the `TaggedString`, or `Colorize` a plain string last.
- **On 1.7 a colour tag replaces the draw colour**, it does not tint it (Waylith's
  `TextLayout`), so a coloured name inside a greyed label stays at full brightness.

## Model

```csharp
// forced: null for a live row; false for one a missing mod or DLC locks; true for one another
// setting holds on. The stored field is never written while forced.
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
        Widgets.CheckboxLabeled(row, label, ref value);
    GUI.color = Color.white;
}

// A gated row: the requirement outranks the restart suffix, and locks the row off.
bool active = ModDetection.IsActive("some.mod.id");
string label = "MyMod_Feature".Translate();
label += active ? "MyMod_RequiresRestartSuffix".Translate() : "MyMod_RequiresSomeModSuffix".Translate();
ToggleRow(listing, label, "MyMod_FeatureDesc".Translate(), ref feature, active ? null : false);
```

The reference implementation is `~/dev/ToxinWarcasket/Source/1.6/Settings/ToxinWarcasketSettings.cs`
(its toxin vacuum row combines all three states).

# Plush Toys design: patches, settings, art and build order

Part of the [Plush Toys design](../Design.md), which explains the status markers and maps
every section number to its file. Section numbers run across the whole design, so a
reference to "section N" may point into another file.

## 11. Harmony patches

| Target | Kind | Purpose |
|---|---|---|
| `JobGiver_OptimizeApparel.ApparelScoreGain` | postfix | only children auto-pickup |
| `Pawn_ApparelTracker.Notify_LostBodyPart` | prefix | drop the toy when the last hand is lost |
| `ApparelUtility.HasPartsToWear` | postfix | a hand inside an artificial arm holds a toy (section 3.2) |
| `Pawn.DropAndForbidEverything` | postfix | drop the toy when its holder dies or is downed, each under its setting (section 3.3) |
| `BabyPlayUtility.GetRoomPlayGainFactors` | postfix | toy near a baby boosts play (Biotech, section 7) |
| `Precept_Relic.GenerateRelic` | postfix | venerated animal for relics (Ideology) |
| `StaticConstructorOnStartupUtility.CallAll` | postfix | rebuild the pool per play-data load |
| `CompStatue.CreateSnapshotOfPawn_HookForMods` | postfix | a statue remembers the held toy's look and nickname (Odyssey) |
| `CompStatue.InitFakePawn_HookForMods` | postfix | the statue's rebuilt toy gets them (Odyssey) |
| `CompStatue.GenerateImageDescription` | postfix | the statue's description names the toy (Odyssey, section 3.4) |
| `PawnApparelGenerator.GenerateStartingApparelFor` | postfix | generated children may hold a toy |
| `RenameUIUtility.DrawRenameButton(Rect, IRenameable)` | prefix | the inspect pane's rename button opens the toy's rename window |
| `Widgets.ColorSelector` | prefix | the styling station's colour row shows the toy with its ribbon in the picked colour, and offers it the pastels (Ideology, section 4.8) |
| `GenRecipe.PostProcessProduct` | prefix | a toy finished at a bench takes the animal and ribbon colour of its unfinished toy, before the method's own craft letter names it (section 8) |
| `BillUtility.MakeNewBill` | postfix | the toy's recipe makes our bill, which can name the animal (section 8) |
| `Building_OutfitStand.DrawAt` | postfix | a toy on an outfit stand is drawn where a holder of the stand's size would hold it (Odyssey, section 5) |

Patch from `ModInit`'s static constructor, each class in its own try/catch (template pattern).

## 12. Settings

Follow `Source/1.7/Settings/CLAUDE.md` (gated rows stay visible and disabled, forced values,
coloured DLC names).

| Setting | Type | Default |
|---|---|---|
| Display: Allow changing a toy's animal (section 8) | Never, While unfinished or Any time | While unfinished |
| Display: Show held toys | toggle | on |
| Display: Ribbons on held toys, under Show held toys (section 4.8) | toggle | on |
| Display: Show toys held by carried people, under Show held toys (section 5) | toggle | on |
| Display: Size of toys held by adults, under Show held toys (section 5) | 20% to 80% in 5% steps | 50% |
| Display: Size of toys held by preteens, under Show held toys (Biotech, section 5) | 20% to 80% in 5% steps | 60% |
| Display: Size of toys held by children, under Show held toys (Biotech, section 5) | 20% to 80% in 5% steps | 60% |
| Display: Size of toys held by babies, under Show held toys (Biotech, section 5) | 20% to 80% in 5% steps | 55% |
| Display: Size of ribbons (section 4.8) | 30% to 60% in 5% steps | 40% |
| Display: the toy previews (below) | | |
| Display: Size of toys not being held (section 4.4) | 0.5 to 1.5 cells in 0.05 steps | 0.9 cells |
| Display: Ribbons on toys not being held (section 4.8) | toggle | on |
| Display: Pastel ribbon colors at styling stations (Ideology, section 4.8) | toggle | on |
| Display: Show toys on outfit stands (Odyssey, section 5) | toggle | on |
| Animals | toggle | on |
| Insectoids | toggle | off |
| Mechanoids | toggle | off |
| Dryads (Ideology) | toggle | on |
| Entities (Anomaly) | toggle | off |
| Drones (Odyssey) | toggle | off |
| Fish (Odyssey, or a fishing mod; section 4.1) | toggle | on |
| Hide undiscovered entities, under the grid (Anomaly, not shown without it; section 4.1) | toggle | on |
| Held toy effects: Manipulation while holding a toy (section 6) | 50% to 110% in 5% steps | 70% |
| Held toy effects: Rest rate bonus (section 7) | -10% to 25% in 1% steps | 5% |
| Held toy effects: Mood of adults holding a toy (section 7) | -5 to +10 in steps of 1 | +2 |
| Held toy effects: Mood of children holding a toy (Biotech, section 7) | -5 to +10 in steps of 1 | +5 |
| Held toy effects: Mood of babies holding a toy (Biotech, section 7) | -5 to +10 in steps of 1 | +4 |
| Held toy effects: Learning rate bonus (Biotech, section 7) | -10% to 30% in 5% steps | 5% |
| Crafting: Work to make a toy (section 10) | 10 to 200 in steps of 5 | 100 |
| Crafting: Textiles to make a toy (section 10) | 5 to 150 in steps of 5 | 50 |
| Downed or dead holders: Taint toys on death (section 3.3) | toggle | on |
| Downed or dead holders: Drop toys when downed (section 3.3) | toggle | off |
| Downed or dead holders: Drop toys on death (section 3.3) | toggle | off |
| Compatibility: Skip unsupported modded animals (section 4.6) | toggle | on |
| Compatibility: Use plain shaders (section 4.6) | toggle | off |
| Compatibility: Childish adults put toys away (The Sims Traits, section 2) | toggle | on |
| Misc: Children arriving with a toy | 0% to 100% in 5% steps | 25% |

Display changes must dirty the render tree of every pawn holding a toy and the toy graphic
caches. Category changes and the unsupported-animals toggle re-filter the pool; existing toys
keep their animal. The window also has the family's "Restore to default settings" button.
Options that do nothing without other mods go under the Compatibility heading, below the
category rows, and so does the plain shaders toggle, which is a way out most players never
need. That toggle swaps each toy's face for its plain one and is the one setting that
redraws statues. While the mod has found a toy shader broken (section 4.6) the toys are
plain whatever the box says, so its row is locked and shown ticked, with "(toy shaders
failed to load)" closing its label; the stored choice is left as it was. The Sims Traits'
row is shown only while that mod's Childish trait is in the game, with the mod's name in
lime green closing its label: it offers nothing to a player without the mod, only a change
to what that mod's trait has an adult do with a toy (`Source/1.7/Settings/CLAUDE.md`
rule 1's first exception).

"Allow changing a toy's animal" is the window's one row that picks from a list: its label,
and at the row's end a button naming the option in force that opens a menu of the three, as
vanilla's options window lays out its own such rows (the autosave interval's). Its tooltip
says what the row decides, with its default, and then what each option does, a paragraph
each that opens on the option's name in cyan, the menu's own label. The tooltip is not shown
while the mouse is on the button or the menu is open, where it would cover the options.

**Effect settings (Decided 2026-12-23, asked for by the maintainer; the stat and
Manipulation ranges and steps are Proposed, the mood range is the maintainer's).** Six
sliders under "Held toy effects", below Toy types, tune what a held toy does to its holder: the
mood for adults, children and babies (section 7, item 1), the two stat offsets (item 2)
and the Manipulation factor (section 6). A seventh, for the mental break threshold, went
with its offset (section 7, **Changed**). Every row is in the units the game shows the
player: mood points, the stats' percentages, the share of Manipulation. Each row's default
is the shipped number and each range reaches a little past zero onto the other side, so a
player can also make a toy a distraction or a burden. Every row is written onto its def
field, whose XML value is the default, and all apply when the window closes, with no
restart. The mood rows are at normal quality, which the section header's tooltip says
once for the three; quality does not move the stat rows (section 7, item 2, **Changed**). The children's and babies' mood rows and the learning row
need Biotech: without it each is a greyed label ending "(requires Biotech)", with no slider.
The rows that need nothing but the game come first (Manipulation, rest, the adults' mood),
and the three that need Biotech follow as one run.
Biotech's name is soft blue (`ColorLibrary.BabyBlue`, the maintainer's pick, after its DLC
icon).

**Crafting settings (Decided 2026-12-24, the maintainer approved building them; the ranges
and steps are Proposed).** Two sliders under "Crafting", below "Held toy effects", set what a
toy takes to make (section 10): the work, 10 to 200 in steps of 5 and 100 by default, and the
textiles, 5 to 150 in steps of 5 and 50 by default: a count of cloth on the def's cost list,
which the recipe takes in any textiles. Both are in the units the game shows the
player. The work is shown as the game writes a work amount, a sixtieth of the `WorkToMake`
stat, the number on the toy's info card and its bill, and stored as the stat (600 to 12000 in
steps of 300). The count is never zero, because an empty cost list would switch the game's
market value calculation to another path. Each row's default is read off the def, and the
player's value is written onto the loaded defs at startup and when the window closes, with no
restart. The work is one write, the toy def's `WorkToMake`, which the recipe reads on every
call. The count is two, the def's `costList` count and the base count of the recipe's
textile ingredient, which the game copied when it generated the recipe. The toy's market value follows
both, toys already made included, since the game works it out from the cost list and the work
on every call (at the defaults, 50 cloth at 1.5 and 6000 work at 0.0036 make 96.6), whatever
textiles went into a toy. An unfinished toy keeps the work left and the textiles it was
started with. The section header's tooltip tells the player that a toy that takes more work
or more textiles is also worth more.
`PlushToysSettings.Crafting.cs` holds the engine facts in its header.

**Size settings (Decided 2026-12-20; the ranges and the 5% and 0.05 steps are Proposed).**
Five sliders size a toy, four for a toy in a hand (section 5), one per age of holder, and
one for a toy anywhere else in the world (section 4.4). **Changed** the same day: they were
first built as one held slider and one ground slider, each a scale from 50% to 150% of the
size the mod gave the toy. Now each is in the unit its size is drawn in. A held row is the share of the
holder's body mesh that the typical toy's longer side takes, 20% to 80%: adults 50%,
preteens 60%, children 60%, babies 55% by default (the first cut pinned 35% for every age). **Changed** 2026-12-21: each default
was ten points lower until the maintainer picked these by eye from the previews.
The holder's developmental stage picks the row, a teenager counting as an adult. **Changed**
2026-12-21: a preteen, a child past its race's first child life stage (the game's preteen,
ages 9 to 12 for a human), has a row of its own instead of counting as a child. The game
draws a preteen with a child's body mesh, head size and body art but sets the head higher on
the body, since the head offset scales with the square root of the life stage's body size
factor (0.35 for a child, 0.58 for a preteen), so the same toy sits on more visible body
(section 5). The ground row is the quad's side in
cells, 0.5 to 1.5, 0.9 by default, the size every toy face is built at. The rows are in the
order adults, preteens, children, babies. None touches the toy's face, so the fit, the outline and
every icon are the same at any setting, and none moves another's size. The outline is a
share of the toy, so a toy set larger has a heavier line. A toy on an outfit stand is drawn
as a held one is, with the held ribbon's box and the adults' or the children's size, so
those three rows stay live while "Show toys on outfit stands" shows one, whatever "Show held
toys" says; that toggle is the Display section's last row, locked without Odyssey as the
pastels' row is without Ideology. The held rows do nothing while
"Show held toys" is off, so each is a child row of that toggle: it sits under it, further
in, and while the toggle is off it is greyed and takes no input, its stored value shown and
kept. Vanilla greys a slider under its toggle the same way (the fixed wealth mode's in
`StorytellerUI`), and so do BetterTradersGuild and OverlordWarcasket. "Size of toys not being
held" is a plain row, since a toy on the ground is drawn whatever that toggle says. "Ribbons
on held toys" (section 4.8) is a child row of the same toggle for the same reason, above the
sizes: a toggle's child boxes come before its child sliders, so the four sliders stay one
run. "Show toys held by carried people" (section 5) is the second such box, under the
ribbon's. A box cannot show its
stored value greyed without reading as still in effect, so while the toggle is off it
shows unticked, as the family's locked boxes do, and the stored value comes back with the
toggle.
"Size of ribbons" (section 4.8, **Changed** 2026-12-23: the ribbon's size was a constant)
is a sixth slider, the side of the bow's quad as a share of a typical toy's, 30% to 60%,
40% by default. It is one plain row under the held sizes, just above the previews, for a
ribbon anywhere, in the hand, on the ground and in the mod's icons, and it moves no toy's
size.
The preteens', children's and babies' held rows need Biotech, which brings those ages:
without it each is a greyed label ending "(requires Biotech)", with no slider, as the effect
rows that need it are.
A statue's toy keeps each held row's default share and its ribbon the ribbon row's, as it
keeps its toy and its ribbon whatever the display toggles say. The pool's test for an unsupported animal (section 4.6)
stays at the mod's own sizes, so a size setting never changes which animals new toys can be.

**Held toy previews (Decided 2026-12-20; the preteen tile and the order Decided 2026-12-21;
their place in the section Decided 2026-12-23).**
Under the rows for held toys and the ribbon's size the Display section has a row of small
tiles, centred in the window and drawn straight
onto it with no frame or background, that show pawns holding a husky toy with a lavender
ribbon, drawn as the map draws pawns, so a player can see what the sliders above do to the
hard body types. **Changed** 2026-12-23: the tiles closed the section, under every row of
it, and with those rows the section filled the window exactly. The row for the ribbon's
size made it a row taller, so the tiles opened cut off at the window's foot. Now the two
rows the tiles do not show, "Size of toys not being held" and "Ribbons on toys not being
held", come after them, and the tiles open in view with every row for a held toy above them. The holders are redrawn when the Show held toys toggle, the ribbon box, the
ribbon's size or a held size slider changes. Left to right, youngest first, they are a baby in a wooden crib, a child
in a synthread kid romper, a preteen in the same romper, and an old adult of the thin body
type in grey hair, a synthread button-down shirt and synthread pants (a grandparent who
might be retired and given a toy instead of a work schedule), all facing south. The baby,
child and preteen need Biotech, so without it the old adult is the only holder.
**Changed** 2026-12-23: a last tile, after the old adult, shows the same husky toy not
being held, since two rows of the section ("Size of toys not being held" and "Ribbons on
toys not being held") and the ribbon's size change a toy the holders do not show. Those
two rows sit right under it. It is drawn at the tiles' scale and at that size setting,
upright, with the lavender ribbon while the ribbon row is ticked, where a toy lying in a
standing holder's cell would be; it follows its rows as they move and stays when "Show
held toys" is off. Nothing clips it, so at 1.5 cells the empty corners of its quad reach
past its tile. The row is centred on the window however many tiles it has.
**Changed** 2026-12-21: the first cut put the child, the old adult and
the baby in that order, with the old adult in the middle, and drew each tile in a frame. The holders exist only while a colony is loaded,
since pawns cannot be built or drawn with no game loaded, and from the main menu a muted
line stands in their place, over the toy that is not being held, which is no pawn and is
the only tile there. Their header comment in `HeldToyPreview.cs` holds the engine
facts.

**Changed:** the window is laid out as the warcasket family's settings windows are. The rows
sit under seven headers (Display, Toy types, Held toy effects, Crafting, Downed or dead
holders, Compatibility, Misc) in a list that scrolls, each row names its default (a slider beside its value while it is at it,
a box and the choice row in the tooltip), the chance slider is the family's shared
`Tunable` row with its value beside it, and a line under Toy types counts the toy types the
cells leave for new toys. The first cut was a plain list of rows with headers over the last
two groups only, and wrote the chance into the slider's label.

**Changed:** the category toggles are a grid of cells, three to a row, each with its box
before its label, as the xenotype grid of the sibling mod XenogermTraderStock lays out its
cells. A click anywhere on a cell flips it and a drag paints the state across cells. Each
label ends with a parenthesized count of the toy types the category offers to the pool (the
kinds of it that the unsupported-animals toggle leaves a look of, so the ticked cells add up
to the count in the line under the header). The categories of the game alone come first,
then those a DLC brings in the order the DLCs were released, and each of those closes its
label on the DLC's coloured name: bare after the count while the DLC is active ("Entities
(14) (Anomaly)"), and as "(requires Anomaly)" in place of the count while it is missing and
the cell is locked. Player text says "toy types", not creatures, because mechanoids and
drones are not creatures. Rows sit 24 px in from their header, and the options under Animal
choice a further 24. The earlier layout put the categories under a "Toy animals" header, one
full-width row each with the box at the row's end, and sat 12 px in.

**Changed (2027-01-01, decided by the maintainer): a seventh cell, Fish** (section 4.1), on by
default and saved as `fish`. It follows Drones, the other category Odyssey brings, and stands
alone on a third row. A fishing mod can bring fish without the DLC, so its label goes three
ways:

- With Odyssey it is "Fish (32) (Odyssey)", a mod's fish counted with the DLC's, as a mod's
  animals are counted under Animals.
- Without Odyssey and with no fish in the game it is locked, "Fish (requires Odyssey)".
- Without Odyssey and with a mod's fish it is an ordinary cell of the game alone, "Fish (25)",
  with no name after the count.

The label never names the mod. A cell has about 235 px for its label: "Fish (32) (Odyssey)"
takes about 125 and "Fish (requires Odyssey)" about 151, but a label that names Vanilla
Fishing Expanded takes about 230 with the mod alone and from 290 to over 370 with both
names, the longest in German, French and Russian, which even the tiny font does not fit.
The widths are worked out from a screenshot of the window, not measured in game.

- **Rejected:** naming both sources in the label, which does not fit, and letting the lone
  cell run into the two empty columns of its row. It would fit there, but only while the
  number of categories stays at seven.

**Decided 2026-12-27:** "Hide undiscovered entities" (section 4.1) is an ordinary row under
the grid, not a child of the Entities cell, which a row inside the grid would break up. It
is not drawn without Anomaly, where a gated row is otherwise shown locked: it offers a
player without the DLC nothing to want, only a change to how the Entities cell's toys are
handed out, and that cell, locked and visible, is what tells them the toys exist
(`Source/1.7/Settings/CLAUDE.md`, rule 1).

## 13. Art and text needed

- The def's picture (**Changed**; the first cut had a teddy bear made by script as a
  placeholder): a white silhouette of a thrumbo in a black outline with a lavender bow, the
  bow at 60% of a typical toy. It is the def icon (bill list, filters, relic precept), what
  a blank toy is drawn with, and `About/ModIcon.png`.
  - A silhouette, so that the icon does not read as the one animal a toy can be, and so
    that it holds at the 24 to 32 pixels it is mostly seen at.
  - The shape is traced from Core's thrumbo. Art that ships in the mod is never drawn from
    a DLC's art: that would hand a DLC's content to players who do not own it.
  - It is the def's `graphicData`, not a `uiIconPath`: with one set, `Widgets.GetIconFor`
    shows that icon for every toy in place of its animal (section 4.4).
- The ribbon (section 4.8): one texture, a white or grey body in a pure black outline,
  centred on its canvas and symmetric. The commissioned one is in, its outer outline
  thickened (section 4.8).
- No gizmo icons (**Changed**): Choose animal draws the toy itself and Rename uses vanilla's
  own icon. The first cut shipped a texture for Choose animal.
- Learning desire icon for Toy play (**Changed**; it was cut from the placeholder): the bow
  alone, untinted. The learning need row draws it at 20 pixels beside vanilla's icons, which
  are white glyphs in a black outline, and a toy with its bow is a smudge at that size.
- Interaction symbol for showing off (**Changed**; it was cut from the placeholder): the
  def's picture, scaled to stay inside the speech bubble. The game draws a symbol on a
  square 0.64 of the bubble's quad, and the bubble's inside is an ellipse within it, so art
  in the square's corners crosses the bubble's outline. A symbol made per show-off from the
  toy really held is specified in `Docs/Specs/DynamicShowOffBubble.md`, not built.
- Preview image (not made yet, `TODOs.md`) and Workshop text.
- Mod-shipped textures are re-resolved through getters, never held in plain statics.
- Player-facing text follows `l10n/languages/English.md`.

## 14. Build order

1. The def with a placeholder generic texture, the layer def, craftable at the spot and benches,
   wearable by a baby, a child and an adult. Check the boot log, the gear tab and Force wear.
2. In-hand render node, drawing the generic texture. This is the one part with no vanilla
   precedent, so it comes before anything is built on it. Check all facings, baby, child and
   adult, a bed (single and double), a bedroll, a crib, a carried baby, swimming, portrait,
   zoomed out, a drawn weapon, and that a child holding a toy is still a non-combatant.
3. Per-instance graphic and icons, random roll, save and load. Check ground, hand, gear tab,
   trade.
4. Manipulation hediff, the auto-pickup patch and the lost-hand patch.
5. Mood thought and stat offsets.
6. Settings, picker window, rename.
7. Biotech: Toy play, baby play (later removed, section 7), room boost.
8. Relic patch and interaction. The bonded and venerated thought and the slept-with memory
   were built in this step too and later removed (section 7).

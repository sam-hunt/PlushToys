# Plush Toys: design

**This is the first-cut design, amended since.** It was written before and during the build as
the record of what was decided and why, and everything in it is coded: all of section 14 and
every item marked Proposed. It is not a specification of the current build:

- **Where this design and the code disagree, the code is right.** Per-item values and
  decompile-verified call paths live in the header comment of the file they describe
  (`CLAUDE.md`, "Where documentation lives") and are kept current there. This design is updated
  when a decision changes, not when a value is tuned.
- **It describes the current state, and git holds the history.** When a decision changes, its
  text is rewritten to say what is true now, with no note of what it replaced. The **Changed**
  markers and the "Since the first cut" list below predate this rule and take no new entries.
- Any part may have drifted from the code; check the file header.
- Section 15 lists what the visual probe showed.

## Status markers

| Marker | Meaning |
|---|---|
| **Decided** | Made by the maintainer, on 2026-12-13 unless the text says otherwise. |
| **Proposed** | The lead's recommendation. Built, and still open to change. |
| **Changed** | Decided differently after the first cut. The text gives the current state and says what it replaced. No longer added. |
| **Rejected** | Considered and dropped, with the reason. |
| **Verify** | Can only be settled in a running game. Everything else was read from the decompile. |

## Sections

Section numbers run across all the files and are identifiers: code and def comments cite them
("Design.md section 3.3"). Never renumber a section; add a new subsection instead.

| Section | File |
|---|---|
| 1. Concept | this file |
| 2. Naming and project setup | this file |
| 3. The toy item (why apparel, the slot, the def, per-toy state, who holds it, weapons, world presence) | [Design/Item.md](Design/Item.md) |
| 4. Appearance (the pool, building the graphic, pose, icons, name, the toy shader, size, the ribbon) | [Design/Appearance.md](Design/Appearance.md) |
| 5. Drawing the toy in the hand | [Design/Rendering.md](Design/Rendering.md) |
| 6. The cost: one hand | [Design/Effects.md](Design/Effects.md) |
| 7. Benefits | [Design/Effects.md](Design/Effects.md) |
| 8. Choosing the animal (and the rejected memorial toys) | [Design/Appearance.md](Design/Appearance.md) |
| 9. Relics | [Design/Item.md](Design/Item.md) |
| 10. Crafting | [Design/Item.md](Design/Item.md) |
| 11. Harmony patches | [Design/Integration.md](Design/Integration.md) |
| 12. Settings | [Design/Integration.md](Design/Integration.md) |
| 13. Art and text needed | [Design/Integration.md](Design/Integration.md) |
| 14. Build order | [Design/Integration.md](Design/Integration.md) |
| 15. Verification in game | [Design/Verification.md](Design/Verification.md) |

What the design deliberately left out is in `TODOs.md`.

## Since the first cut

- **A toy is tainted by its holder's death, and a tainted toy is drawn rotten** wherever it
  is drawn, as vanilla draws tainted apparel (sections 3.3 and 4.4, Changed). The first cut
  switched the tainted flag off and had no rotten look.
- **A corpse keeps its toy down to the skeleton** (section 5, Changed). The first cut drew no
  toy on a dessicated corpse.
- **Three settings say what becomes of a toy whose holder is downed or dies** (section 3.3):
  dropped when downed, dropped on death, both off by default, and tainted by a death, on by
  default. The first cut had no such choice.
- **A toy on the ground is drawn on a quad of 0.9 of a cell, 1.5 times its size in an
  adult's hand, and at 0.8 of that where it shares its cell** (section 4.4, Changed). The first
  cut drew it at 0.6 of a cell everywhere, about the size it has in a hand.
- **The toy shader** that evens out line weight (section 4.6) was added. The first cut drew
  every toy with its animal's own material.
- **The toy is held closer to the body, tilted, and not drawn facing north**, and facing west
  the animal faces west with the holder (section 5, Changed). The first cut held it further
  out and upright, drew it behind a north-facing body, and drew it facing east for both side
  views.
- **A dropped toy is forbidden only when its holder is hostile to the player** (sections 3.3
  and 3.4, Changed). It was forbidden for every holder but the player's own.
- **A toy is always drawn from the animal's side** (section 4.3, Changed). The first cut had a
  "Toy pose" setting with a Front option.
- **A setting skips animals the toy shader cannot restyle** (sections 4.6 and 12), on by
  default, under a Compatibility heading of its own. The first cut drew every animal's toy,
  faint or not.
- **The toy's gizmos show on the toy alone, and Choose animal draws the toy as its icon**
  (sections 8 and 13, Changed). The first cut also put both gizmos on a selected holder's bar
  and shipped an icon texture for Choose animal.
- **A toy is made with a nickname from its animal's namer and renamed from the inspect pane's
  header button**, in a window modeled on vanilla's for a colony animal (sections 4.5 and 11,
  Changed). The first cut made toys unnamed and renamed them from a gizmo.
- **The toy is not drawn in full hands**: while the holder carries something or vanilla draws
  the holder's weapon (section 5, Changed). The first cut drew the toy beside both.
- **A setting can hide the toy of a holder that is being carried** (sections 5 and 12,
  Changed): a carried baby, a downed pawn in a rescuer's arms and a hauled corpse keep their
  toys unless "Show toys held by carried people", on by default, is switched off. The first
  cut always drew them.
- **The unfinished toy is its own def, with art of its own** (section 10, Changed). The
  first cut borrowed Core's unfinished mask, a cut piece of cloth that is named a mask in the
  stockpile filter.
- **A kind offers every distinct look it has, from any life stage, and new toys roll them**
  (section 4.1, Changed). The first cut used the youngest life stage alone, so an elk toy
  never had antlers. With it came a third toy shader, for `CutoutSkin` (section 4.6), which
  the grown pig's art needs.
- **A settings change keeps the toy faces and their materials** (sections 4.6 and 5,
  Changed). The first cut dropped and destroyed them whenever the settings window closed,
  and redrew every statue on a map so that none drew with a dead material.
- **Inhumanized empties a shown-toy memory**, through a `MayRequire` list item on the def,
  the one such item in the main tree (sections 2 and 7, Changed). The first cut left it to
  the interaction worker alone, which stops a new memory and not one already held.
- **The picker shows one cell per look in a single grid** (section 8, Changed). The first
  cut had one cell per kind and a strip of variants under the grid.
- **The toy's art in the rename window opens the picker** (section 4.5, Changed). The first
  cut kept the two windows apart and left the link for later. The art is highlighted under
  the mouse only, where vanilla's own such icon keeps its highlight.
- **The picker is about the size of the styling station's window, with larger cells**
  (section 8, Changed). The first cut was a small window of small cells.
- **In god mode the Choose animal gizmo shows with animal changes switched off and the
  picker offers the whole pool** (section 8).
- **Whether a toy's animal can be changed is a toggle** (sections 8 and 12, Changed). The
  first cut made it a choice of two, Editable or Random.
- **The picker's cells, the rename window's art and the Choose animal gizmo are drawn with
  the toy shader** (section 4.6, Changed), so they carry the outline the toy has in the
  world. The first cut restyled world draws alone.
- **Toys are sized by their animal's body, not its texture** (section 4.7, Changed). The
  first cut drew every texture at one size, so an animal whose art is small in its texture
  made a small toy.
- **The rim the toy shader adds is black, and a toy's edge is blended** (section 4.6,
  Changed). The first cut drew a dark grey rim and cut the toy out at half opacity in the
  world, which left the outline ragged.
- **The outline a toy is given is measured from its art** (section 4.6, Changed). The first
  cut took it from the def's draw size, which left the same texture with two outlines at
  two draw sizes and small animals untouched, thin or heavy.
- **A toy's body is centred in its quad** (section 4.7, Changed), by the toy shaders. The
  first cut drew every texture about its own middle, so a thrumbo toy sat high in the hand
  and a revenant toy low.
- **A toy's animal is chosen while the toy is unfinished** (sections 8, 10 and 12, Changed).
  The unfinished toy rolls the animal when the crafter starts it, shows it, carries the
  Choose animal gizmo and hands the animal to the finished toy, and the setting is a choice
  of Never, While unfinished (the default) or Any time. The first cut rolled the animal when
  the toy was finished and had a toggle, on by default, for a gizmo on finished toys.
- **A toy's bill can name its animal** (section 8, Changed), in the bill's Details window.
  The first cut decided against a choice on the bill.
- **A toy takes 6000 work and 50 cloth** (section 10, Changed). The first cut had 2500 and 35.
- **Settings set what a toy takes to make** (sections 10 and 12, Changed): two sliders under
  "Crafting", the work, 100 by default as the game shows it, and the textiles, 50 by default.
  The first cut fixed both in XML.
- **A toy can be made from any textile but human leather** (section 10, Changed): cloth,
  leathers, wools and whatever a mod adds to the game's Textiles category, mixed freely. A
  new bill takes cloth alone until the player ticks another textile in its Details window,
  and the toy still has no stuff, so it looks, is named and is worth the same whatever went
  in. The first cut took cloth only.
- **Every toy has a ribbon in a colour of its own, and a dye colours the ribbon** (section
  4.8). The first cut had none: a dyed toy looked unchanged, and the styling station showed
  the def's stand-in icon for a toy.
- **Settings size a toy, in a hand by the age of its holder and on the ground** (sections
  4.4, 5 and 12, Changed). Four sliders (adults, preteens, children, babies) set the share of
  the holder's body that a toy's longer side takes, 50%, 60%, 60% and 55% by default, and a
  fifth the size on the ground in cells, 0.9 by default. The first cut had no size setting and
  held every toy at 35% of its holder's body, whatever the holder's age.
- **A setting sizes the ribbon** (sections 4.8 and 12, Changed): "Size of ribbons", the
  bow's side as a share of a typical toy's, 30% to 60% and 40% by default, for a ribbon in
  the hand, on the ground and in the mod's icons alike. The ribbon was a fixed 0.367 of a
  typical toy, tuned on the placeholder bow and about a tenth smaller than that once the
  commissioned bow, which fills less of its canvas, replaced it.
- **The styling station offers a toy's ribbon the pastels** (sections 4.8, 11 and 12,
  Changed): the five colours a new toy rolls are added to the toy's row on the apparel
  colour tab, after the station's own, behind the Display toggle "Pastel ribbon colors at
  styling stations", on by default and locked without Ideology. The station's colours have
  no pastel among them, so a toy dyed once could not be dyed back.
- **Settings tune what holding a toy does** (sections 6, 7 and 12, Changed): six sliders
  under "Held toy effects" for the mood of adults, children and babies, the rest and learning
  offsets and the share of Manipulation kept, each defaulting to the shipped number and
  reaching a little onto the opposite side. The first cut fixed them all in XML.
- **The settings window is laid out as the warcasket family's are** (section 12, Changed):
  headed sections in a scrolling list, a default named on every row, the family's slider row
  and a line counting the toy types new toys can be, over a three-per-row grid of
  category cells (box before the label, a count of toy types on each). The first cut was a
  plain list, and its categories were full-width rows under a "Toy animals" header.
- **The settings window's Display section has previews of held toys** (section 12, Changed:
  they closed the section until the two rows for toys not being held moved under them).
  A baby, a child, a preteen and an old adult are drawn as the map draws pawns, holding a toy, and follow
  the held-toy rows above them. They need a loaded colony, and the main menu shows a note in
  their place. A last tile shows the toy not being held, for the two rows under the
  previews, and needs no colony. The first cut had no previews, so the effect of a size setting on a hard body
  type had to be tried in a colony.
- **Undiscovered entities are kept out of new toys and out of the picker** (sections 4.1, 8
  and 12): an Anomaly entity the entity codex has not recorded as discovered is in no roll
  and not in the picker, behind the setting "Hide undiscovered entities", on by default and shown only
  with Anomaly. The first cut offered every entity, met or not, once Entities was ticked.
- **A kind drawn in parts makes a toy of the whole animal** (sections 4.1, 4.2 and 4.6,
  Changed). Seven Anomaly kinds draw a head, spikes, tentacles or a shell on render nodes of
  their own, and their toys borrow the race's icon, as the game's own icons do. A modded kind
  drawn in parts with no such icon falls under the setting that skips unsupported animals.
  A modded kind is also told as drawn in parts by a part its mod draws in code, on a node
  that names no texture.
  The first cut borrowed the body art of every kind, so a revenant toy had no head.
- **A pawn whose arms are artificial can hold a toy** (section 3.2, Changed). The game
  counts the hand under a bionic, archotech or prosthetic arm as missing, so in the first
  cut a pawn with both arms replaced could not hold one and dropped it when the second arm
  went in.
- **A named toy is labelled "Name, plush toy" and its inspect string names its animal**
  (section 4.5, Changed). The first cut labelled it "Name (deer plush toy)", which put two
  pairs of parentheses in a title with quality and ran too long for the inspect pane.
- **Combat Extended is supported** (sections 2, 3.2 and 5). Under its armour maths the toy
  is soft armour, so it is still worn by hits to the hand, and it is not drawn while a
  shield is. The first cut named no other mod.
- **Toddlers is supported** (sections 2, 3.3 and 3.5). It takes the Baby stage off the wear
  filter of any apparel a child can wear, the toy included, so with it a baby or a toddler
  could not hold a toy; the toy's filter is now put back whenever Toddlers rewrites it. The
  first cut named no other mod.
- **The def's picture, the mod icon and the two activity icons are drawn art** (section 13,
  Changed): a white thrumbo silhouette with a lavender bow for the def, the mod icon and
  the show-off symbol, and the bow alone for toy play. The first cut had a teddy bear made
  by script in each place and no mod icon. A blank toy, which is drawn with the def's
  picture, gets no ribbon of its own over the one in that art (section 4.8).
- **Simple Baby Carry is supported** (sections 2 and 5). It draws a baby in its carry
  itself, which put the baby's toy over the baby at the baby's size, and it keeps that baby
  out of what the game says the carrier carries, which left the carrier's own toy drawn
  beside it. A baby in its carry is now drawn with no toy, and a carrier with the baby in
  bare arms has none drawn either; in a sling the carrier keeps its toy. The first cut
  named no other mod.
- **The Vanilla Expanded Framework is supported** (sections 2 and 5). Its shields are drawn
  over the wearer's lower body, where the toy is, by the framework's copy of the game's rule
  for a weapon and whether a weapon is held or not; the toy is not drawn while such a shield
  is. The first cut named no other mod.
- **The show-off log says "plush toy"** (section 7, Changed 2026-12-24): it names neither
  the animal nor the toy. The first cut named the animal, and a later change the nickname
  too; both were built, and cost a game component and two patches on the play log for one
  line of it.
- **A statue's toy is drawn with the toy shader** (sections 4.6, 4.7 and 5, Changed), so it
  has the outline and the centred body of the toy it was carved from, in the statue's
  colour. The first cut drew it as plain stone under vanilla's cutout, thin-lined and where
  its texture has it. With it a settings change redraws every statue on a map.
- **A statue keeps its toy's nickname, and its description names the toy** (section 3.4,
  Changed): "The statue holds a husky plush toy named Bella in one hand." The first cut
  dropped the nickname, and no text of a statue mentioned the toy.
- **What a toy gives was trimmed** (section 7, Changed), after a review of the benefits
  taken together. The thought for a bonded or venerated animal, the slept-with memory and
  the mental break threshold offset are gone, which leaves one mood thought and two stat
  offsets. Learning is +5% while holding and +15% more during toy play, where the first
  cut had +10% while holding. Toy play with a baby no longer also takes the boost of a toy
  near the baby.
- **Bulk goods traders stock toys outright, at every tech tier** (section 3.7, Changed). The
  first cut had the two exotic goods traders stock them.
- **A child at toy play moves** (section 7, Changed). It potters from spot to spot in the
  room, and at each stop it turns to a side the toy shows from and hops or sways. The first
  cut had it stand at one spot for the whole play, facing whichever way it had walked in,
  and a child that had come in heading north had no toy drawn.
- **Play with a baby using the toy is gone** (section 7, Rejected 2026-12-24). It was
  vanilla's static play with a faster fill and nothing to tell it by. A toy held by a baby
  or lying near it still makes any play with the baby 10% better.
- **Toy play is drawn to a toy box** (section 7, Decided 2026-12-24). A child plays beside
  a toy box when it can reach one, its own bedroom's first, learns 10% faster there, and
  lays toys on the floor round it as it goes. The first cut left the toy box to babies, as
  vanilla does.
- **A toy's quality no longer scales its stat offsets** (section 7, Changed). The rest and
  learning offsets are the same for a toy of any quality. The first cut multiplied them by
  the quality factor through a part added to both stats. Quality still scales the mood and
  the toy play bonus.
- **A toy shader the game cannot draw with is found at startup, and a setting draws every
  toy without the toy shaders** (sections 4.6 and 12; the check Proposed, the setting
  Decided 2026-12-24). The first cut left a failed compile under Verify, and its code
  tested a flag the game never clears for a `ShaderDef`'s shader, so a broken toy shader
  would have drawn its toys as magenta blocks. The mod now asks the engine on every load
  whether each toy shader is registered, was read and compiles, and draws every toy
  without them while one fails; "Use plain shaders", under Compatibility and off by
  default, is the player's way out for what that does not catch, the one setting that
  redraws statues, and the row that shows a failure, ticked and locked.
- **A toy on an outfit stand is drawn** (sections 5 and 11, Decided 2026-12-27), where a
  person of the stand's size would hold it, level with the middle of the mannequin's
  torso, under the held toy's rules: hidden on a stand facing
  north and on a stand that holds a weapon. The first cut drew nothing: a stand draws worn graphics, and the toy has none.
  - **"Show toys on outfit stands" hides it (sections 5 and 12, Changed 2026-12-30, by the
    maintainer).** As first built the stand followed "Show held toys". A stand is there to
    show what is on it, and a player who hides toys in hands may still want one shown
    there, so the stand has a toggle of its own, on by default, and "Show held toys"
    no longer reaches it.
- **The picker has an info card button after the selected look's name** (section 8, Decided
  2026-12-27), for the card of the animal's race. A race still hidden from the player has
  none, except in god mode.
- **A toy's info card names its animal** (section 4.5, Decided 2026-12-27), in a row that
  links to the animal's own card. The first cut named the animal in the label and the
  inspect string alone, neither of which shows it for a named toy in a hand.
- **The Sims Traits is supported** (sections 2, 7 and 12, Decided 2026-12-27). An adult with
  its Childish trait gets a child's mood from holding a toy, and takes the toy it fetched
  for toy play back to storage afterwards unless a setting has it keep the toy. The first
  cut picked the mood by developmental stage alone, so that adult had the adult's, though
  the trait already has it play with a toy as a child does, and it kept the toy it had
  fetched as a child does.
- **A toy can be of a fish** (sections 2, 3.4, 4.1, 4.2, 4.5, 8 and 12, Decided 2027-01-01):
  a seventh toy type category, on by default, of the catchable fish of Odyssey and of fishing
  mods, which the game has as items. The first cut's pool was pawn kinds alone.
- **A fish toy is drawn level** (sections 4.2, 4.3 and 4.7, Changed 2027-01-01): the game's
  fish and Vanilla Fishing Expanded's are all drawn on one diagonal, so the toy shaders turn
  a fish's art 25 degrees. The first cut of the fish drew the picture as it is, nose down.

## Engine facts

All engine facts were read from a decompile of RimWorld **1.7.5028 rev893** (`Assembly-CSharp.dll`)
and the game's own XML. Paths like `Verse/Pawn.cs` are relative to that decompile. A greppable copy
lives outside the repo at `~/.cache/rw-decompile/1.7.5028/` (regenerate with
`ilspycmd -p -o <dir> "$RIMWORLD_PATH/Assembly-CSharp.dll"`). Never copy decompiled source or game
XML into this repo.

## 1. Concept

A craftable plush toy whose look is borrowed at runtime from a real animal in the game, including
modded animals. A pawn of any age holds it in one hand. It is drawn in the hand even when the pawn
is not drafted. Holding it gives mood, learning, play and social benefits, strongest for children
and babies, at the cost of reduced manipulation. It is meant for children and for adults without
jobs; it must never be the best choice for every pawn.

Positioning: deeper, wider (every animal, dynamically) and more polished than existing plush mods.
"Plushies" (decorative buildings) and "My Little RimPony" are not considered comparable.

Closest prior art: **Thrumbo Plushie** (`Arquebus.ThrumboPlushie`, Steam Workshop `2972704114`,
supports 1.4 to 1.6), read from the local Workshop copy after our own numbers were set. It is
XML only, one def:

- A blunt melee weapon in the primary slot (`BaseMeleeWeapon_Blunt`, a 0.01 power "bash" tool,
  weapon tag `NonCombat`). It therefore replaces the pawn's weapon and, on 1.7's code, marks a
  child holder as a combatant (section 3.1). Our apparel route avoids both.
- Its only effect is `LearningRateFactor` +0.2 while equipped (Biotech).
- 40 fabric or leather (stuff based), 3200 work, `ComplexClothing` research, crafting spot and
  both tailoring benches, quality.
- One fixed thrumbo texture; drawn only when a weapon would be.

## 2. Naming and project setup

| Item | Value |
|---|---|
| Mod name | Plush Toys |
| packageId and Harmony id | `shunter.plushtoys` |
| Root namespace | `PlushToys` |
| Def and Keyed prefix | `PLT_` |
| Log prefix | `[Plush Toys]` |
| Target | RimWorld 1.7 only, net10.0 |

- The repo is scaffolded from `~/dev/RimworldModTemplate`; follow `CLAUDE.md` and
  `Source/1.7/Settings/CLAUDE.md`. `~/dev/MindTheBump` is the closest finished 1.7-only sibling.
- Harmony is required (see section 11).
- **Soft DLC dependencies (Decided).** Biotech, Ideology, Anomaly and Odyssey content is optional.
  Gated defs and their DefInjected files go in compat load roots (`1.7/Mods/<Name>/` with
  `IfModActive` in `LoadFolders.xml`), never `MayRequire` in the main tree. A main-tree def must
  not name a DLC def either (a Biotech `StatDef` in `statBases` is a cross-reference error
  without Biotech); such values are added by a patch in the compat root.
  - **One exception (Changed):** a `MayRequire` list item that names a DLC def where vanilla's
    own defs carry the same item. `PLT_ShownToy` lists Anomaly's Inhumanized among its
    `nullifyingHediffs`, as Core's social memories do (section 7). A list item is not a def,
    so it has no DefInjected entry to gate. The first cut allowed none.
- **Combat Extended (Decided 2026-12-21).** Supported through a compat load root of its own
  (`1.7/Mods/Combat Extended/`), gated as the DLC roots are, and with no reference to its
  assembly: the def side is a patch (section 3.2) and the code tells a shield by its class
  name (section 5). Nothing in the main tree names a CE def or class. A toy does not count
  as a full hand for CE's one-handed weapon rule, which stops a pawn with a shield from
  firing a two-handed weapon: weapons are not blocked (section 3.6), and the manipulation
  cost already weighs on CE's reload speed, aiming delay, accuracy and melee.
  `Scripts/visual-probe.py --extra-mod CETeam.CombatExtended` is the test bed.
- **Vanilla Expanded Framework (`OskarPotocki.VanillaFactionsExpanded.Core`; Decided
  2026-12-23).** Supported from code alone
  (`Source/1.7/Compat/VanillaExpandedFrameworkCompat.cs`, which has the facts as read from
  its assembly and source), with no load root, no reference to its assembly and no patch on
  it. The one change is to drawing and is in section 5: a shield of the framework's class is
  a full hand while it is drawn. Everything else already works: a shield and a toy share no
  layer, the framework counts hands from body parts alone, so a toy stops no shield being
  used (as it stops no weapon, section 3.6), and its patches on worn apparel and render
  nodes do not reach the toy. The animals its node classes draw are in section 4.1. The
  framework ships no shield def; Vanilla Armour Expanded, VFE Classical and VFE Medieval 2
  do. `Scripts/visual-probe.py --extra-mod OskarPotocki.VanillaFactionsExpanded.Core
  --extra-mod VanillaExpanded.VARME` is the test bed: Vanilla Armour Expanded is defs and
  art alone, and its riot shield is the probe's.
  - The framework's verb drawing (its second assembly, `MVCF.dll`) needs no rule. It draws a
    verb's picture on the pawn outside the render tree; in every mod found that is a turret
    or a drone placed by the def's own offsets (a shoulder, the back), not in a hand, and
    the toy stays drawn. One mode, `drawAsEquipment`, would put the picture where a carried
    weapon goes with no weapon held, over the toy facing south. No mod found sets it, among
    the installed mods and in a search of public repositories, so it has no rule; one that
    does would want the full-hand treatment of section 5.
- **Toddlers (`cyanobot.toddlers`; Proposed 2026-12-22).** Supported from code alone
  (`Source/1.7/Compat/ToddlersCompat.cs`, which has the facts as read from its assembly), with
  no load root and no reference to its assembly. The break and its fix are in section 3.3
  (the stage filter); who gives a baby or a toddler a toy is in section 3.5. Everything else
  already works: a toddler is the Baby stage with a baby's body, so the baby size setting,
  the baby mood stage and the play boost all apply to it, and the toy's node hangs off the tree
  root, which Toddlers' crawl and wobble animations turn. A toddler's own play gets the
  held toy's room bonus (section 7, item 8), since Toddlers reads the same room factor.
  `Scripts/visual-probe.py --extra-mod cyanobot.toddlers` is the test bed.
  - **Rejected: Toddlers' own list of apparel a baby may wear** (`WearableByBaby`, which an
    XML patch from a compat root could add the toy to). Its "No Babywear" setting takes Baby
    off the listed defs too. That setting is about clothes, and a toy is not clothing.
  - **Rejected (2026-12-23, by the maintainer): a toddler's play activity with its own
    toy**, beside Toddlers' floor drawing, sky dreaming and toy box (`Toddlers.ToddlerPlayDef`).
    The support stays minimal. The def could come from a load root, but gating it on a toy
    in hand needs a subclass of its `ToddlerPlayGiver`, so a reference to its assembly. The
    room bonus above is what a held toy gives a toddler's own play.
  - A toddler can throw its toy down: Toddlers' "remove clothes" mental state picks among
    everything worn. Left alone, as in character.
- **Simple Baby Carry (`b4ttl3m3ds.simplebabycarry`; Decided 2026-12-23).** Supported from
  code alone (`Source/1.7/Compat/SimpleBabyCarryCompat.cs`, which has the facts as read from
  its assembly), with no load root, no reference to its assembly and no patch on it. Both
  changes are to drawing and are in section 5: a baby in its carry has no toy drawn, and a
  baby in bare arms is a full hand for the carrier. Everything else already works: a sling
  and a toy share no layer, and a baby keeps its toy through a pickup, a hand-over and its
  pod. `Scripts/visual-probe.py --extra-mod b4ttl3m3ds.simplebabycarry` is the test bed.
  - A play of the toy's own for a baby (section 7, item 4, since removed) was offered to a
    carrier but was not among the play jobs the mod names by defName for its care after a
    play (the carer keeping the baby, a feed chained on, the walk back to a baby that was
    put down to play with another). A new one would meet the same list.
  - Putting on a toy has a carrier set its baby down and take it up again, as the mod has
    it do for any apparel. Left alone.
- **The Sims Traits (`Goji.TheSimsTraits`; Decided 2026-12-27, by the maintainer).**
  Supported from code alone (`Source/1.7/Compat/SimsTraitsCompat.cs`, which has the facts
  as read from its source), with no load root, no reference to its assembly and no patch on
  it. Two things change, both for an adult with its Childish trait. The mood is in
  section 7, item 1: it takes the child's stage of the holding thought. The other is
  below: it puts its toy away after toy play. The trait is looked up by name and
  nothing in the XML names it, so there is no def and no def text to gate.
  Everything else already works: the trait gives an adult the Learning need in place of
  recreation and lets it do a child's learning activities, toy play among them.
  `Scripts/visual-probe.py --extra-mod Goji.TheSimsTraits` is the test bed.
  - **A Childish adult puts its toy away after toy play (Decided 2026-12-27, by the
    maintainer).** Toy play fetches a toy from storage for whoever plays. A child keeps
    it, trading chores for it; a Childish adult would keep it too, at the Manipulation
    cost for all its work, and under the default apparel policy nothing takes it off
    again. So when its toy play ends it takes the toy off and carries
    it back to storage, by the job vanilla gives a pawn for apparel its policy no longer
    allows; with no storage for it the toy is left at its feet. A toy the player had it
    wear is kept, which is the way to have one Childish adult hold a toy all day, and
    the child's mood then lasts as long as the toy is held. "Childish adults put toys
    away" (section 12), on by default, turns it off for all of them. A play cut short
    by force (a draft, a player's order, a job the play resumes after) leaves the toy in
    hand until the next play.
  - A Childish adult does not pick up a toy unasked, as a child does (section 3.5). Toy
    play fetches one for it. Left alone.
  - **Rejected (2026-12-27, by the maintainer): a mood from Vanilla Traits Expanded's
    animal traits** (`VTE_AnimalLover`, `VTE_AnimalHater`, `VTE_CatPerson`,
    `VTE_DogPerson`). That mod gives a cat person or a dog person no mood for a live animal,
    only a bond chance, from two fixed lists of def names that no other mod's cats and dogs
    are on; its animal lover and animal hater react to bonded animals and to nuzzles, never
    to an animal's likeness. Each would need thought text of its own, and a mood by the
    toy's animal is the bonus section 7 took out (item 5).
- **Vanilla Fishing Expanded (`VanillaExpanded.VCEF`; Decided 2027-01-01).** Supported from
  code alone, with no load root, no reference to its assembly and no patch on it: its fish are
  toy types (section 4.1), found by thing category, the game's `Fish` with Odyssey and the
  mod's own `VCEF_RawFishCategory` without it.
- Without Biotech every pawn is the Adult stage, so the toy is an adult comfort item with the mood
  thought, the stat offsets and the manipulation cost only.

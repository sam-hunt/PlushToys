# Plush Toys: design

**This is the design of the mod as it stands: what was decided and why.** Everything in it is
coded, all of section 14 and every item marked Proposed. It is not a specification of the
build:

- **Where this design and the code disagree, the code is right.** Per-item values and
  decompile-verified call paths live in the header comment of the file they describe
  (`CLAUDE.md`, "Where documentation lives") and are kept current there. This design is updated
  when a decision changes, not when a value is tuned.
- **It describes the current state, and git holds the history.** When a decision changes, its
  text is rewritten to say what is true now, with no note of what it replaced. An alternative
  worth knowing about is kept as Rejected, with the reason.
- Any part may have drifted from the code; check the file header.
- Section 15 lists what the visual probe showed.

## Status markers

| Marker | Meaning |
|---|---|
| **Decided** | Made by the maintainer, on 2026-12-13 unless the text says otherwise. |
| **Proposed** | The lead's recommendation. Built, and still open to change. |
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
  - **One exception:** a `MayRequire` list item that names a DLC def where vanilla's own defs
    carry the same item. `PLT_ShownToy` lists Anomaly's Inhumanized among its
    `nullifyingHediffs`, as Core's social memories do (section 7). A list item is not a def,
    so it has no DefInjected entry to gate.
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
  - The mod gives its care after a play (the carer keeping the baby, a feed chained on, the
    walk back to a baby that was put down to play with another) only to the play jobs it
    names by defName. A play of the toy's own for a baby (section 7, item 4) would not be
    among them.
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
    toy's animal is the bonus section 7 rejects (item 5).
- **Vanilla Fishing Expanded (`VanillaExpanded.VCEF`; Decided 2027-01-01).** Supported from
  code alone, with no load root, no reference to its assembly and no patch on it: its fish are
  toy types (section 4.1), found by thing category, the game's `Fish` with Odyssey and the
  mod's own `VCEF_RawFishCategory` without it.
- Without Biotech every pawn is the Adult stage, so the toy is an adult comfort item with the mood
  thought, the stat offsets and the manipulation cost only.

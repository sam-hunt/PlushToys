# TODOs

- could we put an art comp on this? or at least an author? I'm not sure the same art comp as for sculptures though, maybe a bunch of generic details about the workmanship or style, e.g. cute, simple, fluffy, intricate, cuddly, warm-eyed etc?

- **Creepy variants:** Anomaly entity toys with their own thoughts, different for different pawns. could pawns with occultist/psychopath/volatile etc traits have a greatly increased chance of rolling anomaly entity toys on crafting completion relative to pawns without those traits? Their names belong here too: vanilla has no name generator for entities (the only ones are the animal pair on `AnimalThingBase` and Biotech's `NamerMech` on mechanoids and drones), so what should an entity toy be called, and by which namer?

## Art

- **Child hero** A child, carrying a plush with a ribbon.
- **Ribbon size and place:** `ToyRibbon.Share` and `ToyRibbon.Drop` were set for the placeholder bow, which filled 92% of its canvas; the commissioned one fills 84%, so it is drawn a little smaller. Tune both to it by eye.
- **Ribbon in the game's own icons** (Gear tab, trade rows, the inspect pane): deferred, Design.md 4.8 has the two ways there.
- **Bake ui icons** a thrumbo with the centered ribbon overlay, for toy play icon, show-off symbol, and `ModIcon.png`?

## Before release

- test the full bill flow
- Run the visual probe with `--extra-mod CETeam.CombatExtended` (the hand hits and shield checks), again once Combat Extended ships its own 1.7 build: until then the Workshop copy is its 1.6 build, which the game loads on 1.7.
- Run the visual probe with `--extra-mod cyanobot.toddlers` (the toddlers checks: the stage filter under each of its apparel settings, toddlers holding toys).
- **Check by eye in a colony.** What `Scripts/visual-probe.py` cannot show; what it did show is in Design.md section 15. Numbers in brackets are Design.md sections.
  - **Settings window**
    - Toy previews from the main menu: the note, and under it the toy that is not being held alone, following its two rows and the ribbon's size (12).
    - Toy previews without Biotech: the old adult and the toy that is not being held (12).
    - Held toy previews following a slider dragged by hand, the ribbon's size included (12, 4.8).
    - Held toy previews beside other mods that patch pawn rendering (12).
    - "Size of toys not being held" and "Ribbons on toys not being held", which open below the window's foot: reached by scrolling (12).
    - With "Show held toys" off, the greyed rows refuse a drag (12).
  - **How toys look**
    - Hand offsets, sizes and layering, as a matter of taste (5).
    - The ribbon's size and place with the commissioned art (4.8).
    - The bow at 30% and at 60%, where its outline is lightest and heaviest (4.8).
    - Toys at both ends of each size slider, on a shelf and in a baby's hand most of all (12).
    - Full hands: the toy going and coming back as a holder hauls, picks up a baby, is drafted, hunts or fires undrafted, and whether that flicker reads well (5).
    - "Show toys held by carried pawns" off: a baby or a downed pawn carried on a real job, and a corpse hauled to a grave (5).
  - **In play**
    - How often the mood thoughts, toy play, baby play and showing off come up, and how they feel (7).
    - A save and load with a show-off entry in the log (7).
    - A pawn recolouring a held toy at a styling station, spending dye (4.8).
    - A raider child's toy beside its body, forbidden (3.3).
    - A downed colonist child taking a toy up again through the apparel optimiser (3.3).
    - A tainted toy: its label, its icon in the Gear tab and in trade, the thought on an adult and a child and none on a baby (3.3).
    - A child swapping a tainted toy for a clean one (3.3).
    - A resurrected holder's toy coming clean (3.3).
  - **With other mods**
    - Alien race frameworks, and animals using unusual graphic classes.
    - The toy shader on real modded animals, and what a player sees if it fails to compile (4.6).
    - The unsupported-animals setting on a real modded animal; it has only met stand-ins (4.6).
    - A modded kind drawn in parts, and a part a mod draws in code: New Anomaly Threats' rusted soldiers are the ones to try (4.1).
    - Toddlers: a toddler crawling and wobbling with a toy. Crawling east or west the toy leans with the body; crawling south it is not drawn (2).
    - Toddlers: a baby's toy through a change of the "Baby apparel" setting made in Toddlers' own window (2).
    - Simple Baby Carry: a colonist with a toy carrying a baby through real work, with and without a sling, and how the toy reads over the sling (2, 5).
    - Simple Baby Carry: a baby with a toy in each of its slings and carriers and in its pod (2, 5).
    - Simple Baby Carry: plush play offered to a carrier for the baby it carries, and what the carer does afterwards (2, 5).
    - Vanilla Expanded Framework: a shield wearer with a toy aiming a blow with no weapon, and on a job, duty or lord that shows the weapon (2, 5).
    - Vanilla Expanded Framework: a holder scaled by cosmetic size genes; the toy should keep its size and place (2, 5).
    - Vanilla Expanded Framework: whether any mod's verb drawing (MVCF) puts something in a hand with no weapon drawn (2, 5).
    - Adaptive Storage Framework: its scale reaching the toy and the ribbon together in its storage. Waits on its 1.7 build (4.4).
- **Placeholder art:** `Textures/PlushToys/Things/PlushToy.png` (def icon and fallback) and everything in `Textures/PlushToys/UI/` (toy play icon, show-off symbol) were generated by script.
- The smoke test and sidecar pin Biotech only. Ideology, Odyssey and Anomaly have no compat
  root, but their kinds reach the pool, the relic patch only runs with Ideology and the statue
  patches only with Odyssey. The visual probe boots with every DLC; run it before release.

## Repo setup follow-ups

- `Lib.Harmony` stays on the family pin `3.0.0-rc.6` (rc.11 is out); bump family-wide at 3.0 final.
- Add each further `1.7/Mods/<DLC>/` root and its `IfModActive` line with its first file, and
  pin that DLC in the refresh, smoke and checker shims as Biotech is.
- CI runs only on release tags and never runs `dotnet test` (family norm; consider a test step). can we run this now for 1.7 builds that no longer need unity? From memory, that was the main blocker of running tests in CI? Is that still true across the mod family's releases?

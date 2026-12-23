# TODOs

## Before release

- **Check by eye in a colony.** What `Scripts/visual-probe.py` cannot show; what it did show is in Design.md section 15. Numbers in brackets are Design.md sections.
  - **Settings window**
    - Toy previews without Biotech: the old adult and the toy that is not being held (12).
    - Toy previews from the main menu: the note, and under it the toy that is not being held alone, following its two rows and the ribbon's size (12).
  - **In play**
    - How often the mood thoughts, toy play, baby play and showing off come up, and how they feel (7).
    - A save and load with a show-off entry in the log (7).
    - A pawn recolouring a held toy at a styling station, spending dye (4.8).
  - **With other mods**
    - Simple Baby Carry: plush play offered to a carrier for the baby it carries, and what the carer does afterwards (2, 5).
    - Vanilla Expanded Framework: whether any mod's verb drawing (MVCF) puts something in a hand with no weapon drawn (2, 5).
- The smoke test and sidecar pin Biotech only. Ideology, Odyssey and Anomaly have no compat root, but their kinds reach the pool, the relic patch only runs with Ideology and the statue patches only with Odyssey. The visual probe boots with every DLC; run it before release.
- full review of player-facing English text copy
- rewrite the english workshop description by hand and rederive the readme description from it
- bump the l10n submodule pin and run a full grounded translation pass in all planned languages

## Repo setup follow-ups

- `Lib.Harmony` stays on the family pin `3.0.0-rc.6` (rc.11 is out); bump family-wide at 3.0 final.
- Add each further `1.7/Mods/<DLC>/` root and its `IfModActive` line with its first file, and
  pin that DLC in the refresh, smoke and checker shims as Biotech is.
- CI runs only on release tags and never runs `dotnet test` (family norm; consider a test step). can we run this now for 1.7 builds that no longer need unity? From memory, that was the main blocker of running tests in CI? Is that still true across the mod family's releases?

## Future ideas

- Different mood thought text for adults after sleeping with their toy? "I know I should be too old for this, but it's just so comforting" etc
- Animal type on the toy's info card? does this allow custom ui? could we show a button to the picker on the row's detail pane if the mod setting allows it? so it's accessible to players without dropping the toy
- **Show-off bubble with the toy really held:** specified in `Docs/Specs/DynamicShowOffBubble.md`, not built. Until then the show-off symbol is the fixed thrumbo silhouette with its bow.
  - **Ribbon in the game's own icons** (Gear tab, trade rows, the info card): deferred, to be built with or after the bubble, since it is the same baked picture handed over as `UIIconOverride` (the spec's section 9, Design.md 4.8).
- could we put an art comp on this? or at least an author? I'm not sure the same art comp as for sculptures though, maybe a bunch of generic details about the workmanship or style, e.g. cute, simple, fluffy, intricate, cuddly, warm-eyed etc?
- **Creepy variants:** Anomaly entity toys with their own thoughts, different for different pawns. could pawns with occultist/psychopath/volatile etc traits have a greatly increased chance of rolling anomaly entity toys on crafting completion relative to pawns without those traits? Their names belong here too: vanilla has no name generator for entities (the only ones are the animal pair on `AnimalThingBase` and Biotech's `NamerMech` on mechanoids and drones), so what should an entity toy be called, and by which namer?

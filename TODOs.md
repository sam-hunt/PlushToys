# TODOs

Scope and decisions for the first cut are in `Docs/Design.md`. This ledger holds what was
deliberately left out of it.

- **Memorial plush:** craft a toy of a bonded animal that died, carrying that animal's name and
  look, with a stronger thought for its former master.
- **World presence:** toys in exotic trader stock (a `tradeTags` entry or a
  `StockGenerator_SingleDef` patch), as quest rewards (`thingSetMakerTags`), and visiting or
  raiding factions' children arriving with one (a post-generation hook; `apparelRequired` on a
  kind is the deterministic vanilla route). The def currently has no trade tags and zero
  generation commonality on purpose.
- **Creepy variants:** Anomaly entity toys with their own thoughts, different for different
  pawns.
- **Ground presentation:** experiment after the first cut with a ribbon or tag overlay, or a
  lying-down rotation, so a toy on the floor does not read as a tiny real animal.
- **Alien races:** the "slept with plush toy" comp is patched onto the Human race only.
- **Quality scaling of the stat offsets:** left out of the first cut; quality scales only the
  mood thought and baby play.

## Repo setup follow-ups

- No GitHub repo or `origin` yet; `.gitmodules` uses the family's relative `../rimworld-l10n.git`, which only resolves once `origin` exists.
- Workshop text and README link `github.com/sam-hunt/PlushToys`; confirm once the repo exists.
- `Lib.Harmony` stays on the family pin `3.0.0-rc.6` (rc.11 is out); bump family-wide at 3.0 final.
- `Scripts/expected-injections.json` is a hand-written empty stub; regenerate with the L10nProbe once defs land.
- Refresh and smoke shims load Harmony and Core only; add DLCs (or `WORLDS`) with the first gated compat root.
- Add each `1.7/Mods/<DLC>/` root and its `IfModActive` line with its first file.
- CI runs only on release tags and never runs `dotnet test` (family norm; consider a test step).
- No `About/Preview.png` yet.
- `PLT_SettingsCategory` is the Workshop title key; the settings window must use it.

## Template upstream (`~/dev/RimworldModTemplate`)

- CLAUDE.md and the csproj still claim `UnityEngine.*` facades in `Krafs.Rimworld.Ref`; 1.7.5028 ships none.
- Krafs pin is still `1.7.4977-alpha.1`; `1.7.5028` is out and stable.

# Contributing

Bug reports, fixes, and features are welcome. Open an issue or pull request.
Build instructions are in README.md; the mod builds with
`dotnet build PlushToys.sln -c Release`.

If you work in Claude Code, the repo ships a Stop hook (`.claude/hooks/sync-mod.sh`,
wired by `.claude/settings.json`) that rebuilds and redeploys the mod into your
RimWorld Mods folder after any turn that changed mod files. It does nothing when no
RimWorld install is found. Like any script in a repo you clone, read it before you
let an agent run it.

## Localization

The mod targets the languages below, chosen by RimWorld's per-language
audience size. Contributions for any other language RimWorld supports are
welcome too.

| Language             | Status           | Credit |
| -------------------- | ---------------- | ------ |
| English              | Source           | -      |
| Simplified Chinese   | Machine-assisted | -      |
| Russian              | Machine-assisted | -      |
| Korean               | Machine-assisted | -      |
| German               | Machine-assisted | -      |
| Spanish              | Machine-assisted | -      |
| French               | Machine-assisted | -      |
| Brazilian Portuguese | Machine-assisted | -      |
| Japanese             | Machine-assisted | -      |
| Traditional Chinese  | Machine-assisted | -      |

Statuses: **Source** (the authoritative English strings), **Machine-assisted**
(generated with terminology grounded against the official RimWorld
localization; awaiting native review), **Native** (written or reviewed by a
native speaker), **Planned** (not started, contributions welcome).

Spanish here means Castilian (RimWorld's `Spanish` language folder). RimWorld
also ships a separate Latin American Spanish (`SpanishLatin`); a translation
for it is welcome as its own folder rather than as edits to this one.

Brazilian Portuguese likewise means RimWorld's `PortugueseBrazilian` folder.
European Portuguese (`Portuguese`) is a separate language folder in RimWorld,
so a translation for it is welcome in its own right rather than as edits to
this one.

German is translated in game only. Its Workshop page stays in English, so
there is no `.steamworkshop/Description/German.txt`.

### Contributing a translation

- Files live under `1.7/Languages/<Language>/` (and the matching folder
  of a DLC compat root under `1.7/Mods/<DLC>/`). Translate the Keyed file
  `1.7/Languages/English/Keyed/PlushToys.xml` to
  `1.7/Languages/<Language>/Keyed/PlushToys.xml` with the
  same `PLT_` keys. Keep `{0}`-style and `{PAWN_...}` placeholders as
  they are.
- Every translated entry carries the current English source in a comment
  directly above it, e.g. `<!-- EN: Plush Toys -->`; this is how stale
  translations are detected when the English changes.
- The Workshop page text lives in `.steamworkshop/Description/<Language>.txt`
  (see that folder's README for the format); corrections there are welcome
  too.
- Formatting: UTF-8 without BOM, LF line endings, 2-space indent.
- Validate before opening a PR:

  ```bash
  python3 Scripts/check-translations.py --strict
  ```

  It checks key coverage, placeholders, DefInjected paths, staleness, and
  file hygiene. The checker's engine lives in the `l10n/` git submodule, so
  clone with `git clone --recurse-submodules` (or run
  `git submodule update --init` in an existing clone) before validating.

- Improving a machine-assisted language? Corrections from native speakers
  are gladly merged, no matter how small.

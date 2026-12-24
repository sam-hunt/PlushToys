# .steamworkshop

Publishing metadata for the mod's Steam Workshop page. Nothing in this folder
ships with the mod (the StageMod manifest never matches it) or is loaded by
RimWorld. A `Media/` folder for Workshop images can live here later.

## Description/

One file per language, named after the RimWorld language folders in
`1.7/Languages/`. English is the source of truth; the others are
machine-assisted first passes pending native review. German has no file: it
ships in game only and its players get the English page (`l10n/workshop.md`).
Format:

- Line 1: the Workshop title for that language
- Line 2: blank
- Rest: the BBCode description

Titles are fully localized with no English brand appended: Workshop search is
language-agnostic (any language's title matches regardless of UI language)
and the preview thumbnail already carries the English name. Each title must
equal that language's Keyed settings-category value (`PLT_SettingsCategory`,
the checker's `WORKSHOP_TITLE_KEY`).

A translated page is written for its own players, not sentence by sentence:
it keeps the lines, tags, URLs and facts of `English.txt` and is free inside
each line. Each language's glossary
(`.claude/skills/translate/glossary/<Language>.md`) records its choices, the
FAQ joke included.

Player-facing rules from CLAUDE.md apply here too: no em dashes. The page
describes behavior and settings; when either changes, update this file in the
same commit.

Steam has no API for per-language Workshop text, so updated files are pasted
manually into the Workshop page's edit UI (note Steam's own language names
differ: schinese, koreana, brazilian, latam, ...). The `release` skill diffs
`English.txt` against the last stable release tag and refreshes the translations
whenever it changed.

The English description is a first draft; the page does not exist until the
first release.

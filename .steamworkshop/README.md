# .steamworkshop

Publishing metadata for the mod's Steam Workshop page. Nothing in this folder
ships with the mod (the StageMod manifest never matches it) or is loaded by
RimWorld. `Images/` holds the page's screenshots, numbered in the order the
page shows them.

## Preview.gif

The page's animated thumbnail: the preview picture with snow falling through
it, 640x360, 100 frames at 25 fps (a four second loop with no seam), about
half the 1 MiB Steam takes for a preview. The snow is generated and falls
between the picture's layers: small flakes behind the snowbank, larger ones in
front of the caribou and the hero, all of it behind the title and the badge.

`Images/1WorkshopPreview.gif` is the same animation at gallery size, 1438x810:
the same flakes drawn at that resolution over the same 100 frames, at 88% of
the 2 MiB Steam takes for a gallery image. Like the screenshots it is uploaded
by hand through the page's images and videos UI.

`About/Preview.png` is the same picture with one moment of that snow, the
GIF's frame 40. Away from the flakes all three carry the snowless picture's
own pixels, so a redrawn picture means rebuilding all three from it.

The build of all three is a script, `preview-gif.py`, that works from the
snowless picture and its layers (background, snowbank, caribou, hero, text)
exported at both sizes. None of that is tracked: it is kept with the picture's
source file, and the script's header records the method.

The `release` skill's preview-only SteamCMD update sets the GIF on the page
after each in-game upload; the game's mod list decodes only PNG and JPG, so
`About/Preview.png` stays a static image. The version badge is bumped in place
by the `gif-patch` skill, on the PNG and both GIFs, never by rebuilding. The
gallery GIF needs the tool's `--limit 2097152`: its default is the
thumbnail's 1 MiB.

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

---
name: translate
description: Generate, update, or audit mod localization for a target language, grounded in vanilla Core, Biotech and Ideology terminology for Plush Toys. Use ONLY when explicitly asked to add a language, update translations, or check translation freshness; never start a pass on your own initiative.
disable-model-invocation: true
argument-hint: "[language, e.g. German | update | check]"
---

# Translate

Produce or refresh localization files for Plush Toys. English is the source
of truth; every other language derives from it.

**Translation passes are deferred until shortly before the first release
and are expensive.** They run only when the user asks for one in that
session, one language at a time, and only after the English text is final
(a pass over draft English is thrown away with the next wording change).
Generating or refreshing the expected-key sidecar (step 0 below) is cheap
and always fine; it is the translation itself that waits.

**The family-wide process lives in the `l10n/` submodule, load these first,
and only these** (progressive disclosure; if `l10n/` is empty, run
`git submodule update --init`):

- `l10n/process.md`, non-negotiables, file/format conventions, terminology
  grounding method, and the generation / update / audit workflows. This is
  the workflow authority; follow it step by step.
- `l10n/languages/<Language>.md`, the target language's engine mechanics,
  style rules, and vanilla-grounded common vocabulary. Read ONLY the target
  language's file.
- `glossary/<Language>.md` (beside this file), this mod's own coined-term
  table for the target language. Read it in the same pass. None exist yet;
  the first pass for a language creates it.
- `l10n/lessons.md`, cross-language lessons; read when generating a new
  language, skim otherwise.
- `l10n/workshop.md`, the `.steamworkshop/` conventions, whenever the pass
  touches the Workshop description (every initial generation does).

**Where learnings land:** mod-independent findings (engine mechanics, a
language's grammar rule, corpus style facts) go in the `l10n/` submodule,
edit the canonical checkout at `~/dev/rimworld-l10n`, commit and tag there.
Mod-specific findings (coined terms, phrasing decisions) go in
`glossary/<Language>.md`.

**Before any pass, bump the pin:** run `l10n/tools/bump-consumer.sh` (fetches
upstream's release tags, checks out the latest, commits the pointer as `chore:
Bump l10n submodule vOLD -> vNEW`; no-op when already current). This is one of
the three moments a pin moves (release, pass start, new upstream major), never
per upstream commit. If it reports a MAJOR bump, read the upstream release
notes for the shim or flow edit this repo owes before continuing.

## This mod's translation surface

- **One Keyed file plus the Workshop page, for now.** No def with text exists
  yet. `1.7/Languages/English/Keyed/PlushToys.xml` (keys prefixed `PLT_`) is
  translated to `1.7/Languages/<Language>/Keyed/PlushToys.xml` with the same
  keys. It holds only `PLT_SettingsCategory` today; the settings window's
  strings join it when that lands.
- **Enumerate any DefInjected key set from `Scripts/expected-injections.json`,
  never from a Languages folder or by scanning `1.7/Defs/`.** The sidecar is
  a dump of what the live game walks; regenerate it (game closed) with
  `python3 Scripts/refresh-translation-expectations.py` whenever the
  checker reports it stale. It is empty today. Once the toy's defs land, its
  label and description (and the thoughts, interactions and learning
  activity that follow) arrive through it.
- **Compat roots will carry strings.** Biotech, Ideology, Anomaly and Odyssey
  content is optional and lives in gated roots (`1.7/Mods/<Name>/`). Per
  CLAUDE.md's Localization and Optional-Content Gating section, a gated
  def's DefInjected file sits in the same root, with the gate's name
  suffixed to the filename. None exists yet.
- **Animal names are not ours to translate.** The toy takes its look and
  name from a pawn kind at runtime, so those strings come from the animal's
  own mod and the vanilla language files.
- **Workshop page:** `.steamworkshop/Description/<Language>.txt`, per
  `l10n/workshop.md` and the folder's own `README.md`.

## This mod's grounding domain

Vanilla Core, plus Biotech where the text touches children and babies
(Learning, Play) and Ideology where it touches relics and veneration. Terms
that MUST be grounded before use (ground against the matching DLC tar per
`l10n/process.md`): plush toy or toy, child, baby, learning, play,
manipulation, relic, and any other vanilla word the settings or Workshop
text borrows. Grep the tars for just the handful of terms in play; never
extract or read a whole tar. This mod's own coined terms are coined once and
recorded in `glossary/<Language>.md`.

## Workflows

Follow `l10n/process.md`'s Initial generation / Update pass / Audit-only
workflows verbatim. This mod's specifics on top:

- The checker: `python3 Scripts/check-translations.py` (`--strict` for new
  languages). Sidecar regen: `python3
  Scripts/refresh-translation-expectations.py` (game must be closed; drives
  the deployed L10nProbe, which must have this mod ticked in its settings).
- The public roster is CONTRIBUTING.md's localization table, update it in
  the same commit as any language addition or native review.
- Machine-assisted passes are run as one Opus subagent per language with a
  bounded brief (the key list, the grounded terms, the language file and
  glossary, the register gate); the lead reviews every diff and owns the
  commit. Never fan out to every language at once without being asked; the
  family's token budget is the constraint.

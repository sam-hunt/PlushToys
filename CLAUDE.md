# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Project Overview

**Plush Toys** is a RimWorld 1.7 mod: a craftable plush toy whose look is borrowed at runtime from
a real animal in the game (modded ones included), held in one hand by a pawn of any age, with
mood, learning, play and social benefits that are strongest for children and babies, at a cost
to Manipulation. Requires Harmony (bootstrapped in `ModInit.cs`). Biotech, Ideology, Anomaly and
Odyssey are soft dependencies. Biotech's content is gated by a compat load root (see Localization
and Optional-Content Gating); the other three have no root, only code that matters with them:
their animals join the pool (Anomaly's entities only once discovered, by default), and the
relic, statue and outfit stand patches target vanilla code that runs only with Ideology and
Odyssey. Combat Extended is supported as Biotech is, from
`1.7/Mods/Combat Extended/` and `Source/1.7/Compat/`, with no reference to its assembly
(Design.md section 2). The Vanilla Expanded Framework, Toddlers, Simple Baby Carry and The
Sims Traits are supported from `Source/1.7/Compat/` alone, with no load root.

**Design:** `Docs/Design.md` is the index of the scoped design: its status, the markers
(Decided / Proposed / Changed / Rejected / Verify) and a map from section number to the file
under `Docs/Design/` that holds it. It is the first-cut design, amended since: where it and the
code disagree the code is right. Section numbers are identifiers that code and def comments
cite, so never renumber one. `TODOs.md` is the ledger of what was left out of it. Read the
design section for a feature before building it, and when a decision changes rewrite it there
to say what is true now. The design docs describe the current state and git holds the history:
add no **Changed** marker, no "was X" note and no entry to the index's "Since the first cut"
list. The ones already there predate this rule.

**Status:** all eight build steps of Design.md section 14 are coded, plus the Proposed additions
(first-load allowance, statues, world presence, toy play polish), the size settings, held
toy previews and effect sliders (Design.md 12),
the toy shader that evens out line weight (Design.md 4.6), the fit that evens out toy sizes
(Design.md 4.7) and the ribbon a dye colours (Design.md 4.8), and boot clean with and without
the DLCs.
The in-hand drawing and the new features are checked through the visual probe (Debugging),
and Design.md section 15 lists what was seen. The ribbon and the unfinished toy have commissioned
art; the def's picture, the mod icon and the two activity icons are made from that ribbon and a
thrumbo's silhouette (Design.md 13).

**1.7-only by design.** One `1.7/` content tree and one net10 assembly for the Waylith runtime,
with no 1.6 fallback: a net10 DLL cannot load on 1.6's Mono. A 1.6 game would still pick up the
`1.7/` tree (with no `LoadFolders.xml` block at or below its version, `ModContentPack.InitLoadFolders`
falls back to scanning version-named folders), so `supportedVersions` listing `1.7` alone is the
only guard. The family-wide 1.7 facts live in `~/dev/RIMWORLD_1.7_MIGRATION.md`.

**Key technologies:** C# on .NET 10 (the game's runtime), Harmony 3, RimWorld modding API, XML
defs, xunit tests.

**Def prefix:** `PLT_`.

### Where documentation lives

**This file holds only cross-cutting rules and rationale.** Per-item values and decompile-verified
call paths live in the header comment of the file they describe. When adding or changing
something, put the *why* there and only add a line here if it constrains work in other files. Do
not restate def values or call paths here; they drift.

**Comments describe the present, git describes the past.** A header or code comment explains the
current state where the code does not make it obvious: engine facts it relies on, what a number is
balanced against, cross-file coupling. It carries no dates, no previous values, no record of what
was tried and dropped, and no "seen in game" notes; that history belongs in the commit message
and diff. XML comments are stripped from the shipped copy (see Deployment), so def comments cost
nothing at runtime.

### Working with agents

The lead session delegates subtasks to subagents. **Subagents never commit**: the lead reviews
every diff and owns every commit. Never copy decompiled game source or game XML into this repo.

## Build Commands

```bash
# Build (outputs to 1.7/Assemblies/ AND atomically redeploys to the RimWorld Mods folder)
dotnet build PlushToys.sln -c Release

# Unit tests (headless xunit, on the .NET 10 runtime; the full suite needs the game install)
dotnet test PlushToys.sln

# Stage the mod into an arbitrary folder (used by CI; same manifest as the local deploy)
dotnet build Source/1.7/PlushToys.csproj -c Release \
  -t:StageMod -p:StageDir=/path/to/output/PlushToys

# Override RimWorld install path
RIMWORLD_PATH="/path/to/RimWorld" dotnet build PlushToys.sln -c Release
# Or: dotnet build -p:RimWorldPath="/path/to/RimWorld"
```

The build needs the .NET 10 SDK and compiles against the `Krafs.Rimworld.Ref` NuGet package
(pinned to an exact 1.7 build) everywhere, locally and in CI; the local RimWorld install is never
referenced, only deployed to. The install path (auto-detected on Windows/Linux/Mac, or
`RIMWORLD_PATH`) decides only whether a Release build deploys, gated on the game's `Mods/` folder
existing. Debug builds go to the default `bin/` and never deploy — only Release builds touch
`1.7/Assemblies/` and the Mods folder.

**Package pins.** `Krafs.Rimworld.Ref` and `Lib.Harmony` are pinned to exact versions.
`Lib.Harmony` is always the build the Steam Workshop's Harmony mod ships for the game version a
csproj targets (its `1.7/Assemblies/` here), release candidate or not: that mod's DLL is what runs,
so re-pin whenever it updates (the csproj comment says where to read its build). A
`Krafs.Rimworld.Ref` pin that is a pre-release carries a `PRE-RELEASE PIN` marker in the csproj
comment and must be bumped to the final before the pinning branch merges to `main`.

**Tests that load the game.** CI has no game install, so the release workflow runs only the
tests that load no game assembly. A test class whose code does load one (a `Mathf` call or a
mod type with a `Vector2` member is enough) carries `[Trait("Needs", "GameAssemblies")]`; an
unmarked one fails the release. The Tests csproj header has the mechanics.

**WSL setup:** `RIMWORLD_PATH` in `~/.bashrc` pointing at the Windows install, e.g.
`/mnt/c/Program Files (x86)/Steam/steamapps/common/RimWorld`.

### Deployment

The repo lives outside the Mods folder; every local Release build redeploys automatically and
atomically.

- **One manifest, one place:** the `_ModFiles` ItemGroup in the `StageMod` target of
  `Source/1.7/PlushToys.csproj` — see that target's comments for how it globs and what it
  excludes. It is generic over folders, so a new `1.7/` or `Sounds/` needs no build change; only a
  brand-new *file type* does. Local deploy and CI release both call it, so they can't drift. After
  the copy it rewrites every staged `.xml` without its comments (the inline `StripXmlComments`
  task beside it); the repo files are untouched, so anything that reads XML from disk reads the
  repo and only the game boots the stripped copy. The Steam upload is this same local deploy, so
  it ships stripped too.
- **Stop hook (`.claude/hooks/sync-mod.sh`):** rebuilds+redeploys after a Claude turn when
  mod-relevant files changed, logs to `$TMPDIR/<repo-folder-name>-build.log`. Tracked and wired
  by the tracked `.claude/settings.json`. The script is byte-identical across the mod family and
  derives the solution, project folder and mod name itself, so change it in the template
  (`~/dev/RimworldModTemplate`, its canonical home) and copy it verbatim into every sibling
  repo, never per repo. It bails when no RimWorld install is found, so CI and contributors
  without the game are unaffected.

**`.claude/` is only partly gitignored.** `.gitignore` carries `.claude/*` followed by
`!.claude/skills/`, `!.claude/hooks/` and `!.claude/settings.json`, so the skills, the Stop hook
and its wiring are tracked and shared while `settings.local.json` (personal permissions) stays
local per machine. Editing a skill is a committed, team-visible change and must keep in step with
whatever it automates (e.g. `/release` encodes the CHANGELOG layout and the version scheme below).

## Project Structure

```
About/           - Mod metadata (About.xml)
Textures/        - Art (version-independent, loaded via the "/" root; no Common/ root)
1.7/             - RimWorld 1.7 specific content
  Assemblies/    - Compiled DLLs (build output, gitignored)
  Defs/          - XML definitions (ThingDefs, etc.)
  Patches/       - XML patches to modify base game/other mods
  Shaders/       - GLSL shader sources (the toy shaders; see Conventions)
Source/1.7/      - C# source code targeting net10.0
Tests/1.7/       - Headless xunit tests (repo structure, pure logic)
Scripts/         - Translation checker, refresh and smoke-test shims over l10n/
l10n/            - rimworld-l10n toolkit (git submodule, pinned to a release tag)
.steamworkshop/  - Workshop title and description per language but German, page images, the animated preview
Docs/            - Design.md (design index), Design/ (its sections), Specs/ (features specified, not built)
ProbeShots/      - Visual probe screenshots per run (gitignored)
LoadFolders.xml  - Tells RimWorld which folders to load per game version
CHANGELOG.md     - Keep a Changelog format; load-bearing for releases (see below)
TODOs.md         - Ledger of what the design deliberately left out
```

## RimWorld Modding Context

- Target framework: net10.0. RimWorld 1.7 runs on Ludeon's Waylith engine over .NET 10; the
  Unity API surface survives as `UnityStubs.dll` under the same `UnityEngine` namespaces, so
  `using UnityEngine;` code reads as before. The Unity-null rules below still apply: the stub
  `Object` keeps the overloaded `==`, and the Unity analyzers still enforce them (verified, see
  the csproj).
- References the RimWorld API through the `Krafs.Rimworld.Ref` package (see the csproj header).
  It mirrors the flat install: the `UnityEngine` namespaces live in `UnityStubs.dll`, and there
  are no `UnityEngine.*` facade assemblies.
- Uses `Verse` namespace for core modding APIs
- `[StaticConstructorOnStartup]` attribute triggers code at game startup
- Mod-shipped textures die on an in-process play-data reload (a main-menu language switch):
  `[StaticConstructorOnStartup]` still belongs on the class (main-thread asset loads), but a static
  texture field would go dead, so re-resolve through a getter with a Unity-null `== null` check
  (never `??`/`??=`). Vanilla-path textures persist and are safe as statics. Def-derived startup
  caches need an idempotent per-load `Run()` fired from a `StaticConstructorOnStartupUtility.CallAll`
  postfix (reference: `~/dev/PersonaWeaponsUnbound/Source/1.6/Core/PWU_Startup.cs` and
  `Source/1.6/Defs/PWU_Textures.cs`).
- Harmony is referenced (`Lib.Harmony` 3.x, compile-only) and bootstrapped in `ModInit.cs`; the
  runtime DLL is the `brrainz.harmony` mod dependency's own `1.7/Assemblies/0Harmony.dll`.
  Harmony 3 type-checks injected parameters (`__instance`, `__result`, ...) against the patched
  method at `PatchAll` time; a mismatch is a startup `HarmonyException` ("Unrelated classes
  cannot describe the same non-null object"), so the boot log is the proof for every patch.
- XML Defs define game objects; Patches modify existing Defs via XPath
- **Mod settings windows follow `Source/1.7/Settings/CLAUDE.md`** (gated rows, forced values,
  requirement suffixes, coloured mod names). Read it before writing the first settings row: the
  file only loads on its own once something in that folder is read.
- **Warnings are build errors.** The csproj sets `TreatWarningsAsErrors`, so every compiler and
  analyzer warning fails the build. `.editorconfig` severities at `warning` block the build;
  `suggestion` is IDE-only.

### Conventions

- All defs and Keyed keys use the `PLT_` prefix. **One def per file** in every `Defs/` `.xml`,
  named after the def with the prefix stripped. Defs load recursively and the deploy manifest
  globs, so new files/subfolders need no build change.
- **Shaders:** a shader is a GLSL file in `1.7/Shaders/` plus a `ShaderDef` naming it. Every
  shader file carries the `PLT_` prefix, includes too: the game finds shader sources by bare
  file name across all mods, mod folders before its own, so an unprefixed name could shadow a
  vanilla shader for every mod. They compile in the running game alone, so the proof a shader
  builds is a boot: `ToyShaders` (`Source/1.7/Core/`) has the engine compile each toy shader
  on every load, logs an error for one that fails and has every toy drawn without them
  meanwhile, so a new toy shader goes in its list (a test holds the list to the ShaderDefs). It is also the one file
  that names engine (`Waylith`) types; keep it so, behind its guard against a moved API.
- **C#:** root namespace `PlushToys`; patch classes live in `Source/1.7/Patches/` under the
  `.Patches` namespace suffix to avoid RimWorld type-name conflicts. Log with the `[Plush Toys]`
  prefix.
- **Patch timing:** patches apply from a `[StaticConstructorOnStartup]` (`ModInit.cs`), *not* a
  `Mod` subclass constructor: Mod constructors run before defs load, and applying a detour
  JIT-compiles the target and runs its declaring type's static ctor, so a target type whose cctor
  resolves defs would be permanently broken by an early patch. The settings `Mod` subclass stays
  free of patches and def access for the same reason.
- **Player-facing text follows `l10n/languages/English.md`** (def labels and descriptions,
  `Keyed/`, `About.xml`, `.steamworkshop/`): read it before writing or changing any. Its
  mechanical rules are checked by `Scripts/check-translations.py` as `[player text]` warnings,
  which `--strict` turns into release errors. This file, code comments and def comments are
  unaffected.

**Releases:** run the `/release` skill, or by hand: add the version's `## [X.Y.Z]` section to
`CHANGELOG.md`, bump `About/About.xml` `<modVersion>` and `Source/1.7/Properties/AssemblyInfo.cs`,
then push a `v*.*.*` tag. The GitHub Actions workflow (`.github/workflows/release.yml`) runs the
translation checker, builds, runs the tests that need no game install,
stages via `StageMod`, lifts the tag's CHANGELOG section into the release body — and **fails the
release if that section is missing**. Release candidates are `X.Y.Z-rc.N` tags: CHANGELOG-less and
Workshop-less, with the suffix only in `modVersion` and `AssemblyInformationalVersion` (the numeric
assembly attributes stay `X.Y.Z.0`); `release.yml` treats any suffixed tag as a prerelease.

## Debugging

1. **Dev Mode:** Settings > Dev Mode > Logging.
2. **Log:** `%USERPROFILE%\AppData\LocalLow\Ludeon Studios\RimWorld by Ludeon Studios\Logs\Player.log`
   (WSL: `/mnt/c/Users/*/AppData/LocalLow/Ludeon Studios/RimWorld by Ludeon Studios/Logs/Player.log`;
   Linux: `~/.config/unity3d/Ludeon Studios/RimWorld by Ludeon Studios/Logs/Player.log`). Every
   entry is stamped `YYYY-MM-DD HH:MM:SS.mmm  LEVEL [Category] message` with indented `at ...`
   stack frames. A `Player.log` one level up is a stale pre-1.7 file; ignore it.
3. **Logging convention:** `Log.Message("[Plush Toys] ...")` — grep the prefix to isolate our
   output.
4. **Inspect the API:** `monodis` for signatures, `ilspycmd -t "Namespace.ClassName"` for method
   bodies, both against the local install's `$RIMWORLD_PATH/Assembly-CSharp.dll` (flat install
   root; source of truth over the Krafs ref package), with `UnityStubs.dll` beside it for
   Unity-facing signatures. `Version.txt` in the same folder names the build; a decompile-verified
   call path in a file header should name the build it was verified on, since unstable builds
   move. The `rimworld-logs` skill covers both.
5. **Dev tools:** dev mode has a "Plush Toys" debug action category (`Source/1.7/Dev/ToyDebugActions.cs`:
   a lineup of toy holders, a toy for a clicked pawn, a replay of the first-load allowance).
   `python3 Scripts/visual-probe.py` (game closed, two to six minutes) builds with
   `-p:VisualProbe=true`, boots the game straight into a test map, takes `PLT_probe_*.png`
   screenshots of the lineup, the beds and a size ladder of toys, logs
   `probe: check ...: PASS|FAIL` lines for the cases that cannot be seen, quits, and restores
   the normal deploy. `--extra-mod <packageId>` (repeatable) loads another installed mod
   just before this one, for a compatibility run. The screenshots and the trace land in
   `ProbeShots/<date_time>/` (gitignored, ten newest runs kept). The driver
   (`Source/1.7/Dev/VisualProbe.cs`) is compiled only under that flag and never ships; add a
   case there when a feature can only be proved in a running game.
6. **Greppable decompile:** a full `ilspycmd -p` decompile of the build Design.md was written
   against lives at `~/.cache/rw-decompile/<build>/` (outside the repo; never copy from it). Check
   `$RIMWORLD_PATH/Version.txt` against the folder name before trusting it, and regenerate for a
   new build with `ilspycmd -p -o ~/.cache/rw-decompile/<build> "$RIMWORLD_PATH/Assembly-CSharp.dll"`.

## Localization and Optional-Content Gating

- `MayRequire`/`MayRequireAnyOf` work on def root nodes and list items, but the DefInjected loader ignores XML attributes entirely. A DefInjected entry for a gated def placed in the main tree loads unconditionally and logs a "found no def named ..." startup error whenever the gating mod/DLC is absent.
- The fix is a folder gate: ship the gated content from a compat load root, loaded via an `IfModActive` entry in `LoadFolders.xml` (commented example there). Two flavours, mirroring the ungated roots: `1.7/Mods/<Mod Name>/` for version-specific content (Defs, and the DefInjected targeting them) and root-level `Mods/<Mod Name>/` for version-independent content (art). The def's `MayRequire` becomes redundant and should be dropped when it moves.
- **Mod-active checks from C#:** always `ModDetection.IsActive(packageId)` (`Source/1.7/ModDetection.cs`), never `ModsConfig.IsActive(string)`: the latter is an exact match on the stored ids, and when a packageId is installed both locally and from the Workshop, the Workshop copy is stored with a `_steam` postfix, so the exact match misses it whenever that copy is the active one (a Workshop-only install keeps the plain id; decompile-verified in `ModLister.TryAddMod` on 1.6 and 1.7). `MayRequire`/`IfModActive` are postfix-tolerant, so XML never had the problem.
- Compat roots must sit BESIDE the well-known folders, never inside them: anything under `1.7/Defs/**` or `1.7/Languages/**` loads unconditionally at any depth.
- The game gates a DefInjected entry by the load root that CONTAINS it, never by the def it targets. The reverse mistake also bites: a main-tree def's translation placed in a compat root silently vanishes when the gate is closed.
- A compat root's language files must never reuse a main-tree file's language-relative path (`DefInjected/<Type>/<File>.xml`, `Keyed/<File>.xml`): the game dedups language files per mod by that path and silently skips one whole file, in an enumeration order that is not LoadFolders order. Suffix compat-root filenames with the gate's name (`WeaponTraits_Royalty.xml`).
- No two load roots may share a root-relative path under `Defs/` or `Patches/` (`Patches/ApparelStats.xml` in two compat roots): the game loads one XML file per such path per mod, the later-listed root's, and silently drops the other (`DirectXmlLoader.XmlAssetsInModFolder`, 1.6 and 1.7). Name each compat root's files for what they patch. A mod with a test suite can hold the rule mechanically: HemophageWarcasket's `Tests/1.6/CompatPatchTests.cs` (`NoTwoLoadRoots_ShareADefOrPatchPath`) is the model.
- **Soft DLC content (Decided in Design.md section 2):** Biotech, Ideology, Anomaly and Odyssey
  content goes in `1.7/Mods/<Name>/` compat roots, never `MayRequire` in the main tree. The one
  exception is a `MayRequire` list item naming a DLC def where vanilla's own defs carry the same
  item (`Inhumanized` in a thought's `nullifyingHediffs`): a list item is not a def and has no
  DefInjected entry to gate. Add each
  root's `IfModActive` entry to `LoadFolders.xml` with its first file. `Tests/1.7/LoadFolderTests.cs`
  holds the shared-path rule above mechanically.

## Localization Toolchain

English is the source of truth. The translatable surface is the Keyed file
(`1.7/Languages/English/Keyed/PlushToys.xml`, keys prefixed `PLT_`), the English DefInjected the
defs generate, and the Workshop page. Other languages derive from English via the `/translate`
skill (`.claude/skills/translate/SKILL.md`; the family-wide process lives in the `l10n/`
submodule) and are validated by `python3 Scripts/check-translations.py` (also a CI release gate).
The DefInjected expected set is the checked-in sidecar `Scripts/expected-injections.json`, a dump
of every injection point the *live* game sees for this mod, produced by
`Scripts/refresh-translation-expectations.py` driving the L10nProbe dev mod (source at
`l10n/probe/`; build/deploy it only from the canonical `~/dev/rimworld-l10n` checkout, and tick
this mod in the probe's settings). The checker refuses to run against stale expectations, so new
content forces a regen.

**Translation passes are deferred and expensive; never start one unprompted.** They wait for the
English text to be final and run shortly before release, one language at a time, only when the
user asks. Regenerating the sidecar and running the checker are cheap and always fine.

- **`l10n/` submodule:** pinned to a semver release tag (`git submodule status`; if `l10n/` is
  empty, `git submodule update --init`). `Scripts/*.py` are thin config shims over its engines.
  Never edit `l10n/` in place here: mod-independent learnings go upstream in the canonical
  checkout; mod-specific ones go in the translate skill's glossary. The pin moves only at
  release, at the start of a translation pass, or for a new major (`l10n/tools/bump-consumer.sh`).
- **Startup smoke test (pre-release):** `python3 Scripts/integration-smoke-test.py` (game closed)
  boots the deployed mod on a pinned mod list and fails on any logged error attributed to this
  mod.
- **`.steamworkshop/`** holds the Workshop title and BBCode description per language but German (its
  `README.md` has the format). A behavior or settings change it describes updates `English.txt`
  in the same commit. Its `Preview.gif` is the animated Workshop thumbnail, the preview picture
  with generated snow falling, `Images/1WorkshopPreview.gif` is the same animation at gallery
  size, and `About/Preview.png` freezes one moment of that snow (the README says how they are
  built): new art means rebuilding all three, while a version bump goes through the `gif-patch`
  skill on each file, and the release skill sets the thumbnail GIF on the page after each
  in-game upload (which resets it to the PNG).

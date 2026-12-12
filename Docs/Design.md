# Plush Toys: design

Status: scoped, nothing built. Decisions below marked **Decided** were made by the maintainer on
2026-12-13. Items marked **Proposed** are the lead's recommendation and still open to change.
Items marked **Verify** were read from the decompile but never run in game.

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

## 2. Naming and project setup (Proposed)

| Item | Value |
|---|---|
| Mod name | Plush Toys |
| packageId and Harmony id | `shunter.plushtoys` |
| Root namespace | `PlushToys` |
| Def and Keyed prefix | `PLT_` |
| Log prefix | `[Plush Toys]` |
| Target | RimWorld 1.7 only, net10.0, from `~/dev/RimworldModTemplate` |

- Start from the template and follow its `CLAUDE.md` and `Source/1.7/Settings/CLAUDE.md`.
  `~/dev/MindTheBump` is the closest finished 1.7-only sibling.
- The template pins `Krafs.Rimworld.Ref` to `1.7.4977-alpha.1` while the installed game is
  1.7.5028. Bump the pin before writing code.
- Harmony is required (see section 11), so keep the template's `brrainz.harmony` dependency.
- **Soft DLC dependencies (Decided).** Biotech, Ideology, Anomaly and Odyssey content is optional.
  Gated defs and their DefInjected files go in compat load roots (`1.7/Mods/<Name>/` with
  `IfModActive` in `LoadFolders.xml`), never `MayRequire` in the main tree.
- Without Biotech every pawn is the Adult stage, so the toy is an adult comfort item with the mood
  thought, the stat offsets and the manipulation cost only.

## 3. The toy item

### 3.1 Why apparel and not equipment (Decided: apparel)

Equipment (the primary slot) was ruled out on two verified facts:

- `Verse.AI/Pawn_MindState.cs` (`MindStateTickInterval`) refreshes `lastCombatantTick` whenever
  `pawn.equipment?.Primary != null`, weapon or not. `PawnUtility.IsCombatant` then returns true for
  a child, which removes the non-combatant protection in `Verse.AI/AttackTargetFinder.cs`
  (`ShouldIgnoreNoncombatant`, and `NonCombatantScore` drops from 50 to 25).
- `Verse/Pawn.cs` `TryGetAttackVerb` calls `equipment.PrimaryEq.PrimaryVerb.Available()` with no
  null check, so a primary with no verbs throws. Five more sites dereference the same way
  (`GenAI.EnemyIsNear`, `FloatMenuUtility`, `PawnAttackGizmoUtility`, `DigUtility`,
  `AttackTargetFinder.GetShootingTargetScore`).

Worn apparel touches none of that code.

### 3.2 Slot: custom layer, hands group (Proposed)

- A new `ApparelLayerDef` `PLT_HeldToy` and `bodyPartGroups` = `Hands`.
- A wear slot is a (layer, body part group) pair. `ApparelUtility.CanWearTogether` returns true
  as soon as two items share no layer, so nothing on a vanilla layer can conflict with the toy,
  including modded gloves. Two toys do conflict, which gives one toy per pawn.
- On our own layer, `Hands` means only three things: the pawn needs at least one hand or finger
  to hold it (`HasPartsToWear`), the render node can hide when no hand exists
  (`linkedBodyPartsGroup`), and the toy takes a quarter of the damage from a hit to a hand
  (`ArmorUtility.ApplyArmor`). No vanilla apparel uses the `Hands` group.
- The utility slot (`Belt` layer, `Waist` group) was considered and rejected. It competes with
  shield belts and every pack, and the `Belt` layer carries hard-coded behaviour
  (`ApparelLayerDef.IsUtilityLayer`: pack rendering, "Equip" wording, the gear tab's Equipment
  block, outfit stands). The `ApparelUtility` category is also auto-allowed by the Worker and
  Soldier outfit policies. The tradeoff the maintainer wants is carried by the manipulation cost
  (section 6) instead, which taxes hands and not an unrelated slot.
- The Gear tab sorts by `bodyPartGroups[0]`, so the list must never be empty.

### 3.3 ThingDef

One def, `PLT_PlushToy`, `thingClass` `PlushToys.PlushToy` (a subclass of `Apparel`).

- Parent `ApparelBase` (not the makeable base): it supplies `CompQuality` and `CompStyleable`.
  `CompStyleable` is required for relics (section 9).
- `thingCategories`: `ApparelMisc`. No `tradeTags`, no `apparel.tags`, no `defaultOutfitTags`.
- Not made from stuff. `stackLimit` 1. `tradeNeverGenerateStacked` true.
- `graphicData`: a mod-shipped generic plush texture. It is the def-level icon (bill list,
  stockpile filters, relic precept) and the fallback when an instance has no valid animal.
- `drawerType` `RealtimeOnly`, square `drawSize`, no `uiIconPath`.
- `relicChance` 1 (section 9).
- `statBases`: `MaxHitPoints` about 60, `Flammability` 1.2, `Mass` 0.15, `Beauty` 0 or small
  positive, `EquipDelay` short, `BabyPlayGainFactor` 1.2 (section 7), `WorkToMake` 2500.

`apparel` block, each line neutralising a vanilla system that would otherwise misfire:

| Field | Value | Why |
|---|---|---|
| `layers` | `PLT_HeldToy` | own slot |
| `bodyPartGroups` | `Hands` | needs a hand |
| `developmentalStageFilter` | `Baby, Child, Adult` | default is Adult only; life-stage changes drop apparel whose filter excludes the new stage |
| `wearPerDay` | 0 | no daily wear-out |
| `careIfDamaged` | false | no tattered apparel thought |
| `careIfWornByCorpse` | false | no dead man's apparel thought, no tainted flag |
| `countsAsClothingForNudity` | false | Ideology "covered" precepts ignore layers and would count it as clothing |
| `canBeDesiredForIdeo` | false | never an ideoligion's desired apparel |
| `canBeGeneratedToSatisfyWarmth` | false | safeguard |
| `generateCommonality`, `generateAllowChance` | 0 | generated pawns never spawn wearing one |
| `wornGraphicPath` | empty | no default apparel node; only our custom node is built |
| `renderNodeProperties` | one entry, section 5 | in-hand drawing |

Hit points stay on, so a toy on the ground can burn and a toy in hand is slowly damaged by hits to
that hand. Vanilla has no repair, so this is a small permanent risk. **Verify** it feels right in
play; the alternative is `useHitPoints` false, which makes the toy indestructible.

### 3.4 Per-instance state (`PlushToy : Apparel`)

Saved in `ExposeData`:

- `PawnKindDef kind` (`Scribe_Defs`, so it survives mod list changes)
- `int lifeStageIndex` (always 0 in the first cut, stored for later)
- `bool female`, `int altIndex` (-1 for none)
- `string customName` (null for none)

Behaviour:

- Roll in `PostMake` (runs for every `ThingMaker.MakeThing`: crafting, trader stock, quest
  rewards, debug spawn). Loading a save does not call it.
- If `kind` is null after load (its mod was removed), re-roll once and log one line.
- `CanStackWith` false. A split-off copy must copy the state.
- Losing every hand part removes worn apparel without dropping it
  (`Pawn_ApparelTracker.Notify_LostBodyPart` calls `Remove`). Override `Notify_Unequipped` to
  drop the toy at the pawn when it is left with no holder. **Verify**.

### 3.5 Who holds it (Decided)

- All ages can hold one.
- **Only children pick one up on their own.** Vanilla would send every colonist to storage for
  one: `JobGiver_OptimizeApparel.ApparelScoreGain` scores it 1.0 against a threshold of 0.05.
  A Harmony postfix on `ApparelScoreGain` returns -1000 for our def unless the pawn is a child.
  Babies never run the optimiser (their think tree has no such node).
- Adults and babies get one by a player order: Force wear, or "dress other pawn" for a baby
  (`FloatMenuOptionProvider_DressOtherPawn`, valid for colonist babies).
- A non-forced toy is taken off again if the pawn's outfit policy disallows it. The default
  "Anything" policy allows it through the Apparel category.

### 3.6 Weapons (Decided: not blocked)

A pawn may hold a toy and a weapon together. No equip patches. The cost of the occupied hand is
the manipulation factor in section 6.

## 4. Appearance

### 4.1 Pool

Source: every `PawnKindDef` that is not humanlike, has `lifeStages` and a non-null
`bodyGraphicData`. Modded kinds come in automatically. Survey of the base game and DLCs:

| Category | Kinds | Comes from | Default (Proposed) |
|---|---|---|---|
| Animals | 101 | Core 58, Biotech 2, Odyssey 41 | on |
| Dryads | 8 | Ideology | on |
| Insectoids | 6 | Core 3, Odyssey 3 | off |
| Mechanoids | 24 | Core 7, Biotech 16, Odyssey 1 | off |
| Drones | 3 | Odyssey | off |
| Anomaly entities | 15 | Anomaly | off |

- Classify with `RaceProperties`: `Animal`, `Insect`, `Dryad`, `IsMechanoid`, `IsDrone`,
  `IsAnomalyEntity`. Check the narrower flags before `Animal`.
- Exclude any kind whose graphic class is `Graphic_ActivityStaged` (the fleshmass nucleus); it
  needs a live pawn's comp.
- **Selecting by distinct baby art is not viable.** Only Deer and Penguin ship a dedicated baby
  texture. Seven more (Duck, Turkey, Goat, Elk, Ibex, Sheep, Moose) reuse the female or hornless
  texture for young stages. The other 92 animals only scale the adult texture.
- **Decided:** use the youngest life stage (`lifeStages[0]`) of every eligible kind. This picks
  up baby art wherever it exists. For mechanoids stage 0 is the clean, non-ancient look.
- No rarity or weighting by animal in the first cut (Decided). The roll is uniform over the
  enabled pool. The variant roll (female or an alternate skin) follows it; alternates use their
  own weights.
- Cache the pool per play-data load from a `StaticConstructorOnStartupUtility.CallAll` postfix
  (family pattern, `~/dev/PersonaWarcasketWeapons/Source/1.7/Startup.cs`), and re-filter when the
  category settings change.

### 4.2 Building the graphic

Mirror `Verse/PawnRenderNode_AnimalPart.cs` `GraphicFor`:

1. `stage = kind.lifeStages[index]`, `g = stage.bodyGraphicData.Graphic`.
2. If an alternate is chosen: `kind.alternateGraphics[alt].GetGraphic(g)`. Alternates take
   precedence over gender and are always based on the body data. The returned graphic shares one
   mutable `GraphicData` per alternate, so read what is needed at once.
3. Else if female and `stage.femaleGraphicData` exists, use that.
4. `GetShadowlessGraphic()`, or the toy draws the animal's shadow.
5. Build a single-facing graphic from the chosen facing's material texture with
   `GraphicDatabase.Get(typeof(Graphic_Single), texture, shader, size, color, colorTwo, data,
   shaderParameters, maskPath)`. Pass the mask path explicitly (`path + "_eastm"` or
   `"_southm"`), keep `color` and `colorTwo`. Do not use `Graphic.GetCopy`; it drops the mask.

Facts that shape this:

- Several kinds share a texture and differ only by tint (grizzly and polar bear, cougar and
  panther, hare and snowhare), and many use mask shaders. Colour and mask must be preserved.
- Kinds with alternates: Horse 6, Guinea pig 5, Hermit crab 3, Bog hound 2 (plus some entities).
- All graphic and material requests must run on the main thread.
- Base-game textures are GPU-compressed in `Assets.zip`. Pixel reads are unverified, so do not
  plan on generating altered textures.
- `CutoutWithOverlay` (mechanoids) is drawn without its overlay. Acceptable.

### 4.3 Pose (Decided)

Setting "Toy pose": **Side** (default, the east-facing sprite) or **Front** (south-facing).
In the hand, Side mirrors the sprite when the pawn faces west.

### 4.4 Item graphic and icons

- Override `Thing.Graphic` (virtual) to return the cached per-instance graphic, falling back to
  `base.Graphic`. Override `DrawSize` to match.
- Do **not** override `UIIconOverride`. `Widgets.GetIconFor(Thing)` falls through to
  `thing.Graphic` and applies the UI shader with masks, so gear tab, trade, inspector and float
  menus all show the right animal with no extra code.
- On a change of animal or pose: clear the cache, call `Notify_ColorChanged()`, and if worn call
  `wearer.Drawer.renderer.SetAllGraphicsDirty()`.
- Ground size: fixed, about 0.6 of a cell (**Verify** by eye).

### 4.5 Name (Decided: in scope)

- Default label: the animal's label plus "plush toy", via a Keyed string with a placeholder
  ("deer plush toy").
- A Rename gizmo opens a `Dialog_Rename<PlushToy>` subclass; `PlushToy` implements
  `IRenameable`. With a custom name the label reads `Name (deer plush toy)`.
- Override `Label` and `LabelNoCount` (both overridable).
- Relics are not renamable; the relic precept names them.

## 5. Drawing the toy in the hand

- `apparel.renderNodeProperties` with `nodeClass` `PawnRenderNode_HeldToy` and `workerClass`
  `PawnRenderNodeWorker_HeldToy`. `Verse/DynamicPawnRenderNodeSetup_Apparel.cs` builds the node
  and assigns `node.apparel` after construction, so never read it in the constructor.
- With an empty `wornGraphicPath` no default apparel node is added and nothing errors.
- Node: `GraphicFor` returns the toy's graphic; `GetMesh` returns a small quad.
- Worker: per-facing hand offset and layer (in front for south, east and west; behind the body
  for north), mirrored for west, scaled down for children. Workers are shared singletons, so no
  per-pawn state.
- `Pawn_ApparelTracker` dirties the render tree on wear and remove, so equip and unequip need no
  code.
- A plain `PawnRenderNodeWorker` inherits no hide rules. `CanDrawNow` must handle: the setting
  off, the body hidden in bed, swimming (`NoBody` flag). Portraits should show the toy.
- `CanDrawNow` is only re-evaluated when the tree recaches. Anything outside `PawnDrawParms`
  (a setting change, drafting) needs `SetAllGraphicsDirty()` or `node.requestRecache`.
- With a weapon drawn the toy stays visible in the other hand. **Verify** by eye; fall back to
  hiding the toy while a weapon is displayed (`PawnRenderUtility.CarryWeaponOpenly` or aiming).
- **Risk:** no vanilla apparel uses `renderNodeProperties` (only hediffs, genes and traits do).
  This is the first thing to prototype.
- Setting "Show held toys" (default on). Off hides the node only; all effects still apply.

## 6. The cost: one hand (Proposed: Manipulation x0.7)

Holding a toy multiplies **Manipulation by 0.7**. The maintainer decided on a manipulation cost
in place of a weapon block; the magnitude and form below are the lead's recommendation.

Why Manipulation and not a work speed stat:

- Manipulation feeds 33 vanilla stats: weight 1 on nearly every manual work speed (mining,
  construction, plant work, general labor, smelting, tending, surgery speed and success),
  carrying capacity, shooting accuracy and melee hit chance, and weight 0.3 on yields and
  success chances.
- `WorkSpeedGlobal` could be offset from the apparel in pure XML, but it leaves combat accuracy,
  surgery and tending untouched, so every soldier and doctor could carry a toy for free mood.
- It does **not** touch a child's learning. `LearningRateFactor` has no capacity factors, and
  neither `LearningUtility` nor the learning job drivers read Manipulation. A child's chores
  (hauling capacity, plant work) are slowed.

Why x0.7:

- Vanilla anchors: a lost arm is -50%; Frail, muscle parasites and extreme plague are -30%; a
  bad back is -10%.
- 30% off all manual work and accuracy for +2 mood is plainly a bad trade for any pawn with a
  job, which is the goal. Adults also never pick one up on their own (section 3.5).
- Children do pick toys up on their own, so the cost lands on them by default. x0.5 would halve
  child labour for players who never chose that.

Why a factor and not an offset: an offset of -0.3 can push an injured or frail pawn to zero
Manipulation, which makes them incapable. A factor never reaches zero.

Implementation:

- Capacities are only modified by hediffs and genes; apparel has no capacity or stat-factor
  field. So: a `HediffDef` `PLT_HoldingToy` with one stage, `capMods` Manipulation
  `postFactor` 0.7, visible in the health tab so the cost is legible.
- The toy adds it in `Notify_Equipped` and removes it in `Notify_Unequipped`. The hediff class
  overrides `ShouldRemove` to true when the pawn wears no toy, so a missed removal heals itself.
- The factor lives in XML and is the main balance dial.

## 7. Benefits (all Decided in scope)

Children have no recreation need in 1.7 (`Joy` is Adult only). Children are served by the
Biotech Learning need, babies by the Biotech Play need. Numbers are first-cut proposals.

| # | Mechanic | Needs | Build |
|---|---|---|---|
| 1 | Mood thought while holding | Core | `ThoughtDef` + `ThoughtWorker` |
| 2 | Stat offsets while holding | Core, Biotech for learning | XML |
| 3 | "Toy play" learning activity | Biotech | 3 defs, 2 classes |
| 4 | Baby play with the toy | Biotech | 2 defs, 2 classes |
| 5 | Bonded or venerated animal bonus | Core, Ideology for venerated | `ThoughtDef` + worker |
| 6 | "Showed off plush toy" interaction | Core | 2 defs, 1 class |
| 7 | "Slept with plush toy" memory | Core | comp + def + XML patch |
| 8 | Toy near a baby boosts play | Biotech | Harmony postfix |

1. **Mood.** Situational thought, stages baby +4, child +5, adult +2.
   `developmentalStageFilter` must list `Baby, Child, Adult` (the default omits Baby).
   `nullifyingTraits` Psychopath and Anomaly's `Inhumanized`. Scale by quality in
   `ThoughtWorker.MoodMultiplier`. Side effects for free: a baby's mood drives the crying and
   giggling curves, and parents get the vanilla happy-child thoughts.
2. **Stats.** `equippedStatOffsets` (applies to worn apparel): `RestRateMultiplier` +0.05,
   `MentalBreakThreshold` -0.02. `LearningRateFactor` +0.10 is a Biotech stat, so add it with a
   patch from the Biotech compat root. No quality scaling of stats in the first cut.
3. **Toy play** (name Decided). `LearningDesireDef` `PLT_ToyPlay` + `JobDef` + a
   `LearningGiver` subclass + a `JobDriver`. `CanDo`: base checks and the child holds a toy, or
   an allowed toy is reachable in storage. `TryGiveJob`: if not holding one, give a Wear job for
   the nearest toy; otherwise the play job. The driver calls `FailOnChildLearningConditions()`
   and `LearningUtility.LearningTickCheckEnd` each tick for `job.def.learningDuration`. Growth
   points follow the Learning need level, so no further hook is needed. Needs an icon.
4. **Baby play.** `BabyPlayDef` `PLT_PlayPlush` + `BabyPlayGiver` subclass + a
   `JobDriver_BabyPlay` subclass modelled on `JobDriver_PlayStatic`. `CanDo`: the adult or the
   baby holds a toy. Pass the toy as `playSource` to `BabyPlayUtility.PlayTickCheckEnd`, which
   applies the toy's `BabyPlayGainFactor`. `WorkGiver_PlayWithBaby` picks up new defs by itself.
   **Verify** that the stat reads from an item def.
5. **Bonded or venerated animal.** A second small thought (+2) when the toy's race matches a
   living bonded animal of the pawn (`PawnRelationDefOf.Bond`) or `pawn.Ideo.IsVeneratedAnimal`.
6. **Showed off.** `InteractionWorker` with `RandomSelectionWeight` 0.02 when the initiator
   holds a toy; the recipient gets a small `Thought_MemorySocial` (+opinion). Babies cannot
   initiate. Needs rule pack text.
7. **Slept with.** A `ThingComp` added to the Human race def by XML patch, overriding
   `Notify_AddBedThoughts(Pawn)` to grant a one-day +2 memory when the pawn holds a toy. Alien
   races are not covered (ledgered).
8. **Toy near a baby (Decided: in, since Harmony is already required).** Postfix on
   `BabyPlayUtility.GetRoomPlayGainFactors`: if the baby holds a toy, or one lies in the room
   within 9.9 cells, multiply once by 1.1. Vanilla hard-codes this bonus to `BabyDecoration`.

## 8. Choosing the animal

Setting "Animal choice": **Editable** or **Random** (gacha). Default Editable (Proposed).

- Random: the roll at creation is final and no gizmo is shown.
- Editable: a "Choose animal" gizmo on the toy, on the ground
  (`ThingComp.CompGetGizmosExtra` or `Thing.GetGizmos`) and while held
  (`CompGetWornGizmosExtra`). Worn gizmos are yielded for any selected pawn, so gate on a
  player-controlled wearer. Hide under multi-selection (family pattern,
  `~/dev/UniqueWeaponsUnbound/Source/1.6/Comps/CompCustomizeGizmo.cs`). There is no hook for
  inventory items.
- Picker: our own `Window`. Vanilla has no reusable grid picker. Model the grid on
  `RimWorld/Dialog_SelectXenotypeIcon.cs`, the search on `QuickSearchWidget`, and the family's
  `~/dev/UniqueWeaponsUnbound/Source/1.6/UI/Dialog_WeaponCustomization.Texture.cs`. One cell per
  kind, drawn with our own graphic in the current pose, with the kind label as tooltip. When the
  selected kind has variants (female art, alternate skins) show a variant strip below the grid.
  Commit on Accept.
- Relics never show the gizmo.
- **Not on the bill (Decided).** No per-bill choice.

## 9. Relics (Decided, Ideology)

- `relicChance` > 0 on the def makes it a relic candidate (`RimWorld/PreceptWorker_Relic.cs`).
- `Precept_Relic.GenerateRelic` calls `ThingMaker.MakeThing` (our normal roll runs), forces
  Legendary quality, then sets `StyleSourcePrecept`, which needs `CompStyleable`.
- Harmony postfix on `Precept_Relic.GenerateRelic`: if the result is a `PlushToy` and
  `__instance.ideo.VeneratedAnimals` is not empty, re-roll among the kinds whose race is one of
  those animals, ignoring the category settings. With no venerated animal the normal roll stands.
- The read happens when the relic thing is generated (when its quest resolves), so it uses the
  ideoligion's venerated animals at that moment. The relic precept in the ideoligion screen
  shows the generic def icon, because no thing exists yet.
- A relic's animal and name are locked.

## 10. Crafting (Decided)

- Both tailoring benches via `recipeMaker`: `recipeUsers` `ElectricTailoringBench` and
  `HandTailoringBench`, `workSkill` Crafting, `workSpeedStat` `GeneralLaborSpeed`,
  `effectWorking` `Tailor`, `soundWorking` `Recipe_Tailor`.
- `costList`: **35 Cloth**, fixed. Not stuff-based (stuff colour would tint the animal texture
  and enable the human leather thought).
- `WorkToMake` 2500 (Decided; vanilla kid romper 2000, T-shirt 1600, cowboy hat 1800; Thrumbo Plushie 3200). Quality from the crafter. No research prerequisite (Proposed).
- `unfinishedThingDef`: a fixed-cost one (`UnfinishedBelt` is the vanilla pattern with
  `stuffCategories Inherit="false"`); `UnfinishedApparel` is stuff-based. **Verify**.
- `useIngredientsForColor` false.

## 11. Harmony patches

| Target | Kind | Purpose |
|---|---|---|
| `JobGiver_OptimizeApparel.ApparelScoreGain` | postfix | only children auto-pickup |
| `BabyPlayUtility.GetRoomPlayGainFactors` | postfix | toy near a baby boosts play (Biotech) |
| `Precept_Relic.GenerateRelic` | postfix | venerated animal for relics (Ideology) |
| `StaticConstructorOnStartupUtility.CallAll` | postfix | rebuild the pool per play-data load |

Patch from `ModInit`'s static constructor, each class in its own try/catch (template pattern).

## 12. Settings

Follow `Source/1.7/Settings/CLAUDE.md` (gated rows stay visible and disabled, forced values,
coloured DLC names).

| Setting | Type | Default |
|---|---|---|
| Show held toys | toggle | on |
| Toy pose | Side / Front | Side |
| Animal choice | Editable / Random | Editable |
| Animals | toggle | on |
| Dryads (Ideology) | toggle | on |
| Insectoids | toggle | off |
| Mechanoids | toggle | off |
| Drones (Odyssey) | toggle | off |
| Anomaly entities (Anomaly) | toggle | off |

Pose and display changes must dirty the render tree of every pawn holding a toy and the toy
graphic caches. Category changes re-filter the pool; existing toys keep their animal.

## 13. Art and text needed

- Generic plush texture (def icon and fallback).
- Gizmo icons: choose animal, rename.
- Learning desire icon for Toy play; interaction symbol for showing off.
- Preview image and Workshop text.
- Mod-shipped textures are re-resolved through getters, never held in plain statics.
- Player-facing text follows `~/dev/rimworld-l10n/languages/English.md`.

## 14. Build order

1. Repo from the template, pin bump, def with the generic texture, craftable at the benches.
2. Per-instance graphic and icons, random roll, save and load. Check ground, gear tab, trade.
3. In-hand render node. Check all facings, child and adult, bed, swimming, portrait, a drawn
   weapon, and that a child holding a toy is still a non-combatant.
4. Manipulation hediff and the auto-pickup patch.
5. Mood thought and stat offsets.
6. Settings, picker window, rename.
7. Biotech: Toy play, baby play, room boost.
8. Bonded and venerated thought, relic patch, interaction, slept-with memory.

## 15. Still to verify in game

- The apparel render node path end to end (no vanilla precedent).
- Hand offsets, sizes and layering by eye, including with a weapon drawn.
- `BabyPlayGainFactor` read from an item def.
- The unfinished thing def for a fixed-cost product at the tailoring bench.
- Toy drop on losing all hand parts.
- Relic generation with `CompStyleable` on our def.
- Whether existing saves' outfit policies include a newly added apparel def.
- Behaviour with alien race frameworks and animals using unusual graphic classes.

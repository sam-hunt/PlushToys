# Plush Toys: design

Status: first cut coded (all of section 14), boot-tested, not yet checked in a running colony
(section 15). Decisions marked **Decided** were made by the maintainer on 2026-12-13. Items marked **Proposed** are the lead's recommendation and still open
to change. Items marked **Verify** can only be settled in a running game; everything else was
read from the decompile.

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

### 3.2 Slot: custom layer, hands group (Decided)

- A new `ApparelLayerDef` `PLT_HeldToy` and `bodyPartGroups` = `Hands`. The layer def needs only
  a `drawOrder` (a sort key for the worn list); it is not a utility layer, so the wording is
  "Force wear" and the toy lists under Apparel in the gear tab.
- A wear slot is a (layer, body part group) pair. `ApparelUtility.CanWearTogether` returns true
  as soon as two items share no layer, so nothing on a vanilla layer can conflict with the toy,
  including modded gloves. Two toys do conflict, which gives one toy per pawn.
- No vanilla or DLC apparel uses the `Hands` group. In the human body it holds the hand and its
  five fingers on each side (the arm is `Arms`). On our own layer the group means two things:
  - The pawn needs at least one hand or finger left to hold a toy (`HasPartsToWear`).
  - The toy takes a quarter of every sharp, blunt or heat hit to a hand or finger
    (`ArmorUtility`, a direct group match), and is destroyed at 0 hit points.
- The utility slot (`Belt` layer, `Waist` group) was considered and rejected. It competes with
  shield belts and every pack, and the `Belt` layer carries hard-coded behaviour
  (`ApparelLayerDef.IsUtilityLayer`: pack rendering, "Equip" wording, the gear tab's Equipment
  block, outfit stands). The `ApparelUtility` category is also auto-allowed by the Worker and
  Soldier outfit policies. The tradeoff the maintainer wants is carried by the manipulation cost
  (section 6) instead, which taxes hands and not an unrelated slot.
- The Gear tab sorts by `bodyPartGroups[0]`, so the list must never be empty.

### 3.3 ThingDef

One def, `PLT_PlushToy`, `thingClass` `PlushToys.PlushToy` (a subclass of `Apparel`).

- Parent `ApparelBase` (not the makeable base). It supplies `CompQuality`, `CompStyleable`,
  `CompForbiddable` and `CompColorable`, and nothing else the def needs: `thingCategories`, the
  whole `apparel` block, `costList`, `Mass` and the full `recipeMaker` (section 10) are ours to
  write. `CompStyleable` is required for relics (section 9).
- Inherited values to override: `drawerType` (`MapMeshOnly`), `smeltable` (true), `Beauty` (-3),
  `MaxHitPoints` (100), `Flammability` (1.0). `DeteriorationRate` 2 and `burnableByRecipe` true
  stay: a toy left outdoors wears down and an unwanted one can be burned.
- `CompColorable` stays (setting `Apparel.DesiredColor` logs an error without it), but our
  graphic ignores the toy's own colour. **Verify** that a dyed toy looks unchanged.
- `thingCategories`: `ApparelMisc`. No `tradeTags`, no `apparel.tags`, no `defaultOutfitTags`.
- Not made from stuff. `stackLimit` 1. `tradeNeverGenerateStacked` true. `smeltable` false.
- `graphicData`: a mod-shipped generic plush texture. It is the def-level icon (bill list,
  stockpile filters, relic precept) and the fallback when an instance has no valid animal.
- `drawerType` `RealtimeOnly`, square `drawSize`, no `uiIconPath`.
- `relicChance` 1 (section 9).
- `statBases`: `MaxHitPoints` 60, `Flammability` 1.2, `Mass` 0.15, `Beauty` 0, `EquipDelay` 1
  (dressing a baby waits this long), `WorkToMake` 2500. No Biotech stat here (section 2).

`apparel` block, each line neutralising a vanilla system that would otherwise misfire:

| Field | Value | Why |
|---|---|---|
| `layers` | `PLT_HeldToy` | own slot |
| `bodyPartGroups` | `Hands` | needs a hand |
| `developmentalStageFilter` | `Baby, Child, Adult` | default is Adult only; every wear path checks it, and life-stage changes drop apparel whose filter excludes the new stage. No vanilla apparel lists `Baby`. |
| `wearPerDay` | 0 | no daily wear-out |
| `careIfDamaged` | false | no tattered apparel thought |
| `careIfWornByCorpse` | false | no dead man's apparel thought, no tainted flag |
| `countsAsClothingForNudity` | false | Ideology "covered" precepts ignore layers and would count it as clothing |
| `canBeDesiredForIdeo` | false | never an ideoligion's desired apparel |
| `canBeGeneratedToSatisfyWarmth` | false | safeguard |
| `wornGraphicPath` | empty | no default apparel node and nothing logged; only our custom node is built |
| `renderNodeProperties` | one entry, section 5 | in-hand drawing |

`apparel.drawData` and `apparel.parentTagDef` are read only on the `wornGraphicPath` branch, so
they do nothing here; the node properties carry both.

`generateCommonality` and `generateAllowChance` (fields of the ThingDef itself, not of the
`apparel` block) are 0, so generated pawns never spawn wearing one.

**Hit points stay on (Decided).** A toy on the ground can burn and a toy in hand is damaged by
hits to that hand. Vanilla has no item repair, so this is a small permanent risk.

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
- `CanStackWith` false. With `stackLimit` 1 a toy is never split, so no copy has to carry the
  state.
- `Notify_Equipped(Pawn)` and `Notify_Unequipped(Pawn)` are the wear hooks (virtual on `Thing`;
  `Apparel` overrides the first, so call `base`). Every add and every removal goes through them,
  including destruction. Neither runs when a save loads.
- **Losing every hand part.** `Pawn_ApparelTracker.Notify_LostBodyPart` calls `Remove`, which
  leaves the toy unspawned, unowned and undestroyed: it vanishes from the game. An override of
  `Notify_Unequipped` cannot fix this, because a normal drop and a move to inventory look the
  same at that moment (no owner, not yet spawned) and placing the toy there would double-spawn
  it. Instead a Harmony prefix on `Notify_LostBodyPart` handles each worn toy that no longer
  passes `HasPartsToWear`: `TryDrop` at the pawn when it is on a map (forbidden unless the
  pawn is the player's), else `TryMoveToInventory`. Vanilla's loop then finds nothing of ours
  to remove.
- **Statues (Odyssey).** `CompStatue` stores only the def of each worn apparel and rebuilds it
  with `MakeThing`, so a statue would show a freshly rolled animal. First cut: the render node
  draws nothing on a statue. Carrying the animal over is ledgered.

### 3.5 Who holds it (Decided)

- All ages can hold one.
- **Only children pick one up on their own.** Vanilla would send every colonist to storage for
  one: `JobGiver_OptimizeApparel.ApparelScoreGain` (`static float (Pawn pawn, Apparel ap,
  List<float> wornScoresCache)`) scores it 1.0 against a threshold of 0.05. A Harmony postfix
  returns -1000 for our def unless the pawn is a child. The optimiser takes a worn item off only
  when the policy disallows it, never by score, so the postfix cannot strip a toy an adult holds.
- The optimiser only considers toys that are in storage, unforbidden and allowed by the pawn's
  policy. A child holding a toy at half hit points or less swaps it for a fresh one.
- Babies never run the optimiser (their think tree has no such node).
- Adults and babies get one by a player order: Force wear, or "Force X to wear" for another pawn
  (`FloatMenuOptionProvider_DressOtherPawn`; any colonist is a valid target, babies included).
  Both mark the toy forced, and a forced toy is never taken off automatically.
- A non-forced toy is taken off again if the pawn's outfit policy disallows it. Of the default
  policies, Anything and Nudist allow the toy; Worker, Soldier, Slave and Spacefarer do not.
- A toy survives every life-stage change, since its filter lists all three stages.
- **Adding the mod to a running save (Decided: left to the player).** Filters save a list of
  allowed defs, so a new def is unticked in every existing apparel policy and stockpile. Until
  the player ticks it, children do not fetch toys and toys are not hauled to storage; forced
  toys work at once. This is vanilla behaviour for any added item. The Workshop page says so; an
  automatic fix is ledgered.

### 3.6 Weapons (Decided: not blocked)

A pawn may hold a toy and a weapon together. No equip patches. The cost of the occupied hand is
the manipulation factor in section 6.

## 4. Appearance

### 4.1 Pool

Source: every `PawnKindDef` that is not humanlike, has `lifeStages` and a non-null
`bodyGraphicData`. Modded kinds come in automatically. Survey of the base game and DLCs:

| Category | Kinds | Comes from | Default (Decided) |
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
4. Take the chosen facing's material from that graphic (`MatEast` or `MatSouth`) and wrap it in
   our own `Graphic_ToyFace`, which returns that one material for every rotation. The material
   already carries shader, colour, second colour and mask, so no texture or mask path is
   rebuilt, and with no `GraphicData` of its own the wrapper draws no shadow. The material came
   from `MaterialPool`, which is what lets the icon code swap in the UI shader.
5. A kind that ships only a west texture has `EastFlipped` set; the wrapper then mirrors its
   mesh, and the in-hand node flips once more.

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
  `base.Graphic`. Override `DrawSize` to match. On the ground the graphic is wrapped in
  `Graphic_RandomRotated` with the def's angle, as the def's own graphic is, so a toy lies at a
  slight tilt like other apparel.
- Override the `DrawColor` getter to return the art's tint. `Widgets.GetIconFor` colours an icon
  with `thing.DrawColor` when the shader has no UI variant. It also makes dyeing a toy change
  nothing visible.
- Toys do not hold a graphic for good: `ToyGraphics.Version` goes up when the pose changes or
  play data reloads, and each toy re-resolves when its own version is behind.
- Do **not** override `UIIconOverride`. `Widgets.GetIconFor(Thing)` falls through to
  `thing.Graphic` and applies the UI shader with masks, so gear tab, trade, inspector and float
  menus all show the right animal with no extra code.
- On a change of animal: clear the toy's cache, call `Notify_ColorChanged()`, and if worn call
  `wearer.Drawer.renderer.SetAllGraphicsDirty()`. On a change of pose: bump the version and
  dirty every holder.
- Ground size: fixed, about 0.6 of a cell (**Verify** by eye).

### 4.5 Name (Decided: in scope)

- Default label: the animal's label plus "plush toy", via a Keyed string with a placeholder
  ("deer plush toy").
- A Rename gizmo opens a `Dialog_Rename<PlushToy>` subclass; `PlushToy` implements
  `IRenameable`. With a custom name the label reads `Name (deer plush toy)`.
- Override `Label` and `LabelNoCount` (both overridable). The result must still pass through the
  base comp transform: `ThingWithComps.LabelNoCount` lets `CompStyleable` turn the label into
  the relic's "Name, Relic", which a plain override would lose.
- Relics are not renamable; the relic precept names them.

## 5. Drawing the toy in the hand

No vanilla apparel uses `renderNodeProperties` (only hediffs, genes and traits do), but the path
was read end to end and is simple. Closest things to copy: the Biotech tail genes
(`GeneDefs_Cosmetic.xml`: a body attachment with per-facing offsets and layers) and the Anomaly
tentacle arm (`Hediffs_BodyParts_Prosthetic.xml`: `childScale`, per-facing flip).

**Construction** (`Verse/DynamicPawnRenderNodeSetup_Apparel.cs`):

- For each worn apparel with node properties, the node is built by
  `Activator.CreateInstance(nodeClass, pawn, props, tree)`, so `PawnRenderNode_HeldToy` needs a
  public `(Pawn, PawnRenderNodeProperties, PawnRenderTree)` constructor.
- `node.apparel` is assigned after construction, and the base constructor calls the virtual
  `MeshSetFor`. So neither the constructor nor `MeshSetFor` may read `apparel`. `GraphicFor`
  runs later, on the main thread, with `apparel` set.
- The node is attached to `props.parentTagDef`, or the tree root when unset.
- With a `GraphicFor` override no `texPath` is needed; `workerClass` is
  `PawnRenderNodeWorker_HeldToy`.

**Parent and hiding (Decided: hidden while swimming, shown in every bed).**

- Leave `parentTagDef` unset, so the node hangs off the tree root. A node is skipped whenever
  its parent cannot draw, and the `Body` node does not draw in a bed that hides the sleeper, so
  a toy parented to `Body` would vanish in an ordinary bed.
- `CanDrawNow` is the base check, the "Show held toys" setting, and one hide rule: outside
  portraits, no toy under the `NoBody` flag. Only swimming sets that flag; a bed hides the body
  through the bed def (`bed_showSleeperBody`), not the flag.
- **In a bed that hides the body** (ordinary beds, hospital beds and bedrolls;
  `bed_showSleeperBody` false) the body and its apparel are not drawn, only the head, with the
  tree root shifted so the head lands on the pillow. The toy keeps its normal in-hand placement,
  so it lies over the bed where the hidden torso's hand would be. No bed-specific offset: a toy
  beside the head would clutter the pillow. **Verify** by eye, including a double bed.
- A crib shows the sleeper's body, and a baby carried by an adult is drawn through the carrier
  with its own tree; both use the same placement.
- The base worker already handles invisibility, damage flash and facing.
- `linkedBodyPartsGroup` is not needed: losing the last hand removes the toy itself.

**Layer.** A node's layer is absolute, not relative to its parent, and is clamped to -10..100.
The body's apparel starts at 20, the head is 50, and the weapon node is 90 (-10 facing north).
The toy sits above body apparel and below the weapon for south, east and west, and behind the
body for north. A toy cannot get behind a north-facing weapon (both at the floor). **Verify**.

**Position.** Per-facing offsets in `drawData`, on the side opposite the weapon. A carried weapon
sits at (0, -0.22) facing south, (+0.22, -0.22) east, (-0.22, -0.22) west and (0, -0.11) north,
scaled by the life stage's `equipmentDrawDistanceFactor`. An east-only offset is mirrored for
west automatically, and `flip` mirrors the sprite.

**Scale.** Nothing scales a node by age except its mesh. Leave `overrideMeshSize` unset, so the
mesh follows the life stage's body width (baby 0.95, child 1.125, adult 1.5), and shrink it with
`drawSize`; set `scaleOffsetByBodySize` so the offsets shrink too. The graphic's own `drawSize`
plays no part in a node (`ScaleFor` reads it only for animation graphic states), so the hand
uses the same graphic as the ground. The body mesh is square, so the worker's `ScaleFor`
applies the art's own proportions for a kind whose `drawSize` is not square. **Verify** by eye.

**Threading and caches.**

- The worker runs inside a parallel job. `CanDrawNow`, `GetMaterial`, `GetMesh`, `OffsetFor`,
  `ScaleFor` and `LayerFor` must not create Unity assets, call `GraphicDatabase` or
  `MaterialPool`, or use `Rand`. Workers are shared singletons, so no per-pawn state.
- `CanDrawNow` is re-run when the draw parameters change (facing, posture, bed, carried thing,
  swimming, dead, flags). Offsets and scale are evaluated every frame. Neither notices a setting
  change, drafting or a weapon appearing.
- A zoomed-out pawn is drawn from a baked atlas frame that only `SetAllGraphicsDirty()`
  refreshes. So a settings change calls `SetAllGraphicsDirty()` on every holder, and the toy's
  visibility must not depend on state that changes without a tree rebuild.
- `Pawn_ApparelTracker` dirties the render tree on wear and remove, and the tree is rebuilt on a
  life-stage change, so equip, unequip and growing up need no code.

**Other rules.**

- `rotDrawMode` `Fresh, Rotting`: no toy on a dessicated corpse.
- Nothing on a statue (section 3.4).
- Portraits show the toy (the base worker draws in portraits).
- With a weapon drawn the toy stays visible in the other hand. **Verify** by eye. Hiding it while
  a weapon is displayed is a poor fallback, because drafting does not refresh the atlas frame.
- Fallback if the node path disappoints: `Apparel.DrawWornExtras()` is virtual and called every
  frame, but not in portraits and not for a carried baby.
- Setting "Show held toys" (default on). Off hides the node only; all effects still apply.

## 6. The cost: one hand (Decided: Manipulation x0.7)

Holding a toy multiplies **Manipulation by 0.7**.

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
- Jobs that need Manipulation at all (hauling, feeding a baby, eating) only check that it is
  above zero, so the factor never locks a pawn out. One free side effect: social fight chance
  scales with Manipulation and falls to a little over half.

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
  field. So: a `HediffDef` `PLT_HoldingToy` with one stage (capacity mods live on the stage),
  `capMods` Manipulation `postFactor` 0.7 (vanilla precedent: psychic hangover), no body part,
  visible in the health tab so the cost is legible.
- The def must be inert to every cure and health check: `isBad` false, `everCurableByItem`
  false, `duplicationAllowed` false, and no comps or hediff givers (which also keeps world pawns
  holding a toy mothballable). It is not tendable and has no price impact by default.
- The toy adds it in `Notify_Equipped` (only when the pawn does not have it already) and removes
  it in `Notify_Unequipped` (guarding a null `pawn.health`, since this also runs while a pawn is
  destroyed). The hediff is saved with the pawn, so loading needs nothing. The hediff class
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
| 7 | "Slept with plush toy" memory | Core | Harmony postfix + def |
| 8 | Toy near a baby boosts play | Biotech | Harmony postfix |

1. **Mood.** Situational thought, stages baby +4, child +5, adult +2.
   `developmentalStageFilter` must list `Baby, Child, Adult` (the default omits Baby), and
   `validWhileDespawned` must be set or a carried baby loses the thought. `nullifyingTraits`
   Psychopath. Inhumanized is a hediff, not a trait: the worker returns inactive on
   `pawn.Inhumanized()`, which is safe without Anomaly and needs no gated XML. Scale by quality
   in `ThoughtWorker.MoodMultiplier`. Side effects for free: a baby's mood drives the crying and
   giggling curves, and parents get the vanilla happy-child thoughts once a child's mood passes
   60%.
2. **Stats.** `equippedStatOffsets` (applied to worn apparel by `StatWorker`):
   `RestRateMultiplier` +0.05, `MentalBreakThreshold` -0.02. `LearningRateFactor` +0.10 is a
   Biotech stat, so add it with a patch from the Biotech compat root. No quality scaling of
   stats in the first cut.
3. **Toy play** (name Decided). `LearningDesireDef` `PLT_ToyPlay` + `JobDef` + a
   `LearningGiver` subclass + a `JobDriver`.
   - **How often (Decided: a plain random activity).** A child has two active desires, redrawn
     at random every 20000 to 40000 ticks by `selectionWeight`. Toy play joins that draw at
     weight 1 (the vanilla total is 8.5) and is never gated on the colony owning a toy, like the
     vanilla activities: `CanGiveDesire` stays true. Holding a toy does not make it active.
   - `CanDo`: base checks, and the child holds a toy or an allowed toy is reachable in storage.
     `TryGiveJob`: if not holding one, a Wear job for the nearest toy; otherwise the play job.
   - The driver follows the sky dreaming driver: `FailOnChildLearningConditions()`, then one
     toil calling `LearningUtility.LearningTickCheckEnd(pawn, delta)` for
     `job.def.learningDuration`. Growth points follow the Learning need level, so no further
     hook is needed. The child plays where it stands, and the job ends if the toy leaves its
     hand. After fetching a toy the child draws its next activity afresh, so play may not
     follow at once.
   - `iconPath` is required (the need bar draws it).
4. **Baby play.** `BabyPlayDef` `PLT_PlayPlush` + `BabyPlayGiver` subclass + a
   `JobDriver_PlayStatic` subclass. The vanilla driver passes its cached, saved
   `roomPlayGainFactor` as the play factor and only computes it while negative, so ours fills
   it first (room factor times the toy's) and restates none of the vanilla body.
   - `CanDo`: the adult or the baby holds a toy. An adult is always required; a baby cannot play
     alone.
   - **How often (Decided: random).** `WorkGiver_PlayWithBaby` takes the first doable play type
     in random order, so toy play is one option among the vanilla ones. No patch.
   - **The toy's gain factor (Proposed).** The play factor is multiplied by 1 + 0.2 x the
     toy's quality factor (1.2 at normal; `ToyUtility.QualityFactor`), and no `playSource` is
     passed. Putting `BabyPlayGainFactor` on the def instead would need a Biotech patch,
     cannot scale with quality (the stat has no quality part), scales the adult's recreation by
     quality as a side effect, and makes every toy lying in a room count +8 toward the Playroom
     role. The price is that the factor is not shown as a stat; the description states it.
5. **Bonded or venerated animal.** A second small thought (+2) when the toy's race matches a
   living bonded animal of the pawn (`PawnRelationDefOf.Bond`) or
   `pawn.Ideo.IsVeneratedAnimal(kind.race)` (the overload takes the race `ThingDef` and is false
   without Ideology).
6. **Showed off.** A custom `InteractionWorker` with `RandomSelectionWeight` 0.02 when the
   initiator holds a toy (chitchat is 1); the recipient gets a small `Thought_MemorySocial`
   (+opinion). Babies cannot initiate. The def needs a `symbol` texture and rule pack text.
7. **Slept with (Proposed: a postfix, not a comp).** `Pawn.Notify_AddBedThoughts()` runs once
   the pawn has slept a while. A Harmony postfix on it grants a one-day +2 memory when the pawn
   holds a toy. This replaces the earlier plan of a comp patched onto the Human race def, and
   covers every humanlike race.
8. **Toy near a baby (Decided: in, since Harmony is already required).** Postfix on
   `BabyPlayUtility.GetRoomPlayGainFactors` (`static float (Pawn baby)`): if the baby holds a
   toy (checked on `baby.apparel`; worn things are not in the room's list), or one lies in the
   room within 9.9 cells, multiply once by 1.1. Vanilla hard-codes this bonus to
   `BabyDecoration`; ours stacks with it. Each play job reads the value once, at its start.

## 8. Choosing the animal

Setting "Animal choice": **Editable** or **Random** (gacha). Default Editable (Decided).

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

- `relicChance` != 0 is the only condition for a relic candidate
  (`RimWorld/PreceptWorker_Relic.cs`), and it is also the pick weight. Vanilla relics weigh 1 to
  5, so at 1 a plush relic is rare.
  A relic def without `CompStyleable` is a config error.
- `Precept_Relic.GenerateRelic()` (public, no parameters, returns the `Thing`) calls
  `ThingMaker.MakeThing` (our normal roll runs), forces Legendary quality, then sets
  `StyleSourcePrecept`.
- Harmony postfix on `Precept_Relic.GenerateRelic`: if the result is a `PlushToy` and
  `__instance.ideo.VeneratedAnimals` is not empty, re-roll among the kinds whose race is one of
  those animals, ignoring the category settings. The list holds race `ThingDef`s, so match on
  `kind.race`. With no venerated animal the normal roll stands.
- The read happens when the relic thing is generated (when its quest resolves), so it uses the
  ideoligion's venerated animals at that moment. The relic precept in the ideoligion screen
  shows the generic def icon, because no thing exists yet.
- A relic's animal and name are locked. A relic is `thing.StyleSourcePrecept is Precept_Relic`.
- A relic that is destroyed (burned, or worn down in a hand) fires the vanilla relic-lost
  consequences, like any relic.

## 10. Crafting (Decided)

- **Crafting spot and both tailoring benches** via `recipeMaker`: `recipeUsers` `CraftingSpot`,
  `HandTailoringBench` and `ElectricTailoringBench`, `workSkill` Crafting, `workSpeedStat`
  `GeneralLaborSpeed`, `effectWorking` `Tailor`, `soundWorking` `Recipe_Tailor`. `ApparelBase`
  supplies no `recipeMaker`, so all of it is written out.
- No research prerequisite. Both benches need Complex clothing, which Lost Tribe starts without;
  the crafting spot is what lets a tribal colony make a toy from the start.
- `costList`: **35 Cloth**, fixed. Not stuff-based (stuff colour would tint the animal texture
  and enable the human leather thought).
- `WorkToMake` 2500 (Decided; vanilla kid romper 2000, T-shirt 1600, cowboy hat 1800; Thrumbo
  Plushie 3200). Quality from the crafter.
- `unfinishedThingDef` `UnfinishedMask`: a Core def with no stuff and the unfinished-apparel
  texture. With no stuff the label reads "unfinished" plus the product's label, so "mask" is
  never shown. `UnfinishedApparel` is stuff-based and would name and tint itself after the cloth.
- `useIngredientsForColor` false.

## 11. Harmony patches

| Target | Kind | Purpose |
|---|---|---|
| `JobGiver_OptimizeApparel.ApparelScoreGain` | postfix | only children auto-pickup |
| `Pawn_ApparelTracker.Notify_LostBodyPart` | prefix | drop the toy when the last hand is lost |
| `Pawn.Notify_AddBedThoughts` | postfix | "slept with plush toy" memory |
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

- Generic plush texture (def icon and fallback). A placeholder is enough until step 3.
- Gizmo icons: choose animal, rename.
- Learning desire icon for Toy play; interaction symbol for showing off.
- Preview image and Workshop text. The Workshop text notes that on an existing save the toy has
  to be ticked in apparel policies and stockpiles (section 3.5).
- Mod-shipped textures are re-resolved through getters, never held in plain statics.
- Player-facing text follows `l10n/languages/English.md`.

## 14. Build order

1. The def with a placeholder generic texture, the layer def, craftable at the spot and benches,
   wearable by a baby, a child and an adult. Check the boot log, the gear tab and Force wear.
2. In-hand render node, drawing the generic texture. This is the one part with no vanilla
   precedent, so it comes before anything is built on it. Check all facings, baby, child and
   adult, a bed (single and double), a bedroll, a crib, a carried baby, swimming, portrait,
   zoomed out, a drawn weapon, and that a child holding a toy is still a non-combatant.
3. Per-instance graphic and icons, random roll, save and load. Check ground, hand, gear tab,
   trade.
4. Manipulation hediff, the auto-pickup patch and the lost-hand patch.
5. Mood thought and stat offsets.
6. Settings, picker window, rename.
7. Biotech: Toy play, baby play, room boost.
8. Bonded and venerated thought, relic patch, interaction, slept-with memory.

## 15. Still to verify in game

- The apparel render node end to end (read as sound in the decompile, never run).
- Hand offsets, sizes and layering by eye for all three ages, including with a weapon drawn and
  facing north, where toy and weapon share a layer.
- The toy lying over the bed in beds that hide the body, single and double.
- Zoomed-out (atlas) drawing and the "Show held toys" toggle.
- A dyed toy looks unchanged.
- The lost-hand drop, on a map and in a caravan.
- Relic generation and the relic label with our `Label` override.
- Behaviour with alien race frameworks and animals using unusual graphic classes.

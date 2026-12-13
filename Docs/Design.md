# Plush Toys: design

Status: first cut coded (all of section 14) plus the Proposed additions in sections 3.4, 3.5,
3.7, 7 and 8.1. Boot-tested, and checked in a running game through the visual probe's
screenshots and checks (section 15), but not yet played in a colony. Decisions marked
**Decided** were made by the maintainer on 2026-12-13. Items marked **Proposed** are the lead's
recommendation and still open to change. Items marked **Verify** can only be settled in a
running game; everything else was read from the decompile.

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
- `thingCategories`: `ApparelMisc`. `tradeTags`: `Clothing` (section 3.7). No `apparel.tags`, no
  `defaultOutfitTags`.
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
`apparel` block) are 0, so vanilla's apparel generator never picks one. The only way a generated
pawn gets a toy is the patch in section 3.7.

**Hit points stay on (Decided).** A toy on the ground can burn and a toy in hand is damaged by
hits to that hand. Vanilla has no item repair, so this is a small permanent risk.

### 3.4 Per-instance state (`PlushToy : Apparel`)

Saved in `ExposeData`:

- `PawnKindDef kind` (`Scribe_Defs`, so it survives mod list changes)
- `int lifeStageIndex` (always 0 in the first cut, stored for later)
- `bool female`, `int altIndex` (-1 for none)
- `string customName` (null for none)
- The memorial state (section 8.1): a flag, the remembered animal's name and the list of
  mourners (pawn references)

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
- **Statues (Odyssey; Proposed).** `CompStatue` stores only the def of each worn apparel and
  rebuilds it with `MakeThing`, so the statue's copy of the toy rolls a fresh animal. Its two
  empty `_HookForMods` methods are the way in: a postfix on `CreateSnapshotOfPawn_HookForMods`
  stores the held toy's look in the statue's saved mod-data dictionary (as a `ToySnapshot`, an
  `IExposable`, which that dictionary's deep save requires), and a postfix on
  `InitFakePawn_HookForMods` applies it to the rebuilt toy. The fake pawn's apparel is added
  without `Wear`, so it gets no hediff and the toy has no wearer. A statue saved before this
  existed, or whose animal's mod is gone, keeps the rolled look. The custom name is not kept.
  Drawing is in section 5.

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
- **Adding the mod to a running save (Proposed: allowed once, automatically).** Filters save a
  list of allowed defs and nothing in the game re-adds a def that appeared later, so the toy
  would be unticked in every existing apparel policy and stockpile: no child would fetch one and
  none would be hauled to storage. `GameComponent_AllowToysOnce` fixes that the first time such
  a save loads (a saved flag; a new game sets it without touching anything, because fresh
  filters are built from categories and already include the toy).
  - The rule is "this filter would have included the toy": it already allows a whole reference
    set of **Core** defs. Core only, because a DLC or mod added after the save was made would
    read as "the player unticked this".
  - Storage: the reference set is every other Core def in the toy's category (`ApparelMisc`:
    shirts, pants, parka, duster and so on), less what the storage's parent settings forbid.
    Leaving one of those unticked leaves the toy alone. Storage is every stockpile zone, every
    player storage building and every storage group on every map (a bookcase can never take a
    toy). Hit-point and quality ranges and special filters are left alone.
  - Apparel policies: the policy allows every Core apparel def (the default Anything policy), or
    every Core apparel def that covers neither legs nor torso (the default Nudist policy). Those
    are the two default policies a fresh game lets the toy into. The category rule does not
    work for policies: the default Worker policy allows all the ordinary clothes through their
    outfit tag, which the toy does not have.
  - Not reached: storage that is not spawned (a minified shelf, a blueprint, a gravship in
    flight). Removing and re-adding the mod loses the flag, so the fix runs again.
  - The dev-mode action "Redo first-load allowance" unticks the toy everywhere and runs the
    rule again, to see it work without an old save.

### 3.6 Weapons (Decided: not blocked)

A pawn may hold a toy and a weapon together. No equip patches. The cost of the occupied hand is
the manipulation factor in section 6.

### 3.7 World presence (Proposed)

- **Traders buy and sometimes sell toys.** A trader deals in a def only when one of its stock
  generators handles it, so with no trade tag no trader would even buy a toy. `tradeTags`
  `Clothing` is the tag vanilla's makeable clothing carries: every trader with a clothing line
  buys toys, and its market-value pool can roll one (a low chance per trader; the pool holds
  every clothing def). The toy is Neolithic, so tribal traders qualify too.
- **Exotic goods traders stock them outright.** An XML patch adds a `StockGenerator_SingleDef`
  (0 to 2 toys) to `Orbital_Exotic` and `Caravan_Outlander_Exotic`. Trader stock goes through
  `MakeThing`, so each toy rolls its animal from the enabled pool, and gets a trader-item
  quality.
- **Children arrive holding one.** A postfix on `PawnApparelGenerator.GenerateStartingApparelFor`
  gives a generated baby or child a toy with a chance taken from the settings (25% by default; at
  0 the postfix returns before any `Rand` call), through the same steps vanilla's own gear uses
  (quality and hit points by pawn kind, then `Wear`, which adds the hediff). That one method
  dresses every generated pawn: visitors' and traders' children, child raiders, and the refugee,
  beggar and wanderer quests. Player starting pawns are left alone. Newborns are never dressed
  by the generator, so a baby born in the colony has none.
- **Quest rewards: not viable.** Reward generation drops any item worth less than 15% of the
  reward's total value, and a toy is worth about as much as a shirt.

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
- **On a statue (Proposed)** the node draws like any other holder's. The base worker replaces
  the material's colour with the statue's stone colour, and vanilla nodes switch to a plain
  cutout shader there, so masks and second colours do not show through. The toy does the same:
  on a statue the node's graphic is the same art as a white cutout material
  (`ToyGraphics.StatueFaceFor`). The "Show held toys" setting does not apply to a statue: the
  toy is part of the sculpture.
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
| 9 | Memorial of a dead bonded animal (Proposed) | Core | `ThoughtDef` + worker, section 8.1 |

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
   Biotech stat, so add it with a patch from the Biotech compat root.
   - **Quality (Proposed).** Each offset is multiplied by the toy's quality factor
     (`ToyUtility.QualityFactor`, 0.6 awful to 1.5 legendary, the factor the mood thought
     uses). `StatWorker.StatOffsetFromGear` passes a gear item's offset through the stat's
     parts with the item as the request, so a `StatPart_ToyQuality` that acts only on a toy
     scales the holder's value, the gear line in the holder's stat explanation and the toy's
     own info card together, and the card explains it with vanilla's quality multiplier line.
     `Startup.Run` adds the part to every stat the def offsets, so the Biotech stat needs no
     gated XML. The bonded, venerated and memorial thoughts stay flat: they are about the
     animal, not the sewing.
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
     hook is needed. The job ends if the toy leaves the child's hand.
   - **Where (Proposed).** Before playing the child walks to a random free cell of its own
     bedroom, or failing that of the room it is in; outdoors or in a huge room it plays where it
     stands. Nothing is reserved, as with sky dreaming.
   - **Play follows the fetch (Proposed).** When the giver sends the child for a stored toy it
     also puts the play job at the head of the child's job queue, which the think tree serves
     before anything else, so the child plays as soon as the toy is in hand. Without that the
     child would draw its next activity afresh. If the fetch fails the queued job ends at once
     (no toy held) and is not requeued.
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
   - **The log names the animal (Proposed):** "Ann showed off her husky plush toy to Bob."
     `TryInteractWith` builds a plain `PlayLogEntry_Interaction` itself, and what a worker can
     hand back is saved as def references, so nothing per interaction survives a save. The
     kind is kept in a side table instead, `GameComponent_ShowOffLog` (log entry id to
     `PawnKindDef`, pruned on save): the worker's `Interacted` leaves the kind pending, a
     postfix on `PlayLog.Add` maps the entry added next, and a prefix on
     `PlayLogEntry_Interaction.ToGameStringFromPOV_Worker` writes the sentence for an entry
     with a record, from the def's rules plus the kind's `ANIMAL_` rules and the constant
     `TOY_hasAnimal`. The def's `plushtoy` rule has a branch for the constant being absent, so
     any miss (an entry from before, a social fight skipping `Interacted`, a kind whose mod
     is gone) reads "plush toy".
   - **Not a `LogEntry` subclass.** A saved subclass loads as null once the mod is removed, the
     play log never drops nulls, and a null entry throws in `PlayLog.Notify_PawnDiscarded`
     (so in world pawn GC) and in every log tab. With the side table a removed mod costs two
     load errors for the component and nothing stays behind.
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

### 8.1 Memorial toys (Proposed)

A toy can be made into a memorial of a dead animal that a colonist was bonded to. It takes that
animal's look and name, and the colonists who were bonded to it get a mood thought while
holding it.

- **Trigger.** A "Make memorial" gizmo beside the other two, under the same gates (not a relic,
  one thing selected, a player-controlled wearer). It shows only while a candidate exists, and
  whatever the "Animal choice" setting says: Random forbids re-picking a look, and remembering
  an animal is a different act. It opens a float menu, one option per animal: "Biscuit the
  husky, bonded to Ann". An existing toy is converted; there is no separate recipe, because a
  bill has no way to name the animal.
- **Candidates.** Every dead, undiscarded animal that a living colonist has a `Bond` relation
  with and whose kind is in the pool (category settings ignored, as for relics), each once,
  with all its living bonded colonists. Colonists are
  `PawnsFinder.AllMapsCaravansAndTravellingTransporters_Alive_Colonists`: maps (including
  caskets and loaded transporters), caravans and pods in flight, slaves included. The scan
  walks every container on every map, so the gizmo's answer is cached for 60 ticks.
- **Why the animal is still there.** `Bond` has no `removeOnDeath`, so the relation stays on
  both pawns. `Pawn.Kill` passes the dead pawn to `WorldPawns` at once and the corpse only
  refers to it, so butchering or rotting away does not lose it. `WorldPawnGC` keeps a bonded
  animal while a colonist bond exists (`GetCriticalPawnReason`, "BondedAnimal"). When the
  colonist leaves the faction the animal is discarded at a later pass, which clears the bond.
- **Applying.** The look is the animal's kind at the youngest stage, the female art when the
  animal was female and the stage has some, and the animal's alternate skin
  (`PawnGraphicUtils.GetGraphicIndex` re-derives it from the pawn's id, with no render tree).
  The custom name becomes the animal's name. An animal with only a numbered name leaves the
  toy's name alone (rare: bonding names the animal).
- **State.** The toy saves the flag, the animal's name as it was, and the mourners: the
  colonists bonded to the animal at that moment. It keeps no reference to the animal, so the
  thought does not depend on how long the game keeps a dead world pawn. Mourners are saved
  with `saveDestroyedThings` (a dead colonist is a destroyed thing that stays a world pawn, and
  gets the thought back if resurrected); null and discarded entries are dropped on save and
  load.
- **Thought.** `PLT_HoldingMemorialToy`, situational, +4, one stage, not scaled by quality,
  with the same stage filter, despawned, Psychopath and Inhumanized rules as the other holding
  thoughts. It stacks with the main mood thought. Vanilla's bonded-animal-died memory is -8 for
  20 days, so +4 with an adult's +2 for any toy takes back most of the grief while the toy is
  in hand, and stays as a small lasting comfort.
- **Surfaces.** The label already carries the name ("Biscuit (husky plush toy)"). The inspect
  pane adds "In memory of Biscuit." and keeps saying so after a rename.
- **Ending it.** Choosing another animal in the picker ends the memorial and keeps the name. A
  rename does not end it. If the animal's mod is removed the toy re-rolls its look (section
  3.4) and stays a memorial.
- Not covered: a statue's copy of the toy, and relics.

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
| `CompStatue.CreateSnapshotOfPawn_HookForMods` | postfix | a statue remembers the held toy's look (Odyssey) |
| `CompStatue.InitFakePawn_HookForMods` | postfix | the statue's rebuilt toy gets that look (Odyssey) |
| `PawnApparelGenerator.GenerateStartingApparelFor` | postfix | generated children may hold a toy |
| `PlayLog.Add` | postfix | tie a show-off's log entry to the toy's animal |
| `PlayLogEntry_Interaction.ToGameStringFromPOV_Worker` | prefix | the show-off sentence names the animal |

Patch from `ModInit`'s static constructor, each class in its own try/catch (template pattern).

## 12. Settings

Follow `Source/1.7/Settings/CLAUDE.md` (gated rows stay visible and disabled, forced values,
coloured DLC names).

| Setting | Type | Default |
|---|---|---|
| Show held toys | toggle | on |
| Toy pose | Side / Front | Side |
| Animal choice | Editable / Random | Editable |
| Children arriving with a toy | 0% to 100% in 5% steps | 25% |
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
- Gizmo icons: choose animal, rename, make memorial.
- Learning desire icon for Toy play; interaction symbol for showing off.
- Preview image and Workshop text.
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

## 15. Verification in game

`Scripts/visual-probe.py` boots the real game into a test map, spawns a lineup of toy holders and
takes screenshots, and logs a PASS or FAIL line for each case that cannot be seen. Run on
1.7.5028 rev893 with every DLC.

Seen in the screenshots, nothing wrong found (placement and size are still the maintainer's call
by eye):

- The in-hand node draws for adults, children and babies at all four facings, with the side and
  the front pose, and with a rifle drawn. Facing north the toy sits behind the body and shows
  at the pawn's side.
- Sleepers in a bed, a double bed and a bedroll show the toy over the blanket; so does a baby in
  a crib, and a carried baby keeps its toy.
- Zoomed out (the atlas frame) the toys are still drawn.
- "Show held toys" off hides the toy on every pawn.
- A dyed toy looks the same as an undyed one, in the hand and on the ground.
- A statue of a holder shows the same animal in the statue's stone colour.
- The picker opens on the toy's kind with its variant strip (a horse and its six skins), the
  rename dialog opens on the toy's name, and the settings window lays out every row including
  the chance slider.
- A selected holder shows the Choose animal, Rename and Make memorial gizmos.

Proved by the probe's checks:

- A holder who loses both hands drops the toy at their feet, unforbidden, and loses the hediff.
  In a caravan the toy moves to the holder's inventory instead.
- A statue's toy has the subject's look (both `CompStatue` hook patches run).
- The first-load allowance ticks the toy in the Anything and Nudist policies, a default
  stockpile and a shelf, and leaves an edited stockpile alone.
- About a quarter of generated children and babies hold a toy with its hediff; adults and
  player starters never do.
- Exotic traders stock about one toy each, a bulk goods trader rarely, clothes traders buy
  them and an arms dealer does not.
- A child sent to fetch a stored toy has the play job queued, and ends up holding the toy and
  playing. A child with a bedroom walks into it and plays there.
- A relic toy is legendary, takes a venerated animal, is labelled with the precept's name
  ("Archo-Toy, relic") and offers no toy gizmos.
- The mood thought has the right stage for a baby, a child and an adult and scales with
  quality; a Psychopath gets nothing from it. The kindred thought follows a living bonded
  animal and stops at its death. A sleeper holding a toy gains the slept-with memory.
- Showing off has weight 0.02 for a holder and 0 for a baby or a pawn without a toy, gives
  the recipient its memory, and the log names the animal from both points of view. The play
  log holds a plain vanilla entry, the side table keeps the kind after the toy is changed and
  destroyed, and an entry without a record reads "plush toy".
- Baby play: the giver needs a toy on the adult or the baby, the job runs and raises the
  baby's play, and the cached factor is the room's times the toy's (1.43 for a legendary toy
  held in the room). The room boost is 1.1 for a held toy, for a toy on the floor, and for
  both together.
- The three stat offsets are 1.5 times larger for a legendary toy, in the holder's value, the
  gear line and the toy's info card.
- Memorial: a dead bonded animal is offered once and still is after its corpse is destroyed
  and a world pawn GC; the toy takes its kind, skin and name; the mourner gets +4 and another
  holder of such a toy nothing; the inspect line shows; a rename keeps the memorial and the
  picker ends it.

Still to verify:

- Hand offsets, sizes and layering by eye, as a matter of taste, including the toy under a
  south-facing rifle.
- The mood thoughts, toy play, baby play and the show-off interaction over time in a colony:
  the probe proves each works when started, not how often they come up or how they feel.
- The Make memorial float menu by hand, and the gizmo appearing after a bonded animal dies.
- A save and load of a memorial toy and of a show-off log entry.
- Behaviour with alien race frameworks and animals using unusual graphic classes.

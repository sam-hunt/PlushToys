# Plush Toys design: the toy item

Part of the [Plush Toys design](../Design.md), which explains the status markers and maps
every section number to its file. Section numbers run across the whole design, so a
reference to "section N" may point into another file.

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
    **Changed:** a hand inside an artificial arm counts. A bionic, archotech or prosthetic
    arm goes on the shoulder and the game marks every part under it missing, the hand and
    fingers included, so by vanilla's test a pawn with both arms replaced has no hand. A
    postfix on `ApparelUtility.HasPartsToWear` says yes for the toy when a part of its group
    sits under an added part (`HediffSet.AncestorHasDirectlyAddedParts`, the test vanilla's
    capacity maths uses for such a part). The first cut left such a pawn unable to hold a
    toy.
  - The toy takes a quarter of every sharp, blunt or heat hit to a hand or finger
    (`ArmorUtility`, a direct group match), and is destroyed at 0 hit points.
  - **With Combat Extended** the armour maths is CE's own (`ArmorUtilityCE`), which reaches
    the toy by the same group match. It expects apparel to be soft (made of fabric or
    leather, or marked so) or to carry an armour rating; the toy as written is neither, and
    CE logs an error for it at the first hit to a holder's hand and never damages it. A
    patch in the CE compat root marks the toy soft: it then takes a fifth of each sharp
    hit, nothing from a blunt one and a heat hit in proportion to its flammability, and
    stops none of it, as CE's cloth clothing does. The same patch writes the toy's `Bulk`
    (1, what it takes up in a pack; nothing while held).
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
- `CompColorable` stays (setting `Apparel.DesiredColor` logs an error without it). The
  animal's art ignores the toy's own colour; it is the colour of the toy's ribbon (section
  4.8, **Changed**: the first cut had no ribbon and a dyed toy looked unchanged).
- `thingCategories`: `ApparelMisc`. `tradeTags`: `Clothing` (section 3.7). No `apparel.tags`, no
  `defaultOutfitTags`.
- Not made from stuff. `stackLimit` 1. `tradeNeverGenerateStacked` true. `smeltable` false.
- `graphicData`: a mod-shipped generic plush texture. It is the def-level icon (bill list,
  stockpile filters, relic precept) and the fallback when an instance has no valid animal.
- `drawerType` `RealtimeOnly`, square `drawSize`, no `uiIconPath`.
- `relicChance` 1 (section 9).
- `statBases`: `MaxHitPoints` 60, `Flammability` 1.2, `Mass` 0.15, `Beauty` 0, `EquipDelay` 1
  (dressing a baby waits this long), `WorkToMake` 6000 (section 10). No Biotech stat here
  (section 2).

`apparel` block, each line neutralising a vanilla system that would otherwise misfire:

| Field | Value | Why |
|---|---|---|
| `layers` | `PLT_HeldToy` | own slot |
| `bodyPartGroups` | `Hands` | needs a hand |
| `developmentalStageFilter` | `Baby, Child, Adult` | default is Adult only; every wear path checks it, and life-stage changes drop apparel whose filter excludes the new stage. No vanilla apparel lists `Baby`. The field is on the loaded def and another mod can rewrite it: see Toddlers below. |
| `wearPerDay` | 0 | no daily wear-out |
| `careIfDamaged` | false | no tattered apparel thought |
| `careIfWornByCorpse` | true (**Changed**) | a toy is tainted by its holder's death, as clothes are; see below |
| `countsAsClothingForNudity` | false | Ideology "covered" precepts ignore layers and would count it as clothing |
| `canBeDesiredForIdeo` | false | never an ideoligion's desired apparel |
| `canBeGeneratedToSatisfyWarmth` | false | safeguard |
| `wornGraphicPath` | empty | no default apparel node and nothing logged; only our custom node is built |
| `renderNodeProperties` | one entry, section 5 | in-hand drawing |

`apparel.drawData` and `apparel.parentTagDef` are read only on the `wornGraphicPath` branch, so
they do nothing here; the node properties carry both.

**The stage filter under Toddlers (Proposed 2026-12-22).** Toddlers decides what a baby may
wear by rewriting `developmentalStageFilter` on the loaded apparel defs, at startup and
whenever its settings are written: every def that lists `Child`, from any mod, loses `Baby`
unless its "Baby apparel" setting allows it, and by default that is a short list of its own.
A toddler is the Baby stage too. So with Toddlers no baby or toddler could hold a toy: Force
wear was refused and `Pawn_ApparelTracker.Wear` logged a warning and left the toy unworn.
`ToddlersCompat.KeepToyForBabies` puts `Baby` back on the toy's def, at every play-data load
and from a postfix on Toddlers' method (found by name), which covers either load order and
a change of its setting. The patch that hands generated children a toy (section 3.7) asks
the filter before it makes one, as it asks for the body parts, so a filter narrowed by
anything else costs no warning and no stray toy.

**Tainted toys (Changed, by the maintainer on 2026-12-14; the first cut set
`careIfWornByCorpse` false so that a toy was never tainted).** `Apparel.Notify_PawnKilled` sets
the tainted flag on a held toy, and so does a holder rising as a corpse-like mutant. Both
read `careIfWornByCorpse` at each death, so the "Taint toys on death" setting (Decided
2026-12-19, on by default) is that field written on the loaded def and needs no patch.
Switched off, a death leaves the toy clean; a toy already tainted stays tainted. What the
flag brings, all of it vanilla:

- The tainted mark on the label and in the inspect text, a tenth of the market value
  (`StatPart_WornByCorpse`), and no sale to any trader (`TradeUtility.PlayerSellableNow`).
- The tainted apparel thought (-5 for one item) for a child or an adult who holds the toy
  next, against the toy's own +5 or +2: a tainted toy is worth nothing to a child and costs an
  adult mood. A baby never gets the thought (its stage filter is the default, which leaves
  babies out), so a tainted toy is as good as a clean one for a baby.
- The tainted filter applies to the toy in stockpiles, apparel policies and "do until" bills.
  The default policies disallow tainted apparel, and the optimiser scores a tainted toy below
  its threshold, so no child fetches one on its own. By the same scoring a child holding one
  should swap it for a clean toy in storage (**Verify**).
- So the toys of dead child raiders (section 3.7) are no free supply of clean toys, and a relic
  toy (section 9) is tainted like any other.
- A tainted toy is drawn rotten wherever it is drawn, as vanilla draws tainted apparel: in a
  hand (a corpse's at any rot stage, or a living holder's), on the ground and as an icon,
  from the death until a resurrection clears the flag. Sections 4.4 and 5 have the how.

**Dropping the toy (Decided 2026-12-19, by the maintainer; two settings, both off by
default).** Vanilla drops a dead or downed pawn's weapon, inventory and carried thing
(`Pawn.DropAndForbidEverything`) and leaves its apparel on it, so by default a corpse or a
downed pawn keeps the toy in its hand. A postfix there drops the toy beside the holder:

- "Drop toys on death": after the corpse is placed. The toy is tainted or clean as the
  setting above has it, since the tainted flag is set earlier in the death.
- "Drop toys when downed": not for a holder in a bed, whom vanilla lets keep the weapon
  too, and not for a baby, which is always downed.
- Only on a map, as for a weapon: a holder who dies or is downed in a caravan or a
  container keeps the toy. A captured or traded pawn keeps it as well, with its clothes.
- **Forbidden only for a hostile holder (Changed 2026-12-21).** A toy its holder lets go
  of, here or by losing its hands (section 3.4), lands forbidden only when the holder's
  faction is hostile to the player. That is vanilla's own test for apparel a pawn swaps for
  another piece (`Pawn_ApparelTracker.Wear`) and for a thing dropped from a pawn's hands
  (`Pawn_CarryTracker.TryDropCarriedThing`), and a toy is both. So a colonist's toy can be
  hauled and taken up again, as can a visitor's, a quest child's or a faction-less
  holder's, and a raider's lies forbidden like the weapon beside it. It replaced "forbidden
  unless the holder is the player's", a test no vanilla drop uses.
  - **Rejected: vanilla's weapon rule.** A dropped weapon is forbidden whoever dropped it,
    but that leans on the pawn fetching the weapon again once it is up, by a job that can
    ignore the flag. Nothing fetches a toy (below), so a colonist child's toy would lie
    forbidden until the player noticed.
  - **Rejected: a setting for it.** The flag is one click on the toy, and both drop
    settings are already off by default.
- **Rejected: fetching the toy again on recovery.** Vanilla remembers a downed pawn's
  weapon and has the pawn pick it up once it is up. The same for a toy needs a reference
  saved per pawn and a node in the think tree, several times the rest of this for one
  setting that is off by default. A child takes a toy up again as it would any toy, through
  the apparel optimiser, and the setting's tooltip says the toy is not picked up again.

`generateCommonality` and `generateAllowChance` (fields of the ThingDef itself, not of the
`apparel` block) are 0, so vanilla's apparel generator never picks one. The only way a generated
pawn gets a toy is the patch in section 3.7.

**Hit points stay on (Decided).** A toy on the ground can burn and a toy in hand is damaged by
hits to that hand. Vanilla has no item repair, so this is a small permanent risk.

### 3.4 Per-instance state (`PlushToy : Apparel`)

Saved in `ExposeData`:

- `PawnKindDef kind` (`Scribe_Defs`, so it survives mod list changes)
- `ThingDef item` (`Scribe_Defs`, saved as `toyItem` beside `toyKind`), the fish of a fish toy
  (section 4.1, **Changed** 2027-01-01). A look has a kind or an item, never both. A save from
  before fish has no such node and loads unchanged.
- `int lifeStageIndex` (always 0 in the first cut, stored for later)
- `bool female`, `int altIndex` (-1 for none)
- `string nickname` (null for none) and `bool nicknameTyped` (section 4.5)

Behaviour:

- Roll in `PostMake` (runs for every `ThingMaker.MakeThing`: crafting, trader stock, quest
  rewards, debug spawn). Loading a save does not call it.
- If both `kind` and `item` are null after load (the mod of either was removed), re-roll once
  and log one line.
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
  passes `HasPartsToWear`: `TryDrop` at the pawn when it is on a map (forbidden only for a
  hostile holder, section 3.3; **Changed**), else `TryMoveToInventory`. Vanilla's loop then finds nothing of ours
  to remove. A holder whose arms are artificial keeps the toy (section 3.2) until the arm
  itself is lost.
  - **Rejected (2026-12-21): destroying the toy, as a rule or as a setting.** Vanilla's
    designed case is the weapon of a pawn that loses Manipulation, which is dropped at its
    feet (into the inventory in a caravan) and destroyed only where there is nowhere to put
    it. Clothes a child outgrows are dropped too. The vanishing above reaches only pants and
    the face mask and destroys nothing, so it is no precedent. The blow that takes a hand
    already wears the toy (section 3.2). Destroying it would also fire the relic-lost
    consequences for a relic toy and lose a named toy to an event the player cannot answer,
    and the hook fires for surgery as it does for a wound.
- **Statues (Odyssey; Proposed).** `CompStatue` stores only the def of each worn apparel and
  rebuilds it with `MakeThing`, so the statue's copy of the toy rolls a fresh animal. Its two
  empty `_HookForMods` methods are the way in: a postfix on `CreateSnapshotOfPawn_HookForMods`
  stores the held toy's look in the statue's saved mod-data dictionary (as a `ToySnapshot`, an
  `IExposable`, which that dictionary's deep save requires), and a postfix on
  `InitFakePawn_HookForMods` applies it to the rebuilt toy. The fake pawn's apparel is added
  without `Wear`, so it gets no hediff and the toy has no wearer. A statue saved before this
  existed, or whose animal's mod is gone, keeps the rolled look. Drawing is in section 5.
  - **Changed (2026-12-23; Proposed): the nickname is kept, and the statue's description
    names the toy.** The first cut dropped the nickname, and nothing of a statue showed it:
    the fake pawn is private to `CompStatue` and only ever drawn, and every text a statue
    has (its title, the description in its Art tab, the "Subject" line of its inspect pane)
    is built from the subject pawn alone. The snapshot now carries the nickname to the
    rebuilt toy, and a postfix on `CompStatue.GenerateImageDescription` ends the description
    with one sentence from the `PLT_StatueToy` rule pack: "The statue holds a husky plush
    toy named Bella in one hand." It is resolved with the toy's rules (`ToyGrammar`) and
    under the statue's own description seed, so it reads the same each time. The letter for
    a masterwork or legendary statue quotes the description, so it has the sentence too.
    - The sentence names the rebuilt toy, so the text and the drawing always agree: a
      statue with no snapshot names the animal it rolled, with no nickname.
    - A relic has no nickname (section 4.5), so its statue names the animal alone.
    - Vanilla's text may give the statue a random prop of its own ("holding a staff in one
      hand"), which the toy's sentence stands beside and does not replace.
    - **Rejected (2026-12-23): a line in the statue's inspect pane.** It would sit under
      "Subject" on every selection of the statue; the Art tab is where a statue is described.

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
  - **With Toddlers** something does: an adult on childcare dresses babies and toddlers from
    storage (its `JobGiver_OptimizeBabyApparel`), and a toddler that has learned to dress
    itself runs vanilla's optimiser. Both score apparel through `ApparelScoreGain`, so the
    postfix above keeps a toy out of both and a baby or a toddler still gets one by a player
    order only.
  - **Rejected (2026-12-23, by the maintainer): letting any juvenile choose one**, so that
    with Toddlers a baby or a toddler is brought a toy. The Toddlers support stays minimal.
    A toy brought that way is not forced, and Toddlers strips a baby of everything it wears
    when one worn piece falls out of its apparel policy (its `JobGiver_OptimizeBabyApparel`
    gives vanilla's Strip job), so the toy would go with the clothes.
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
the manipulation factor in section 6. The toy is not drawn while the weapon is (section 5).

### 3.7 World presence (Proposed)

- **Traders buy and sometimes sell toys.** A trader deals in a def only when one of its stock
  generators handles it, so with no trade tag no trader would even buy a toy. `tradeTags`
  `Clothing` is the tag vanilla's makeable clothing carries: every trader with a clothing line
  buys toys, and its market-value pool can roll one (a low chance per trader; the pool holds
  every clothing def). The toy is Neolithic, so tribal traders qualify too.
- **Bulk goods traders stock them outright, at every tech tier (Changed 2026-12-23).** An XML
  patch adds a `StockGenerator_SingleDef` (0 to 2 toys) to `Caravan_Neolithic_BulkGoods`,
  `Caravan_Outlander_BulkGoods` and `Orbital_BulkGoods`. Trader stock goes through
  `MakeThing`, so each toy rolls its animal from the enabled pool, and gets a trader-item
  quality. The first cut put that generator on the two exotic goods traders, which have no
  clothing line and so no longer deal in toys at all.
- **Children arrive holding one.** A postfix on `PawnApparelGenerator.GenerateStartingApparelFor`
  gives a generated baby or child a toy with a chance taken from the settings (25% by default; at
  0 the postfix returns before any `Rand` call), through the same steps vanilla's own gear uses
  (quality and hit points by pawn kind, then `Wear`, which adds the hediff). That one method
  dresses every generated pawn: visitors' and traders' children, child raiders, and the refugee,
  beggar and wanderer quests. Player starting pawns are left alone. Newborns are never dressed
  by the generator, so a baby born in the colony has none.
- **Quest rewards: not viable.** Reward generation drops any item worth less than 15% of the
  reward's total value, and a toy is worth about as much as a shirt.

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
- `costList`: **50 Cloth** (Decided 2026-12-21, **Changed**: the first cut had 35, and
  it rose with the work below), the default of a settings row (section 12). Not stuff-based
  (stuff colour would tint the animal texture and enable the human leather thought).
- **Any textile but human leather makes a toy** (Decided 2026-12-30, **Changed**: the first
  cut took cloth only), for a colony that has moved past cloth or sits where cotton does not
  grow. The 50 can be cloth, leathers, wools and whatever a mod has put in the game's
  `Textiles` category, mixed freely.
  - The toy still has no stuff, so a toy looks, is named and is worth the same whatever went
    in, and no thought follows from it. A toy's market value is the game's sum over the cost
    list, which stays Cloth, so costly textiles put into a toy are lost to its value: 50
    thrumbofur make a toy worth what 50 cloth make.
  - It is vanilla's patchleather recipe over again (`Make_Patchleather`): a category for an
    ingredient, a product with no stuff, `allowMixingIngredients`, and human leather left out,
    which a toy with no stuff would take with nothing to show for it.
  - A generated recipe can only take the cost list as fixed ingredients and no def field
    widens one, so `ToyRecipe.cs` opens the generated recipe's Cloth ingredient to the
    category at startup. A hand-written `RecipeDef` in place of the `recipeMaker` was
    **Rejected**: its label, job string and description would be ours to translate, where
    the generated recipe takes the game's.
  - A new bill takes cloth alone (`recipeMaker.defaultIngredientFilter`), and the player
    ticks other textiles in the bill's Details window, where vanilla draws the list for any
    recipe with such an ingredient. So nothing is made of leather or of a costly fabric
    until the player says so, and no setting gates it: the bill's own list is the choice.
    A default of every cheap textile, by a cut-off on market value, was **Rejected** as a
    rule of our own beside vanilla's list.
  - No migration. A bill saved while the ingredient was fixed has an empty list, which
    `Bill_PlushToy` fills with the recipe's default as it loads. The Details window gives
    vanilla's list the right column less the height of the Animal section (section 8), which
    sits under it.
- `WorkToMake` 6000 (Decided 2026-12-24, **Changed**; vanilla kid romper 2000, T-shirt 1600,
  cowboy hat 1800; Thrumbo Plushie 3200), the default of a settings row (section 12). The
  first cut had 2500, then it was 5000, and 6000 reads as a clean 100 in the unit the game
  shows the player, a sixtieth of the stat rounded up. What a toy gives sits on top
  of anything vanilla apparel offers, so it costs more work than any of them, and the longer
  make is also how long the unfinished toy's animal can still be changed (section 8). The
  toy's market value follows the work and the cloth, as it has no `MarketValue` of its own.
  Quality from the crafter.
- `unfinishedThingDef` `PLT_UnfinishedPlushToy` (**Changed**): our own def with no stuff and
  a texture of its own (a half-sewn toy on its cloth), as Core has one unfinished def per
  product family. With no stuff the label reads "unfinished" plus the product's label.
  `UnfinishedApparel` is stuff-based and would name and tint itself after the cloth. The first
  cut borrowed Core's `UnfinishedMask`, a cut piece of cloth that is listed as "unfinished
  mask" in the stockpile filter.
  Its thing class is ours too (`UnfinishedPlushToy`): it holds the animal and the ribbon colour
  the finished toy takes, names the animal in its label and carries the "Choose animal" gizmo
  (section 8).
- `useIngredientsForColor` false.

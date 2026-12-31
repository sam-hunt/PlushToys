# Plush Toys design: appearance

Part of the [Plush Toys design](../Design.md), which explains the status markers and maps
every section number to its file. Section numbers run across the whole design, so a
reference to "section N" may point into another file.

## 4. Appearance

### 4.1 Pool

Source: every `PawnKindDef` that is not humanlike, has `lifeStages` and a non-null
`bodyGraphicData`, and every fish, which is an item (**Changed**, below). Modded ones come in
automatically. Survey of the base game and DLCs:

| Category | Toy types | Comes from | Default (Decided) |
|---|---|---|---|
| Animals | 101 | Core 58, Biotech 2, Odyssey 41 | on |
| Dryads | 8 | Ideology | on |
| Insectoids | 6 | Core 3, Odyssey 3 | off |
| Mechanoids | 24 | Core 7, Biotech 16, Odyssey 1 | off |
| Drones | 3 | Odyssey | off |
| Anomaly entities | 15 | Anomaly | off |
| Fish | 14 | Odyssey (13 without Biotech, which the toxfish needs) | on |

- Classify a kind with `RaceProperties`: `Animal`, `Insect`, `Dryad`, `IsMechanoid`, `IsDrone`,
  `IsAnomalyEntity`. Check the narrower flags before `Animal`.
- **Changed (2027-01-01, decided by the maintainer): a catchable fish is a toy type, in a
  category of its own.** The first cut's pool was pawn kinds alone. The game has no fish
  creature: Odyssey has each fish as an item in the thing category `Fish`, which is the
  game's only marker of one (`ThingRequestGroup.Fish` tests that category). A fishing mod
  adds its fish to the same category. Vanilla Fishing Expanded adds 18 species with Odyssey
  active, dropping the 7 it shares with the DLC, and without Odyssey has 25 in a category of
  its own, `VCEF_RawFishCategory`.
  - Every item within either category is a toy type ("anything in the fish category"), so
    another mod's fish come in on their own, as modded animals do. The two categories are
    found by name, so nothing references Odyssey or the mod and there is no compat load root.
  - A toy's look is a kind or an item, never both (section 3.4). A fish has one look: no life
    stages, sex or alternate skins.
  - The pool lists kinds and fish together as toy types, and the roll for a new toy is
    uniform over the enabled ones, fish included: with every DLC and the default categories,
    14 of the survey's 123, and with Vanilla Fishing Expanded as well, 32 of 141.
  - A relic's venerated animal (section 9) is a pawn kind, since only an animal can be
    venerated.
- Exclude any kind whose graphic class is `Graphic_ActivityStaged` (the fleshmass nucleus); it
  needs a live pawn's comp.
- **Changed (2026-12-21): a kind drawn in parts borrows its race's picture of the whole
  animal.** The body art is the whole animal only while the race's render tree draws nothing
  else. Seven Anomaly kinds are drawn in parts, on tree nodes that name textures of their
  own: the revenant's head, the spikes and tentacles of the bulbfreak, toughspike, trispike,
  fingerspike and dreadmeld, and the nociosphere's shell. The first cut borrowed the body art
  of every kind, so a revenant toy had no head and a nociosphere toy was its red core.
  - **The picture is the race's `uiIconPath`.** The game ships one for exactly these seven
    kinds (and the excluded nucleus), side-on and facing as the body art does, and draws its
    own icons from it where it is set and from the body art's east side otherwise
    (`ThingDef.ResolveIcon`). The toy follows the same rule, for a kind drawn in parts only:
    for any other the body art is the animal, with its colours, mask and shader.
  - Such a kind has one look, whatever stages, female art or alternate skins it has.
  - A kind is told as drawn in parts from def data: some node of its race's render tree
    names a texture (`ToyPool.DrawnInParts`). The standard trees name none, and a
    mechanoid's turret comes from a comp, not the tree.
  - **Changed (2026-12-21): a part a mod's node class draws counts too.** On a mod's own
    tree, a graphic node other than the body whose node class is a mod's makes the kind
    drawn in parts, though the node names no texture: the class picks the art in code. New
    Anomaly Threats' four rusted soldiers are built so (a head chosen per pawn; each race
    ships the picture, so their toys borrow it), as is the Vanilla Expanded Framework's
    monster tree (head, tail and wings from a pawn's traits). The body is the node tagged
    `Body`, as the game finds it. The first cut of the test read texture names alone, so a
    rusted soldier toy was a headless torso.
    - Only on a mod's tree. A node a mod patches onto one of the game's own trees is an
      addition to animals that are whole without it, and counting it would take every
      animal that shares the tree.
    - A mod's node class on the body node alone changes nothing. Read in the installed
      mods, such a class swaps the whole body for another state of the animal: armour lost
      to damage (VFE Insectoids 2's durapod, ironclad, silverfish and tankroach), blades
      grown in the cold (Cryptoforge's ice crawler and megamidge), art by terrain or by
      ideology style (the Vanilla Expanded Framework's two trees) and a tint (Vanilla
      Psycasts Expanded's rock construct). The def's body art is the animal as it is
      normally seen, which is the toy to make.
  - **Rejected: composing the parts.** A spike or tentacle is placed and moved by its node's
    worker and the nociosphere's shell is laid out in code, so a toy would have to run a
    render tree without a pawn to get a still picture the game already ships.
  - A kind drawn in parts whose race has no such picture (a mod's) keeps its body art and
    counts as unsupported (4.6).
  - Not told from def data, and so borrowed as before: parts a comp, hediff or gene adds
    to a pawn's tree at run time.
- **Selecting by distinct baby art is not viable.** Only Deer and Penguin ship a dedicated baby
  texture. Seven more (Duck, Turkey, Goat, Elk, Ibex, Sheep, Moose) reuse the female or hornless
  texture for young stages. The other 92 animals only scale the adult texture.
- **Changed (2026-12-16): every distinct look of a kind, from any life stage.** A kind's
  looks are its distinct art: each life stage's body and female art from the youngest up,
  wherever that art is not already a younger stage's, then its alternate skins. Art is told
  apart by what a toy draws of it (texture, mask, shader, colours), not by its draw size,
  because every toy is drawn at one size: an animal that only scales one texture stays one
  look. The first cut used the youngest stage alone (Decided then, to pick up baby art),
  which left the best-known art of several animals out of reach. In the base game and DLCs
  the older stages add 40 looks (the visual probe's "looks" check lists them):
  - 15 on animals. New art: the antlered elk, moose and deer, the doe, the horned goat, ibex
    and ram, the nanny goat, the drake, the tom turkey and the grown penguin. The same
    texture in another colour: the hen and the rooster, the dark grown ostrich and the
    darker boar;
  - 23 on mechanoids, whose second stage is the worn art of one over a hundred years old
    (stage 0 is the clean look);
  - 2 on the metalhorror, its later growth stages.
- A kind is eligible by its youngest stage, as before. An alternate skin is offered on the
  youngest stage's body only, and one that repeats art already listed is left out (the
  first of the hermit crab's three shells is its body's own).
- No rarity or weighting by animal in the first cut (Decided). The roll is uniform over the
  enabled pool. **Changed (2026-12-16):** the variant roll that follows takes an alternate
  skin by the kind's own chance and weights, as a real pawn gets one, and otherwise rolls
  evenly over the kind's other looks, older stages included: an elk toy is antlered half the
  time, a deer toy a fawn, a stag or a doe a third each. The first cut rolled male or female
  art of the youngest stage. Rolling the older looks keeps every look obtainable with animal
  changes switched off, which leaves no picker (section 8).
- **Undiscovered entities are kept out of new toys and out of the picker (Decided
  2026-12-27).** Setting "Hide undiscovered entities", on by default. While it is on, an
  Anomaly entity the player has not discovered is in no roll and is not offered by the
  animal picker (section 8), so a toy does not show a player an entity before the game
  does.
  - **The test is the entity codex's record of the race (Changed 2026-12-27, the same
    day),** `EntityCodex.Discovered` on the kind's race. The codex records a race when a
    thing of it is seen, spawned or unfogged in view or grown visible, under every Anomaly
    playstyle, ambient horror included. With Entities ticked a new colony gets no entity
    toy until it meets one. The record is per race, so of the four fleshbeasts that share
    a codex entry only those seen can be toys.
    - **It replaced the game's list of hidden defs,** `HiddenItemsManager.Hidden`, the
      first choice because the picker's info card button reads it (section 8). The game
      clears that list for a race when the first thing of it spawns, seen or not. Half of
      all ancient dangers hold sleeping fleshbeasts while Anomaly is active, placed by the
      map's generation, so on such a map a new colony could make fleshbeast toys from the
      first day, and a toy told the player what was in the sealed vault. An unseen
      sightstealer was the same leak, later and smaller.
    - **A race no codex entry links still goes by the hidden list,** since the codex
      never records it. Every entity race of the DLC has an entry; a mod's may not.
    - The info card button stays on the hidden list, as the game's own links do. A race
      the codex records in play is unhidden in the same call, so an entity that is offered
      has a card that opens.
    - The archonexus quest's move to a new colony (`MoveColonyUtility.MoveColonyAndReset`)
      empties the codex and not the hidden list, so the new colony's toys are no entity
      again until it meets one. Nothing else empties it: abandoning a map, settling another
      tile and flying a gravship all leave the codex as it was.
  - **Every roll, not the bench's alone.** A trader's toy and an arriving child's come from
    the same roll (section 3.7) and would show an undiscovered entity as well. Where the settings
    then leave no kind (Entities alone ticked, none discovered) the roll takes the whole
    pool less the undiscovered, as it takes the whole pool when every category is off.
  - **God mode opens the picker, not the roll.** The picker lists the whole pool in god
    mode as before (section 8). A roll is the same with god mode on, so a toy made while it
    happens to be on gives nothing away.
  - **A toy and a bill keep an animal they already have,** and the picker still lists a
    toy's own look.
  - **Asked at each roll and each opening of the picker, never kept.** The answer differs
    from one game to the next and changes during one with no signal, so the pool's enabled
    lists, the settings window's counts and its summary line do not follow it.
  - **A setting, where the game has none for its own hiding,** because a player who ticks
    Entities in a colony that never meets one would otherwise never see an entity toy.
  - The cost is the setting and its two strings: no patch and no saved state.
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
   A kind drawn in parts (4.1, **Changed**) skips steps 1 to 3: its graphic is a
   `Graphic_Single` of the race's `uiIconPath` under `Cutout`, on a quad of the picture's
   proportions as long as the body art is authored.
4. Take the chosen facing's material from that graphic (`MatEast` or `MatSouth`) and wrap it in
   our own `Graphic_ToyFace`, which returns that one material for every rotation. The material
   already carries shader, colour, second colour and mask, so no texture or mask path is
   rebuilt, and with no `GraphicData` of its own the wrapper draws no shadow. The material came
   from `MaterialPool`, which is what lets the icon code swap in the UI shader.
5. A kind that ships only a west texture has `EastFlipped` set; the wrapper then mirrors its
   mesh, and the in-hand node flips once more.

**A fish (Changed 2027-01-01)** has no body art, so its toy borrows the item's picture of one
fish, in place of steps 1 to 3 and the facing of step 4.

- The game draws a fish by its stack (`Graphic_StackCount`: one fish, a few, a pile), and the
  item's own icon is the pile. The picture is therefore asked for as the art of a stack of one
  (`SubGraphicForStackCount(1, def)`), which is how the game draws a lone fish on the ground.
- Odyssey's pictures are 64 by 64 px and Vanilla Fishing Expanded's 128 by 128. They are
  `Cutout` art authored one cell long, so they get the toy shader (4.6) and the size fit (4.7)
  as any animal does, and none is unsupported.
- Every fish in both sets is drawn head to the west, where an animal's side view faces east,
  so a fish's face is mirrored and a fish toy faces as the others do.
- **Verify:** another mod's fish drawn facing east would come out backwards. The game's own
  and Vanilla Fishing Expanded's have been looked at in game (section 15).
- **Changed (2027-01-01, asked for by the maintainer): a fish's picture is drawn level.**
  Every fish in both sets is drawn on one diagonal, head down, where an animal's side view
  is level. Measured over the single-fish art of the game's 14 and Vanilla Fishing
  Expanded's 26 (the long axis of each silhouette), the 33 with an axis to read lean 25.4
  degrees on average with a spread of 4, the two sets alike; the other 7 are round. So a
  fish's art is turned 25 degrees (`ToyGraphics.FishLean`), one angle for the category. The
  first cut of the fish drew the picture as it is, so every fish toy pointed nose down
  beside the level toys of the other categories.
  - **Rejected: an angle per def or per texture**, whether listed by hand or read from each
    texture's own axis. A list has to be kept for every fishing mod. A measured axis is
    nonsense on a round body (13 degrees for the flounder, 88 for a picture drawn upright)
    and no better than the one angle on the rest, whose spread is mostly fins and tails.
  - **Done in the toy shaders**, which turn the art inside the quad about the centre of
    its body (`_PLT_Turn`, `PLT_ToyInk.glsl`), as they centre it (4.7). The ground, the
    hand, the mirrored meshes and our own icons follow with no geometry of their own, and
    the ribbon, a quad of its own over the middle, stays upright. **Rejected: turning the
    quad**, for the reasons 4.7 gives against moving it, and it would take the ribbon
    with it on every path.
  - **The quad has room for the turn.** Levelled, three of the game's fish are as long as
    their texture is wide or longer (the dogfish, the marlin and the tuna), and a turned
    texture's corners pass its own sides. The quad of a turned face is therefore larger
    than the art, by the least that holds the turned texture whole (1.33 times for a
    square at 25 degrees, `ToyFit.Room`), and the shader draws the art that much smaller
    in it, so the body's size is the fit's as before and nothing is cut off.
  - **The art is measured as it is drawn**: the fit and the centre (4.7) are those of the
    levelled body. Level, a fish is a little longer than the bounds of its leaning
    picture are wide, so a fit taken from those bounds would draw it too large (the
    toxfish by most, about a tenth).
  - **Not levelled:** what is drawn without a toy shader, as with the centre: every toy
    under "Use plain shaders", the icons the game draws and a greyed-out Choose animal
    gizmo. Those show the fish leaning, at the size the levelled fit gives.
  - **Verify:** another mod's fish drawn level would be tipped nose up by the same 25
    degrees, and one drawn steeper keeps the difference (Vanilla Fishing Expanded's
    lobster, at 49 degrees, still leans).

Facts that shape this:

- Several kinds share a texture and differ only by tint (grizzly and polar bear, cougar and
  panther, hare and snowhare), and many use mask shaders. Colour and mask must be preserved.
- Kinds with alternates: Horse 6, Guinea pig 5, Hermit crab 3, Bog hound 2 (plus some entities).
- All graphic and material requests must run on the main thread.
- Base-game textures are not CPU-readable. `TextureAtlasHelper.MakeReadableTextureInstance`
  reads one back through a render texture (the probe's texture dump uses it), but the toy
  generates no altered textures: it restyles the art in a shader (4.6).
- `CutoutWithOverlay` (mechanoids) is drawn without its overlay under the toy shader (4.6),
  which every mechanoid's art gets. Acceptable. Where the toy shader does not apply (a small
  modded mechanoid, a toy shader the game cannot draw with, or the "Use plain shaders"
  setting) the art keeps its own material, and
  then the base worker gives it an overlay in the holder's faction colour in the hand, while
  on the ground it has none.

### 4.3 Pose (Changed)

Changed by the maintainer on 2026-12-14; the first cut had a "Toy pose" setting with a Front
option (the south-facing sprite). A toy is always drawn with the animal's side view (its
east-facing sprite), on the ground, in icons and in the hand. In the hand the sprite is
mirrored when the holder faces west (section 5). A fish has one picture, drawn mirrored so
that it faces the same way and turned level as a side view is (4.2).

### 4.4 Item graphic and icons

- Override `Thing.Graphic` (virtual) to return the cached per-instance graphic, falling back to
  `base.Graphic`. Override `DrawSize` to match. On the ground the graphic is wrapped in
  `Graphic_RandomRotated` with the def's angle, as the def's own graphic is, so a toy lies at a
  slight tilt like other apparel.
- Override the `DrawColor` getter to return the art's tint. `Widgets.GetIconFor` colours an icon
  with `thing.DrawColor` when the shader has no UI variant. It also keeps a dye off the
  animal's art: the toy's own colour is its ribbon's (section 4.8, **Changed**; in the first
  cut dyeing a toy changed nothing visible).
- **Tainted toys (Changed, section 3.3).** Vanilla draws tainted apparel in
  `PawnRenderUtility.GetRottenColor` of its colour wherever it is drawn: `Apparel.DrawColor`
  returns the rotten mix while the flag is set, and the worn graphic, the ground graphic and
  the icon are all built from it. The toy's art does not take a colour through `DrawColor`, so
  the toy picks a second cached graphic while it is tainted, the Tainted face, for the hand,
  the ground and the icon alike, and its `DrawColor` returns that face's colour. Nothing tells
  a toy its flag changed, so it compares the flag whenever it resolves its graphic.
  - The one departure from vanilla apparel is the mask. A masked shader tints only where the
    mask is red, which on an animal's art would leave most of it clean, so the Tainted face is
    the same art under `Cutout`, tinted whole, as a rotting animal's own body is drawn.
- Toys do not hold a graphic for good: `ToyGraphics.Version` goes up on a settings change
  and when play data reloads, and each toy re-resolves when its own version is behind. Only
  the reload drops the cached faces (**Changed**, section 4.6).
- Do **not** override `UIIconOverride`. `Widgets.GetIconFor(Thing)` falls through to
  `thing.Graphic` and applies the UI shader with masks, so gear tab, trade, info card and float
  menus all show the right animal with no extra code.
- On a change of animal: clear the toy's cache, call `Notify_ColorChanged()`, and if worn call
  `wearer.Drawer.renderer.SetAllGraphicsDirty()`. On a settings change: bump the version and
  dirty every holder.
- Ground size (**Changed**, section 4.7; the value by the maintainer on 2026-12-19): a quad
  of 0.9 of a cell for a typical animal, whose body fills about 0.6 of a cell of it,
  whatever share of its texture the body fills. That is the quad vanilla's cowboy hat,
  bowler hat and parka lie on, a little under its default of one cell for an item, and
  1.5 times the toy's size in an adult's hand. A toy on the ground is something the
  player clicks, so it must be found and told apart without zooming in; the ribbon (4.8)
  is what tells it from a small animal at that size. It stops short of one cell because
  the outline every toy is brought up to (4.6) is a share of the toy's size, and at one
  cell it is as heavy as a pawn's or a corpse's and draws the eye as much as they do. A
  toy in a hand is never clicked and is weighed against the holder's clothes and gear, so
  it stays small (section 5). The first cut drew every texture at 0.6 of a cell.
- The "Size of toys not being held" setting (section 12) sets that quad's side, from 0.5 to
  1.5 cells, 0.9 by default (**Changed**: it was a scale from 50% to 150% of the 0.9): it is
  one more factor on the ground graphic's own draw size, so the shared-cell rule, the ribbon
  and a storage mod's scaling all work from the scaled quad. Set above 0.9 a toy's outline
  is heavier than the one this size was picked for, and above one cell the toy reaches past
  its cell; that is the player's choice to make.
- A toy that shares its cell with another item, on a shelf say, is drawn at 0.8 of that
  with its ribbon. It is vanilla's rule for any item, which vanilla applies where it writes
  an item into the map mesh (`Graphic.Print`); a toy is drawn every frame and never
  printed, so its ground graphic repeats the rule with vanilla's own test
  (`MultipleItemsPerCellDrawn`) and factor.
- Storage mods. Adaptive Storage Framework draws a stored item whose graphic has its own
  `DrawWorker` by scaling that graphic's `drawSize` around a call to it, at the building's
  own place and rotation for the item (read in its 1.6 source; it has no 1.7 build, so
  **Verify** in game once it has). The toy's ground graphic reads `drawSize` at every draw
  and sizes the ribbon by the same factor, so the two scale together, and the shared-cell
  factor above is the one that framework expects an item to have applied. LWM's Deep
  Storage leaves a shown item to vanilla's drawing. Either hides a toy with the rest of a
  closed container's contents.

### 4.5 Name (Decided: in scope; Changed)

- Unnamed label: the animal's label plus "plush toy", via a Keyed string with a placeholder
  ("deer plush toy"). A fish toy takes the fish's label the same way, and is an animal in
  player text: its inspect line and card row read "Animal: Salmon", the row's link and the
  picker's info card button (section 8) open the fish item's own card, and a statue's sentence
  takes the fish's label through the grammar rules a kind's goes through (section 3.4).
- **Changed: with a nickname the label reads `Name, plush toy`**, the comma form vanilla
  gives a persona weapon ("Name, persona monosword (legendary)"), without the animal. The
  first cut read `Name (deer plush toy)` and called that the persona weapon's form, which it
  is not: with quality after it the title had two pairs of parentheses. The animal is left
  out for length. It is the one part with no bound (any mod's animal), a nickname is at most
  16 characters, and the inspect pane's title holds about 33 before the game cuts it short,
  quality first; a typical toy named with its animal ran to 35 or more.
  - **The inspect string names the animal** in its first line ("Animal: Husky"), on every toy
    that has one, as the line under a pet's name gives its kind. It is the only text that
    names a named toy's or a relic's animal.
  - **The info card has an Animal row (Decided 2026-12-27)**, under the hit points, with a
    link to the animal's own card, as a Gauranlen tree's card names its dryad. A toy in a
    hand cannot be selected, so its inspect string is never seen, and the Gear tab's info
    button opens the card of the toy itself. The cost is one string: no patch and no saved
    state. A card builds its rows when it opens, so a change of animal tells the game to
    build them again, for a card that is open on the toy.
  - **Rejected:** "plushie" for the named form (a second noun beside the def's "plush toy",
    for two characters), and the name alone as a book is labelled (it would read as a pet in
    the gear tab and in trade).
- **Changed: a toy is made with a nickname.** It comes from the namer a tamed animal or a
  colony mechanoid of its kind would be named by (the kind's name maker, then its race's
  generator): the animal pair for animals, insectoids and dryads, `NamerMech` for mechanoids
  and drones with Biotech. A kind with no namer (every Anomaly entity; mechanoids without
  Biotech) makes an unnamed toy. The first cut made every toy unnamed.
  - **A fish toy is made unnamed (Decided 2027-01-01, for now).** A fish is no pawn kind and
    has no race, so it has no name maker, and the rename window offers no Randomize, as for an
    Anomaly entity. A typed name works as on any toy.
- **Changed: renamed like a colony animal.** No gizmo: the rename button vanilla draws in the
  inspect pane's header for any `IRenameable` thing, which a Harmony prefix points at our own
  "Rename toy" window (section 11). The window is vanilla's `Dialog_NamePawn` rebuilt for a
  thing (that class is bound to a pawn): the toy's art, a nickname field, Randomize from the
  toy's namer, Cancel and Accept. An empty nickname is accepted and removes the name. The
  first cut had a Rename gizmo opening a `Dialog_Rename<PlushToy>` subclass, beside vanilla's
  header button, which opened a second, stricter dialog.
- **The nickname follows the animal until the player touches it.** When the animal is changed
  and the new look calls for a different kind of name (another namer, or the female art), a
  nickname still as the namer left it is rolled again. A change between two animals of one
  namer keeps it, and a nickname the player typed or cleared is never touched.
- **Rejected:** putting the animal grid in the rename window. Renaming is a small quick
  window and the picker a large one; vanilla keeps the two apart the same way (the xenotype
  editor opens its icon picker from a button).
- **Changed (2026-12-16): the toy's art in the rename window opens the picker**, as the
  xenotype editor's icon opens its icon picker, with a "Choose animal" tooltip. It is a
  second way in, not a replacement for the Choose animal gizmo (section 8): art alone is
  hard to read as a button, and an animal's art is shown all over the game without being
  one. It is a button only where the gizmo would show.
  - **Changed (2026-12-16): highlighted under the mouse only.** It was first drawn as the
    xenotype editor draws its icon, on a highlight that is always there. The box behind the
    toy looked heavier than the art alone, so this departs from vanilla's precedent on
    purpose. The picker commits to the toy while the rename window
  stays open, so that window follows the toy: a nickname the change of animal rolled again
  replaces the field's text unless the player has edited it.
- Override `Label` and `LabelNoCount` (both overridable). The result must still pass through the
  base comp transform: `ThingWithComps.LabelNoCount` lets `CompStyleable` turn the label into
  the relic's "Name, Relic", which a plain override would lose.
- Relics are not renamable and have no nickname; the relic precept names them, and the
  header button is not drawn for one.

### 4.6 Line weight (Decided: a toy shader)

Every toy is drawn at about one size, whatever size its animal's art was authored for, so a
bluebird toy keeps its bold outline while a hive queen's art, shrunk to 13%, loses its outline
to the texture filtering and reads as a pale, finely detailed miniature beside it.

- A toy is drawn with a toy shader that adds to its outline (`ToyGraphics.cs`,
  `1.7/Shaders/PLT_ToyInk.glsl`): a black rim around the silhouette, mostly outside it, and a
  mild spread of interior dark lines.
- **Changed (2026-12-18, asked for by the maintainer): the rim is black and the edge is
  blended.** Both came of the added rim looking ragged, worst on a held toy against light
  clothing.
  - The first cut drew the rim in a dark grey. The outline of the game's own art is pure
    black on all but 4 of its 192 side views, so the rim showed as a grey band outside the
    black line. **Not done:** taking the rim's colour from each texture's measured outline,
    which would only matter for a mod's art with a lighter or coloured outline.
  - The first cut cut a toy out at half opacity in the world, as `Cutout` does, a hard edge.
    That is all stair-steps on an outline as thin and as small as a toy's, so the toy
    shaders now leave the edge for the pipeline to blend, as they already did in our icons.
    A look that needs no ink gets the blended edge too.
  - The shaders write depth, so a fragment is still dropped under a tenth opacity: left in,
    the empty part of the quad hid a pawn's shadow in a square round a held toy.
  - **Open:** the rim round thin parts (an elephant's tail and trunk) is still patchy, since
    the rim is found by sampling round each pixel. A distance map baked per texture from
    the readback is the candidate fix.
- **Changed (2026-12-18, asked for by the maintainer): the amount is measured, not taken
  from the draw size.** Every toy's outline is brought up to one target, a share of the
  typical toy's length (`ToyOutline.Target`). The art's own outline is measured per texture,
  in the readback that measures the body (4.7), and scaled by how large the toy draws it;
  the shader adds the shortfall and no more (`ToyOutline.cs`).
  - The first cut took the amount from the def's draw size, on the premise that vanilla art
    carries one line weight per cell. It does not. Measured on the side views of the game
    and its DLCs (192 textures), the outline runs from 0.9 to 6.4 texels wide, 0.7% to 5% of
    the texture, and the textures from 40 to 427 pixels per cell of draw size. The hare's
    outline is under one texel of a 64 pixel texture and the rat's nearly four of 128, at
    the same draw size.
  - One texture is also drawn at several draw sizes: the piglet and the grown pig share
    theirs, and so came out as one toy with two outlines, since only the larger draw size
    was owed anything. Art authored at toy size or smaller was never touched, which left
    both the thinnest toys (a lamb, a kid, a piglet) and the heaviest (a bluebird, a
    sparrow) as they were.
  - With the first cut's rule the outlines of the game's toys ran 3.8 times apart, and 1.6
    times between the tenth and the ninetieth percentile. Measured, all but the few below
    come to the target.
  - **The shader cannot thin an outline.** Art whose own outline is heavier than the target
    once drawn at toy size is left as it is: 19 of the game's 232 looks (the bluebird, the
    sparrow, the crow, the chicken, the rat, the hermit crab, a few mechanoids), at up to
    1.5 times the target. **Not done:** eroding the silhouette's edge in the shader, a
    higher target, or holding back the fit (4.7) for them. To be judged by eye first.
  - Art with no dark outline to measure (a dark body, or a readback that failed) is
    assumed to carry the target at its authored size, which is the first cut's rule. In the
    game that is the sightstealer alone.
  - Every look under one of the four shaders is drawn with its toy shader, where the first
    cut left small animals on their own material; a look that needs no ink is drawn as its
    animal is.
  - **Rejected: the texture's resolution in place of the draw size**, with no measuring. An
    outline's width in texels varies fourfold on its own, so it evened out little.
- Detail is not reduced further: the shrink already removes it, and a stronger interior pass
  turned shading to mud on the largest animals.
- Three shaders mirror `Cutout`, `CutoutComplex` (mask and second colour) and `CutoutSkin`
  (its warm shading). `CutoutWithOverlay` takes the `Cutout` one, so a mechanoid toy shows no
  faction-coloured lights in the hand or on the ground. Art under any other shader, a mod's
  included, keeps its own material. **Changed (2026-12-16):** the `CutoutSkin` one was added
  with the older life stages (section 4.1), for the boar: the pig's art is `CutoutSkin`, and
  where the piglet's is authored at toy size the boar's is not. It also covers modded
  animals drawn with that shader.
- **Art the toy shaders cannot restyle (Decided 2026-12-15: the setting. Proposed: the
  test).** Art that keeps its own material and is also authored larger than a toy makes a
  faint toy beside the others. Such a look stays in the pool, and the "Skip unsupported
  modded animals" setting (section 12, on by default) keeps it out of new toys and out of the
  picker; a kind with no other look goes with it. Toys that already exist keep their animal,
  and a relic still takes a venerated animal whatever the setting says, as it does with the
  category toggles (one of its styled looks, where it has any).
  - **Changed (2026-12-21): the setting also takes a kind drawn in parts that has no
    picture of the whole animal** (4.1), whose toy would be the body alone. The game's own
    such kinds all have the picture, so this too is for modded animals only, and the
    tooltip names both reasons.
  - The test has two halves (`ToyGraphics.IsShrunk` and `HasToyShader`): the art is
    authored larger than a toy, and its shader has no toy counterpart. Art authored at toy
    size is never skipped.
  - It goes by the def's draw size and not by the measured outline, so that the pool can
    answer for every look at startup without reading any art. Shrinking is what makes such
    a toy faint, and a small animal's art under an odd shader was never restyled.
  - It is not a test for mod shaders. Any shader but the four is caught, the game's own
    included (`Transparent`, the mote shaders), and a mod's art under one of the four is
    restyled like the game's. The label says "modded" all the same, because the game
    alone has no such kind and a label that left the word out read as if it had.
  - The test is per look, on the graphic data that look draws. The game and its DLCs have no
    such look at any life stage (the visual probe fails if one appears).
  - The settings tooltip says how many kinds the toggle applies to (those with at least one
    such look), and the startup log names them, since nothing else shows that an animal was
    left out.
- **Changed (2026-12-17, asked for by the maintainer): the icons we draw take it too.** The
  first cut changed world draws alone, in the hand and on the ground, so a picker cell showed
  a large animal with a thinner outline than the toy it stood for. The picker's cells, the
  rename window's art and the Choose animal gizmo now draw the toy shader's material too.
  It was a second material with a soft edge in place of the cutout until the world draws
  took the soft edge themselves (above); now it is the one material.
  - The icons the game draws for a toy (Gear tab, trade, info card, float menus, all
    through `Widgets.ThingIcon`) use the animal's own material as before.
    **Rejected (2026-12-17, by the maintainer):** restyling the game's icons too. It would
    take a Harmony patch on `Widgets.ThingIcon`, which every icon in the game passes
    through, and a greyscale mode for the toy shaders.
- **Changed (2026-12-23; Proposed): a statue's toy takes it too.** The first cut drew a
  statue's toy as plain stone under vanilla's `Cutout`, so it had the thin outline of its
  animal's art beside the heavier one of every other toy, a hard edge, and a body that sat
  where its texture has it, with the ribbon over the middle of the quad and so off the body
  of a thrumbo. The statue's face of a look is now a material of the `Cutout` toy shader
  over the same white art, with the look's own ink and centre.
  - Nothing else changes in how a statue is drawn. The node's property block still
    replaces the material's colour with the statue's, the toy shader tints its art whole
    by it as `Cutout` does, and the added rim is black under any tint, as the dark lines of
    the statue's own body are. No mask or second colour shows through.
  - **No statue is redrawn for it** (**Changed**). A statue's fake pawn is in none of the
    game's pawn lists, so a material destroyed under one could only be put right by
    redrawing every statue on every map, and one in a caravan's packs would be missed. The
    toy shader materials now last through a settings change (below), and no setting
    changes how a statue's toy is drawn, so a statue is left alone. It replaced a redraw
    of every statue on a map when the settings window closed.
  - Each look on a statue has one material more, made when a statue first draws it, and
    the statue's toy is drawn by the toy shader's 25 texture reads a fragment in place of
    one, as every other toy in the world is (the cost is measured below).
  - A greyed-out Choose animal gizmo falls back to the animal's own material: the toy
    shaders have no greyscale.
- A toy's art can therefore be under one of several materials. The header of `ToyGraphics.cs`
  holds the two tables that say which: by draw path (icon, picker cell, ground, hand) and by
  the kind of face (plain, tainted, statue) and the animal's own shader. A new shader path or
  draw path starts there.
- The toy shader materials are made per animal and destroyed when the graphics cache is
  dropped, which is on a play-data reload alone (**Changed**): the game reloads play data
  only from the main menu, where no holder or statue is left to draw with one. A settings
  change keeps the faces and their materials, since no setting changes a face, and only
  has each toy take its ground graphic again. It replaced a drop on every settings change,
  which had every holder and statue found and redrawn so that none drew with a dead
  material, and left an entry in vanilla's `InvisibilityMatPool` for each held look every
  time. They are not `MaterialPool` materials, so they can never be the material the game's
  own icons start from, and nothing may hold one across a drop (section 5).
- **What the toy shaders cost the GPU (measured 2026-12-23 on 1.7.5041 rev1065, an RTX
  4080 at 3840 by 2160; `visual-probe.py --shader-cost`, `Probe_ShaderCost.cs`).** A toy
  shader reads its texture 25 times a fragment (26 with a mask) where the shader it mirrors
  reads once or twice. A whole screen of toy-shaded pixels costs about 0.2 ms a frame;
  the same art under its own shader costs too little to measure, 512 screens of it fitting
  inside one 60 fps frame. A toy on the ground at the closest zoom is about a thousandth
  of the screen (a held one a little less), so about a fifth of a microsecond, and the
  total is bounded by the share of the screen toys cover, never by how many the colony
  owns. 64 whole screens of toy-shaded pixels still fit inside a 60 fps frame.
  - How: whole-screen quads stacked 128, 256 and 512 deep, which is what it takes to make
    this GPU the bottleneck, timed by the wall clock. Frame time grows by 0.21 ms a
    layer, in a straight line, and by 0.17 ms for layers that do the reads and write
    nothing, which shows that depth was not hiding layers from the first figure.
  - Submitting a toy's draw costs the CPU about a microsecond whichever shader it has,
    several times what the toy shader costs this GPU: a screen with a toy in every cell,
    drawn 32 times over, is slowed by its 34,400 draws and by the same amount under
    either shader.
  - It is one fast GPU, and the stacked quads magnify the art where a toy shrinks it.
    Nothing was measured on an integrated GPU, where the same work is likely tens of
    times slower and still a small share of a frame for the toys a screen can hold.
  - **Not done:** leaving the 24 extra reads out where a look takes no ink (19 of the
    game's 232). Nothing measured asks for it.
- A 1.7 shader is GLSL source in the load root's `Shaders/` folder plus a `ShaderDef`, compiled
  on the player's machine on first use. No asset bundle is involved.
- **Rejected:** baking a restyled texture per animal. It needs pixel readback and hand
  compositing of masks, and it owns textures that die on a play-data reload; the shader needs
  none of that.
- **A toy shader the game cannot draw with (Proposed 2026-12-24).** The game draws a broken
  shader as a solid magenta quad, and nothing on the Unity side of its API tells one from a
  working shader: a `ShaderDef`'s shader is never null and always "supported". So the mod
  asks the engine itself, on every load and before any toy material is built
  (`ToyShaders.cs`, which has the call paths): is the shader registered, were its uniforms
  and inputs read, and does its source compile, by the engine's own compiler on the text
  the engine would hand it. A shader that fails is logged as an error, and while one is
  broken every toy is drawn as under "Use plain shaders" (below), with that setting's row
  ticked and locked and the reason in its label ("toy shaders failed to load").
  - All the toys and not only those of the broken shader, so that inked toys and faint
    ones do not lie side by side, and so that the window can show the player one plain
    state they already have a name for.
  - The compile is the game's compiler turning text into SPIR-V with no graphics driver in
    it, so it comes out the same on every machine. What can differ is the text: a game
    update can change what a fragment shader is handed or the game's `MaskGate.glsl`, which
    one toy shader includes, and another mod can ship a file named as an include, which the
    game then reads in its place.
  - The cost: the engine keeps compiled shaders on disk, and the check's compile is the
    entry the engine's own makes, so after the first boot on a source the check reads it
    back. 50 to 100 ms a shader on that first boot, 1 ms for all three after it (1.7.5041
    rev1065).
  - **Rejected:** a Harmony patch on the engine's compile, to catch a failure where it
    happens. It is exact, variant by variant, but it patches engine internals, acts a frame
    after the magenta is on screen, and has faces to rebuild in the middle of a game.
  - Not caught: a variant of a shader that fails where the plain one compiles, the vertex
    stage (the engine's own, shared with every `Cutout`), a graphics driver that turns down
    the compiled shader or its pipeline, and anything at all on a game version that has
    moved the engine calls the check makes (it then says so in the log and takes the
    shaders to work).
- **"Use plain shaders" (Decided 2026-12-24).** A toggle under Compatibility, off by default,
  that draws every toy without the toy shaders: each face with its animal's own material
  and the ribbon under `Cutout`. It is the player's way out for what the check does not
  catch. Under it a toy looks as art the shaders cannot restyle does: thin-lined and fainter
  where the art is authored large, lying where its texture has it, and a mechanoid with its
  overlay in the hand. A look's plain face is a face of its own, built with no toy material
  and cached beside the other, so switching the setting destroys nothing and no draw
  chooses between two materials (a render node warms the invisible variant of the one its
  face has). A toy lying about takes it with the click; holders and statues are redrawn
  when the settings are applied, the statues only for this setting.
  - **Rejected:** one face that answers each draw with one of its two materials by the
    setting. Built first; the parallel pre-draw would then create the invisible variant of
    the material a node had not warmed, off the main thread, for an invisible holder.
- **Verify:** modded animals (other shaders, art that touches its texture edge).

### 4.7 Size (Changed 2026-12-17, asked for by the maintainer; the rule is Proposed)

The first cut drew every animal's texture at one size, and the toys came out uneven: a hare,
a deer and a thrumbo small, a cat, a guinea pig and a centipede large. The cause is how much
of its texture each body fills. Measured on the side views of the game and its DLCs (192
textures), the body's longer side runs from 0.46 to 1.00 of the texture and its filled area
from 9% to 66%. An artist makes up for a padded texture with a larger draw size, and a toy
drops the draw size, so the padding is all that is left.

- **Nothing in the defs predicts it.** Draw size and body size correlate with the fill at
  between -0.09 and +0.25, so the art itself is measured.
- **The rule: a blend of length and area.** Each texture's quad is scaled so that the
  geometric mean of two sizes of the body is the same for every look: its longer side, and
  the side of a square of its filled area. The typical animal keeps the size it had, so the
  hand offsets stand. The body sizes that ran 2.2 times (length) and 2.7 times (area) apart
  now run 1.5 times apart on both.
  - **Rejected: the longer side alone.** A rat and a centipede mechanoid come out one length,
    and the chunky one has over twice the visual mass.
  - **Rejected: the filled area alone.** The rat and the alligator come out half as long
    again as everything else, and the blocky mechanoids small.
  - **Rejected: a table of factors per animal.** It would leave modded animals out.
- A body is never drawn longer than 1.1 times the typical toy, which stops a sliver of a
  body running long; in the game only the rat and the monitor lizard reach it.
- **Measured in the running game**, once per texture: the texture is drawn into a small
  render texture and read back, and the pixels the `Cutout` shaders keep are counted
  (`ToyFit.cs`). Modded animals are measured like the game's. Art that cannot be measured
  keeps the first cut's size.
- It applies where the toy is drawn in the world (the ground, the hand, a statue's hand)
  and to the icons the mod draws itself: the picker's cells, the rename window's art and
  the Choose animal gizmo. An icon vanilla draws for a toy (a Gear tab or trade row) still
  fits the whole texture to its rect, since vanilla's icon code has no scale per thing.
- The outline added to a toy (4.6) follows the size really drawn: the fit enlarges padded
  art, its own outline with it, and less is added.
- **Changed (2026-12-18, asked for by the maintainer; the rule is Proposed): the body is
  centred.** A few bodies sit off the centre of their texture (the thrumbo a sixth of it
  high, the alpaca a tenth high and the goat a tenth low), and enlarging the quad
  enlarges the shift, so those toys sat high or low in the hand, on the ground and in the
  picker's cells. Each look now names the point of its texture that is drawn at the middle
  of its quad. The first cut drew every texture about its own middle.
  - **The rule: midway between the centre of the body's bounds and its centre of mass**,
    from the same readback (`ToyFit.cs`). Of the 192 textures, 31 have bounds more than a
    twentieth of the texture off the middle, top or bottom.
  - **Rejected: the centre of the bounds alone.** A gazelle's horns and a stag's antlers
    count for as much as the trunk, and the trunk is pushed down to make room for them.
  - **Rejected: the centre of mass alone.** A sea lion, all its weight at one end, slides
    tail-first to the edge.
  - The point is held where the bounds stay inside the texture's frame, so centring never
    pushes art off the quad. That decides 30 textures, all bodies that fill their texture
    along one side and so cannot move along it.
  - **Done in the toy shaders**, which move the art inside the quad (`_PLT_Centre`,
    `PLT_ToyInk.glsl`), so the ground, the hand and our own icons follow with no geometry
    of their own: the tilt, the mirrored meshes and an icon's rect stay as they were.
    **Rejected: moving the quad.** It takes an offset in the hand's node worker that
    follows the tilt and the mirroring, a ground graphic that draws its own tilt
    (`Graphic_RandomRotated` takes no offset) and a shifted rect per icon.
  - **Not centred:** what is drawn without a toy shader. Art the toy shaders cannot
    restyle (4.6), the icons the game draws and a greyed-out Choose animal gizmo. A
    statue's toy is centred, since it has one (4.6).
  - A fish's leaning picture (4.2) is measured as levelled, for the fit and for the
    centre, and its centre is held inside the larger quad a turned face has.
- **Cost:** under 2 ms a texture, once per load, the outline (4.6) included (measured by
  the visual probe's "fit" check: 0.37 s for all 216). The picker builds only the looks of
  the rows in view, so its first opening pays for a screenful of cells and scrolling for a
  row at a time.

### 4.8 Ribbon (Decided 2026-12-19; the size is a setting, Changed 2026-12-23; the colours' values are Proposed)

Every toy has a ribbon: a bow over its body, just under the middle, in a colour of its own.
It is what tells a toy on the floor from a small animal, and it gives a dye something to
colour.
The first cut had none, so the styling station listed a toy on its apparel colour tab and a
dyed toy looked no different.

- **A second quad over the toy's, not part of the toy's material (Decided).** One texture
  (`Textures/PlushToys/Things/Ribbon.png`), a white and grey body in a black outline, under a shader
  that multiplies it by the colour: the body takes the colour, the outline stays black, and
  no mask is needed. A pooled graphic per colour (`ToyRibbon.cs`).
  - **Rejected: compositing it in the toy shaders.** One draw and a perfect fit, but a
    material per look and colour, made outside the pool and so once more for every colour
    the styling station previews; no ribbon on a toy without a toy shader (art
    the shaders cannot restyle, a shader that failed to compile); and no way to switch it
    per place, since the ground and the hand share one material.
- **The colour is the toy's own apparel colour**, the `CompColorable` that `ApparelBase`
  gives the def, so vanilla's whole path reaches it with no code of ours: the styling
  station sets the desired colour, the recolour job spends the dye, and the station's
  portraits preview a colour by setting the comp around the render. It is read as
  `Apparel.DrawColor` gives it, so a tainted toy's ribbon is rotten like the toy (4.4).
- **A new toy rolls one of five pastels** (pink, blue, yellow, green, lavender), in
  `PostMake`. **Rejected: a `colorGenerator` on the def**, vanilla's own way to roll one:
  `ThingDef.ResolveIcon` tints the def's icon with it, which suits a garment that takes its
  colour all over and not an icon of the whole toy.
- **The styling station offers a toy the five pastels (Changed 2026-12-24).** Its colours
  are one list for all apparel (`Dialog_StylingStation.AllColors`: the pawn's ideoligion
  colour and every `ColorDef` of type `Ideo` or `Misc`), with nothing near a pastel in it,
  so a toy dyed once could not be dyed back. The `Widgets.ColorSelector` prefix that draws
  the toy's row (section 11) hands that row the station's colours with the pastels after
  them, so every colour keeps the place it has on the rows of the pawn's clothes. A Display
  toggle, on by default, switches it (section 12).
  - **Rejected: the pastels as `ColorDef`s of type `Misc`**, which needs no code. The
    station would list them for every garment, pawn generation picks favourite colours
    from the same defs (about one pawn in eight would favour a pastel), the hair colours
    take any `ColorDef` that does not opt out, and each def needs a translated label.
- **Where it is drawn:**
  - in the hand, by a child of the held-toy node (section 5);
  - on the ground, a shelf or carried, by the toy's ground graphic, after the toy and at
    the toy's tilt;
  - in the icons the mod draws (the picker's cells, the rename window's art, the Choose
    animal gizmo), grey on a greyed-out gizmo. A picker cell carries the ribbon of the toy
    being changed;
  - on the styling station's apparel colour tab, where the row's icon is the toy with its
    ribbon in the colour being picked (section 11). Vanilla draws the def's icon there,
    whole in that colour.
- **Not drawn on a blank toy** (no valid animal; **Changed**), in the hand or in the mod's
  icons: it is drawn with the def's picture, whose art has a bow of its own (section 13).
- **Not drawn** in the icons the game draws for a toy (a Gear tab or trade row, the info
  card): `Widgets.ThingIcon` draws one material. The inspect pane draws no icon of the
  selected thing. **Deferred (2026-12-19, by the
  maintainer).** The two ways there are a patch on `Widgets.ThingIcon` (rejected once for
  the toy shader, 4.6) and an icon baked per toy and handed over as `UIIconOverride`, which
  would carry the outline, the fit and the centre into the game's icons too and reverses 4.4.
  - The patch misses the two gizmos that select a stored or a carried thing: they take the
    icon from `Widgets.GetIconFor` and draw it themselves
    (`ContainingSelectionUtility`, 1.7.5041 rev1065). `UIIconOverride` is read in
    `GetIconFor`, so it reaches them and every `ThingIcon` caller.
  - The baked icon is the picture `Docs/Specs/DynamicShowOffBubble.md` specifies for the
    show-off bubble, at another fit, so the two are to be built together (the spec's
    section 9 has what the icon adds).
- **Two settings say where it is drawn (Decided), both on by default** (section 12):
  ribbons on held toys, a
  child row of "Show held toys" since a hidden toy has no ribbon (it is also the ribbon's
  on an outfit stand, section 5), and
  ribbons on toys not being held, which takes the mod's own icons with it. The colour picker's
  row always shows the ribbon, since the ribbon is what it colours. A statue's toy always
  has one, in the statue's stone colour, as the held-toy setting leaves a statue alone.
- **Size (Changed 2026-12-23, asked for by the maintainer: a setting; its range is
  Proposed):** one bow on every toy, a quad whose side is a share of a typical toy's
  (`ToyRibbon.Share`), set by "Size of ribbons" (section 12): 30% to 60% in 5% steps, 40% by
  default, which is 0.36 cells on the ground where a typical toy's quad is 0.9, and the
  same proportion in the hand and in an icon. One row for every place, since it is one bow.
  It is a plain row, whatever the two boxes say, because the colour picker's row always
  shows the ribbon. A statue's ribbon keeps the default, as its toy keeps its held size's.
  - **The default (Decided 2026-12-23).** The size was a constant, 0.367, tuned by eye on the placeholder bow,
    which filled 92% of its canvas. The commissioned bow fills 84% (54 of 64 pixels), so
    it was drawn about a tenth smaller than tuned. 40% is the tuned size again
    (0.367 x 92 / 84 = 0.40), and on a step of the slider.
  - **The outline and the range.** The bow's outer outline is part of its art, 3 of the
    canvas's 64 pixels, so it thins and thickens with the bow: two fifths of the weight
    every toy's is brought up to (4.6) at 30%, a little over half at 40% and five sixths
    at 60%. The commissioned art's own was a third of that weight and read as a darker
    shade of the ribbon's colour, so a black rim was added outside its silhouette, and
    the slider stops at 30% because at 25% the rimmed outline would be back to a third.
    The lines inside the bow are as commissioned.
  - **Rejected: a row for held toys and a row for the rest**, as the two boxes are split.
    The mod's icons and the colour picker would then disagree with the hand over what one
    toy looks like.
- **Place (the drop is Proposed):** just under the middle of the toy's quad, by 0.03 of a
  typical toy's quad (`ToyRibbon.Drop`), measured down the toy and so tilted with it. The
  middle of the quad is the middle of the body wherever a toy shader draws the toy (4.7);
  on a toy without one (art the shaders cannot restyle) it is the middle of the texture.
- The bow is symmetric: a west-facing holder mirrors it with the toy. Art that wants a part
  left untinted (a bell, a button) needs a mask and the masked shader.
- A toy saved before the ribbon has no colour set and gets a white one.

## 8. Choosing the animal

Setting "Allow changing a toy's animal": a choice of three, "While unfinished" by default
(Decided 2026-12-21). **Changed:** it was a toggle, on by default, that put the gizmo on every
finished toy. A toy is not a part-swapping figure, so by default its design is open only
while it is being made and settled once it comes off the bench. (The first cut had the
toggle's two behaviours as a choice of "Editable" or "Random".)

- **Never** (gacha): the roll is final, no "Choose animal" gizmo is shown and no bill names an
  animal. Rename stays: it works whatever this setting says.
- **While unfinished**: a bill can name the animal (below), and the gizmo is on the unfinished
  toy a crafter is working on
  (`UnfinishedPlushToy`, the thing class of `PLT_UnfinishedPlushToy`), beside vanilla's Cancel.
  The unfinished toy rolls its animal and its ribbon's colour when the crafter starts it,
  names the animal in its label ("unfinished deer plush toy") and shows it as the gizmo's
  icon, so the player sees what is coming and acts only on a roll they do not want. The
  finished toy takes both from it (a prefix on `GenRecipe.PostProcessProduct`, section 11:
  vanilla hands nothing of an unfinished thing to its product). A finished toy has no gizmo.
  A toy that never had an unfinished thing (a trader's, a quest's, a visiting child's, one a
  mod makes outside a bill job) keeps its own roll.
  - How long the choice stays open is how long the toy takes to make, which is part of why
    `WorkToMake` is 6000 (section 10): about two and a half hours of a crafter's time at
    normal speed.
  - Rejected: leaving the animal undecided until the toy is finished unless the player picks
    one. It keeps the surprise, and the player who wants a say would then have to catch
    every toy on the bench, not only the rolls they dislike.
- **Any time**: the bill's animal, the unfinished toy's gizmo, and the same gizmo on the
  finished toy
  (`Thing.GetGizmos`), shown whenever the toy
  itself is selected: on the ground or a shelf, and inside a container whose tab selects its
  contents, as an outfit stand's does. Its icon is the toy, so the button shows the animal it
  is now. Hide under multi-selection (family pattern,
  `~/dev/UniqueWeaponsUnbound/Source/1.6/Comps/CompCustomizeGizmo.cs`). The toy's art in the
  rename window opens the same picker (section 4.5).
- **God mode (Decided 2026-12-16).** With dev mode and god mode on
  (`DebugSettings.ShowDevGizmos`, the switch vanilla's own dev gizmos use) the gizmo shows
  where the setting would hide it too, labelled "DEV: Choose animal", and the picker offers every look
  in the pool whatever the category toggles say. Proposed with it: the unsupported-animals toggle
  is passed over too, so a faint toy can be made on purpose to look at.
- **Undiscovered entities are not offered (Decided 2026-12-27)** while their setting is on
  (section 4.1), except in god mode and except the toy's own look.
- **Changed: nothing on the holder.** The first cut also showed both gizmos on the bar of a
  selected pawn holding the toy (`Apparel.GetWornGizmos`) and gave Choose animal a fixed icon.
  They cluttered the holder's bar, so they are the toy's alone. Vanilla has no way to select a
  worn or carried thing, so a toy in a hand is dropped to be renamed or changed. Rename has
  since left the gizmo bar altogether (section 4.5).
  - **Rejected (2026-12-27): a button for a toy in a hand on its info card**, the one
    window such a toy opens (the Gear tab's info button), in the pane of its Animal row
    (section 4.5). The pane draws a row's explanation and its links and nothing else, and
    a link opens cards and the game's own tabs alone, so the button would be a patch that
    copies the pane's place from vanilla's layout and reads a private field for the
    selected row. The card also opens from a visitor's Gear tab and a trade row, where it
    would need a rule for whose toy it is. Too much for what it gives: at the setting's
    default a finished toy's animal cannot be changed at all.
- Picker: our own `Window`. Vanilla has no reusable grid picker. Model the cells on
  `RimWorld/Dialog_SelectXenotypeIcon.cs`, the search on `QuickSearchWidget`, and the family's
  `~/dev/UniqueWeaponsUnbound/Source/1.6/UI/Dialog_WeaponCustomization.Texture.cs`. Commit on
  Accept.
- **Changed (2026-12-16): one cell per look, all in the one grid.** An animal with several
  looks (section 4.1) takes a run of cells side by side, sorted with its animal. The first
  cut had one cell per kind and a strip of the selected kind's variants below the grid,
  which hid every variant behind a second click, never showed one for an animal the player
  did not click, and cut into the grid whenever it appeared. Inline costs about a third
  more cells with the default categories (109 animals and dryads, 35 further looks) and a
  run of similar cells for the horse and the guinea pig. Rejected with it: a strip that is
  always there with a "no variants" line, and a fixed panel with a large preview.
  - A cell's tooltip names the look: the animal alone for its first look, and otherwise what
    sets the look apart, in the game's own words for life stages and genders ("Elk (adult,
    male)", "Cow (female)", "Horse (alternate 3)"). The search matches that whole name, and
    the name of the selected look is shown between Cancel and Accept.
  - **An info card button after the selected look's name (Decided 2026-12-27).** It is
    vanilla's own button and opens the card of the look's race, as vanilla's links from a
    pawn kind to its animal do (a kind has no card of its own), so every look of one animal
    opens the same card. The name and the button are centred as a pair. A race still hidden
    from the player (an Anomaly entity the colony has not met) gets no button, as vanilla
    kills its own links to a hidden def, except in god mode. The cost is the one window: no
    patch, no saved state and no text of the mod's own.
  - **Fish (Changed 2027-01-01)** are merged with the animals, alphabetically by label, one
    cell each, named by the fish alone. Its info card button opens the fish item's own card.
  - The window is sized from its cells, so the grid is a whole number of columns and rows
    with one gap all round, and it opens scrolled to the toy's own look. It pauses the game and has Cancel and
    Accept at vanilla's button size, as vanilla's larger editing windows do, and a close X
    that does as Cancel.
  - **Changed (2026-12-16): about the size of the styling station's window**
    (`Dialog_StylingStation`, 950 by 750), with cells half as large again as the first cut's
    so the looks of one animal can be told apart. That many cells close together felt
    cramped at the standard margin, so the window's margin is the wider one of vanilla's
    mods page and the grid stands as far from the search box and the buttons. The title is
    "Choose toy animal", since the window has no toy beside it to say what the animal is
    for. The search box stops short of the scrollbar, so it is as wide as the cells' part
    of the panel.
  - **Rejected:** cells further inside the panel's border than they are from each other, as
    the styling station has them (the uneven spacing looked wrong), and the selected look's
    name in the title's font.
- Relics never show the gizmo.
- **On the bill (Decided 2026-12-21, Changed).** The toy's bill can name the animal every
  toy it makes is started as, "Any animal" by default, which leaves each toy its own roll. The
  first cut had no per-bill choice. With the animal chosen on the unfinished toy, the bill is
  the way to ask for one ahead of time, and the unfinished toy's gizmo is the way to change
  a toy already begun.
  - **Where it is set.** An Animal section in the bill's Details window, where vanilla has
    its one per-bill look, the Ideology style button: a button naming the animal that opens a
    menu of "Any animal" and "Choose animal...", the picker, and under it a picture of the
    toy, its ribbon white (the art untinted) since each toy rolls its own colour. It is in
    the right column, under the list of textiles and the ingredient radius, which is the one
    seam the window offers (`DoIngredientConfigPane`, as `Dialog_MechBillConfig` uses it);
    vanilla's list is handed the column less the section's height (section 10). The bill's
    label names the animal ("Make husky plush toy"), so its
    row in the bench's tab shows the choice, and so does the window's icon.
  - **How it reaches the toy.** Through the unfinished toy, which is where a toy's design
    lives while it is made: the bill hands its animal over once, when work on the unfinished
    toy first starts, and the finished toy takes it from there as it takes a roll. A change
    made with the unfinished toy's gizmo afterwards wins, and so does the toy's own animal
    over a bill edited or swapped later.
  - **The bill's class.** Our own (`Bill_PlushToy`), swapped in by a postfix on
    `BillUtility.MakeNewBill` (section 11): vanilla picks a bill's class from the recipe's
    shape and no def can name one. It saves the animal and copies it on copy and paste.
  - **Rejected:** a control in the bill's row (vanilla has no look control there and the row
    is cramped), an entry per animal in the Add bill menu, as Ideology adds one per precept
    building (over a hundred entries in a menu with no search), and a recipe per animal (the
    same menu, and a def per look).

### 8.1 Memorial toys (Rejected)

The idea: a "Make memorial" gizmo gives a toy the look and name of a dead animal a colonist was
bonded to, and the colonists bonded to it get a lasting thought (+4) while holding it. Do not
build it:

- **It rewards the animal's death.** A living bonded animal is worth nothing to its colonist
  through the toy (the +2 thought it once gave is gone, section 7, item 5), and vanilla adds
  +5 only for the assigned master of a guard-trained one
  (`ThoughtWorker_BondedAnimalMaster`), which most farm animals cannot learn. A dead one
  would cost one -8 memory for 20 days and then pay +4 for good, with no feed and no risk:
  the dead animal would be the better one to have.
- **It is not how the game treats loss.** Vanilla answers a death with a memory that fades, a
  grave and, with Ideology, a funeral. Nothing turns a death into a permanent mood bonus.
- **The mechanics do not fit either.** The change is free and instant, the toy has to save a
  list of pawns, and a `Bond` outlives the animal for as long as its colonist stays, so every
  toy would show the gizmo for the rest of the game after the first bonded animal died.
- **The player can already do it.** Choose animal and Rename make a toy that looks like the
  lost animal and carries its name, with no mechanics attached.

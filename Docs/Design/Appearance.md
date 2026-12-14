# Plush Toys design: appearance

Part of the [Plush Toys design](../Design.md), which explains the status markers and maps
every section number to its file. Section numbers run across the whole design, so a
reference to "section N" may point into another file.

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
- Base-game textures are not CPU-readable. `TextureAtlasHelper.MakeReadableTextureInstance`
  reads one back through a render texture (the probe's texture dump uses it), but the toy
  generates no altered textures: it restyles the art in a shader (4.6).
- `CutoutWithOverlay` (mechanoids) is drawn without its overlay under the toy shader (4.6),
  which every mechanoid's art gets. Acceptable. Where the toy shader does not apply (a small
  modded mechanoid, or a shader that failed to compile) the art keeps its own material, and
  then the base worker gives it an overlay in the holder's faction colour in the hand, while
  on the ground it has none.

### 4.3 Pose (Changed)

Changed by the maintainer on 2026-12-14; the first cut had a "Toy pose" setting with a Front
option (the south-facing sprite). A toy is always drawn with the animal's side view (its
east-facing sprite), on the ground, in icons and in the hand. In the hand the sprite is
mirrored when the holder faces west (section 5).

### 4.4 Item graphic and icons

- Override `Thing.Graphic` (virtual) to return the cached per-instance graphic, falling back to
  `base.Graphic`. Override `DrawSize` to match. On the ground the graphic is wrapped in
  `Graphic_RandomRotated` with the def's angle, as the def's own graphic is, so a toy lies at a
  slight tilt like other apparel.
- Override the `DrawColor` getter to return the art's tint. `Widgets.GetIconFor` colours an icon
  with `thing.DrawColor` when the shader has no UI variant. It also makes dyeing a toy change
  nothing visible.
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
- Toys do not hold a graphic for good: `ToyGraphics.Version` goes up when a settings change
  drops the cached graphics or play data reloads, and each toy re-resolves when its own
  version is behind.
- Do **not** override `UIIconOverride`. `Widgets.GetIconFor(Thing)` falls through to
  `thing.Graphic` and applies the UI shader with masks, so gear tab, trade, inspector and float
  menus all show the right animal with no extra code.
- On a change of animal: clear the toy's cache, call `Notify_ColorChanged()`, and if worn call
  `wearer.Drawer.renderer.SetAllGraphicsDirty()`. On a settings change: bump the version and
  dirty every holder.
- Ground size: fixed, about 0.6 of a cell (**Verify** by eye).

### 4.5 Name (Decided: in scope; Changed)

- Unnamed label: the animal's label plus "plush toy", via a Keyed string with a placeholder
  ("deer plush toy"). With a nickname the label reads `Name (deer plush toy)`, as vanilla
  labels a persona weapon.
- **Changed: a toy is made with a nickname.** It comes from the namer a tamed animal or a
  colony mechanoid of its kind would be named by (the kind's name maker, then its race's
  generator): the animal pair for animals, insectoids and dryads, `NamerMech` for mechanoids
  and drones with Biotech. A kind with no namer (every Anomaly entity; mechanoids without
  Biotech) makes an unnamed toy. The first cut made every toy unnamed.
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
- **Rejected for now:** putting the animal grid in the rename window. Renaming is a small
  quick window and the picker a large one; vanilla keeps the two apart the same way (the
  xenotype editor opens its icon picker from a button). Linking them like that, with the
  toy's art in the rename window as the button that opens the picker, belongs to the
  picker's polish pass (`TODOs.md`).
- Override `Label` and `LabelNoCount` (both overridable). The result must still pass through the
  base comp transform: `ThingWithComps.LabelNoCount` lets `CompStyleable` turn the label into
  the relic's "Name, Relic", which a plain override would lose.
- Relics are not renamable and have no nickname; the relic precept names them, and the
  header button is not drawn for one.

### 4.6 Line weight (Decided: a toy shader)

Every toy is drawn at about one size, whatever size its animal's art was authored for. Vanilla
art carries about the same line weight per cell (textures run near 100 pixels per cell: a
bluebird is 64 px for 0.6 cells, a hive queen 512 px for 4), so a bluebird toy keeps its bold
outline while a hive queen's art, shrunk to 15%, loses its outline to the texture filtering and
reads as a pale, finely detailed miniature beside it.

- Art authored larger than the toy is drawn with a toy shader that adds back the lost share of
  the line weight (`ToyGraphics.cs`, `1.7/Shaders/PLT_ToyInk.glsl`): a dark rim around the
  silhouette, mostly outside it, and a mild spread of interior dark lines. Art authored at toy
  size or smaller is left alone, so nothing changes for small animals.
- Detail is not reduced further: the shrink already removes it, and a stronger interior pass
  turned shading to mud on the largest animals.
- Two shaders mirror `Cutout` and `CutoutComplex` (mask and second colour). `CutoutWithOverlay`
  takes the `Cutout` one, so a mechanoid toy shows no faction-coloured lights in the hand or
  on the ground. Art under any other shader, a mod's included, keeps its own material.
- **Art the toy shaders cannot restyle (Decided 2026-12-15: the setting. Proposed: the
  test).** Art that keeps its own material and is also authored larger than a toy makes a
  faint toy beside the others. Such a kind stays in the pool, and the "Skip unsupported
  modded animals" setting (section 12, on by default) keeps it out of new toys and out of the
  picker. Toys that already exist keep their animal, and a relic still takes a venerated
  animal's look whatever the setting says, as it does with the category toggles.
  - The test has two halves, shared with the code that builds the materials
    (`ToyGraphics.OwesLineWeight` and `HasToyShader`): the art is owed line weight, and its
    shader has no toy counterpart. Art authored at toy size is drawn as it is under any
    shader, so it is never skipped.
  - It is not a test for mod shaders. Any shader but the three is caught, the game's own
    included (`CutoutSkin`, `Transparent`, the mote shaders), and a mod's art under one of the
    three is restyled like the game's. The label says "modded" all the same, because the game
    alone has no such kind and a label that left the word out read as if it had.
  - The game and its DLCs have no such kind at the youngest stage (the visual probe fails if
    one appears). The piglet and the kid are `CutoutSkin`, but at 0.6 cells, toy size. The
    grown pig is `CutoutSkin` at 1.6 cells, so offering older life stages would need a toy
    counterpart for `CutoutSkin` first, or the setting would drop a vanilla animal.
  - The settings tooltip says how many kinds the toggle applies to, and the startup log names
    them, since nothing else shows that an animal was left out.
- Only world draws change: in the hand and on the ground. Icons and statues use the animal's
  own material as before.
- A toy's art can therefore be under one of several materials. The header of `ToyGraphics.cs`
  holds the two tables that say which: by draw path (icon, ground, hand) and by the kind of
  face (plain, tainted, statue) and the animal's own shader. A new shader path or draw path
  starts there.
- The toy shader materials are made per animal and destroyed when the graphics cache is
  dropped (a settings change, a play-data reload). They are not `MaterialPool` materials, so
  they can never be an icon material, and nothing may hold one across a drop (section 5).
- A 1.7 shader is GLSL source in the load root's `Shaders/` folder plus a `ShaderDef`, compiled
  on the player's machine on first use. No asset bundle is involved.
- **Rejected:** baking a restyled texture per animal. It needs pixel readback and hand
  compositing of masks, and it owns textures that die on a play-data reload; the shader needs
  none of that.
- **Verify:** modded animals (other shaders, art that touches its texture edge), and what the
  game does when the shader fails to compile on a player's machine.

## 8. Choosing the animal

Setting "Animal choice": **Editable** or **Random** (gacha). Default Editable (Decided).

- Random: the roll at creation is final and the "Choose animal" gizmo is not shown. Rename
  stays: it works whatever this setting says.
- Editable: a "Choose animal" gizmo on the toy (`Thing.GetGizmos`), shown whenever the toy
  itself is selected: on the ground or a shelf, and inside a container whose tab selects its
  contents, as an outfit stand's does. Its icon is the toy, so the button shows the animal it
  is now. Hide under multi-selection (family pattern,
  `~/dev/UniqueWeaponsUnbound/Source/1.6/Comps/CompCustomizeGizmo.cs`).
- **Changed: nothing on the holder.** The first cut also showed both gizmos on the bar of a
  selected pawn holding the toy (`Apparel.GetWornGizmos`) and gave Choose animal a fixed icon.
  They cluttered the holder's bar, so they are the toy's alone. Vanilla has no way to select a
  worn or carried thing, so a toy in a hand is dropped to be renamed or changed (`TODOs.md`
  holds the open question of a way in from the Gear tab). Rename has since left the gizmo
  bar altogether (section 4.5).
- Picker: our own `Window`. Vanilla has no reusable grid picker. Model the grid on
  `RimWorld/Dialog_SelectXenotypeIcon.cs`, the search on `QuickSearchWidget`, and the family's
  `~/dev/UniqueWeaponsUnbound/Source/1.6/UI/Dialog_WeaponCustomization.Texture.cs`. One cell per
  kind, drawn with our own graphic, with the kind label as tooltip. When the selected kind
  has variants (female art, alternate skins) show a variant strip below the grid. Commit on
  Accept.
- Relics never show the gizmo.
- **Not on the bill (Decided).** No per-bill choice.

### 8.1 Memorial toys (Rejected)

The idea: a "Make memorial" gizmo gives a toy the look and name of a dead animal a colonist was
bonded to, and the colonists bonded to it get a lasting thought (+4) while holding it. Do not
build it:

- **It rewards the animal's death.** A living bonded animal is worth +2 to its colonist through
  the toy (section 7, item 5), and vanilla adds +5 only for the assigned master of a
  guard-trained one (`ThoughtWorker_BondedAnimalMaster`), which most farm animals cannot
  learn. A dead one would cost one -8 memory for 20 days and then pay +4 for good, with no feed
  and no risk. A memorial thought above the living animal's +2 makes the dead animal the
  better one to have, and at +2 or below the feature adds nothing worth its mechanics.
- **It is not how the game treats loss.** Vanilla answers a death with a memory that fades, a
  grave and, with Ideology, a funeral. Nothing turns a death into a permanent mood bonus.
- **The mechanics do not fit either.** The change is free and instant, the toy has to save a
  list of pawns, and a `Bond` outlives the animal for as long as its colonist stays, so every
  toy would show the gizmo for the rest of the game after the first bonded animal died.
- **The player can already do it.** Choose animal and Rename make a toy that looks like the
  lost animal and carries its name, with no mechanics attached.

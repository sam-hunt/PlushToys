# Spec: the show-off symbol shows the toy really held

**Status:** specified, not built. Written 2026-12-23 after an investigation with the
maintainer; every engine fact below was read from the decompile of build **1.7.5041 rev1065**
(`~/.cache/rw-decompile/1.7.5041/`, and `ilspycmd` on the install's `UnityStubs.dll`) unless it
is marked **Verify**. Check `$RIMWORLD_PATH/Version.txt` before trusting it, and read the
methods named here again rather than this summary where a detail matters.

The markers are the design's own (`Docs/Design.md`): **Decided** by the maintainer,
**Proposed** by the lead and open to change, **Rejected**, **Verify** for what only a running
game can settle.

When this is built, move what lasts into the design (see "Documents to update") and delete
this file; git keeps it.

## 1. What the player sees

When a pawn shows off a plush toy, the speech bubble over it holds a picture of **that toy**:
its animal, as a toy is drawn (the toy shader's outline, the fit, the centring), with its bow
in **the toy's own ribbon colour**. Today the bubble holds one fixed symbol for every
show-off: a white thrumbo silhouette with a lavender bow
(`Textures/PlushToys/UI/ShowOffToy.png`).

- **Decided:** the bubble shows the held toy, with its own bow colour (a dye's colour, and
  the rotten colour of a tainted toy, included).
- **Decided:** the bow in the symbol is drawn at **50%** of a typical toy, whatever "Size of
  ribbons" is set to. A symbol is seen small and from far out, and the bow is what marks the
  picture as a toy, so it is a little larger than the 40% a toy has by default.
- **Decided:** the fixed symbol stays as the fallback, wherever a picture of the toy cannot
  be made (section 6).
- **Proposed:** the same picture is the entry's icon in the Log tab and the Social tab, for
  as long as the entry lives, saves and loads included.
- **Proposed:** the symbol always has the bow, whatever the two "Show ribbons" settings say,
  as the colour picker's row does. The fixed symbol has one in its art.

## 2. Why this shape: how vanilla draws a symbol

- `Pawn_InteractionsTracker.TryInteractWith` runs, in this order: the worker's `Interacted`
  (skipped when a social fight starts), then
  `MoteMaker.MakeInteractionBubble(initiator, recipient, intDef.interactionMote, intDef.GetSymbol(faction, ideo), intDef.GetSymbolColor(faction))`,
  then it builds a `PlayLogEntry_Interaction` and calls `PlayLog.Add`.
- `MoteMaker.MakeInteractionBubble(Pawn, Pawn, ThingDef, Texture2D, Color?)` is public and
  static. It destroys a bubble already on the initiator only if that bubble's def is
  `Mote_Speech` or one of the two thought motes, makes the mote, and calls
  `MoteBubble.SetupMoteBubble(symbol, recipient, iconColor)`. Its other callers are an
  ability's warm-up and three in `SocialInteractionUtility`.
- `MoteBubble.SetupMoteBubble` takes a `Texture2D` and makes the icon's material from the
  pool: that texture, `ShaderDatabase.TransparentPostLight`, white.
- `MoteBubble.DrawAt` draws the icon on a unit plane scaled to **0.64 of the mote def's draw
  size**, at the mote's own position, so about the middle of the bubble's quad. `Mote_Speech`
  has a draw size of 1.25, so a symbol is drawn on a square of 0.8 cells.
- While the bubble fades, `DrawAt` asks the pool for a material of **the same texture and
  shader in the faded colour**, and casts the material's main texture to `Texture2D` to do
  it. So a symbol is a plain `Texture2D` and nothing else: no material property of ours and
  no second quad survives a fade. `MaterialRequest` compares colours exactly and the pool
  never frees, so every symbol texture gathers one pooled material per fade step for the
  session. Vanilla's own symbols do the same.
- Vanilla already changes a symbol per interaction: `InteractionDef.symbolSource` puts the
  initiator's faction or ideoligion icon in the bubble, and the log entry keeps the faction
  and the ideoligion so that `IconFromPOV` can return the same icon later. A symbol that
  depends on who is talking is vanilla's idiom; a texture made at run time is ours.
- `PlayLogEntry_Interaction.IconFromPOV(Thing pov)` is a public override that returns
  `intDef.GetSymbol(initiatorFaction, initiatorIdeo)`. It is called on every repaint for
  every row in view, by `ITab_Pawn_Log_Utility.LogLineDisplayableLog.Draw` and by
  `InteractionCardUtility.DrawInteractionsLog`, and drawn at 26 by 26 pixels in
  `IconColorFromPOV ?? white`. `intDef` and `initiator` are protected fields of the entry;
  `LogEntry.LogID` is its id.

### The bubble's inside

The symbol's square is larger than the white inside of the bubble at its corners. Measured
on `Things/Mote/Speech` (128 pixels), in units of the symbol's square (0 to 1, y down), the
white runs:

| y | x from | x to |
|---|---|---|
| 0.1 | 0.22 | 0.82 |
| 0.2 | 0.10 | 0.94 |
| 0.3 to 0.7 | 0.00 | 1.00 |
| 0.8 | 0.01 | 0.93 |
| 0.9 | 0.00 | 0.79 |

Most of vanilla's 27 symbols keep to about 0.06 to 0.95 across and 0.12 to 0.88 down, and
all of them keep out of the corners. The fixed symbol was made to an **ellipse about the square's middle with
half-axes of 0.47 across and 0.42 down**, and in the running game it sits cleanly inside the
bubble (visual probe, 2026-12-23). Use the same ellipse.

## 3. The parts

### 3.1 A picture of a toy: `ToySymbol` (new, `Source/1.7/Core/`)

One function, on the main thread: a look, a ribbon colour and whether the toy is tainted go
in, a `Texture2D` comes out, or null where none can be made.

- **What is drawn** is what `ToyGraphics.DrawIcon(Rect, ToyLook, Color? ribbon, float scale)`
  draws for the animal picker's cells: the face with its toy material, fitted and centred,
  and the ribbon over it. Two things in that path need a way round, without changing what
  the picker gets:
  - `DrawStyled` and `ToyRibbon.DrawIcon` draw only on a repaint event
    (`Event.current.type`), and a picture is also made outside the GUI (the bubble's is
    made in a tick);
  - `ToyRibbon.DrawIcon` sizes the bow by `ToyRibbon.Share`, the setting, and the symbol
    wants 50%.
- **Tainted:** the face is `ToyGraphics.FaceFor(look, ToyFaceKind.Tainted)` and the ribbon
  colour is the one `PlushToy.RibbonColor` already gives a tainted toy.
- **Into a render target and back.** `ToyFit.Measure` is the precedent in this mod: a
  temporary `RenderTexture`, drawn into, read back with `Texture2D.ReadPixels`, the previous
  active target restored in a `finally`. The engine's stubs implement what a placed draw
  needs: `GL.Clear` clears the active render texture, `GL.LoadPixelMatrix` sizes itself by
  the active target, `GL.PushMatrix` and `PopMatrix` keep the GUI's transform, and
  `Graphics.DrawTexture` has overloads that take a `Material`.
  **Verify:** that our toy materials and the ribbon draw into a render target as they do on
  screen. Nothing in the mod has done it yet. If `Graphics.DrawTexture` will not,
  `Graphics.Blit(source, dest, material)` exists too.
- **Straight alpha.** The toy shaders leave a toy's edge for the pipeline to blend
  (Design.md 4.6). Blended onto an empty target, a soft edge comes back darker and more
  transparent than it is, and `TransparentPostLight` then blends it a second time: a dark
  or thin fringe. The result must be plain colour with straight alpha. A way that does not
  depend on the blend state: draw the picture once over black and once over white, and per
  pixel take the alpha as one minus the difference and the colour as the black copy divided
  by the alpha. Keep that arithmetic in a pure function so a unit test can hold it.
- **The fit (Proposed).** The toy's own middle, the point the fit already draws at the
  middle of a toy's quad (Design.md 4.7), goes on the middle of the symbol. The picture is
  then scaled as large as it goes with **every opaque pixel, bow and outline included,
  inside the ellipse** of section 2. Simplest: draw once at a known scale, read back, find
  the opaque pixel furthest from the middle in the ellipse's own measure (x over 0.47, y
  over 0.42, in symbol widths), and draw again scaled by its inverse. Keep the measure in a
  pure function for a unit test.
  - **Rejected: the smallest ellipse round the art, wherever its middle falls.** It makes a
    toy a little larger, but a raised tail and ears count for as much as the trunk, and the
    trunk is pushed off the middle: a husky sat low and left in the mock. It is the same
    trade Design.md 4.7 made for a toy in the hand.
- **Size (Proposed):** 128 pixels square. Vanilla's symbols are 64; at 0.8 cells a symbol is
  on screen larger than 64 pixels when zoomed in, and a camera mod zooms further.
  **Verify** whether a texture made this way has mipmaps and how it looks zoomed out.
- **Where no picture can be made, return null:** an invalid look (a blank toy), a face with
  no toy material (art the toy shaders cannot restyle, or a shader that failed to compile),
  a readback that failed or came back empty. Warn once, as `ToyFit.Measure` does.

### 3.2 The cache

- Keyed by look, ribbon colour (as `Color32`) and tainted. A colony shows off a few dozen
  distinct toys at most.
- **Kept, never made per show-off.** A new texture per show-off would leave its pooled
  fade materials behind for good (section 2).
- **Invalidation.** `ToyGraphics.Version` goes up when a settings change drops the cached
  graphics or play data reloads; a picture made under an older version is stale. Drop the
  reference then and make it again when asked. Decide in the build whether a dropped
  texture is destroyed: a bubble still fading holds a pooled material of it, so destroying
  it at once can blank that bubble for a second, and leaving it leaks one small texture per
  drop. Test a held texture with the Unity-null `== null`, never `??` (CLAUDE.md, "RimWorld
  Modding Context").

### 3.3 The bubble: a prefix on `MoteMaker.MakeInteractionBubble`

- `ref Texture2D symbol`: when `symbol` is the show-off def's own symbol and
  `initiator.HeldToy()` is a toy with a valid look, replace it with the toy's picture, or
  leave it when that is null. Nothing else in the call changes, so vanilla makes, places
  and fades the bubble.
- Telling ours apart: the texture is the one `PLT_DefOf.PLT_ShowOffToy.GetSymbol(...)`
  returns (the def caches it in a private field), so comparing references is enough, and
  the method's other callers pass other textures.
- In its own try and catch with `Log.ErrorOnce`, and in its own try and catch in `ModInit`,
  as every patch is.

### 3.4 The log: the side table and a postfix on `PlayLogEntry_Interaction.IconFromPOV`

- `GameComponent_ShowOffLog` maps a log entry's id to the toy's `PawnKindDef` and nickname,
  recorded as pending in `InteractionWorker_ShowOffToy.Interacted` and tied to the entry by
  the postfix on `PlayLog.Add`. It needs three more things per entry: the **look** (a kind
  has several: life stage, female, alternate), the **ribbon colour** and **tainted**.
  - `ToyLook.Expose` already writes a look (`toyKind`, `toyLifeStage`, `toyFemale`,
    `toyAlt`).
  - A save made before this loads as it does now: its entries have a kind and a nickname
    and no picture, and show the fixed symbol.
  - The new records are pruned with the old ones on save, and dropped on load when the
    kind's mod is gone, as a kind record is.
- The postfix: for an entry of exactly `PlayLogEntry_Interaction` whose def is
  `PLT_ShowOffToy` and that has a record, the result is the toy's picture, or left alone
  when that is null. The existing prefix on `ToGameStringFromPOV_Worker` is the model for
  the type test and the injected protected field.
- It runs on every repaint for every row in view, so past the first call it must be a
  dictionary read. The first call for a toy may make the picture **during a GUI repaint**:
  the render target and the GUI's transform must be exactly as they were afterwards.
  `ToyFit` already reads back while the animal picker draws.
- The row shows the bubble's picture, fitted to the ellipse. A second picture fitted to
  the whole square would be larger in a row; not asked for.

## 4. Rejected ways

- **Our own mote def**, named by `InteractionDef.interactionMote`, with a `MoteBubble`
  subclass that draws the toy's material and the ribbon itself. `MakeInteractionBubble`
  clears an old bubble only when it is `Mote_Speech` or a thought mote, so ours would stay
  under the next bubble, and a mod that restyles `Mote_Speech` would miss ours.
- **Handing the bubble the toy's own material.** The fade rebuilds the material from the
  texture, the shader and the colour alone (section 2), which loses the ink and the centre,
  and the ribbon is a second quad.
- **A patch on `MoteBubble.DrawAt`.** More reach into vanilla for no gain over a texture.
- **The bow alone as the fixed symbol.** It fills the bubble best, but the maintainer chose
  the def's picture for the fallback so that one mark stands for a toy everywhere.

## 5. Costs, as weighed on 2026-12-23

- **Code:** the picture maker and its cache, two small patches, three saved fields. About
  250 to 350 lines.
- **Running cost:** one small render and readback per distinct toy and colour, on the order
  of the fit's measured 2 ms, then a dictionary read. A show-off is rare (weight 0.02
  against chitchat's 1).
- **Memory:** about 64 KB a picture at 128 pixels, plus its pooled fade materials.
- **Other mods (not checked against any mod's code):** a mod that hides or replaces speech
  bubbles leaves the prefix with nothing to do; a mod that redraws the bubble's texture in
  another shape may cut a toy at the edge; a mod that reads a log entry's icon gets an
  ordinary texture.
- **A white toy on the white bubble** is told from it by its black outline alone (a husky's
  legs, a guinea pig's markings), and a pale bow likewise. It comes with the idea; judge it
  in the probe's screenshot.

## 6. What falls back to the fixed symbol

A blank toy; art the toy shaders cannot restyle; a picture that failed to render; a patch
that failed to apply; a show-off whose `Interacted` was skipped by a social fight (no
pending record, so no log record: the bubble can still show the toy, the log row cannot); a
log entry from a save made before this.

## 7. Proving it

- **Unit tests** (`Tests/1.7/`, pure logic only): the ellipse measure and the scale it
  gives; the two-background alpha arithmetic.
- **Visual probe** (`Source/1.7/Dev/`, a new `Probe_*.cs`; CLAUDE.md "Debugging" has the
  workflow). Cases that cannot be seen get a `probe: check ...` line:
  - a picture is made for a spread of looks: a tall one, a long one, a small one, one under
    each of the three toy shaders, and a tainted toy; each is non-empty, has every opaque
    pixel inside the ellipse, and has the ribbon's colour at its middle;
  - the edge is straight alpha: no pixel of a white toy's outline region is both half
    transparent and darker than the art it borders, or a comparison with the same icon
    drawn on screen;
  - a forced show-off (`TryInteractWith` with the show-off def) leaves a bubble whose icon
    material's texture is the toy's picture, and a log entry whose `IconFromPOV` returns
    the same texture;
  - a blank toy and a kind the shaders cannot restyle give the fixed symbol;
  - the active render target and the GUI transform are unchanged after a picture is made
    inside a repaint;
  - a second request for the same toy returns the same texture object.
- **A screenshot** of several pawns showing off toys of different shapes and ribbon colours,
  zoomed in, and one of a Log tab with show-off rows.
- **Left for a colony (`TODOs.md`, the check by eye):** a save and load of a show-off entry with its
  picture; the bubble against real clothing and at the far zoom.

## 8. Documents to update with the build

- `Docs/Design/Effects.md`, section 7, item 6 ("Showed off"): a **Changed** sub-point with
  what was decided and why, and the rejected ways above.
- `Docs/Design/Integration.md`: two rows in section 11's table; the symbol's line in
  section 13.
- `Docs/Design.md`: an entry in "Since the first cut".
- `Docs/Design/Verification.md`, section 15: what the probe showed. What is left for a
  colony goes in `TODOs.md`, under the check by eye.
- The header comments of the files touched (`GameComponent_ShowOffLog.cs`,
  `InteractionWorker_ShowOffToy.cs`, `Defs/InteractionDefs/ShowOffToy.xml`), which hold the
  call paths and name the build they were verified on.
- `TODOs.md`: remove this item. `CLAUDE.md`: the status paragraph, and the `Specs/` entry
  if this was the last spec.
- No new player-facing text and no setting, so no Keyed, sidecar or Workshop change.

## 9. Out of scope, but keep the door open

`TODOs.md` defers the ribbon in the icons the game draws for a toy (a Gear tab or trade
row, the info card). One of the two ways there (Design.md 4.8) is an icon made per toy
and handed over as `UIIconOverride`, which is this spec's picture fitted to the whole
square. Do not build it here, but do not shape `ToySymbol` so that the fit cannot be
swapped.

What the icon would add to this spec, read in `Widgets.GetIconFor(Thing)`,
`Widgets.ThingIcon(Rect, Thing)` and `ThingIconWorker` (1.7.5041 rev1065), none of it
built or run:

- **The game tints the override.** It is drawn with no material and `GUI.color` set to the
  toy's `DrawColor`, which today is the art's tint, or the rotten colour on a tainted toy.
  The picture already holds both, so `DrawColor` would have to answer white for a toy that
  hands a picture over. **Verify** first who else reads a toy's `DrawColor`.
- **It is drawn square, at 0.9 of the rect:** the proportions are the def's
  `graphicData.drawSize` and the scale is `GenUI.IconDrawScale`, whatever the texture's
  shape. The def's `uiIconOffset` is not applied.
- **Greyscale and alpha need nothing:** the game applies both to the texture.
- **Small sizes.** A Gear tab row is 28 pixels, so a 128 pixel picture is shown at under a
  quarter of its size and needs mipmaps to keep its outline (the **Verify** in 3.1).
- **A toy with no picture** (a blank toy, a face with no toy material) returns null and
  keeps the icon it has now.

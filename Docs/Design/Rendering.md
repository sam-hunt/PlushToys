# Plush Toys design: drawing the toy in the hand

Part of the [Plush Toys design](../Design.md), which explains the status markers and maps
every section number to its file. Section numbers run across the whole design, so a
reference to "section N" may point into another file.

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
  (the Statue face in `ToyGraphics`). The "Show held toys" setting does not apply to a statue: the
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

**Layer (Changed, by the maintainer on 2026-12-14; the first cut drew the toy facing north too,
behind the body at layer -5).** A node's layer is absolute, not relative to its parent, and is
clamped to -10..100. The body's apparel starts at 20, the head is 50, and the weapon node is 90
(-10 facing north). The toy sits above body apparel and below the weapon for south, east and
west. Facing north it is not drawn at all: `visibleFacing` lists the other three, and the base
worker's `CanDrawNow` reads it. Only a standing holder can face north: a lying humanlike is
drawn facing south, east or west (`PawnRenderer.LayingFacing`), so sleepers, babies, the downed
and corpses always show their toy.

**Position (Changed, by the maintainer on 2026-12-14; the first cut held the toy further out, on
the side opposite the weapon, upright, and set `flip` for west).** Per-facing offsets in
`drawData`, low and just off the torso's centre line: to the viewer's left facing south, ahead
of the holder side-on. A carried weapon sits at (0, -0.22) facing south, (+0.22, -0.22) east,
(-0.22, -0.22) west and (0, -0.11) north, scaled by the life stage's
`equipmentDrawDistanceFactor`, so the toy overlaps it a little, a layer below.

- An east-only offset is mirrored for west automatically.
- The toy is tilted by `rotationOffset`, clockwise facing south and east and by the same angle
  anticlockwise facing west. A rotation is not mirrored for west, so west names its own.
- The sprite faces the way the holder does with no `flip` anywhere: the body mesh set already
  holds a mirrored mesh for west, and `flip` on top of it turned the animal back to face east.
  The node flips only for art that is itself mirrored (a kind that ships only a west texture).
  The base worker negates the tilt whenever the node flips, so the toy's worker undoes that:
  mirrored art is tilted like any other.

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
- "Every holder" includes corpses, which no `PawnsFinder` list holds while they are on a map:
  `ToyUtility.DirtyAllHolders` sweeps each map's corpses itself. A node keeps its graphic until
  its tree is dirtied, and a settings change destroys the toy shader materials (section 4.6),
  so a holder that is missed would draw with dead materials; `Graphic_ToyFace` falls back to
  the animal's own material for that case.
- `Pawn_ApparelTracker` dirties the render tree on wear and remove, and the tree is rebuilt on a
  life-stage change, so equip, unequip and growing up need no code.

**Other rules.**

- **Corpses and tainted toys (Changed, by the maintainer on 2026-12-14; the first cut listed
  `Fresh, Rotting` and drew no toy on a dessicated corpse, and a later cut tinted the toy by
  the holder's rot stage).** `rotDrawMode` lists all three modes, so a corpse keeps its toy in
  hand down to the skeleton. The node has no rot rule of its own. The toy follows vanilla's
  idiom for apparel, which is the tainted flag and not the rot stage: a tainted toy is drawn
  rotten on any holder, from the moment of death, and stays so in a living hand (sections 3.3
  and 4.4).
  - The node's graphic is the toy's Tainted face, one material for every draw. The worker
    chooses no material and sets no colour.
  - A look that depends on the holder or the toy's state is always a face picked when the
    tree is built (`PawnRenderNode_HeldToy.GraphicFor`), never a branch at draw time: the
    engine warms the invisible variant of the one material a node's graphic answers with,
    and a second material chosen in the parallel pre-draw would be created there.
- Portraits show the toy (the base worker draws in portraits).
- With a weapon drawn the toy stays visible in the other hand. **Verify** by eye. Hiding it while
  a weapon is displayed is a poor fallback, because drafting does not refresh the atlas frame.
- Fallback if the node path disappoints: `Apparel.DrawWornExtras()` is virtual and called every
  frame, but not in portraits and not for a carried baby.
- Setting "Show held toys" (default on). Off hides the node only; all effects still apply.

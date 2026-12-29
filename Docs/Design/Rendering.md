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
- `CanDrawNow` is the base check, the "Show held toys" setting, and three hide rules, all
  outside portraits only: no toy under the `NoBody` flag, no toy in full hands, and no toy on
  a carried holder while the setting for it is off (both below).
  Only swimming sets that flag; a bed hides the body through the bed def
  (`bed_showSleeperBody`), not the flag.
- **Full hands (Changed on 2026-12-16, asked for by the maintainer; the exact rule below is
  Proposed. The first cut drew the toy beside a drawn weapon and a carried thing).** The toy is not drawn while the holder carries something
  (a hauled thing, a baby, another pawn) or while vanilla draws the holder's weapon. Only the
  drawing changes: the toy is still worn, with its benefits and its cost.
  - The weapon test is vanilla's own, not a rule of ours: the conditions of
    `PawnRenderNodeWorker_Carried.CanDrawNow` and
    `PawnRenderUtility.DrawEquipmentAndApparelExtras`, so the toy goes exactly when a weapon
    comes out (drafted, a job, duty or lord that shows the weapon, or aiming at a target) and
    comes back when it is put away. A drafted holder with no weapon keeps the toy.
  - The carried thing is in the draw parms (`PawnDrawParms.carriedThing`), so the tree asks
    its nodes again when it changes, and a carrying pawn is never drawn from the atlas.
  - The weapon is in neither. `Apparel.DrawWornExtras` is the watch: vanilla calls it for every
    worn apparel each frame, right after it has drawn the weapon or not, on the main thread,
    for a zoomed-out holder too. When the answer changes the toy sets `requestRecache` on the
    tree's root (the flag the tree checks beside the parms) and marks the holder's atlas
    frames dirty, so the toy follows the weapon a frame behind. No tree is rebuilt.
  - A portrait keeps the toy whatever the hands hold. Vanilla leaves the weapon and the
    carried thing out of a portrait, and nothing redraws one when they change.
  - A baby being carried keeps its own toy; it is the carrier's that goes.
  - **A Combat Extended shield is a full hand too (Decided 2026-12-21).** CE draws a shield
    on the off-hand side while its wearer is drafted, or on a job or duty that always shows
    the weapon, whether a weapon is held or not; facing south and west that is where the
    toy is. The toy is not drawn while the shield is, by CE's own test, and an undrafted
    wearer keeps its toy. Drafting is not in the draw parms either, so the same watch
    covers it.
  - **A Vanilla Expanded Framework shield is a full hand too (Decided 2026-12-23).** The
    framework draws its shields itself over the wearer's lower body, by each def's offsets:
    in the mods read, a cell and a half across, over the toy facing south and west and
    behind the wearer facing east. Its test is a copy of
    vanilla's for a weapon with the shield in the weapon's place (aiming, or carried
    openly: drafted, or a job, duty or lord that shows the weapon), and needs no weapon.
    The toy is not drawn while the shield is, by that test, in every facing, and an
    undrafted wearer keeps its toy; the same watch covers it. The framework's check that
    the shield can be used (two hands, a weapon that suits a shield) is left out: with such
    a weapon the weapon rule hides the toy anyway, and a one-handed wearer with no weapon
    loses the drawn toy while drafted though no shield is drawn
    (`VanillaExpandedFrameworkCompat` has why). The pictures the framework draws for a
    verb (a shoulder turret, a drone) are not in a hand and are not a full hand
    (section 2).
  - **A baby in bare arms under Simple Baby Carry is a full hand too (Decided 2026-12-23).**
    That mod keeps a baby in its carry out of `Pawn_CarryTracker.CarriedThing`, so that the
    carrier's weapon is still drawn, and the draw parms take their carried thing from
    there: the rule above never sees the baby. The carry tracker's container still holds
    it, so that is what is read, with the mod's own mark on the baby. A carrier wearing one
    of its slings or carriers has its hands free and keeps its toy, by the mod's own list
    of which apparel those are. Nothing in the draw parms changes at the pickup, so the
    same watch covers it.
- **A carried holder (Changed on 2026-12-21, asked for by the maintainer; the first cut always
  drew a carried holder's toy).** The "Show toys held by carried people" setting (section 12),
  on by default, says if a holder that another pawn is carrying is drawn with its toy. Off
  hides the node only, as "Show held toys" does. Carried means in a pawn's arms (a baby, a
  downed pawn being rescued or captured) or hauled as a corpse; a hauled corpse's pawn is held
  by the corpse, not the carrier, so it has a test of its own. A portrait keeps the toy.
  - **A baby in Simple Baby Carry's carry has no toy drawn, whatever the setting says
    (Decided 2026-12-23).** That mod draws such a baby itself, in the carrier's arms or
    sling, and not through the baby's tree: it asks each node's worker whether the node
    draws, each by itself, and draws the node's graphic at the middle of the baby's body
    at the body's size, with none of the node's offset, tilt, scale or layer. A toy drawn
    so covers the baby, and a ribbon was drawn with no toy under it whenever the toy's
    worker said no and the ribbon's was asked all the same. So the toy's worker says no
    for a baby in that carry, and the ribbon's worker asks the toy's, whoever calls it.
    In a sling the mod draws only the baby's head, so no toy showed there before either.
    Its pod draws the baby through the baby's own tree, toy and all.
  - Being carried is not in the draw parms, and neither a pickup nor a put-down rebuilds the
    tree. A pickup changes the parms only by chance (a baby leaving a crib loses its bed, one
    lifted off the floor may keep the facing it lay in), so the rule needs a watch.
  - The worker hands the toy the carried state each answer was given for. The node's
    `RecacheRequested`, which the tree reads on every draw of its own beside the parms, is
    true while that differs from the holder's state now, so the tree asks again in the same
    frame. It covers every way a pawn enters or leaves a carry, with no patch.
  - A holder drawn from an atlas frame has no tree draw to notice with: a hauled corpse
    seen zoomed out, or a pawn put down in front of a zoomed-out camera. A living carried
    pawn is never drawn from the atlas. `Apparel.DrawWornExtras` runs on the atlas path and
    is the second watch there: it marks the frame dirty, and the bake asks the tree.
  - The setting is part of what is watched, so flipping it is seen as a pickup is, and
    while it is on nothing is asked again at all.
- **On a statue (Proposed)** the node draws like any other holder's. The base worker replaces
  the material's colour with the statue's stone colour, and vanilla nodes switch to a plain
  cutout shader there, so masks and second colours do not show through. The toy does the same:
  on a statue the node's graphic is the same art in white, whole in one colour
  (the Statue face in `ToyGraphics`), under the `Cutout` toy shader, so the statue's toy
  keeps the outline and the place the toy has (section 4.6). The "Show held toys" setting
  does not apply to a statue: the toy is part of the sculpture.
- **On an outfit stand (Decided 2026-12-27)** the toy is drawn as a person of the stand's
  size would hold it. A stand has no render tree: it draws each stored apparel's worn
  graphic over its mannequin and passes over apparel with none, which the toy has on purpose
  (section 3.3), so vanilla draws nothing for a toy. A postfix on
  `Building_OutfitStand.DrawAt` draws the toy and its ribbon as the two nodes would, from the
  def's own node (how far across the body, tilt, layer, facings) and the same art, so the
  hand and the stand cannot drift. The kid stand does not override `DrawAt` and is covered by the same patch.
  - The stand is an adult, the kid stand a child: the toy takes the "Size of toys held by
    adults" or "... by children" setting, of that body's width.
  - A holder's rules apply. "Ribbons on held toys" off hides
    its ribbon; a stand facing north shows no toy, as a holder seen from behind; and a stand
    that holds a weapon shows no toy, since the stand always draws its weapon where the toy
    would be, as a holder's drawn weapon fills its hands.
  - **"Show toys on outfit stands" (section 12, Changed 2026-12-30, by the maintainer), on
    by default, hides the toy when off.** "Show held toys" does not reach a stand, where
    as first built it hid the toy there too: a stand is there to show what is on it, so a
    player who hides toys in hands can still have one on show. It is also the way out
    where the drawing goes wrong on another mod's stand, the one draw path here that
    reads a building's own art. A statue has no such toggle: its toy is part of the
    sculpture (above).
  - Height is not the hand's. The mannequin is a torso on a base, with no arms or legs, and
    the base is where a holder's legs would be, so a toy at hand height lay across the base.
    The toy's middle is level with the middle of the torso instead, and the two middles are
    one measure of art: the point the toy shaders put at the middle of a toy's quad
    (section 4.7), taken of the torso's own texture. No number is tuned by eye, so the kid
    stand's short torso and a retextured stand need none of their own.
- **In a bed that hides the body** (ordinary beds, hospital beds and bedrolls;
  `bed_showSleeperBody` false) the body and its apparel are not drawn, only the head, with the
  tree root shifted so the head lands on the pillow. The toy keeps its normal in-hand placement,
  so it lies over the bed where the hidden torso's hand would be. No bed-specific offset: a toy
  beside the head would clutter the pillow. **Verify** by eye, including a double bed.
- A crib shows the sleeper's body, and a baby carried by an adult is drawn through the carrier
  with its own tree; both use the same placement.
- The base worker already handles invisibility, damage flash and facing.
- `linkedBodyPartsGroup` is not needed: losing the last hand removes the toy itself.

**The ribbon (section 4.8)** is a child of the toy's node, declared under it in the def
(`PawnRenderNode_ToyRibbon`). A child is asked to draw only when its parent drew, and its
matrix is the parent's offset, tilt and scale followed by its own, so the ribbon follows
every rule above with none of its own. It names a layer, one above the toy's, and its
worker takes the toy's size back out of the scale, since the bow is one size on every toy,
the "Size of ribbons" setting's (the default on a statue),
lowers it by the ribbon's drop, and reads the "Ribbons on held toys" setting. Only the node an apparel declares is handed
that apparel, so the child reads the toy from its parent. Its graphic is pooled per colour;
a change of colour dirties the holder's tree (`Apparel.Notify_ColorChanged`), which is all
that gives the node a new one.

**Layer (Changed, by the maintainer on 2026-12-14; the first cut drew the toy facing north too,
behind the body at layer -5).** A node's layer is absolute, not relative to its parent, and is
clamped to -10..100. The body's apparel starts at 20, the head is 50, and the weapon node is 90
(-10 facing north). The toy sits above body apparel for south, east and west (and below the
weapon's layer, though the two are never drawn together: "Full hands" above). Facing north it is not drawn at all: `visibleFacing` lists the other three, and the base
worker's `CanDrawNow` reads it. Only a standing holder can face north: a lying humanlike is
drawn facing south, east or west (`PawnRenderer.LayingFacing`), so sleepers, babies, the downed
and corpses always show their toy.

**Position (Changed, by the maintainer on 2026-12-14; the first cut held the toy further out, on
the side opposite the weapon, upright, and set `flip` for west).** Per-facing offsets in
`drawData`, low and just off the torso's centre line: to the viewer's left facing south, ahead
of the holder side-on. A carried weapon sits at (0, -0.22) facing south, (+0.22, -0.22) east,
(-0.22, -0.22) west and (0, -0.11) north, scaled by the life stage's
`equipmentDrawDistanceFactor`: the same place, which is why the toy gives way to it.

- An east-only offset is mirrored for west automatically.
- The toy is tilted by `rotationOffset`, clockwise facing south and east and by the same angle
  anticlockwise facing west. A rotation is not mirrored for west, so west names its own.
- The sprite faces the way the holder does with no `flip` anywhere: the body mesh set already
  holds a mirrored mesh for west, and `flip` on top of it turned the animal back to face east.
  The node flips only for art that is itself mirrored (a kind that ships only a west texture).
  The base worker negates the tilt whenever the node flips, so the toy's worker undoes that:
  mirrored art is tilted like any other.

**Scale** (**Changed**: the def pinned the node's `drawSize` at 0.35 for every age, and one
"Size of held toys" setting scaled that). Nothing scales a node by age except its mesh. Leave
`overrideMeshSize` unset, so the mesh follows the life stage's body width (baby 0.95, child
1.125, adult 1.5), and leave the node's `drawSize` unset too: the worker's `ScaleFor` applies
the share of that body the typical toy's longer side takes, read from the "Size of toys held
by adults, preteens, children and babies" settings (section 12). A teenager counts as an adult,
as the body widths split, and a preteen has a row of its own although its body mesh is a
child's, because the game sets its head higher on the body (section 12). At the defaults (50%,
60%, 60% and 55%) that side is 0.75 of a cell in an adult's hand, about 0.68 in a child's or a
preteen's and about 0.52 in a baby's.
Set `scaleOffsetByBodySize` so the offsets shrink with the body. The graphic's own `drawSize`
plays no part in a node (`ScaleFor` reads it only for animation graphic states), so the hand
uses the same graphic as the ground. The body mesh is square, so `ScaleFor` also applies the
art's own proportions for a kind whose `drawSize` is not square, and with them the fit that
evens out how large each animal's body is drawn (section 4.7). **Verify** by eye. The share is
the player's setting on a pawn; a statue takes the row's default, never the setting. The toy
grows and shrinks about the node's own place, so the hand offsets stand at any setting, and
the ribbon follows because a child node is drawn inside its parent's scale.

**Threading and caches.**

- The worker runs inside a parallel job. `CanDrawNow`, `GetMaterial`, `GetMesh`, `OffsetFor`,
  `ScaleFor` and `LayerFor` must not create Unity assets, call `GraphicDatabase` or
  `MaterialPool`, or use `Rand`. Workers are shared singletons, so no per-pawn state.
- `CanDrawNow` is re-run when the draw parameters change (facing, posture, bed, carried thing,
  swimming, dead, flags) or a node's `requestRecache` is set. Offsets and scale are evaluated
  every frame. Neither notices a setting change, drafting or a weapon appearing.
- A zoomed-out pawn is drawn from a baked atlas frame, which stays as it is until it is marked
  dirty (`SetAllGraphicsDirty()`, or `GlobalTextureAtlasManager.TryMarkPawnFrameSetDirty` for
  the frames alone). So a settings change calls `SetAllGraphicsDirty()` on every holder, and
  any state outside the draw parms that the toy's visibility depends on needs a watch on the
  main thread that requests the recache and dirties the frames, as the weapon has, or a node
  whose `RecacheRequested` reports it, as a carried holder has.
- "Every holder" includes corpses, which no `PawnsFinder` list holds while they are on a map:
  `ToyUtility.DirtyAllHolders` sweeps each map's corpses itself. A statue's fake pawn is in
  no list at all and is not swept (**Changed**): no setting changes how a statue's toy is
  drawn, and the toy shader materials last through a settings change (section 4.6). A node
  keeps its graphic until its tree is dirtied, so should a face's toy material ever be
  destroyed under one, `Graphic_ToyFace` falls back to its pooled material (the animal's
  own, or the plain cutout of a tainted toy or a statue's).
- `Pawn_ApparelTracker` dirties the render tree on wear and remove, and the tree is rebuilt on a
  life-stage change, so equip, unequip and growing up need no code.

**Other rules.**

- **Corpses and tainted toys (Changed, by the maintainer on 2026-12-14; the first cut listed
  `Fresh, Rotting` and drew no toy on a dessicated corpse, and a later cut tinted the toy by
  the holder's rot stage).** `rotDrawMode` lists all three modes, so a corpse keeps its toy in
  hand down to the skeleton, unless the "Drop toys on death" setting has dropped it beside
  the body (section 3.3). The node has no rot rule of its own. The toy follows vanilla's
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
- With a weapon drawn or something carried the toy is not drawn ("Full hands" above).
- Fallback if the node path disappoints: `Apparel.DrawWornExtras()` is virtual and called every
  frame, but not in portraits and not for a carried baby.
- Setting "Show held toys" (default on). Off hides the node only; all effects still apply.
- Setting "Show toys held by carried people" (default on), under it ("A carried holder" above).

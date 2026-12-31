# Plush Toys design: verification in game

Part of the [Plush Toys design](../Design.md), which explains the status markers and maps
every section number to its file. Section numbers run across the whole design, so a
reference to "section N" may point into another file.

## 15. Verification in game

`Scripts/visual-probe.py` boots the real game into a test map, spawns a lineup of toy holders and
takes screenshots, and logs a PASS or FAIL line for each case that cannot be seen. Run on
1.7.5028 rev893 with every DLC.

Seen in the screenshots, nothing wrong found (placement and size are still the maintainer's call
by eye):

- The in-hand node draws for adults, children and babies facing south, east and west. The toy
  is tilted, clockwise facing south and east and anticlockwise facing
  west, and side-on the animal faces the way the holder does. Facing north no toy is drawn.
- Full hands: the row of drafted holders with a rifle drawn shows no toy in any facing, and
  the drafted holders with no weapon beside them keep theirs. The adult carrying a baby shows
  no toy of her own.
- Sleepers in a bed, a double bed and a bedroll show the toy over the blanket; so does a baby in
  a crib, and a carried baby keeps its toy.
- Zoomed out (the atlas frame) the toys are still drawn.
- "Show held toys" off hides the toy on every pawn.
- A dyed toy's animal looks the same as an undyed one's, in the hand and on the ground; the
  dye shows on its ribbon alone.
- The ribbon (section 4.8; on 1.7.5041 rev1065): a bow just under
  the middle of every toy's body, in the toy's own colour. On the ground it lies at the toy's
  tilt. In the hand it follows the toy in every facing, on adults, children and babies, in
  a bed and zoomed out, and goes with the toy when the hands are full. A tainted toy's is
  rotten brown and a statue's is stone. The picker's cells carry the ribbon of the toy
  being changed, and the rename window's art and the Choose animal gizmo the toy's own.
- The styling station's apparel colour tab lists the toy as itself with its ribbon in the
  colour picked for it, in place of the def's icon, and the station's portraits show the
  held toy's ribbon in that colour. The toy's row ends on the five pastels, part way along
  its third line, and the rows of the holder's clothes above it have the station's colours
  alone, box for box under the toy's.
- A statue of a holder shows the same animal in the statue's stone colour, with the outline
  the toys beside it have, and a statue's thrumbo toy has its body and its ribbon in the
  hand as a holder's has.
- The picker opens scrolled to the toy's own look (a horse's last skin) with whole rows of
  cells, every look of an animal side by side and the selected look named between Cancel and
  Accept. In god mode it lists the mechanoids, insectoids and entities too. The info card
  button sits after the name, the two centred as a pair, and the horse's card opens over the
  picker with its description and stats and leaves the picker open under it; a chimera,
  hidden in a new game, has a button in god mode alone (1.7.5041 rev1065). The rename window
  opens on the toy's nickname with its art and a Randomize button,
  and the settings window lays out every row under its header in a list that scrolls, with
  the chance beside its slider, the count of toy types under Toy types, and the seven
  categories three to a row, each with its box before its label and its own count after it,
  "Fish (14) (Odyssey)" alone on the third row (the toy types shot).
- A selected toy on the ground shows the Choose animal gizmo, drawn with the toy's animal,
  and the rename button in the inspect pane's header.
- A tainted toy is rotten brown all over wherever it is: held by a fresh, a rotting and a
  dessicated corpse, held by a living pawn, and on the ground beside clean ones. The corpses'
  toys are redrawn after a settings change.
- The size ladder (chicken to hive queen, then the hare, the rat and the alligator, in a child's
  hand, an adult's hand and on the ground): the bodies are about one size, where the hare, the
  deer and the thrumbo were small and the guinea pig, the cat and the centipede large (section
  4.7; on 1.7.5041 rev1065). The picker's cells show the same. The bodies sit in one place:
  the thrumbo and the alpaca, whose art is high in its texture, and the goat, whose art is
  low, lie on one line with the rest on the
  ground and sit at the hand like the rest, where the thrumbo sat up by the holder's chin.
  With the toy shader the large animals carry an outline as bold
  as the small ones' and their interiors are not darkened. All three shaders compile and draw
  with no error in the log. A ground toy of 1.35 cells and a held one at 52.5%
  of an adult's body were seen once in the ladder, ribbons in place.
- The outlines by eye, with the amount measured from the art (4.6; on 1.7.5041 rev1065): the
  piglet and the grown pig carry one outline, as do the two ostriches; the hare, the guinea
  pig and the cat are outlined about as boldly as the husky and the deer; the rat is no
  heavier than they are. The bluebird and the chicken, whose own outlines are over the
  target, are drawn as before and stay the boldest of the ladder.
- The picker's cells carry the toy shader's outline (4.6): the horse, the mammoth, the snail
  and the megasloth are outlined about as boldly as the guinea pigs beside them, with soft
  edges and their colours unchanged (on 1.7.5041 rev1065). The husky in the rename window
  and on the Choose animal gizmo carries the same rim, at the size and place it had.
- Older-stage looks on the ground beside their animal's first look: the darker boar (the one
  draw under the `CutoutSkin` toy shader) keeps its pink shading and carries the outline, and
  the antlered elk, the stag and the doe, the dark ostrich and the worn scyther each draw as
  their own art.
- The toy bill's Details window with the textiles in it (10; on 1.7.5041 rev1065): the left
  column reads "Requires: 50x textiles", and the right column holds vanilla's list, with
  Leathers and Wools as folded groups over cloth, devilstrand, hyperweave and synthread, the
  search radius slider under it and the Animal section under that, the picture whole and
  nothing overlapping.

Proved by the probe's checks:

- A holder who loses both hands drops the toy at their feet, not forbidden for a colonist,
  and loses the hediff. In a caravan the toy moves to the holder's inventory instead.
- A holder with both arms replaced keeps the toy (3.2; on 1.7.5041 rev1065), under each of
  the four kinds of arm a recipe installs with every DLC loaded (simple prosthetic, bionic,
  archotech and Royalty's drill arm). Taken off, the toy goes back on through vanilla's own
  `Wear`, and when both artificial arms are lost it drops at the holder's feet, undestroyed.
  The same holds with Prosthetic No Missing Body Parts loaded, whose postfix on the same
  method runs before ours (`visual-probe.py --extra-mod Mlie.ProstheticNoMissingBodyParts`).
- A statue's toy has the subject's look and nickname (both `CompStatue` hook patches run),
  for a named husky and for an unnamed thrumbo. Each is drawn with its Statue face's
  `PLT_ToyCutout` material in the statue's colour, and after a settings change each
  statue's node still holds that face, its material live. Each statue's description ends with a sentence that
  names the animal, and the nickname for the husky, the same on every read.
- The first-load allowance ticks the toy in the Anything and Nudist policies, a default
  stockpile and a shelf, and leaves an edited stockpile alone.
- About a quarter of generated children and babies hold a toy with its hediff; adults and
  player starters never do.
- Bulk goods traders stock about one toy each at all three tech tiers (the tribal caravan,
  the outlander caravan and the orbital ship). A visiting trader buys toys; an exotic goods
  trader and a combat supplier neither stock nor buy them.
- A child sent to fetch a stored toy has the play job queued, and ends up holding the toy and
  playing. A child with a bedroom walks into it and plays there.
- Toy play fills the Learning need faster by the toy's bonus: one interval of the play toil
  with a legendary toy gains 1.225 times what the child's learning rate gives alone.
- A child at toy play in its bedroom moves from spot to spot without leaving the room, and
  never faces north at a stop. Over four stops it faced west and south and both hopped and
  swayed, drawn off its cell only while stopped, and its Learning need rose through the
  walks as through the stops.
- With a toy box in another room the same child is sent there with the box as the job's
  second target, makes its stops within reach of the box, keeps six toy motes on the floor
  of that room and no more, and gains 1.25 times the plain rate with a normal toy. The
  selected box shows "Toy play learning rate: +10%". A second box in the child's bedroom
  wins the choice. Shot as `PLT_probe_toy_box`.
- Saving and loading during toy play (a one-off run on 1.7.5041 rev1065, not a case the
  probe keeps): the game was saved and loaded at once with the child at a stop by a toy
  box, on the walk between two stops, and on its way to fetch a stored toy with the play
  job queued. Each time the child's job, toil, ticks left in the stop, played ticks, hop or
  sway, facing, Learning need, queued job and held toy came back as saved, and its path
  where it was walking, read before the loaded game had ticked, as did the look, nickname,
  quality, colour and holder of all 118 toys and unfinished toys on the probe's map, and no
  error was logged. After the load
  the stop ran out its remaining ticks with the same move and facing, the walk ended on the
  cell it was heading for, the fetched toy was put on and the queued play started, the toy
  motes came back from the next stop on (none are saved), and the play ended on a full
  need.
- A relic toy is legendary, takes a venerated animal, is labelled with the precept's name
  ("Archo-Toy, relic") and offers no toy gizmos.
- The mood thought has the right stage for a baby, a child and an adult and scales with
  quality; a Psychopath gets nothing from it.
- Showing off has weight 0.02 for a holder and 0 for a baby or a pawn without a toy, gives
  the recipient its memory, and adds a log entry whose sentence resolves cleanly.
- Baby play: the room boost is 1.1 for a toy the baby holds, for a toy on the floor, and
  for both together.
- A holder's death taints the toy and redraws the holder: on a fresh, a rotting and a
  dessicated corpse the node draws the toy's Tainted face, an unmasked material in the rotten
  mix of the art's colour, and the toy's `DrawColor` is that colour. The same holds for a
  tainted toy in a living hand and on the ground. After a settings change each corpse's node
  holds the toy's current graphic.
- Full hands (section 5): a drafted holder with a rifle has no draw request for the toy and
  a drafted holder with no weapon has one; an adult carrying a baby has none while the baby's
  own tree keeps its toy's. Undrafting the rifle holder brings the request back within a few
  frames and drafting again removes it, close up (the tree draws) and zoomed out past the
  atlas threshold (the frame is baked again).
- A carried holder (section 5; on 1.7.5041 rev1065): with "Show toys held by carried people"
  on, the carried baby's tree asks for its toy. Switched off with nothing redrawn, the
  request goes within a few frames, comes back when the adult puts the baby down and goes
  again when it picks the baby up, and the shot shows the baby in the adult's arms with no
  toy. Zoomed out past the atlas threshold, a fresh corpse loses the request when a pawn
  hauls it and has it back when it is put down, and each time the toy's remembered answer
  ends up current, so the frame is baked once and not again.
- Simple Baby Carry (sections 2 and 5; its 7.2.0 on 1.7.5041 rev1065, with
  `visual-probe.py --extra-mod b4ttl3m3ds.simplebabycarry`): the game starts with no error
  from either mod. The probe's carrying adult ends up with the baby in that mod's carry, in
  bare arms. Asked the way the mod asks, each alone, the workers of the baby's toy and
  ribbon nodes say no facing south, east and west, with "Show toys held by carried people" on
  and off, and the toy's says yes for a portrait; the shots show the baby with no toy and
  no ribbon over it. The adult's tree has no request for its own toy while the baby is in
  bare arms, has one within a few frames of a sling going on, and drops it again when the
  sling comes off. The carried holder checks above are skipped in that run, since the baby's
  tree is not asked, and every other check passes as without the mod.
- The Vanilla Expanded Framework (sections 2 and 5; its VEF.dll 1.1.7.0 with Vanilla Armour
  Expanded on 1.7.5041 rev1065, with `visual-probe.py --extra-mod
  OskarPotocki.VanillaFactionsExpanded.Core --extra-mod VanillaExpanded.VARME`): the game
  starts with no error from any of the three mods. A drafted adult with a toy, a riot shield
  and no weapon has no request for its toy, and the lineup shot shows the shield with no toy
  over it. Undrafted, the request is back within a few frames, and drafted again it is gone.
  Every other check passes as without the mods.
- The Sims Traits (sections 2, 7 and 12; Workshop item 3604588393 on 1.7.5041 rev1065, with
  `visual-probe.py --extra-mod Goji.TheSimsTraits`): the game starts with no error from
  either mod. An adult with the Childish trait holding a normal toy has the child's stage of
  the holding mood at the child's number. When its toy play ends it takes vanilla's job that
  takes the toy off and stores it. It does not when the toy is forced, with "Childish adults
  put toys away" off, or when the play is cut short by a draft, a player's order or a job
  the play resumes after: drafted it stands ready, ordered it starts the order, and nothing
  is queued ahead of a resumed play. A child with the trait keeps its toy. Every other check
  passes as without the mod.
- A selected toy on the ground offers exactly one toy gizmo, Choose animal, and so does a toy
  selected on an outfit stand, where it is not spawned. A selected holder offers none.
- A toy on an outfit stand is drawn (section 5; 1.7.5041 rev1065, the `PLT_probe_stands`
  shot): across the middle of the mannequin's torso, on the outfit stand and the kid stand
  alike, facing south, east and west, with its ribbon, and over a shirt or a romper on a
  dressed stand. Measured in the shot, the ribbon of a south-facing stand's toy is within
  a hundredth of a cell of where the torso's measured middle puts it, on both stands. A stand facing north shows no toy, and a stand that
  holds a rifle shows the rifle and no toy. The postfix is applied and both stands accept
  the toy, the clothes and the weapon as a hauler would bring them. With "Show held toys"
  off every stand keeps its toy (`PLT_probe_stands_held_off`), and with "Show toys on
  outfit stands" off no stand shows one, the clothes and the rifle still drawn
  (`PLT_probe_stands_hidden`). The row is the last of the Display section, ticked
  (`PLT_probe_settings_display_foot`), and without Odyssey (`--mods core`) it is greyed
  and unticked with "(requires Odyssey)" in its label. With "Show held toys" off and the
  stands' toggle on, the held ribbon's box and the adults' and children's sizes stay live
  under it while the other three rows grey (the second settings shot).
- A new toy has a nickname from its animal's namer and is labelled with it ("Name, plush
  toy"), and its inspect string opens with the animal's line. The nickname is
  kept across a change to another animal of the same namer and rolled again on a change to a
  mechanoid (which has its own namer with Biotech and none without); a typed or cleared
  nickname survives any change; an Anomaly entity's toy is unnamed; a relic has no nickname;
  the header button's patch is applied.
- The info card of a named husky toy has the Animal row under its hit points, fourth of the
  card's rows, reading "Husky"; selected, the pane beside it has the row's one sentence and
  "View: Husky" with the husky's icon. A blank toy has no such row. With the card open the
  toy is changed to an agrihand, and the row reads "Agrihand" and is still selected
  (1.7.5041 rev1065).
- The looks (4.1): the game's 156 kinds offer 232 looks, each builds its own art and no two
  of a kind the same; the pig has two, the elk two, the deer three, the horse seven and the
  hermit crab three (its first shell is its body's own art and is named by it). 300 rolls of
  an elk give both of its looks and no other. The picker's list is the enabled looks, every
  look in god mode, and a toy's own filtered-out look put back once beside its kind.
- With "Allow changing a toy's animal" off a selected toy has no Choose animal button, and
  in god mode it has one labelled "DEV: Choose animal".
- The unsupported-animals setting (4.6): the pool's verdict from def data matches the material built
  for every one of the game's 232 looks, none of which is unsupported, and a stand-in for a
  modded animal (a thrumbo's art under `Transparent`) is left out of new toys while the
  setting is on, let in while it is off, and drawn with its own material. The same art at toy
  size is not skipped.
- A toy shader the game cannot draw with, and "Use plain shaders" (4.6; on 1.7.5041
  rev1065): the startup check passes all three toy shaders, and a source that is not GLSL
  comes back from the game's compiler as a fault, with the compiler's own message. With
  one toy shader marked as broken and the setting off, a look of every toy shader gets its
  plain face and the ribbon `Cutout`, and all are back once the mark is gone; the settings
  window then shows the row ticked, greyed and locked, labelled "Use plain shaders (toy
  shaders failed to load)" (`PLT_probe_settings_forced`). Ticking the box redraws the
  window's held toy tiles plain with the click (`PLT_probe_settings_plain`). With the
  setting on, a look of each toy shader has a plain face of its own, drawn
  with the animal's own material on every draw path and sized as its toy face, and the
  ribbon is under `Cutout`; with it off again both are back. Once it is applied, none of
  the map's 40 toys, its holders' nodes or its two statues' has a toy material left.
  Seen on the size ladder under the setting (`PLT_probe_sizes_plain`): nothing magenta, the
  small animals as they were, the elephant and the thrumbo thin-lined and fainter, in the
  hand and on the ground. Not seen: a toy shader that really fails in the game's own draw,
  which would take shipping a broken one.
- Kinds drawn in parts (4.1): the seven Anomaly kinds and no other are told as drawn in
  parts (the devourer and the centurion are not), each has one look, and its toy wears the
  race's picture of the whole animal under a toy shader. The revenant with its picture taken
  away is unsupported: left out of new toys while the setting is on, let in while it is off.
  Seen on the size ladder: the revenant toy has its head, in a child's hand, an adult's and
  on the ground (on 1.7.5041 rev1065).
- Undiscovered entities (4.1): in a new game with Entities ticked, none of 600 rolls gave an
  entity the codex had not recorded, the rolls with the entities alone ticked among them,
  and the picker listed none but a toy's own. A race written into the codex came back into
  both with the game's hidden list untouched, a race with its codex entry taken away
  followed the hidden list, and with the setting off every entity was in. On a map whose
  ancient danger held sleeping fleshbeasts the game had unhidden the bulbfreak and the
  trispike before the first tick, and both stayed out with the other twelve kinds; on
  another map it had unhidden none (on 1.7.5041 rev1065).
- The fit (4.7): every one of the game's 232 looks is measured in the running game, and the
  thrumbo, guinea pig, hare, hive queen, bison, rat and centurion come to the fits their art
  gives when measured outside the game, to within 0.01. Measuring all 216 textures took about
  a third of a second. With the measurements dropped first, the picker measures the art of
  the rows in view while it draws them, and its cells come out as in the shot.
- The centre (4.7): the thrumbo, alpaca, goat and sea lion measure in the running
  game the centre their art gives outside it, to the third decimal, and every toy material
  carries its texture's. Which way the art moves on screen is seen, not checked: in the
  picker a horse that sat 8 pixels above the middle of its 126 pixel cell sits 2 above it.
- The outline (4.6): the hare, rat, bluebird, guinea pig, pig, thrumbo and elephant measure
  in the running game what their art gives outside it, to within a hundredth of their
  outline, and the hive queen, read at half size, to within a seventh. The piglet and the
  grown pig are given the same ink. No look is given more than the target; 19 of the 232
  have more of their own and are given none, and the four sightstealer looks have no
  outline to measure.
- The ribbon (4.8): a new toy has a colour of its own, which its ribbon reads; a tainted
  toy's is the rotten mix of it. A toy on the ground draws through the graphic that adds
  the ribbon, and the game's icons still reach the animal's art through it. A new colour
  drops that graphic, and on a held toy gives the ribbon's node a new one once the tree is
  built again. The node is the held-toy node's one child. With "Ribbons on held toys" off
  the ribbon's node does not draw and the toy's still does. The styling station opens on
  its apparel colour tab with the toy among the colours it previews, and the toy's row is
  handed the station's colours with the pastels after them.
- The toy's recipe leaves our own unfinished thing with no stuff, labelled "Unfinished plush
  toy" and untinted, drawing our own texture. In the lineup shot it is a white half-sewn toy
  on its cloth.
- What a toy can be made of (10; on 1.7.5041 rev1065, every DLC): the recipe's ingredient
  and its filter allow all 37 textiles but human leather, the recipe mixes them and reads
  "textiles". A new bill allows cloth alone, takes plainleather once it is ticked and never
  human leather, and a bill with an empty filter is given cloth as it loads while one that
  allows something is left alone. A colonist with 30 cloth and 30 plainleather and a bill
  that allows both made a toy of 30 cloth and 20 plainleather, and neither the unfinished
  toy nor the toy had a stuff. The crafting rows still move the recipe's count and the
  toy's market value together.
- A toy whose holder dies (3.3): with "Drop toys on death" off it stays worn by the dead
  holder, and with it on it lies beside the corpse, not forbidden for a colonist. Either
  way it is tainted with "Taint toys on death" on and clean with it off. Dropped by a
  holder of a faction at peace with the player or of no faction it is not forbidden either,
  and dropped by a holder of a hostile faction it is.
- A toy whose holder is downed (3.3): with "Drop toys when downed" off the holder keeps it,
  and with it on it lies beside the holder, clean, not forbidden, the holding hediff gone.
  A holder downed in a bed keeps it, and so does a baby made downed.
- A toy sharing a shelf cell with a stack of silver or with a second toy is drawn smaller
  than a toy alone on the floor, its ribbon smaller with it (4.4; the beds shot).
- The size settings (12): at the defaults an adult, a preteen, a child and a baby each hold
  the toy at their row's default share. At 0.5 and at 1.5 cells the ground setting scales the
  ground graphic and leaves the face and the held scales alone, and each held row at 20% and at 80%
  sets the share for a holder of its own age only and never for a statue's draw, and leaves
  the ground graphic alone. "Size of ribbons" (4.8) at its default, at 30% and at 60% sets
  the share of a typical toy that the ribbon's node is scaled to on every age of holder,
  and the side of the ribbon's plane on the ground (0.36, 0.27 and 0.54 cells), with the
  drop under the toy's middle the same at each. A statue's ribbon stays at the default,
  and no toy's size moves with it. With "Show held toys" off the rows under it are greyed, the held
  ribbon's box unticked and the held sizes showing their stored values (the second settings
  shot).
- The held toy previews (12; on 1.7.5041 rev1065): with Biotech the settings window builds a
  baby, a child, a preteen and an old adult, in that order, none of them spawned or in a
  faction, each holding a husky toy with the lavender ribbon and each with a rendered texture. Each
  held-toy node draws the toy's face under its toy shader material (`PLT_ToyCutoutComplex`
  with the husky's ink), as a holder on the map does. Every
  holder's tree draws the toy at the defaults and at the largest sizes, and none does with
  "Show held toys" off, so a tile follows the rows above it. In the three settings shots
  the row of tiles is centred on the window, the baby lies in a
  wooden crib with the green sheets a crib has on the map, the toys are gone in the second
  shot and at 80% in the third they still fit their tiles. The last tile is the husky toy
  on its own, upright with its ribbon: it stays in the second shot, and in the third, at
  1.5 cells, it fills its tile and stops short of the scrollbar.
- Fish toys (4.1 and 4.2; on 1.7.5041 rev1065, every DLC and no other mod): the pool's fish
  are the 14 items of the game's Fish category, each one toy type with one look, none
  unsupported, and each toy's face is the picture of a single fish, not the pile the item's
  icon shows, mirrored and under a toy shader. A fish toy is labelled by its fish, has the
  fish's own info card and no nickname. With the Fish cell unticked no fish is rolled or
  listed, a fish toy's own look aside, and with it alone ticked every roll is a fish. A
  salmon, a marlin and a guppy toy lie under the size ladder and are held by an adult each,
  one fish apiece with the ribbon on its body, facing as the animal toys beside them do, and
  the god mode picker lists the fish among the animals by name. The fit, the centre and the
  outline checks pass with the fish's art among the looks they measure. With Vanilla Fishing
  Expanded loaded as well the same checks pass on 32 fish, the cell reads "Fish (32)
  (Odyssey)" and the mod's fish, the lobster among them, stand in the picker facing as the
  rest do. Not seen: the cell without Odyssey, with that mod's fish or with none.
- Level fish (4.2; on 1.7.5041 rev1065, every DLC): every fish's face is turned 25 degrees,
  has the room for it (1.33) and a toy material that carries the turn, and an animal's face
  has neither. Read back from the art the game has loaded and levelled, the long axis of
  the 12 of the game's 14 fish that have one lies a median of 3 degrees off level, the
  dogfish furthest at 10, and the salmon, guppy, marlin and tilapia come to the fits their
  levelled art gives when measured outside the game. The salmon, the marlin and the guppy
  toys are level in their holders' hands and in the picker's cells, whole to the tips,
  with the ribbon upright on the body, and lie on the ground at the tilt any loose toy
  has. With Vanilla Fishing Expanded loaded as well the median is the same 3 degrees over
  26 of 32 fish, and its fish are level in the picker but for the lobster, which is drawn
  steeper and keeps 24 degrees of its lean. Not seen: a fish toy under "Use plain
  shaders" or in an icon the game draws, which are expected to lean.

What the probe cannot show is checked by eye in a colony and is not recorded here.

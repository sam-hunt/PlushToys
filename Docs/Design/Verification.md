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
  held toy's ribbon in that colour.
- A statue of a holder shows the same animal in the statue's stone colour, with the outline
  the toys beside it have, and a statue's thrumbo toy has its body and its ribbon in the
  hand as a holder's has.
- The picker opens scrolled to the toy's own look (a horse's last skin) with whole rows of
  cells, every look of an animal side by side and the selected look named between Cancel and
  Accept. In god mode it lists the mechanoids, insectoids and entities too. The rename window
  opens on the toy's nickname with its art and a Randomize button,
  and the settings window lays out every row under its header in a list that scrolls, with
  the chance beside its slider, the count of toy types under Toy types, and the six
  categories three to a row, each with its box before its label and its own count after it.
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
  with no error in the log.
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
  statue's node holds the new face. Each statue's description ends with a sentence that
  names the animal, and the nickname for the husky, the same on every read.
- The first-load allowance ticks the toy in the Anything and Nudist policies, a default
  stockpile and a shelf, and leaves an edited stockpile alone.
- About a quarter of generated children and babies hold a toy with its hediff; adults and
  player starters never do.
- Exotic traders stock about one toy each, a bulk goods trader buys them and a combat supplier
  does not. (A bulk goods trader stocked 5 toys in 40 rolls; that count is logged, not
  checked.)
- A child sent to fetch a stored toy has the play job queued, and ends up holding the toy and
  playing. A child with a bedroom walks into it and plays there.
- A relic toy is legendary, takes a venerated animal, is labelled with the precept's name
  ("Archo-Toy, relic") and offers no toy gizmos.
- The mood thought has the right stage for a baby, a child and an adult and scales with
  quality; a Psychopath gets nothing from it. The kindred thought follows a living bonded
  animal and stops at its death. A sleeper holding a toy gains the slept-with memory.
- Showing off has weight 0.02 for a holder and 0 for a baby or a pawn without a toy, gives
  the recipient its memory, and the log names the animal and the toy's nickname from both
  points of view. The play log holds a plain vanilla entry, the side table keeps the kind and
  the nickname after the toy is renamed, changed and destroyed, an entry without a record
  reads "plush toy", and a toy with no nickname is shown by its animal alone.
- Baby play: the giver needs a toy on the adult or the baby, the job runs and raises the
  baby's play, and the cached factor is the room's times the toy's (1.43 for a legendary toy
  held in the room). The room boost is 1.1 for a held toy, for a toy on the floor, and for
  both together.
- The three stat offsets are 1.5 times larger for a legendary toy, in the holder's value, the
  gear line and the toy's info card.
- A holder's death taints the toy and redraws the holder: on a fresh, a rotting and a
  dessicated corpse the node draws the toy's Tainted face, an unmasked material in the rotten
  mix of the art's colour, and the toy's `DrawColor` is that colour. The same holds for a
  tainted toy in a living hand and on the ground. After a settings change each corpse's node
  holds the toy's new graphic.
- Full hands (section 5): a drafted holder with a rifle has no draw request for the toy and
  a drafted holder with no weapon has one; an adult carrying a baby has none while the baby's
  own tree keeps its toy's. Undrafting the rifle holder brings the request back within a few
  frames and drafting again removes it, close up (the tree draws) and zoomed out past the
  atlas threshold (the frame is baked again).
- A carried holder (section 5; on 1.7.5041 rev1065): with "Show toys held by carried pawns"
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
  ribbon nodes say no facing south, east and west, with "Show toys held by carried pawns" on
  and off, and the toy's says yes for a portrait; the shots show the baby with no toy and
  no ribbon over it. The adult's tree has no request for its own toy while the baby is in
  bare arms, has one within a few frames of a sling going on, and drops it again when the
  sling comes off. The carried holder checks above are skipped in that run, since the baby's
  tree is not asked, and every other check passes as without the mod.
- A selected toy on the ground offers exactly one toy gizmo, Choose animal, and so does a toy
  selected on an outfit stand, where it is not spawned. A selected holder offers none.
- A new toy has a nickname from its animal's namer and is labelled with it ("Name, plush
  toy"), and its inspect string opens with the animal's line. The nickname is
  kept across a change to another animal of the same namer and rolled again on a change to a
  mechanoid (which has its own namer with Biotech and none without); a typed or cleared
  nickname survives any change; an Anomaly entity's toy is unnamed; a relic has no nickname;
  the header button's patch is applied.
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
- Kinds drawn in parts (4.1): the seven Anomaly kinds and no other are told as drawn in
  parts (the devourer and the centurion are not), each has one look, and its toy wears the
  race's picture of the whole animal under a toy shader. The revenant with its picture taken
  away is unsupported: left out of new toys while the setting is on, let in while it is off.
  Seen on the size ladder: the revenant toy has its head, in a child's hand, an adult's and
  on the ground (on 1.7.5041 rev1065).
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
  its apparel colour tab with the toy among the colours it previews.
- The toy's recipe leaves our own unfinished thing with no stuff, labelled "Unfinished plush
  toy" and untinted, drawing our own texture. In the lineup shot it is a white half-sewn toy
  on its cloth.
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
  shot and at 80% in the third they still fit their tiles.

Still to verify:

- Hand offsets, sizes and layering by eye, as a matter of taste.
- The held toy previews outside the probe (12): the muted line that stands in their place
  from the main menu, the old adult alone without Biotech, a slider dragged by hand, and
  the tiles beside other mods that patch pawn rendering.
- The two Display rows under the previews (12), "Size of toys not being held" and "Ribbons
  on toys not being held": they open below the window's foot, so the settings shots do not
  show them, and they are reached by scrolling.
- The ribbon's size in play (4.8, 12): the slider dragged with the previews in view, and
  how the bow reads at 30% and at 60%, where its outline is lightest and heaviest.
- The size settings in play (12): the sliders moved in a colony, the greyed rows
  refusing a drag, and how toys read at the ends of the range, on a shelf and in a baby's
  hand most of all. A ground toy of 1.35 cells and a held one at 52.5% of an adult's body
  were seen once in the size ladder, ribbons in place.
- "Show toys held by carried pawns" in play (5): a baby or a downed pawn carried by a pawn
  doing a real job, and a corpse hauled to a grave, with the setting off. The probe moves
  them by hand, in a paused game.
- Full hands in play: the toy going and coming back as a holder hauls, picks up a baby, is
  drafted, hunts or fires undrafted (an aiming stance shows the weapon only for the shot), and
  whether that flicker reads well.
- The Vanilla Expanded Framework (sections 2 and 5; its VEF.dll 1.1.7.0 with Vanilla Armour
  Expanded on 1.7.5041 rev1065, with `visual-probe.py --extra-mod
  OskarPotocki.VanillaFactionsExpanded.Core --extra-mod VanillaExpanded.VARME`): the game
  starts with no error from any of the three mods. A drafted adult with a toy, a riot shield
  and no weapon has no request for its toy, and the lineup shot shows the shield with no toy
  over it. Undrafted, the request is back within a few frames, and drafted again it is gone.
  Every other check passes as without the mods.
- The mood thoughts, toy play, baby play and the show-off interaction over time in a colony:
  the probe proves each works when started, not how often they come up or how they feel.
- A save and load of a show-off log entry.
- Behaviour with alien race frameworks and animals using unusual graphic classes.
- The toy shader on modded animals, and what a player sees if it fails to compile (4.6). The
  unsupported-animals setting has only met stand-ins, never a real modded animal, and no
  modded kind drawn in parts has been tried. The test for a part a mod draws in code (4.1)
  was read against the installed mods' defs and art and has not been run with any of them:
  New Anomaly Threats' rusted soldiers are the ones to try.
- The ribbon's size and place by eye, again once the commissioned art is in, and the dye
  job in play: a pawn recolouring a held toy at a styling station (the probe sets colours
  directly and opens the station's window; no pawn has spent dye on a toy).
- Toddlers in play (2): a toddler crawling and wobbling with a toy, which the probe cannot
  show, since both animations run only while the pawn moves. Crawling east or west the
  toy should lean with the body; crawling south it is not drawn. Also a baby's toy through
  a change of Toddlers' "Baby apparel" setting made in its own window, which the probe
  makes by calling the method behind it.
- Simple Baby Carry in play (2, 5): a colonist with a toy carrying a baby through real
  work, with and without a sling, and how the toy reads over the sling, where the mod draws
  its cloth and the baby's head. A baby with a toy in each of its slings and carriers and in
  its pod, which the probe has not set up: the sling and pod drawing is read from its
  assembly. Plush play offered to a carrier for the baby it carries, and what the carer
  does afterwards. The probe puts the sling on by hand, in a paused game.
- The Vanilla Expanded Framework in play (2, 5): a shield wearer with a toy aiming a blow
  with no weapon, and on a job, duty or lord that shows the weapon, which the probe does not
  set up (it drafts). A holder its cosmetic size genes scale: the patch resizes the body and
  head nodes of a humanlike alone, so the toy should keep its size and place on a larger or
  smaller body, which is read from its source and not seen. Whether any mod has its verb
  drawing (MVCF's, which a mod switches on) put something in a hand with no weapon drawn.
- The toy in a storage mod's building (4.4): Adaptive Storage Framework has no 1.7 build
  yet, so its scale reaching the toy and the ribbon together is read from its source, not
  seen.
- The three settings for a downed or dead holder in play (3.3): a raider child's toy
  beside its body, forbidden, and a downed colonist child taking a toy up again through
  the apparel optimiser.
- A tainted toy in play: the label, its icon in the gear tab and in trade, the thought on an
  adult and a child and none on a baby, a child swapping it for a clean one, and a
  resurrected holder's toy coming clean (3.3).

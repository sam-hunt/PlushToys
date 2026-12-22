# TODOs

- should/could statues also get our outline-enhancing shader? would it be worth it? are there tradeoffs/costs? (The icons are settled: Design.md 4.6.) A statue's toy would be centred with it: the toy shaders do the centring (Design.md 4.7), so a statue's toy still sits where its texture has it.
- could we put an art comp on this? or at least an author? I'm not sure the same art comp as for sculptures though, maybe a bunch of generic details about the workmanship or style, e.g. cute, simple, fluffy, intricate, cuddly, warm-eyed etc?

- **Toddlers: should babies and toddlers be brought a toy?** With Toddlers an adult on childcare dresses babies and toddlers from storage, and a toddler that can dress itself runs the optimiser, but a toy is only ever chosen by a child (`JobGiver_OptimizeApparel_ApparelScoreGain_Patch`, Design.md 3.5), so they get one by a player order only. Letting any juvenile choose one is a one-word change there and does nothing without Toddlers, where no baby is ever scored. Against it: Toddlers strips a baby of everything when one worn piece falls out of its apparel policy (its `JobGiver_OptimizeBabyApparel` gives vanilla's Strip job), and a toy that was fetched is not forced.
- **Toddlers: a toddler playing with its own toy.** Toddlers has self-play activities for toddlers (`Toddlers.ToddlerPlayDef`: floor drawing, sky dreaming, the toy box), and a held toy would suit one. The def can come from a `1.7/Mods/Toddlers/` root, but gating it on a toy in hand needs a subclass of its `ToddlerPlayGiver`, so a reference to its assembly, which the Combat Extended compat avoided. Until then a held toy already gives a toddler's own play the 10% room bonus.
- **Simple Baby Carry: a carried baby's toy is drawn wrongly.** Investigated on its 7.2.0 build (`b4ttl3m3ds.simplebabycarry`, decompile at `~/.cache/rw-decompile/sbc-7.2.0/`); both mods boot clean together and no Harmony target is shared. It draws a baby in its own carry itself, node by node (`CarriedBabyOverlayDrawer`): each node's worker is asked `CanDrawNow` alone and the graphic is then drawn at the baby's body centre at body size, with no offset, tilt, scale or parent rule. So the baby's toy covers the baby, and the ribbon is drawn alone when the toy is refused ("Show toys held by carried pawns" off, or facing north). Seen in `visual-probe.py --extra-mod b4ttl3m3ds.simplebabycarry`. Fix: both workers answer no for a baby in its carry (its `CompHiddenWhileCarried.IsHidden`, read by name as Combat Extended's shield is), and the ribbon's worker asks its parent's worker whoever calls it. In a sling it already leaves the toy out.
- **Simple Baby Carry: plush play is not one of its play jobs.** Its carried-baby play does pick `PLT_PlayPlush` (it asks vanilla's work giver) and the job runs, but its job tests name `PlayStatic`, `PlayWalking`, `PlayToys` and one other mod's job by defName (`SCBJobSets.IsColonistPlayJob`). After plush play the carer does not keep the baby or chain a feed, and a carrier who puts baby A down to play with baby B is not sent back for A. Read from source, not played. Fix: a postfix on that test from `Source/1.7/Compat/`, or ask its author to add the def.
- **Simple Baby Carry: the carrier's own toy.** It hides the carried baby from `Pawn_CarryTracker.CarriedThing` so a weapon is still drawn, so our full-hands rule does not see the baby and the carrier's toy is drawn beside it. Right with a sling; decide whether a carry in bare arms should hide it. The probe's four carried-baby checks fail with it loaded for the same reason and want cases of their own if either fix is built.
- Check compat with VEF. Does it draw a shield in the off hand as Combat Extended does? If so the toy wants hiding while it is drawn (`ToyUtility.HandsFull`).

- **Creepy variants:** Anomaly entity toys with their own thoughts, different for different pawns. could pawns with occultist/psychopath/volatile etc traits have a greatly increased chance of rolling anomaly entity toys on crafting completion relative to pawns without those traits? Their names belong here too: vanilla has no name generator for entities (the only ones are the animal pair on `AnimalThingBase` and Biotech's `NamerMech` on mechanoids and drones), so what should an entity toy be called, and by which namer?
- **A statue's toy name:** a statue keeps the held toy's animal but not its custom name. is that visible anywhere? an easy copy?

## Art

- **Child hero** A child, carrying a plush with a ribbon.
- **Ribbon size and place:** `ToyRibbon.Share` and `ToyRibbon.Drop` were set for the placeholder bow, which filled 92% of its canvas; the commissioned one fills 84%, so it is drawn a little smaller. Tune both to it by eye.
- **Ribbon in the game's own icons** (Gear tab, trade rows, the inspect pane): deferred, Design.md 4.8 has the two ways there.
- **Bake ui icons** a thrumbo with the centered ribbon overlay, for toy play icon, show-off symbol, and `ModIcon.png`?

## Before release

- test the full bill flow
- Run the visual probe with `--extra-mod CETeam.CombatExtended` (the hand hits and shield checks), again once Combat Extended ships its own 1.7 build: until then the Workshop copy is its 1.6 build, which the game loads on 1.7.
- Run the visual probe with `--extra-mod cyanobot.toddlers` (the toddlers checks: the stage filter under each of its apparel settings, toddlers holding toys).
- **Check by eye in a colony:** the "Still to verify" list in Design.md section 15. The rest was checked through `Scripts/visual-probe.py`, not by playing.
- **Placeholder art:** `Textures/PlushToys/Things/PlushToy.png` (def icon and fallback) and everything in `Textures/PlushToys/UI/` (toy play icon, show-off symbol) were generated by script.
- The smoke test and sidecar pin Biotech only. Ideology, Odyssey and Anomaly have no compat
  root, but their kinds reach the pool, the relic patch only runs with Ideology and the statue
  patches only with Odyssey. The visual probe boots with every DLC; run it before release.

## Repo setup follow-ups

- `Lib.Harmony` stays on the family pin `3.0.0-rc.6` (rc.11 is out); bump family-wide at 3.0 final.
- Add each further `1.7/Mods/<DLC>/` root and its `IfModActive` line with its first file, and
  pin that DLC in the refresh, smoke and checker shims as Biotech is.
- CI runs only on release tags and never runs `dotnet test` (family norm; consider a test step). can we run this now for 1.7 builds that no longer need unity? From memory, that was the main blocker of running tests in CI? Is that still true across the mod family's releases?

## Template upstream (`~/dev/RimworldModTemplate`)

- CLAUDE.md and the csproj still claim `UnityEngine.*` facades in `Krafs.Rimworld.Ref`; 1.7.5028 ships none.
- Krafs pin is still `1.7.4977-alpha.1`; `1.7.5028` is out and stable.
- The Stop hook there watches `Shaders/` folders, but `StageMod` has no `.glsl` line and CLAUDE.md has no shader convention; bring both over from here.

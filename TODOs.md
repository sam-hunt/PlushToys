# TODOs

## Before release

- Test a save and load during toy play
- rewrite the english workshop description and `About.xml` and rederive the readme description from it
- run a full grounded translation pass in all planned languages
- cut screenshots for workshop page images

## Future ideas

- Animal type on the toy's info card? does this allow custom detail rhs ui? could we show a button going to the picker on the row's detail pane if the mod setting allows it? so it's accessible to players without dropping the toy
- **Show-off bubble with the toy really held:** specified in `Docs/Specs/DynamicShowOffBubble.md`, not built. Until then the show-off symbol is the fixed thrumbo silhouette with its bow.
  - **Ribbon in the game's own icons** (Gear tab, trade rows, the info card): deferred, to be built with or after the bubble, since it is the same baked picture handed over as `UIIconOverride` (the spec's section 9, Design.md 4.8).
- **Toy waggle during play:** turn or bob the toy itself in the hand while a child plays with it (and perhaps while a carer plays with a baby), where today the whole child hops or sways and the toy moves only with it. It would be the held toy's render node worker reading the holder's job. Not looked into: whether the worker's rotation and offset are asked for on every draw or cached with the draw parms, and what a zoomed-out holder shows, since it is drawn from a baked atlas frame.
- **Skill gains from play (to be scoped later, all opt-in settings):** small skill experience from the solo learning activities, which give none today: Animals from our toy play, Artistic from floor drawing, Plants from nature running, each at a slightly lower rate than work watching (0.16 a tick) or a lesson (0.25 a tick times the learning rate). Possibly a couple of new opt-in learning activities to round out the set: horseshoe throwing for Shooting, play fighting for Melee, telescope use for Intellectual.
- **Baby play with a toy, afresh:** the first version was dropped (Design.md section 7, item 4): a subclass of vanilla's static play with a faster fill, which nothing on screen told apart from vanilla's. Revisit with fresh eyes and build something clean and new, as the child's toy play is, instead of reusing one of vanilla's narrow, closed play types. Simple Baby Carry gives its care after a play only to the play jobs it names, so a new one would need a look there too.
- **Toy mood shaped by other mods' traits:** traits that could raise or lower an adult's mood from holding a toy, where today only Psychopath and Inhumanized switch it off. The Sims Traits has Childish (`ST_Childish`), who might get a child's mood from a toy; Vanilla Traits Expanded has Animal Lover and Animal Hater (`VTE_AnimalLover`, `VTE_AnimalHater`), and Cat Person and Dog Person (`VTE_CatPerson`, `VTE_DogPerson`), who might care which animal the toy is. Not scoped: whether it is a stage picked by the worker or a separate thought, and how each trait's text is gated on its mod.
- could we put an art comp on this? or at least an author? I'm not sure the same art comp as for sculptures though, maybe a bunch of generic details about the workmanship or style, e.g. cute, simple, fluffy, intricate, cuddly, warm-eyed etc?
- **Creepy variants:** Anomaly entity toys with their own thoughts, different for different pawns. could pawns with occultist/psychopath/volatile etc traits have a greatly increased chance of rolling anomaly entity toys on crafting completion relative to pawns without those traits? Their names belong here too: vanilla has no name generator for entities (the only ones are the animal pair on `AnimalThingBase` and Biotech's `NamerMech` on mechanoids and drones), so what should an entity toy be called, and by which namer?

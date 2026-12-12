# TODOs

Scope and decisions for the first cut are in `Docs/Design.md`. This ledger holds what was
deliberately left out of it.

- **Memorial plush:** craft a toy of a bonded animal that died, carrying that animal's name and
  look, with a stronger thought for its former master.
- **World presence:** toys in exotic trader stock (a `tradeTags` entry or a
  `StockGenerator_SingleDef` patch), as quest rewards (`thingSetMakerTags`), and visiting or
  raiding factions' children arriving with one (a post-generation hook; `apparelRequired` on a
  kind is the deterministic vanilla route). The def currently has no trade tags and zero
  generation commonality on purpose.
- **Creepy variants:** Anomaly entity toys with their own thoughts, different for different
  pawns.
- **Ground presentation:** experiment after the first cut with a ribbon or tag overlay, or a
  lying-down rotation, so a toy on the floor does not read as a tiny real animal.
- **Alien races:** the "slept with plush toy" comp is patched onto the Human race only.
- **Quality scaling of the stat offsets:** left out of the first cut; quality scales only the
  mood thought and baby play.

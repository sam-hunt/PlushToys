# Plush Toys design: cost and benefits

Part of the [Plush Toys design](../Design.md), which explains the status markers and maps
every section number to its file. Section numbers run across the whole design, so a
reference to "section N" may point into another file.

## 6. The cost: one hand (Decided: Manipulation x0.7; a setting moves it, Changed 2026-12-23)

Holding a toy multiplies **Manipulation by 0.7**.

Why Manipulation and not a work speed stat:

- Manipulation feeds 33 vanilla stats: weight 1 on nearly every manual work speed (mining,
  construction, plant work, general labor, smelting, tending, surgery speed and success),
  carrying capacity, shooting accuracy and melee hit chance, and weight 0.3 on yields and
  success chances.
- `WorkSpeedGlobal` could be offset from the apparel in pure XML, but it leaves combat accuracy,
  surgery and tending untouched, so every soldier and doctor could carry a toy for free mood.
- It does **not** touch a child's learning. `LearningRateFactor` has no capacity factors, and
  neither `LearningUtility` nor the learning job drivers read Manipulation. A child's chores
  (hauling capacity, plant work) are slowed.
- Jobs that need Manipulation at all (hauling, feeding a baby, eating) only check that it is
  above zero, so the factor never locks a pawn out. One free side effect: social fight chance
  scales with Manipulation and falls to a little over half.

Why x0.7:

- Vanilla anchors: a lost arm is -50%; Frail, muscle parasites and extreme plague are -30%; a
  bad back is -10%.
- 30% off all manual work and accuracy for +2 mood is plainly a bad trade for any pawn with a
  job, which is the goal. Adults also never pick one up on their own (section 3.5).
- Children do pick toys up on their own, so the cost lands on them by default. x0.5 would halve
  child labour for players who never chose that.

Why a factor and not an offset: an offset of -0.3 can push an injured or frail pawn to zero
Manipulation, which makes them incapable. A factor never reaches zero.

Implementation:

- Capacities are only modified by hediffs and genes; apparel has no capacity or stat-factor
  field. So: a `HediffDef` `PLT_HoldingToy` with one stage (capacity mods live on the stage),
  `capMods` Manipulation `postFactor` 0.7 (vanilla precedent: psychic hangover), no body part,
  visible in the health tab so the cost is legible.
- The def must be inert to every cure and health check: `isBad` false, `everCurableByItem`
  false, `duplicationAllowed` false, and no comps or hediff givers (which also keeps world pawns
  holding a toy mothballable). It is not tendable and has no price impact by default.
- The toy adds it in `Notify_Equipped` (only when the pawn does not have it already) and removes
  it in `Notify_Unequipped` (guarding a null `pawn.health`, since this also runs while a pawn is
  destroyed). The hediff is saved with the pawn, so loading needs nothing. The hediff class
  overrides `ShouldRemove` to true when the pawn wears no toy, so a missed removal heals itself.
- The factor lives in XML and is the main balance dial.
- **Changed (2026-12-23, asked for by the maintainer; the range is Proposed): a setting
  moves the factor.** "Manipulation while holding a toy" (section 12) is the share a holder
  keeps, 50% to 110% in steps of 5, and the XML's 0.7 is its default. It stays a factor, so
  no setting can take a pawn to zero. At 100% the toy costs nothing and the hediff, which
  stays on the holder, is hidden from the health tab (`Hediff_HoldingToy.Visible`); over
  100% the toy adds to Manipulation, the small allowance every effect row has on the side
  it was not designed for. A pawn's capacities are cached, so a change dirties every
  holder's when the settings window closes.

## 7. Benefits (all Decided in scope)

Children have no recreation need in 1.7 (`Joy` is Adult only). Children are served by the
Biotech Learning need, babies by the Biotech Play need. Numbers are first-cut proposals.

| # | Mechanic | Needs | Build |
|---|---|---|---|
| 1 | Mood thought while holding | Core | `ThoughtDef` + `ThoughtWorker` |
| 2 | Stat offsets while holding | Core, Biotech for learning | XML |
| 3 | "Toy play" learning activity | Biotech | 3 defs, 2 classes |
| 4 | Baby play with the toy | Biotech | 2 defs, 2 classes |
| 5 | Bonded or venerated animal bonus | Core, Ideology for venerated | `ThoughtDef` + worker |
| 6 | "Showed off plush toy" interaction | Core | 2 defs, 1 class |
| 7 | "Slept with plush toy" memory | Core | Harmony postfix + def |
| 8 | Toy near a baby boosts play | Biotech | Harmony postfix |

1. **Mood.** Situational thought, stages baby +4, child +5, adult +2.
   `developmentalStageFilter` must list `Baby, Child, Adult` (the default omits Baby), and
   `validWhileDespawned` must be set or a carried baby loses the thought. `nullifyingTraits`
   Psychopath. Inhumanized is a hediff, not a trait: the worker returns inactive on
   `pawn.Inhumanized()`, which is safe without Anomaly and needs no gated XML. Scale by quality
   in `ThoughtWorker.MoodMultiplier`. Side effects for free: a baby's mood drives the crying and
   giggling curves, and parents get the vanilla happy-child thoughts once a child's mood passes
   60%.
   - **Changed (2026-12-23, asked for by the maintainer, who set the range): settings set
     the mood.** Three rows (section 12), one for each stage of the thought, in mood points
     as the game shows them: adults, children and babies, -5 to +10 in steps of 1, with the
     XML's +2, +5 and +4 as their defaults. Each is written onto its stage's
     `baseMoodEffect`, as the stat rows are written onto their def (item 2). Below zero
     the thought is a bad one, and at zero it is not given
     (`ThoughtWorker_HoldingToy`). Quality still multiplies the row.
2. **Stats.** `equippedStatOffsets` (applied to worn apparel by `StatWorker`):
   `RestRateMultiplier` +0.05, `MentalBreakThreshold` -0.02. `LearningRateFactor` +0.10 is a
   Biotech stat, so add it with a patch from the Biotech compat root.
   - **Quality (Proposed).** Each offset is multiplied by the toy's quality factor
     (`ToyUtility.QualityFactor`, 0.6 awful to 1.5 legendary, the factor the mood thought
     uses). `StatWorker.StatOffsetFromGear` passes a gear item's offset through the stat's
     parts with the item as the request, so a `StatPart_ToyQuality` that acts only on a toy
     scales the holder's value, the gear line in the holder's stat explanation and the toy's
     own info card together, and the card explains it with vanilla's quality multiplier line.
     `Startup.Run` adds the part to every stat the def offsets, so the Biotech stat needs no
     gated XML. The bonded or venerated animal thought stays flat: it is about the animal, not
     the sewing.
   - **Changed (2026-12-23, asked for by the maintainer; the ranges are Proposed): a setting
     moves each offset** (section 12). The XML values are the rows' defaults, read off the
     def when defs load and written back onto it, as the family's def-backed settings are
     (`PlushToysSettings.Effects.cs` holds the lifecycle and the engine facts). Rest runs
     from -10% to +25% and the break threshold from -10% to +5%, in steps of 1, and learning
     from -10% to +30% in steps of 5. Each range reaches a little onto the side the toy was
     not designed for (a toy that distracts a child from learning). The good ends sit under
     vanilla's own: Quick sleeper is +50% rest, Steadfast -9% and Iron-willed -18% on the
     threshold, and a blackboard or the child labor precept +20% learning. Quality still
     multiplies whatever the row says, a value below zero included.
3. **Toy play** (name Decided). `LearningDesireDef` `PLT_ToyPlay` + `JobDef` + a
   `LearningGiver` subclass + a `JobDriver`.
   - **How often (Decided: a plain random activity).** A child has two active desires, redrawn
     at random every 20000 to 40000 ticks by `selectionWeight`. Toy play joins that draw at
     weight 1 (the vanilla total is 8.5) and is never gated on the colony owning a toy, like the
     vanilla activities: `CanGiveDesire` stays true. Holding a toy does not make it active.
   - `CanDo`: base checks, and the child holds a toy or an allowed toy is reachable in storage.
     `TryGiveJob`: if not holding one, a Wear job for the nearest toy; otherwise the play job.
   - The driver follows the sky dreaming driver: `FailOnChildLearningConditions()`, then one
     toil calling `LearningUtility.LearningTickCheckEnd(pawn, delta)` for
     `job.def.learningDuration`. Growth points follow the Learning need level, so no further
     hook is needed. The job ends if the toy leaves the child's hand.
   - **Where (Proposed).** Before playing the child walks to a random free cell of its own
     bedroom, or failing that of the room it is in; outdoors or in a huge room it plays where it
     stands. Nothing is reserved, as with sky dreaming.
   - **Play follows the fetch (Proposed).** When the giver sends the child for a stored toy it
     also puts the play job at the head of the child's job queue, which the think tree serves
     before anything else, so the child plays as soon as the toy is in hand. Without that the
     child would draw its next activity afresh. If the fetch fails the queued job ends at once
     (no toy held) and is not requeued.
   - `iconPath` is required (the need bar draws it).
4. **Baby play.** `BabyPlayDef` `PLT_PlayPlush` + `BabyPlayGiver` subclass + a
   `JobDriver_PlayStatic` subclass. The vanilla driver passes its cached, saved
   `roomPlayGainFactor` as the play factor and only computes it while negative, so ours fills
   it first (room factor times the toy's) and restates none of the vanilla body.
   - `CanDo`: the adult or the baby holds a toy. An adult is always required; a baby cannot play
     alone.
   - **How often (Decided: random).** `WorkGiver_PlayWithBaby` takes the first doable play type
     in random order, so toy play is one option among the vanilla ones. No patch.
   - **The toy's gain factor (Proposed).** The play factor is multiplied by 1 + 0.2 x the
     toy's quality factor (1.2 at normal; `ToyUtility.QualityFactor`), and no `playSource` is
     passed. Putting `BabyPlayGainFactor` on the def instead would need a Biotech patch,
     cannot scale with quality (the stat has no quality part), scales the adult's recreation by
     quality as a side effect, and makes every toy lying in a room count +8 toward the Playroom
     role. The price is that the factor is not shown as a stat; the description states it.
5. **Bonded or venerated animal.** A second small thought (+2) when the toy's race matches a
   living bonded animal of the pawn (`PawnRelationDefOf.Bond`) or
   `pawn.Ideo.IsVeneratedAnimal(kind.race)` (the overload takes the race `ThingDef` and is false
   without Ideology).
6. **Showed off.** A custom `InteractionWorker` with `RandomSelectionWeight` 0.02 when the
   initiator holds a toy (chitchat is 1); the recipient gets a small `Thought_MemorySocial`
   (+opinion). Babies cannot initiate. The def needs a `symbol` texture and rule pack text.
   - **The log names the animal (Proposed):** "Ann showed off her husky plush toy to Bob."
     `TryInteractWith` builds a plain `PlayLogEntry_Interaction` itself, and what a worker can
     hand back is saved as def references, so nothing per interaction survives a save. The
     kind is kept in a side table instead, `GameComponent_ShowOffLog` (log entry id to
     `PawnKindDef`, pruned on save): the worker's `Interacted` leaves the kind pending, a
     postfix on `PlayLog.Add` maps the entry added next, and a prefix on
     `PlayLogEntry_Interaction.ToGameStringFromPOV_Worker` writes the sentence for an entry
     with a record, from the def's rules plus the kind's `ANIMAL_` rules and the constant
     `TOY_hasAnimal`. The def's `toykind` rule has a branch for the constant being absent, so
     any miss (an entry from before, a social fight skipping `Interacted`, a kind whose mod
     is gone) reads "plush toy".
   - **Changed: the log names the toy too**, where it has a nickname: "Ann showed off her
     husky plush toy Bella to Bob." A named toy's label leaves the animal out (section 4.5),
     so without the nickname the label and the log shared no word but "plush toy". The log
     has the room for both. The side table keeps the nickname beside the kind, as it was when
     the toy was shown (a second table, log entry id to the name), and the sentence gets the
     rule `TOY_name` and the constant `TOY_hasName`. The name follows the toy with no comma,
     as in "my dog Rex": one `plushtoy` rule then fits the middle of a sentence and its end,
     where "Bella, her husky plush toy," would need each sentence written twice. A relic has
     no nickname, so its show-off names the animal alone. A nickname the grammar resolver
     would read as a symbol (`GrammarResolver.ContainsSpecialChars`, which the rename window
     cannot type) is left out.
   - **Not a `LogEntry` subclass.** A saved subclass loads as null once the mod is removed, the
     play log never drops nulls, and a null entry throws in `PlayLog.Notify_PawnDiscarded`
     (so in world pawn GC) and in every log tab. With the side table a removed mod costs two
     load errors for the component and nothing stays behind.
7. **Slept with (Proposed: a postfix, not a comp).** `Pawn.Notify_AddBedThoughts()` runs once
   the pawn has slept a while. A Harmony postfix on it grants a one-day +2 memory when the pawn
   holds a toy. This replaces the earlier plan of a comp patched onto the Human race def, and
   covers every humanlike race.
8. **Toy near a baby (Decided: in, since Harmony is already required).** Postfix on
   `BabyPlayUtility.GetRoomPlayGainFactors` (`static float (Pawn baby)`): if the baby holds a
   toy (checked on `baby.apparel`; worn things are not in the room's list), or one lies in the
   room within 9.9 cells, multiply once by 1.1. Vanilla hard-codes this bonus to
   `BabyDecoration`; ours stacks with it. Each play job reads the value once, at its start.

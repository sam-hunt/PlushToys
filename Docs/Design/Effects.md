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

## 7. Benefits (all Decided in scope; trimmed 2026-12-23, Changed)

Children have no recreation need in 1.7 (`Joy` is Adult only). Children are served by the
Biotech Learning need, babies by the Biotech Play need. Numbers are first-cut proposals.

**Changed (2026-12-23, by the maintainer after a balance review): the stack was trimmed.**
The first cut balanced each benefit against vanilla on its own and none against the
others. Together a child at normal quality had +7 mood at all times (+9 with a bonded or
venerated animal), a lower break threshold worth about two more, and +10% learning, for a
Manipulation cost that touches a child's chores and nothing a baby does; and vanilla has
no apparel that gives mood to every wearer. What changed, each under its item below:

- The bonded or venerated animal thought (item 5) and the slept-with memory (item 7) are
  gone, which leaves one mood thought: +5 for a child, +4 for a baby, +2 for an adult.
- The break threshold offset (item 2) is gone. It was mood under another name, and in
  vanilla only traits and hediffs move that stat.
- Learning is +5% while holding and +15% more during toy play (items 2 and 3), where it
  was +10% while holding. A child's toy now trades chores for learning.
- Toy play with a baby no longer also takes the boost of a toy near the baby (items 4
  and 8).

| # | Mechanic | Needs | Build |
|---|---|---|---|
| 1 | Mood thought while holding | Core | `ThoughtDef` + `ThoughtWorker` |
| 2 | Stat offsets while holding | Core, Biotech for learning | XML |
| 3 | "Toy play" learning activity | Biotech | 3 defs, 2 classes |
| 4 | Baby play with the toy | Biotech | 2 defs, 2 classes |
| 5 | Bonded or venerated animal bonus (**Rejected** 2026-12-23) | | removed |
| 6 | "Showed off plush toy" interaction | Core | 2 defs, 1 class |
| 7 | "Slept with plush toy" memory (**Rejected** 2026-12-23) | | removed |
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
   `RestRateMultiplier` +0.05. `LearningRateFactor` +0.05 is a Biotech stat, so add it with
   a patch from the Biotech compat root.
   - **Changed (2026-12-23, by the maintainer): no break threshold offset, and learning
     +0.05.** The first cut also had `MentalBreakThreshold` -0.02, and `LearningRateFactor`
     +0.10. The threshold offset did what two points of mood do, out of sight, and vanilla
     moves that stat by traits and hediffs alone, never by apparel. Half of the learning
     moved into toy play (item 3): vanilla ties its own learning bonuses to an activity
     (a school desk's blackboards count only for a lesson at that desk), and the offset
     while holding is the one benefit the toy's Manipulation cost never touches.
   - **Quality (Proposed).** Each offset is multiplied by the toy's quality factor
     (`ToyUtility.QualityFactor`, 0.6 awful to 1.5 legendary, the factor the mood thought
     uses). `StatWorker.StatOffsetFromGear` passes a gear item's offset through the stat's
     parts with the item as the request, so a `StatPart_ToyQuality` that acts only on a toy
     scales the holder's value, the gear line in the holder's stat explanation and the toy's
     own info card together, and the card explains it with vanilla's quality multiplier line.
     `Startup.Run` adds the part to every stat the def offsets, so the Biotech stat needs no
     gated XML.
   - **Changed (2026-12-23, asked for by the maintainer; the ranges are Proposed): a setting
     moves each offset** (section 12). The XML values are the rows' defaults, read off the
     def when defs load and written back onto it, as the family's def-backed settings are
     (`PlushToysSettings.Effects.cs` holds the lifecycle and the engine facts). Rest runs
     from -10% to +25% in steps of 1, and learning from -10% to +30% in steps of 5. Each
     range reaches a little onto the side the toy was not designed for (a toy that
     distracts a child from learning). The good ends sit under vanilla's own: Quick sleeper
     is +50% rest, and a blackboard or the child labor precept +20% learning. Quality still
     multiplies whatever the row says, a value below zero included. The break threshold
     had a row too, which went with its offset.
3. **Toy play** (name Decided). `LearningDesireDef` `PLT_ToyPlay` + `JobDef` + a
   `LearningGiver` subclass + a `JobDriver`.
   - **How often (Decided: a plain random activity).** A child has two active desires, redrawn
     at random every 20000 to 40000 ticks by `selectionWeight`. Toy play joins that draw at
     weight 1 (the vanilla total is 8.5) and is never gated on the colony owning a toy, like the
     vanilla activities: `CanGiveDesire` stays true. Holding a toy does not make it active.
   - `CanDo`: base checks, and the child holds a toy or an allowed toy is reachable in storage.
     `TryGiveJob`: if not holding one, a Wear job for the nearest toy; otherwise the play job.
   - The driver feeds `LearningUtility.LearningTickCheckEnd(pawn, delta)` under
     `FailOnChildLearningConditions()`, for `job.def.learningDuration` of play at most, the
     length of a sky dreaming. Growth points follow the Learning need level, so no further
     hook is needed. The job ends if the toy leaves the child's hand.
   - **Play in motion (Changed 2026-12-24, by the maintainer).** The play is a loop, the one
     vanilla's nature running has: a stop of 300 to 600 ticks, a walk to another spot no
     more than about 5 cells off in the same room, and round again, with the need fed
     through both. At each stop the child turns east, south or west at random, never north,
     since the toy is not drawn on a holder seen from behind, and hops on the spot or sways
     from side to side (`ForcedBodyOffset`, as vanilla's dance and its walking play with a
     baby move a pawn). Outdoors or in a huge room there is no next spot and the child plays
     on where it stands, turning and moving the same. No sound, no motes: vanilla gives a
     child's activities none of the latter, and its play sound was left for another day.
     The first cut was one toil at one spot, sky dreaming's without the lying down: nothing
     moved, nothing set the facing, and a child that had walked in heading north played
     for hours with no toy drawn.
   - **The toy's learning bonus (Changed 2026-12-23, by the maintainer).** Toy play fills
     the Learning need 0.15 x the toy's quality factor faster than a plain activity (15%
     at normal; `ToyUtility.QualityFactor`), on top of the child's learning rate, which
     holds the toy's own +5% (item 2). The two multiply to about 1.21, a lesson at a school
     desk with one blackboard (1.2), and a legendary toy's 1.32 stays under two (1.4). A
     desk needs a room and an adult to teach; the toy needs 50 cloth and the hand the child
     would work with. The driver adds the bonus share to the need itself, before vanilla's
     call adds the plain share and checks for the end, so none of the vanilla body is
     restated. It is a constant with no settings row, as the baby play bonus is (item 4),
     and the activity's description tells the player. The first cut had no bonus here:
     toy play was worth what sky dreaming is.
   - **Where (Proposed).** Before playing the child walks to a random free cell of its own
     bedroom, or failing that of the room it is in; outdoors or in a huge room it plays where it
     stands. Nothing is reserved, as with sky dreaming. The spots after the first are in
     whichever room the child is then standing in (Play in motion, above). A toy box comes
     before all of that (next).
   - **Toy boxes (Decided 2026-12-24, by the maintainer).** Vanilla has no use for a toy
     box once a baby has grown; toy play gives it one, so that a playroom is worth keeping.
     - *Where.* A child plays at a toy box if it can reach one: a box in its own bedroom,
       else the nearest reachable box anywhere, and only with no box its bedroom or the room
       it is in, as above. Vanilla's own activities send a child as far (the nearest comms
       console or school desk, a spot outside the colony). The spots are the cells within
       about 4 of the box, in the box's room. The box is the job's target B. It is not
       reserved, so any number of children share one, and it must not be forbidden or
       burning, as vanilla's baby play at a toy box asks.
     - *Bonus.* While the child is in the box's room and within 9.9 cells of it (vanilla's
       distance for a baby decoration), toy play fills the Learning need another 10% faster:
       0.1 added to the toy's bonus share, whatever the toy's quality and however many
       boxes there are. Play at a box runs at about 1.31 with a normal toy and 1.42 with a
       legendary one, either side of a lesson with two blackboards (1.4), which needs a
       teacher. A constant with no settings row. The activity's description tells the
       player, and so does a line on the selected box, "Toy play learning rate: +10%",
       after the blackboard's own "Learning rate: +20%" (a comp added to Biotech's def by a
       patch from the Biotech root).
     - *Toys on the floor.* Each stop at a box lays two of vanilla's toy motes (the ones
       round a baby at a toy box) on cells beside the child, and the play keeps the latest
       six, so the toys trail the child round the box and fade when the play ends. Biotech
       art, drawn by the game, none shipped.
     - **Rejected: blackboard-style stacking** (0.2 a box, up to three) and **the box's own
       `BabyPlayGainFactor`** (1.25) as the multiplier: either lets a child alone with a toy
       out-learn a taught lesson.
     - Skill experience from play was left for later (`TODOs.md`): vanilla's solo activities
       give none.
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
     passed. **Changed (2026-12-23):** the room factor it multiplies is vanilla's alone,
     without the boost of a toy near the baby (item 8), so one toy counts once: 1.2 just
     under the toy box's 1.25. The first cut multiplied both in, 1.32 for a baby playing
     with the toy it holds. Putting `BabyPlayGainFactor` on the def instead would need a Biotech patch,
     cannot scale with quality (the stat has no quality part), scales the adult's recreation by
     quality as a side effect, and makes every toy lying in a room count +8 toward the Playroom
     role. The price is that the factor is not shown as a stat; the description states it.
5. **Bonded or venerated animal (Rejected 2026-12-23, by the maintainer; it was built).** A
   second small thought (+2) when the toy's race matched a living bonded animal of the pawn
   or an animal its ideoligion venerates. It added little: with Ideology the venerated
   animal is the whole ideoligion's and the player picks a toy's animal (section 8), so
   it was +2 for every holder and no personal tie, and it cost a second thought worker
   polled for every pawn. A relic still takes a venerated animal (section 9).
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
7. **Slept with (Rejected 2026-12-23, by the maintainer; it was built).** A one-day +2
   memory for a pawn that slept holding a toy, from a postfix on
   `Pawn.Notify_AddBedThoughts()`. The game gives bed memories once a day to a sleeper, so
   for anyone who keeps a toy the memory never lapsed: it was a second holding thought
   that the holding thought's numbers did not count.
8. **Toy near a baby (Decided: in, since Harmony is already required).** Postfix on
   `BabyPlayUtility.GetRoomPlayGainFactors` (`static float (Pawn baby)`): if the baby holds a
   toy (checked on `baby.apparel`; worn things are not in the room's list), or one lies in the
   room within 9.9 cells, multiply once by 1.1. Vanilla hard-codes this bonus to
   `BabyDecoration`; ours stacks with it. Each play job reads the value once, at its start.
   - **Changed (2026-12-23): not for toy play itself.** The toy play job of item 4 reads
     the room factor without this boost, since its own factor is already the toy's. The
     boost is for every other play: 1.1, the same as a baby decoration.

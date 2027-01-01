# German glossary, Plush Toys

Initial generation, 2026-12-25 (machine-assisted, pending native review).
German ships in game only: there is no Workshop page. Family-wide mechanics
and vocabulary live in `l10n/languages/German.md`.

| English | German | Grounding | Notes |
|---|---|---|---|
| plush toy, toy | Kuscheltier (n.), pl. Kuscheltiere | Coined: vanilla has no plush toy. The everyday word a German child uses and a toy shop's category name | One word for both English forms. Not Plüschtier (correct, less warm) or Stofftier (names cloth, and a toy can be leather or wool), not Spielzeug (any toy; it only defines the item once, in its description, as `Spielzeug in Tierform`), never `ausgestopft` (vanilla's word, and it means taxidermy) |
| Plush Toys! (the mod's name, `PLT_SettingsCategory`) | Kuscheltiere! | the core term in the form a title takes, with the English name's exclamation mark | No Workshop page; the name shows in the settings list |
| Plush Toys (mod name) | Kuscheltiere | the same word | |
| toy play | mit Kuscheltier spielen | Coined after Biotech LearningDesireDef `Floordrawing` (auf dem Boden zeichnen), `Radiotalking` (über Funk reden) | Nominalised as `beim Spielen mit Kuscheltier` in the toy box line |
| ribbon | Schleife (f.) | Coined: no ribbon in vanilla. A tied bow is a Schleife, a Band is the untied strip | |
| toy box | Spielkiste | Biotech `ToyBox.label` | |
| learning rate, learning rate bonus | Lernrate, Lernratebonus | Biotech `Blackboard` and `SchoolDesk` comps | |
| rest rate bonus | Erholungsratebonus | Core `RestRateMultiplier.label` (Erholungsrate-Faktor), built like Lernratebonus | |
| manipulation | Arbeitsfähigkeit | Odyssey AbilityDef `ThrumboRoar.description`, `WarTrumpet.description` | The capacity's own label is `Arbeiten` (Core `Manipulation.label`), which does not work in a sentence |
| mood | Stimmung | Core `Mood.label` | |
| preteen, child | ältere Kinder, jüngere Kinder | Biotech `HumanlikePreTeenager.label` and Core `HumanlikeChild.label` are both `Kind` | The two size tooltips name the ages (9 to 12, under 9) so the rows can be told apart |
| adult, baby | Erwachsener, Baby (pl. Babys) | Core Keyed `Adult`, `Babies` | |
| cloth | Stoff | Core `Cloth.label` | |
| textiles | Textilien (pl.) | Core ThingCategoryDef `Textiles.label` | The material group: cloth, leather, wool and the rest. Plural only, so an amount is `Die Menge an ...`, not `Wie viel ...` |
| work to make | Herstellungsaufwand | Core `WorkToMake.label` | |
| bill | Auftrag | Core Keyed `TabBills` | |
| unfinished | unfertig | Core Keyed `UnfinishedItem`, Royalty `UnfinishedPiano.label` | `PLT_UnfinishedToyLabel` is `unfertiges {0}`: the toy is always neuter, and Core's `UnfinishedItem` would look the composed label's gender up, miss and print `unfertiger` |
| tainted | verunreinigt | Core `AllowDeadmansApparel.label`, `DeadMansApparel` | |
| downed | zu Boden gehen, am Boden liegen | Core Keyed `Difficulty_EnemyDeathOnDownedChanceFactor_Label` | |
| styling station | Styling-Station | Ideology `StylingStation.label` | |
| insectoids | Insekten | Core FactionDef `Insect.pawnsPlural` (English: insects) | Vanilla German calls these creatures Insekten; the noun `Insektoid` occurs once, for an implanter |
| mechanoids, dryads, entities, drones | Mechanoiden, Dryaden, Entitäten, Drohnen | Core `Mechanoid.pawnsPlural`, Ideology Keyed `DryadPlural`, Anomaly `Entities.label`, Odyssey `Drone_Hunter.labelPlural` | |
| fish | Fische, Fisch-Kuscheltier | Odyssey `Fish.label` | |
| cells, c | Zellen | Core `MoveSpeed.description` | Written out: vanilla abbreviates to `Z` only inside `Z/s` |
| requires {0} | benötigt {0} | Anomaly Keyed `HoldingPlatformRequiresStrength` | |
| Misc | Diverses | Core `Misc.label` | |
| Any animal | Beliebiges Tier | Core Keyed `AnyLower` (beliebig) | Cited in ASCII single quotes |
| held (apparel layer) | in der Hand | Coined: vanilla's layers are places (`Haut`, `außen`) | |
| not being held | abgelegt | Coined | |
| outfit stand | Outfitständer (m.), pl. Outfitständer | Odyssey ThingDef `Building_OutfitStand.label` | With `an`, and a toy there `hängt`: Odyssey JobDef `PutApparelOnOutfitStand.reportString` (hängt TargetA an TargetB.) |
| undiscovered entity, discover | unentdeckte Entität, entdecken | Anomaly Keyed `UndiscoveredEntity`, `UndiscoveredEntityDesc`, `VoidMonolithRequiresDiscoveryShort` (Unentdeckte Entitäten) | |
| childish (the trait of The Sims Traits) | kindisch, cited as `Merkmal 'kindisch'` | Coined, pending native review: the mod ships English only. Merkmal is Core Keyed `Traits` | Not kindlich, which is childlike and approving |
| put toys away, take back to storage | wegräumen, zurück ins Lager bringen | wegräumen coined, the everyday word for tidying toys up. Lager is Core Keyed `MessageAlreadyInStorage` (im Lager) | |
| forced to wear | das Tragen erzwungen | Core Keyed `ApparelForcedLower` (erzwungen), `ForcedApparel` (Erzwungene Kleidung) | The order itself is `Bekleide dich mit ...` (Core Keyed `ForceWear`), which names no force |

## Phrasing decisions

- **Toy label:** `{lookup: {0}; plt_compound}-Kuscheltier`, a hyphenated
  compound. The head is always neuter, so the animal's gender never matters.
  `1.7/Languages/German/WordInfo/plt_compound.txt` holds the compound form of
  the labels that change (Elefant, Elefanten-Kuscheltier). A label without a
  row is used as it is (Husky-Kuscheltier). Vanilla's own `compound` table,
  used by its `MeatLabel`, was not reused: it turns all three Raupe mechanoids
  into `Raupen`, and the first row loaded for a key wins, so a mod cannot
  correct it. A new animal whose compound form differs gets a row, with the exact label as
  its key.
- **Types:** `Kuscheltierarten` are the single kinds that are counted (Husky, Elch). The seven
  toggles are `Kategorien`, under the heading `Vorlagen für neue Kuscheltiere`.
- **Fainter toys:** weaker outlines (`schwächer`, `schlechter zu erkennen`), not `blasser`,
  which means faded colour.
- **`PLT_ShownToy`:** a sentence about the other pawn, as Core's `hat mich beleidigt`.
- **WordInfo:** `Gender/Neuter.txt` and `plural.txt` list Kuscheltier, so
  vanilla strings that inflect around the def label get `verunreinigtes` and
  `Kuscheltiere`. Accepted risk: the game looks a gender up by the whole label, so a
  vanilla string that inflects around a full toy label (Elefanten-Kuscheltier) treats it
  as masculine (`verunreinigter`). Every animal's compound cannot be listed.
- **Toggle frame:** `Wenn aktiviert, ... Wenn deaktiviert, ... Standard: {0}.`
- **Show-off log:** vanilla's `_nameDefNom` and `_nameDefDat` rules, which
  German's `GlobalUtility` pack supplies to every request.
  `[INITIATOR_possessive]` takes no ending before a neuter accusative.
  `showedoff` is an adverb here, since the verbs differ in word order.
- **Statue sentence:** `plushtoy` carries no article. The sentences write
  `ein` or `einem`, so `[ANIMAL_indefinite]` is not needed.

## For a native speaker to check

- Kuscheltier for mechanoids, entities and drones (Militor-Kuscheltier).
- Erholungsratebonus, and Arbeitsfähigkeit beside the health tab's `Arbeiten`.
- `abgelegt` for toys on the ground or in storage.
- `kindisch` for The Sims Traits' childish trait, whose own label stays English in game.
- Animal labels of several words from other mods keep their space
  (`Arctic Wolf-Kuscheltier`), where German spelling wants a second hyphen.

# French, Plush Toys glossary

Machine-assisted, pending native review. Mechanics and shared vocabulary:
`l10n/languages/French.md`.

## Terms

| English | French | Grounding | Notes |
|---|---|---|---|
| plush toy, toy | peluche (f.) | coined: the everyday word; vanilla has only `jouets` (Biotech `ToyBox.label`) | one word for both English terms; `jouet` only in the def description's opener |
| Plush Toys! (title) | Peluches ! | coined, how a toy shop names the aisle | `PLT_SettingsCategory` = Workshop line 1. The space before the exclamation mark is French typography |
| {0} plush toy | {0} en peluche | coined, see Label composition | |
| held (layer), held toy | en main, tenue en main | beside Core `OnSkin.label` `peau`, `Shell.label` `extérieur` | |
| holding a plush toy | peluche en main | coined noun phrase, no gendered participle | thoughts and hediff alike |
| ribbon | ruban | no vanilla term | `nœud` names the bow alone |
| toy play | jouer aux peluches | infinitive like Biotech `Floordrawing.label` `dessiner au sol`, `NatureRunning.label` `courir dans la nature` | the pattern of "jouer aux poupées" |
| unfinished plush toy | peluche inachevée | Core `UnfinishedApparel.label` `vêtement inachevé`, `UnfinishedSculpture.label` | |
| toy box | coffre à jouets | Biotech `ToyBox.label` | |
| preteen | préadolescent | Biotech `HumanlikePreTeenager.label` | |
| cloth | tissu | Core `Cloth.label` | |
| textiles | textiles (m.) | Core `Textiles.label` | the material group; `tissu` stays the word for cloth alone |
| leather | cuir | Core `Leathers.label` `cuirs`, `Leather_Plain.label` `cuir` | singular in running text |
| wool | laine | Core `Wools.label` `laines`, `WoolSheep.label` `laine de mouton` | singular in running text |
| crafting spot | lieu d'assemblage | Core `CraftingSpot.label` | |
| tailor bench | établi de tissage | Core `HandTailoringBench.label`, `ElectricTailoringBench.label` | the Workshop page drops manuel / électrique |
| bill | tâche | Core Keyed `AddBill`, `TabBills` | |
| styling station | coiffeuse | Ideology `StylingStation.label` | |
| tainted | souillé | Core Keyed `NotTainted`, `IncludeTainted` | |
| downed | à terre | Core Keyed `DownedLower` | |
| learning rate | taux d'apprentissage | Biotech `CompInspectStringBlackboard.inspectString` | |
| learning rate bonus | bonus d'apprentissage | Biotech `CompStatEntrySchoolDesk.statLabel` | `Bonus de repos` is its twin |
| manipulation, mood | manipulation, humeur | Core `Manipulation.label`, `Mood.label` | |
| insectoid, mechanoid, dryad, entity, drone | insectoïde, mécanoïde, dryade, entité, drone | Core `Spelopede.description`, `Mechanoid.pawnSingular`; Keyed `DryadPlural`; Anomaly `Entities.label`; Odyssey `Drone.label` | |
| fish | poissons | Odyssey `Fish.label` | |
| raider | pillard | Core prose, 39 uses against 13 of `pilleur` | |
| requires X | nécessite X | Anomaly Keyed `HoldingPlatformRequiresStrength` | |
| c (cells) | c, spaced | Core `MoveSpeed.formatString` `{0} c/s` | |
| rest rate | taux de repos | Core `RestRateMultiplier.label` `multiplicateur de taux de repos` | |
| toy type (toggled category) | type | coined | the seven toggles only |
| toy type (counted kind) | modèle | coined | the numbers in the summaries; `type` would clash with the toggles |
| force target to wear | Obliger la cible à porter | Core Keyed `ForceTargetToWear` | cited on the Workshop page |
| storage | stockée(s) | plain French, `Zones de stockage` in Core Keyed `StockpilePlural` | `un stockage` is not idiomatic |
| back to storage | rapporter au stockage | Core Keyed `StockpileGroup` `stockage`, `LowFoodDesc` `dans le stockage` | the verb is coined; `au stockage` with the definite article only |
| put away (label) | ranger | coined, the everyday verb | `PLT_ChildishAdultsPutToysAway` |
| forced to wear | obligé à porter | Core Keyed `ForceWear` `Obliger à porter` | not `forcé`, which vanilla keeps for the apparel itself (`ApparelForcedLower`) |
| outfit stand | porte-vêtements (invariable) | Odyssey `Building_OutfitStand.label` | |
| undiscovered entity | entité non découverte | Anomaly Keyed `UndiscoveredEntity`, `UndiscoveredEntityDesc` | |
| childish (trait) | puéril | coined, pending native review: The Sims Traits ships English only; the dictionary word | the game shows the English label. `le trait puéril du mod {1}`, bare like Biotech's `le trait asexué` |
| Misc | Divers | Core `PawnMisc.label` | |
| mod settings | paramètres du mod | Core Keyed `ModSettings` | |

## Phrasing

- **Label composition.** `{0} en peluche` ("renard arctique en peluche") needs
  no agreement and no elision with any injected label. The noun phrase's
  gender is the animal's.
- **WordInfo.** `1.7/Languages/French/WordInfo/Gender/Female.txt` lists
  `peluche` and `peluche inachevée`, which would otherwise default to
  masculine articles. Full labels ("vache en peluche") are not listed.
- **Toggle frame.** `Si cette option est activée, ... Sinon, ... Par défaut :
  {0}.` `PLT_Enabled` and `PLT_Disabled` are feminine to agree with `option`.
- **Show-off log.** `a` + participle with `avoir`, so no agreement with the
  pawn. `sa peluche` is literal, never `[INITIATOR_possessive]`.
- **Statue rules.** `[ANIMAL_indefinite] en peluche`. A nickname follows `qui
  s'appelle`: `nommé(e)` would need the animal's gender, and `du nom de` would
  let the worker collapse a nickname that opens on "Le". `[plushtoy]` closes
  every sentence so the relative clause cannot capture what follows.
- **Holder.** Never `porteur`: it clashes with the "personnes portées" of the
  carried-pawn toggle. Say `la personne qui tient` or drop the noun.
- **Fainter toys** are about thin outlines, so `contours trop fins` or `moins
  lisibles`, never `pâles`.
- **Counts.** `{0} sur {1}` avoids "1 types".
- **Workshop joke.** `Mon champagne a trop de bulles !` replaces the lobster.

## For a native speaker

- `âge avancé` (`PLT_LookOlder`), chosen because it needs no agreement.
- `puéril` for the childish trait: it leans pejorative, and `enfantin` is the milder
  alternative.
- `shaders simples` and `moddés`, community usage with no vanilla term.
- The Workshop headings (`À vos aiguilles !`, `Place aux câlins !`, `Et un
  joli ruban !`), freer than the English ones.

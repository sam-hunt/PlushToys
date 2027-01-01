# Russian glossary, Plush Toys

First machine-assisted pass 2026-12-25, revised after a blind read by a second
agent that did not see the English; pending human native review. Only this
mod's terms and decisions; mechanics and shared vocabulary live in
`l10n/languages/Russian.md`.

## Terms

| English | Russian | Grounding | Notes |
|---|---|---|---|
| plush toy | плюшевая игрушка (f.) | Coined; `игрушка` per Biotech `ToyBox.label` `коробка с игрушками` | What shops and children call it. `мягкая игрушка` is the shop category and says less |
| Plush Toys! (title, `PLT_SettingsCategory`) | Плюшевые игрушки! | the core term in the plural | Line 1 of the Workshop page, byte-identical |
| toy | игрушка | Biotech `ToyBox.label` | |
| ribbon | бантик | Coined, no vanilla term | The art is a bow; `лента` would be a flat strip. Never `лента` or `бант` |
| toy play (LearningDesireDef) | играть с игрушкой | Biotech `LearningDesireDef` labels are infinitives (`рисовать на полу`, `читать`) | In the toy box line it becomes `при игре с игрушкой` |
| toy types: the toggled categories / the counted kinds | виды игрушек / варианты | Coined | `вид` is only the category (Животные, Дроны); every count says `вариант`, so the numbers do not seem to count the toggles |
| alternate {0} / older (animal picker) | облик {0} / постарше | Coined | `вариант` is taken by the counted kinds; `постарше` needs no gender |
| holder | хозяин (settings), человек с игрушкой в руке | Coined; `человек`, never `персонаж` | |
| unfinished plush toy | незаконченная плюшевая игрушка | Core `UnfinishedApparel.label` `незаконченная одежда` | |
| held (apparel layer) | в руке | shape of Core `ApparelLayerDef` labels | |
| manipulation | «Работа», показатель «Работа» | Core `Manipulation.label` `работа` | Always in guillemets: bare `работа` reads as "work" |
| rest rate multiplier | эффективность сна | Core `RestRateMultiplier.label` | |
| learning rate | качество обучения | Biotech `LearningRateFactor.label`, the blackboard's `inspectString` | |
| work to make / work amount | объём работ | Core `WorkToMake.label`, Keyed `WorkAmount` | |
| cloth / crafting spot / hand and electric tailor bench | ткань / рабочее место / стол портного, швейная машинка | Core labels | |
| textiles (the material group) | текстиль (m., no plural) | Core `Textiles.label` (ThingCategoryDef) `текстиль` | In the game it covers leather and wool too, which everyday `текстиль` does not. So never `кожа и другой текстиль`: name the group first (`из любого текстиля, будь то ткань, кожа или шерсть`) |
| leather / wool | кожа / шерсть | Core `Leathers.label`, `Wools.label` (ThingCategoryDef) | Workshop page only; both as mass nouns in the singular |
| bill / Details | задание / детали | Core Keyed `TabBills`, `AddBill`, `Details` | |
| styling station / dye | туалетный столик / краситель | Ideology `StylingStation.label`, Core `Dye.label` | |
| baby / child / adult | младенец / ребёнок / взрослый | Biotech Keyed `DevelopmentStage_*` | |
| preteen | ребёнок от 9 до 12 лет | Biotech `HumanlikePreTeenager.label` is `ребёнок`, the same word as for a child | The ages (Core `Races_Humanlike.xml`: 9, teenager at 13) tell the two size rows apart, so the children's row says `до 9 лет` |
| entities | твари | Anomaly `Entities.pawnsPlural` | `тёмные феномены` is the faction and the codex section |
| (un)discovered entity | (не)обнаруженная тварь; `Скрывать необнаруженных тварей` | Anomaly Keyed `VoidMonolithRequiresDiscoveryShort` `Необнаруженные твари`, `MessageEntityDiscovered` `Обнаружена новая тварь` | The codex tile (`UndiscoveredEntity`) says `Тварь не найдена`, a sentence that does not fit a label |
| insectoids / mechanoids / dryads / drones | инсектоиды / механоиды / дриады / дроны | Core, Ideology `DryadPlural`, Odyssey `Drone_*` | |
| fish | рыбы (acc. рыб) | Odyssey `Fish.label` | |
| downed | обездвижен | Anomaly Keyed `EntityDowned`, Biotech `MechControllerDowned` | |
| tainted | снято с трупа | Core Keyed `WasWornByCorpse`, `NotTainted` | |
| raider / the colony | налётчик / поселение | Biotech `Difficulty_ChildRaidersAllowed_Label`; upstream row | |
| blunt weapon | дробящее оружие | Core `MeleeBlunt.label` `дробящее ближнего боя` | Workshop FAQ |
| enabled / disabled | включено / отключено | Core Keyed `Enabled`, `Disabled` | |
| cells | {0} кл | Core `MoveSpeed.formatString` `{0} кл/с` | No full stop, as in the move speed |
| outfit stand | стойка для одежды (f.) | Odyssey `Building_OutfitStand.label`; taking a thing off it is `убрать со стойки`, Odyssey Keyed `EjectApparelTooltip` | |
| childish (The Sims Traits' trait) | ребячливый; as a trait, черта «ребячливость» | Coined, the mod ships English only; pending native review | Core's trait labels are nouns and never adjectives (`трудолюбие`, `доброта`), so the cited trait is a noun. Not `инфантильный`, which is a reproach |
| put toys away / back to storage | убирать на место (label), отнести обратно на склад (tooltip) | `склад` per Core Keyed `Stockpile`, `TabStorage`; `убирать на место` is ordinary Russian for tidying up | |
| forced to wear | приказать надеть | Core Keyed `ForceWear` `Надеть ...`, the order the player clicks | `принудительно` (Core `ApparelForcedLower`) is the mark in the outfit column |
| Misc | Прочее | Core Keyed `MiscRecordsCategory` | |

## Label composition and `WordInfo`

- `PLT_ToyLabel` is `плюшевая игрушка «{0}»`, the form of a toy shop listing.
  The quoted animal stays nominative, so any label fits. An agreeing
  `плюшевый олень` would need the animal's gender, which a string argument
  does not carry.
- `1.7/Languages/Russian/WordInfo/` holds `case.txt`, `plural.txt` and
  `Gender/Female.txt` rows for the toy and the unfinished toy. The worker's
  case lookup falls back to the longest leading part of a label that has a
  row and keeps the rest (`LanguageWorker_Russian.TryLookUp`, 1.7.5041), so
  `{lookup: ...; Case; 3}` in vanilla's `ForceWear`, `ForceTargetToWear` and
  `RecipeMake` gives `плюшевую игрушку «олень»` for every animal. The head
  noun must therefore stay first in the label.
- A nicknamed toy (`Белла, плюшевая игрушка`) starts with the name and
  misses the lookup, so it stays nominative there, its name in lowercase.
  The plural lookup is exact and covers only the two bare def labels.

## Phrasing

- Toggles: `Если включено, ... Если отключено, ... По умолчанию: {0}.`
  (Core `SmoothCameraJumpsDesc`), consequence in the future tense.
- Social log: present tense, as Core's interactions, so no gender rules;
  `свою` replaces the possessive symbol. Both names are always subjects
  (`..., а [RECIPIENT_nameDef] смотрит`): a name is never declined, and a
  reader noticed it in a dative or instrumental slot at once.
- Statue: `[plushtoy]` is always accusative and quotes the animal like the
  label. No rule uses the subject's name, which could not be declined.
- Counts are written `{0} из {1}` after a colon to avoid numeral agreement.
- Workshop joke: the lobster is `И опять на завтрак чёрная икра!`, an echo of
  the customs officer's caviar complaint in the film «Белое солнце пустыни».

## For a native speaker to check

- `показатель «Работа»` on the Workshop page: clear to a reader who has not
  opened the health tab?
- `бантик` against `бант` in the settings rows.
- `хвастовство плюшевой игрушкой` as the interaction's label.

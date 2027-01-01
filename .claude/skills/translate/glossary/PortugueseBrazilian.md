# Brazilian Portuguese, Plush Toys-specific terminology

First pass 2026-12-25, machine-assisted, pending native review. Mechanics, style
and shared vocabulary: `l10n/languages/PortugueseBrazilian.md`.

## Terms

| English | Translation | Grounding | Notes |
|---|---|---|---|
| plush toy (def label) | bichinho de pelúcia (m.) | coined: vanilla has no plush toy | The everyday Brazilian name; the diminutive is lexical, not cute |
| toy (short form in settings and prose) | pelúcia (f.), pl. pelúcias | coined | The usual one-word name. `brinquedo` is kept for the general sense (toy box, the def description) |
| Plush Toys! (title, `PLT_SettingsCategory`) | Bichinhos de Pelúcia! | coined | Equals line 1 of the Workshop page |
| ribbon | laço | coined: no vanilla ribbon | The bow. `fita` would be the uncut strip |
| toy play | brincar com pelúcia | Biotech `Play.label` "brincar"; LearningDesireDef labels are infinitives (`Radiotalking` "falar no rádio") | |
| toy box | caixa de brinquedo | Biotech `ToyBox.label` | |
| learning rate (toy box line, toy play description) | taxa de aprendizado | Biotech `Blackboard` inspectString | |
| learning rate bonus (slider) | Bônus no fator de aprendizado | Biotech `LearningRateFactor.label` "fator de aprendizado" | The slider changes this stat |
| toy types / the seven toggles | tipos de pelúcia / categorias | coined | `tipos` counts the individual kinds; the toggles are categories in `PLT_ToyTypesSummaryNone` |
| fainter | com traços mais finos | coined | Outline weight, not faded colour, so not `apagadas` |
| rest rate | taxa de descanso | Core `RestRateMultiplier.label` "multiplicador de taxa de descanso" | |
| manipulation / mood | manipulação / humor | Core `Manipulation.label`, `Mood.label` | |
| preteen | pré-adolescente | Biotech `HumanlikePreTeenager.label` | |
| cloth | pano | Core `Cloth.label` | never `tecido` |
| textiles | têxteis (m. pl.) | Core `Textiles.label` (ThingCategoryDef) | The material group a toy is made from. Never `tecidos`, which would leave out leather |
| leather / wool (page) | couro / lã | Core `Leathers.label` "couros", `Wools.label` "lãs" (ThingCategoryDef); singular as in `Leather_Plain.label` "couro liso", `WoolSheep.label` "lã de ovelha" | Singular mass nouns in prose |
| crafting spot | ponto de fabricação | Core `CraftingSpot.label` | |
| tailor bench | mesa de alfaiate | Core `HandTailoringBench.label`, `ElectricTailoringBench.label` | |
| bill / details | tarefa / detalhes | Core Keyed `TabBills`, `Details` | |
| unfinished | inacabado | Core Keyed `UnfinishedItem`, `UnfinishedApparel.label` | |
| tainted | contaminado(a) | Core `AllowDeadmansApparel.description`, Keyed `NotTainted` | |
| downed | abatido | Core `Downed.label` | |
| styling station | estação de estilismo | Ideology `StylingStation.label` | |
| insectoid / mechanoid / dryad / entity / drone | insetoide / mecanoide / dríade / entidade / drone | Core `DefeatedInsectHive` stage label; Biotech Keyed `Mechanoid`; Ideology `DryadPlural`; Anomaly `Entities.label`; Odyssey `Drone_Hunter.label` | |
| fish | peixes | Odyssey `Fish.label` | |
| storage | armazenamento | Core Keyed `MessageAlreadyInStorage` | |
| work to make | trabalho para fazer | Core `WorkToMake.label` | |
| Show ... (toggle) | Exibir ... | Core Keyed `ShowApparel`, `ShowHeadgear` | |
| Hide ... (toggle) | Esconder ... | Core Keyed `CommandHideLabel` "Esconder", `HideAllZones` | In tooltips a hidden toy or ribbon `ficará oculto(a)` |
| Misc | Diversos | Core `PawnMisc.label` | |
| held (layer) | na mão | coined, beside Core "pele", "meio", "exterior" | |
| held / not being held | na mão / fora da mão | coined | One pair across all settings |
| raider / blunt weapon (page) | invasor / arma contundente | Ideology `Raider_All.label`; Core `MeleeWeapon_Warhammer.description` "impactos contundentes" | |
| outfit stand | expositor de roupas (m.) | Odyssey `Building_OutfitStand.label` "Expositor de Roupas" | Lowercase in prose. Odyssey Keyed `OutfitStandEmpty` and `EjectApparelTooltip` say "suporte de roupas"; the building's own label wins |
| undiscovered entity (label) | entidade desconhecida | Anomaly Keyed `UndiscoveredEntity` "Entidade desconhecida" | The codex's own name for it |
| discover (an entity) | descobrir (`entidades que você ainda não descobriu`) | Anomaly Keyed `UndiscoveredEntityDesc` "Você não descobriu esta entidade.", `MessageEntityDiscovered` | Tooltips say it this way, which also explains the label's `desconhecidas` |
| childish (The Sims Traits' trait) | infantil, pl. infantis | coined: that mod ships English only | Pending native review. `traço infantil` with Core Keyed `Traits` "Traços" |
| put away / take back to storage | guardar / levar de volta ao armazenamento | coined, on Core Keyed `MessageAlreadyInStorage` "armazenamento" | |
| forced to wear | forçado a vestir | Core Keyed `ForceWear` "Forçar a vestir {1_labelShort}", `ForcedApparel` "Vestuário Forçado" | `vestir` is odd for a toy but is the menu's verb |

## Phrasing decisions

- **Toy label:** `{0} de pelúcia` ("cervo de pelúcia", "raposa ártica de pelúcia").
  Agrees with nothing, so it holds for any label and gender.
- **Unfinished toy in play:** Core's `UnfinishedItem` is a fixed masculine, so a feminine
  animal gives "raposa ártica de pelúcia inacabado". The template is vanilla's.
- **Toggles:** `Quando ativado, ... Quando desativado, ... Padrão: {0}.` with the
  masculine words `ativado` / `desativado`. Consequences are in the synthetic future.
- **Statue rules:** `uma pelúcia de [ANIMAL_label]`, with `chamada` agreeing with the fixed
  noun `pelúcia`. `[ANIMAL_indefinite]` defaults to masculine for animals outside the gender
  lists, so it is not used.
- **Show-off log:** `o bichinho de pelúcia`, no possessive: `[INITIATOR_possessive]` resolves
  to a bare article in pt-BR and `seu` could be read as the recipient's. `para` avoids the
  contraction with `a`.
- **Workshop joke:** the lobster becomes "Minha picanha está macia demais!", the Brazilian
  luxury cut. "Que bicho vai dar" plays on the jogo do bicho idiom.

## For a native speaker to check

- `na mão` as an apparel layer name on the info card.
- `Ao ser abatido ou morrer` as a section heading.
- `variação {0}` and `versão mais velha` in the animal picker.
- `infantil` for the childish trait of The Sims Traits, and `Adultos infantis` in the toggle label.

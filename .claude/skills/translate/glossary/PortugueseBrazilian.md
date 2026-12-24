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
| toy types / the six toggles | tipos de pelúcia / categorias | coined | `tipos` counts the individual kinds; the toggles are categories in `PLT_ToyTypesSummaryNone` |
| fainter | com traços mais finos | coined | Outline weight, not faded colour, so not `apagadas` |
| rest rate | taxa de descanso | Core `RestRateMultiplier.label` "multiplicador de taxa de descanso" | |
| manipulation / mood | manipulação / humor | Core `Manipulation.label`, `Mood.label` | |
| preteen | pré-adolescente | Biotech `HumanlikePreTeenager.label` | |
| cloth | pano | Core `Cloth.label` | never `tecido` |
| crafting spot | ponto de fabricação | Core `CraftingSpot.label` | |
| tailor bench | mesa de alfaiate | Core `HandTailoringBench.label`, `ElectricTailoringBench.label` | |
| bill / details | tarefa / detalhes | Core Keyed `TabBills`, `Details` | |
| unfinished | inacabado | Core Keyed `UnfinishedItem`, `UnfinishedApparel.label` | |
| tainted | contaminado(a) | Core `AllowDeadmansApparel.description`, Keyed `NotTainted` | |
| downed | abatido | Core `Downed.label` | |
| styling station | estação de estilismo | Ideology `StylingStation.label` | |
| insectoid / mechanoid / dryad / entity / drone | insetoide / mecanoide / dríade / entidade / drone | Core `DefeatedInsectHive` stage label; Biotech Keyed `Mechanoid`; Ideology `DryadPlural`; Anomaly `Entities.label`; Odyssey `Drone_Hunter.label` | |
| storage | armazenamento | Core Keyed `MessageAlreadyInStorage` | |
| work to make | trabalho para fazer | Core `WorkToMake.label` | |
| Show ... (toggle) | Exibir ... | Core Keyed `ShowApparel`, `ShowHeadgear` | |
| Misc | Diversos | Core `PawnMisc.label` | |
| held (layer) | na mão | coined, beside Core "pele", "meio", "exterior" | |
| held / not being held | na mão / fora da mão | coined | One pair across all settings |
| raider / blunt weapon (page) | invasor / arma contundente | Ideology `Raider_All.label`; Core `MeleeWeapon_Warhammer.description` "impactos contundentes" | |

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

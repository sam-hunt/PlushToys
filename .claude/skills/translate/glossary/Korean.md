# Korean: Plush Toys glossary

First pass, 2026-12-25, grounded in the Core, Biotech, Ideology, Anomaly and
Odyssey Korean tars. No native review yet. Josa mechanics, style rules and the
common vocabulary live in `l10n/languages/Korean.md`.

## Terms

| English | Korean | Grounding | Notes |
|---|---|---|---|
| plush toy | 봉제 인형 | coined: the everyday retail term, vanilla ships none | Also the mod's name and Workshop title. Ideology has `[Animal] 인형` in a rule pack (`thrownObject`, `RulePacks_Ideo_Description`), so an animal name set before 인형 is vanilla's own shape |
| Plush Toys! (the mod's name, `PLT_SettingsCategory`) | 봉제 인형! | the core term in the form a title takes, with the English name's exclamation mark | Line 1 of the Workshop page |
| toy (ours) | 인형 | short form of the above | Used in settings and on the Workshop page |
| toy box | 장난감 상자 | Biotech `ToyBox.label` | 장난감 only here |
| toy play | 인형놀이 | Biotech `Interactions_Social`, rule string `babyGame->인형놀이` | One word, no space |
| ribbon | 리본 | coined, vanilla has none | |
| held (apparel layer) | 손에 든 물건 | coined | Core's layers are nouns (내의, 외투, 머리장비); 손장비 would read as gloves |
| manipulation | 조작 능력 | Core `Manipulation.label` 조작; 조작 능력 in vanilla prose | |
| mood | 기분 | Core `Mood` | |
| rest rate multiplier | 수면 효율 | Core `RestRateMultiplier.label` | Row: 수면 효율 보너스 |
| learning rate bonus | 학습 속도 보너스 | Biotech `SchoolDesk` inspect string | |
| learning rate (inspect line, description) | 학습률 | Biotech `Blackboard` inspect string | |
| learning activity | 학습 활동 | Biotech `Learning.description` | |
| baby / child / adult | 아기 / 어린이 / 성인 | Core `LifeStageDef` labels | Prose on the Workshop page, in descriptions: 아이, 어른, as vanilla prose does |
| preteen | 9~12세 어린이 | Biotech `HumanlikePreTeenager.label` = 어린이 | Same word as `HumanlikeChild`, so the size rows tell the two apart by age; the child row says 9세 미만 어린이 |
| cloth | 천 | Core `Cloth.label` | |
| textiles | 옷감 | Core `Textiles.label` (ThingCategoryDef) | The material group: cloth, leather, wool and the rest. 천 is the one material |
| leather / wool | 가죽 / 털 | Core `Leathers.label`, `Wools.label` (ThingCategoryDef) | Workshop page only. 양털 is sheep's wool alone (Core `WoolSheep.label`) |
| crafting spot / tailor bench | 간이 제작 장소 / 재봉 작업대 | Core labels | |
| bill | 계획서 | Core `TabBills`, `AddBill` | |
| unfinished | 미완성 | Core `UnfinishedItem` | |
| work to make | 제작 작업량 | Core `WorkToMake.label` | |
| normal quality | 평범 품질 | Core `QualityCategory_Normal` | |
| tainted | 유품 | Core `AllowDeadmansApparel.label` (유품 옷 허용) | Row: 사망 시 인형을 유품으로 취급. 오염 (Core `IncludeTainted`) is avoided: in Biotech it is the word for pollution |
| downed | 쓰러짐 | Core `Downed.label` | |
| styling station | 화장대 | Ideology `StylingStation.label` | |
| insectoid / mechanoid / dryad / entity / drone | 곤충 / 메카노이드 / 나무지기 / 실체 / 드론 | Core `Insect.pawnSingular`, `Mechanoid.label`; Ideology `DryadPlural`; Anomaly `EntitiesSection`; Odyssey `Drone.label` | |
| fish | 물고기 | Odyssey `Fish.label` | Not 생선, which is fish as food |
| raider | 습격자 | Core `Difficulty_RaidLootPointsFactor_Info` | |
| prisoner | 수감자 | Core `Prisoner` | |
| blunt weapon | 둔기 | Core weapon tool labels | |
| statue | 조각상 | Odyssey `Statue.label` | |
| cells (`{0}c`) | {0}칸 | Core `MoveSpeed.formatString` | |
| enabled / disabled | 활성화됨 / 비활성화됨 | Core `Enabled`; Odyssey hack inspect string | Core `Disabled` 사용 안 함 does not pair with the frame |
| requires {0} | {0} 필요 | Anomaly `HoldingPlatformRequiresStrength` | |
| outfit stand | 의상 거치대 | Odyssey `Building_OutfitStand.label` | 거치대 alone once named. A toy is put on it with 놓다, as in Odyssey `PutApparelOnOutfitStand.reportString` |
| undiscovered entity | (아직) 발견하지 못한 실체 | Anomaly Keyed `UndiscoveredEntity`, `UndiscoveredEntityDesc` | |
| childish (The Sims Traits' trait) | 아이 같은; the trait itself '아이 같음' 특성 | coined, pending native review: the mod ships English only | 유치한 is avoided as an insult. The trait shows in game as "Childish" |
| trait | 특성 | Core Keyed `Traits`; `특성을 지닌` in `MessageInsectTameDesignated` | |
| put away / take back to storage | 정리 / 보관 장소에 다시 가져다 두다 | 보관 장소 from Core Keyed `TheOnlyAvailableFoodIsInStorageOfHigherPriority`; the verbs are coined | 저장구역 (Core `Stockpile`) is the zone alone and leaves out shelves |
| force to wear | 강제 착용 | Core Keyed `ForceWear` | Prose: 강제 착용을 지시한 인형 |

## Phrasing decisions

- **Toy label:** `{0} 봉제 인형`. Plain apposition, right for any animal label
  and needing no josa.
- **Toggle frame:** `활성화하면 …. 비활성화하면 …. 기본값: {0}.`, vanilla's own
  frame (`SmoothCameraJumpsDesc`), not the 켜면 / 끄면 of the warcasket mods.
- **Counts:** a number is always followed by a fixed counter (가지, 칸), so no
  particle touches a digit.
- **Social log:** nominal endings (`-함.`, `-줌.`), `[X_nameDef](이)가`,
  `에게`. The possessive is 자신의 once and dropped elsewhere.
- **Statue pack:** `[plushtoy]` always ends in 인형, so its particle is
  literal (을, 이). A nickname reads `'[TOY_name]'(이)라는 이름의`; the marker
  sees through ASCII single quotes. A nickname ending in the digit 0, 1, 3,
  6, 7 or 8 takes the wrong form. The hand is 손, never 한 손, since
  vanilla's text may already use 한 손 and 다른 손.
- **Workshop joke:** the buttery lobster becomes `투뿔 한우가 입에서 너무 살살
  녹아요!` (top-grade beef that melts in the mouth), the stock Korean luxury
  praise turned into a complaint. Punchline: `내 게임은 내 마음대로!`

## For a native reviewer

- 손에 든 물건 as an apparel layer.
- 9~12세 어린이 and 9세 미만 어린이 in the size rows.
- 상상 놀이 for "play pretend" in the toy play description.
- 유품 for a tainted toy.
- 나이 든 모습 for the older look of an animal or a mechanoid.
- 봉제 인형을 구경함 as the thought of someone shown a toy.
- The Workshop joke.

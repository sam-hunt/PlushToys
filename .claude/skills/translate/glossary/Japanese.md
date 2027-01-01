# Japanese glossary, Plush Toys

Machine-assisted first pass, pending native review. Shared mechanics and vocabulary are in
`l10n/languages/Japanese.md`.

## Terms

| English | Japanese | Grounding | Notes |
|---|---|---|---|
| plush toy, toy, Plush Toys (title) | ぬいぐるみ | Ideology `IdeoStoryPatternDef` pack, `[Animal]のぬいぐるみ` | The everyday word. Also used for the short "toy", so おもちゃ only means the toy box or a toy in general |
| Plush Toys! (the mod's name, `PLT_SettingsCategory`) | ぬいぐるみ！ | the core term in the form a title takes, with the English name's exclamation mark | Line 1 of the Workshop page. Full-width ！, as the page's headings use |
| {0} plush toy | {0}のぬいぐるみ | same rule | |
| toy box | おもちゃ箱 | Biotech `ToyBox.label` | |
| toy play | ぬいぐるみ遊び | coined, on `Play.label` 遊び | Label, toy box line and Workshop page |
| ribbon | リボン | coined, no vanilla term | |
| held (apparel layer) | 手持ち | coined | Beside Core 下着, 上着, 帽子 |
| manipulation | 指の機能 | Core `Manipulation.label` | |
| mood | 心情 | Core `Mood.label` | |
| rest rate bonus | 休息しやすさボーナス | Core `RestRateMultiplier.label` 休息しやすさ | |
| learning rate (bonus) | 学習速度(ボーナス) | Biotech `Blackboard` and `SchoolDesk` inspect strings | The stat `LearningRateFactor` itself is 学習率係数 |
| learning activity | 学習活動 | Biotech `Learning.description` | |
| baby / child / adult | 赤ん坊 / 子供 / 大人 | Biotech Keyed `Baby`, `DevelopmentStage_Child`, `DevelopmentStage_Adult` | |
| preteen | 9歳以上の子供 | ages of the life stage | See below |
| cloth | 布 | Core `Cloth.label` | |
| textiles | 織物 | Core `Textiles.label` (ThingCategoryDef) | The word means woven goods, so running text that lists 革 under it says 「織物」に分類される素材 |
| leather | 革 | Core `Leathers.label` (ThingCategoryDef) | Workshop page only |
| wool | 毛, 動物の毛 | Core `Wools.label` (ThingCategoryDef) 毛 | Workshop page only, 動物の毛 in running text. Not 羊毛, which is sheep wool alone (`WoolSheep.label`) |
| crafting spot / tailor bench | 工芸作業場 / ミシン台 | Core `CraftingSpot.label`, `HandTailoringBench.label` | The electric bench is 電動ミシン台 |
| bill / Details | 加工 / 詳細 | Core Keyed `TabBills`, `Details` | 加工の詳細画面 as in `GameplayTips.RenamingBills` |
| unfinished X | X(未完成) | Core `UnfinishedApparel.label` | |
| work to make | 工数 | Core `WorkToMake.label` | |
| normal (quality) | 標準品 | Core `QualityCategory_Normal` | |
| tainted | 穢れた, 穢れる | Core `DeadMansApparel` | |
| downed | ダウン | Core Keyed `Difficulty_EnemyDeathOnDownedChanceFactor_Info` | |
| styling station | 化粧台 | Ideology `StylingStation.label` | |
| pastel | パステルカラー | Core `Structure_*Pastel` パステル〜 | |
| insectoid | 虫 | Core `Insect.pawnSingular`, `CorpsesInsect.label` | |
| mechanoid / dryad / drone | メカノイド / ドライアド / ドローン | Core, Ideology `DryadPlural`, Odyssey `Drone.label` | |
| fish | 魚 | Odyssey `Fish.label` | |
| entity | 「存在」 | Anomaly `Entities.label` | The brackets are part of vanilla's term |
| undiscovered entity | 未知の「存在」 | Anomaly Keyed `UndiscoveredEntity` | In a sentence, まだ発見していない「存在」 (Anomaly Keyed `UndiscoveredItemDesc`) |
| outfit stand | 衣服スタンド | Odyssey `Building_OutfitStand.label` | The kid outfit stand is 子供服スタンド |
| statue | 像, 彫像 | Odyssey `ArtDescription_Statue` | |
| raider | 襲撃者 | Core `QuestPartRaidsDelayDesc` | |
| blunt weapon | 鈍器 | Core `Blunt.deathMessage` | |
| cells, c | セル | Core `MoveSpeed.formatString` | |
| Misc / default / enabled / disabled | その他 / デフォルト / 有効 / 無効 | Core | |
| mod settings | Mod 設定 | Core Keyed `ModSettings` | |
| childish (trait, The Sims Traits) | 子供っぽい | coined, the mod ships English only | The trait is 「子供っぽい」性格, with 性格 from Core Keyed `Traits` 才能・性格 |
| storage | 保管場所 | Core Keyed `StockpilePlural` | |
| put away / take back to storage | 片付ける / 保管場所に戻す | coined, no vanilla term | Label / tooltip |
| forced to wear | 着用を強制 | Core Keyed `ApparelForcedLower` 服装を強制 | 着用, since a toy is not 服装. The menu option `ForceWear` is 着させる |

## Phrasing decisions

- **Preteens and children.** Vanilla labels the 3 to 8 stage 少年 and the preteen stage 子供, so
  the literal labels would mislead. The rows say 9歳以上の子供 and 9歳未満の子供.
- **Never** is 変更不可: vanilla's 決して does not stand alone as an option.
- **Any animal** is ランダムな動物 (as Core `RandomPet`), since each toy is a random animal.
- **Toggles:** 有効にすると,….無効にすると,….デフォルト: {0}.
- **Statue:** the nickname follows the noun, `[ANIMAL_label]のぬいぐるみ「[TOY_name]」`, so that it
  cannot read as the animal's name. Plain form, as vanilla's statue text. A named toy's label is
  built the same way, `{1}「{0}」`, in place of the bare comma the game puts in a persona weapon's
  label.
- **種類 and カテゴリー:** 種類 counts the kinds a toy can look like; the toggles that group them are
  カテゴリー (Anomaly Keyed `KnowledgeCategory`) where a sentence speaks of both.
- **Fainter** is a thinner outline (輪郭線が細い), not 薄い, which reads as faded colour.
- **Social log:** the possessive is dropped; one rule says 自分の.
- **Punctuation:** in game ASCII `,` and `.` with no space after, as vanilla. The Workshop page
  uses 、。！？ as ordinary Japanese web text does.
- **Workshop joke:** the lobster is 大トロ (fatty tuna) with too much fat, ending the run of 〜すぎ.
  The punchline is あなたのゲームなんですから、ルールを決めるのはあなたです。

## For a native speaker to check

- 別パターン{0} (alternate look) and 高齢 (older look, mechanoids included) in the animal picker.
- 手持ち for the apparel layer.
- 子供っぽい for The Sims Traits' childish trait, which the game itself shows in English.
- 着用を強制 for a toy the player forced someone to wear.
- 指の機能 on the Workshop page: vanilla's term, but odd to anyone who plays in English.
- The 大トロ joke and its punchline.

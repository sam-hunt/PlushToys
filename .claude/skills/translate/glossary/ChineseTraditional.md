# Traditional Chinese glossary, Plush Toys

Grounded against the zh-Hant Core and DLC tars. No entry has had native
review. Shared mechanics and vocabulary: `l10n/languages/ChineseTraditional.md`.

## Terms

| English | Use | Grounding | Notes |
|---|---|---|---|
| plush toy; Plush Toys (title) | 絨毛玩偶 | coined; 玩偶 is Ideology's word for a stuffed animal (`RulePacks_Ideo_Description.xml`, 一個填充[Animal]玩偶) | 絨毛玩偶 is the everyday Taiwan name. Same in singular and title |
| Plush Toys! (the mod's name, `PLT_SettingsCategory`) | 絨毛玩偶！ | the core term in the form a title takes, with the English name's exclamation mark | Line 1 of the Workshop page. Full-width ！ |
| toy (short form) | 玩偶 | as above | 玩具 stays for the toy box, Biotech `ToyBox.label` 玩具箱. Classifier 隻 |
| ribbon | 蝴蝶結 | coined, no vanilla hit | the art is a bow; 緞帶 would be a plain strip |
| toy play | 玩偶家家酒 | coined; siblings are Biotech `LearningDesireDef` labels (地板塗鴉, 觀摩工作) | 扮家家酒 is "play pretend", as in the description |
| hold / held (layer) | 抱著 / 手持 | Odyssey `RulePacks_Art_Statues.xml` 雕像單手抱著[Animal]; layer beside Core `OnSkin.label` 貼身 | 拿著 only where the text means a thing in the hand |
| holder | 持有者 | upstream table | |
| baby / child / adult | 嬰兒 / 兒童 / 成人 | Biotech `HumanlikeBaby.label`, Core Keyed `Child`, `Adult` | |
| preteen | 青春期前兒童 | Biotech `HumanlikePreTeenager.label` 青春期前 | the label is attributive, so 兒童 is added |
| manipulation | 操作 (prose 操作能力) | Core `Manipulation.label` | |
| rest rate bonus | 休息效率加成 | Core `RestRateMultiplier.label` 休息效率 | |
| learning rate bonus (setting) | 學習速度加成 | Biotech `LearningRateFactor.label` 學習速度 | the row changes that stat |
| learning rate (toy box line, activity) | 學習效率 | Biotech `Blackboard` inspectString 學習效率 | vanilla itself uses two words |
| cloth | 棉布 | Core `Cloth.label` | |
| textiles | 紡織品 | Core `Textiles.label` (`ThingCategories.xml`) | not 織物, which is the stuff category `Fabric.label` |
| leather (prose) | 皮革 | Core `Leathery.noun`, `Stat_Race_LeatherType_Desc` | the category `Leathers.label` is 毛皮, which reads as fur beside cloth and wool |
| wool (prose) | 羊毛 | Core `Stat_Animal_WoolAmountDesc`, `Alpaca.description`; items are `WoolSheep.label` 綿羊毛 | the category `Wools.label` is 毛線, which reads as knitting yarn |
| crafting spot / tailor bench | 手工製作點 / 裁縫桌 | Core `CraftingSpot.label`, `HandTailoringBench.label` | |
| bill / Details | 工作 / 細項 | Core Keyed `AddBill`, `Details` | written 工作細項 so it is not read as "while working" |
| unfinished plush toy | 絨毛玩偶半成品 | Core `UnfinishedApparel.label`, Keyed `UnfinishedItem` {0}半成品 | |
| tainted | 污穢 | Core Keyed `NotTainted`, `DeadMansApparel` description | |
| downed | 倒地 | Core `Downed.label` | |
| styling station | 梳妝台 | Ideology `StylingStation.label` | |
| insectoid / mechanoid / dryad / entity / drone | 蟲族 / 機械族 / 樹精 / 實體 / 無人機 | Core `Spelopede.description`, `Mechanoid.label`; Ideology `DryadPlural`; Anomaly `Entities.label`; Odyssey `Drone.label` | |
| fish | 魚類 | Odyssey `Fish.label` 魚 | 類 marks the category |
| raider | 襲擊者 | Core `GameplayTips.DroppingChunksWillForceDoorsOpen` | |
| blunt weapon | 鈍擊武器 | Core `BluntDamageMultiplier.description` | |
| apparel | 衣物 | Core `Apparel.label` | |
| cells unit | {0}格 | Core `MoveSpeed.formatString` {0}格/秒 | |
| pastel | 粉彩色 | coined; Core has only 粉藍色, 粉綠色 | |
| look (what a toy resembles) | 造型 | coined | |
| not being held (label) / in storage | 放置中 / 儲存起來 | Core Keyed `TabStorage` 儲存 | 儲存區 is only a stockpile zone and would leave out shelves |
| toy types: counted kinds / the toggles | 種 (玩偶種類) / 類別 | coined | |
| fainter (outline) | 輪廓不明顯 | coined | about line weight, not colour |
| shader | 著色器 | coined, the usual Taiwan term | |
| Compatibility / Misc | 相容性 / 雜項 | 相容 in Core prose; `ItemsMisc.label` | |
| outfit stand | 服裝架 | Odyssey `Building_OutfitStand.label` | Keyed `OutfitStandEmpty` says 裝備架; the building's label wins. The child-sized one is 兒童服裝架 |
| undiscovered entity (label) / not discovered yet (prose) | 未探索實體 / 尚未發現的實體 | Anomaly Keyed `UndiscoveredEntity`, `UndiscoveredEntityDesc` 你尚未發現此實體 | vanilla itself uses two words |
| trait | 特性 | Core Keyed `Traits` | not Odyssey's weapon-trait 特質. With a person: 帶有…特性 (`DrugUsageTipForJoy`) |
| childish (The Sims Traits' trait) | 孩子氣 | coined, pending native review; that mod ships English only, no vanilla hit | 幼稚 is a put-down |
| put away (label) / take back to storage (prose) | 收起 / 放回儲存的地方 | 收起 as in Core 把TargetA收起; 儲存 is Core Keyed `TabStorage` | 儲存區 is only a stockpile zone |
| forced to wear | 強制裝備 | Core Keyed `ForcedApparel`, `ForceEquipApparel` | |

## Phrasing decisions

- **Labels:** `{0}絨毛玩偶`, solid and unquoted, as an ordinary compound
  (哈士奇絨毛玩偶). An untranslated modded label also sits solid.
- **Named toy:** `{0}, {1}` keeps the ASCII comma, because
  `CompGeneratedNames` joins a persona weapon's name with a hard-coded `", "`.
- **Toggles:** 啟用時，…。停用時，…。預設值：{0}。 with 啟用 / 停用.
- **Suffixes** are ASCII parentheses set solid, without the English leading
  space. DLC names: (需要「生機」DLC).
- **Show-off log:** 自己的 replaces `INITIATOR_possessive`, since 他的 could
  also mean the recipient's.
- **Statue:** `ANIMAL_label` with a written 一隻, since the language has no
  article. A nickname takes 「」.
- **Workshop:** the heading 玩偶抱好抱滿！ plays on the Taiwan phrase
  "X好X滿". The buttery lobster became 連我珍奶裡的珍珠都太多了！ (too many
  pearls in my bubble tea).

## For native review

A blind native-style read was applied to the first pass's text, and the strings added
since (the info card's animal row and the outfit stand, undiscovered entity and childish
adult toggles) had the translator's own read alone; still open to a real one:
絨毛玩偶 against 絨毛娃娃 or 布偶; 玩偶家家酒 as a label; 抱好抱滿 and the
bubble tea joke; 其他外觀{0} and 較老 in the animal picker; 孩子氣 for the
childish trait.

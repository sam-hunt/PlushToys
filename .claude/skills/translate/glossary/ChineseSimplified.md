# Simplified Chinese glossary, Plush Toys

First pass: machine-assisted generation, 2026-12-25, then revised after a blind
machine read of the Chinese alone. No human native review yet.
Vanilla terms are grounded against the 1.7 `ChineseSimplified (简体中文).tar`
of Core, Royalty, Ideology, Biotech, Anomaly and Odyssey. No WordInfo files:
Chinese labels do not inflect.

## Terms

| English | Simplified Chinese | Grounding | Notes |
|---|---|---|---|
| plush toy, Plush Toys (title) | 毛绒玩偶 | coined | The everyday word for a stuffed animal. Not 毛绒玩具: see the label section |
| Plush Toys! (the mod's name, `PLT_SettingsCategory`) | 毛绒玩偶！ | the core term in the form a title takes, with the English name's exclamation mark | Line 1 of the Workshop page. Full-width ！ |
| toy (short form) | 玩偶 | coined | One word everywhere, measure word 只. 玩具 stays for the vanilla toy box alone |
| ribbon | 蝴蝶结 | coined, no vanilla term | Names the bow the player sees, not a loose 丝带 |
| toy play | 过家家 | coined | The native word for children's pretend play; sits beside Biotech 野游, 白日梦, 听课. Report string follows 正在野游。 |
| held (apparel layer) | 手持 | coined | Beside Core 贴身, 夹层, 外套, 头饰 |
| holding a toy / held toy | 拿着玩偶 / 手中的玩偶 | vanilla prose 手中, 拿着 | |
| toy box | 玩具盒 | Biotech `ToyBox.label` | |
| learning rate (toy box, activity) | 学习速率 | Biotech `Blackboard` inspectString and description | |
| learning rate factor (settings row) | 学习效率 | Biotech `LearningRateFactor.label` | Vanilla itself uses two words; each slot follows its own analog |
| rest rate multiplier | 休息效率 | Core `RestRateMultiplier.label` 休息效率乘数 | Row: 休息效率加成 |
| manipulation / mood | 操作能力 / 心情 | Core `Manipulation.label`, `Mood.label` | |
| adult / child / baby | 成人 / 儿童 / 婴儿 | Core `Humanlike*` LifeStageDef labels | |
| preteen | 9至12岁儿童 | Biotech `HumanlikePreTeenager.label` 儿童 | Vanilla uses the same word as for child, so the age tells the two rows apart. Not 大龄儿童, a joking name for a childish adult |
| a toy's animal (what it looks like) | 造型; 做成哪种动物 | coined | 玩偶的动物 reads as an animal the toy owns. The button and inspect line stay 选择动物, 动物 |
| toy type / its toggle categories | 玩偶类型 / 类别 | coined | 类型 is the counted kind (husky, elk) |
| toys not being held | 放置的玩偶 | coined | |
| Force target to wear | 强制为目标穿戴 | Core Keyed `ForceTargetToWear` | Named on the Workshop page |
| older (`PLT_LookOlder`) | 老龄 | coined | Fits both an animal and a machine |
| normal quality | 一般品质 | Core `QualityCategory_Normal` | |
| work to make / work amount | 工作量 | Core `WorkToMake.label`, Keyed `WorkAmount` | |
| market value | 市场价值 | Core `MarketValue.label` | |
| cloth | 布 | Core `Cloth.label` | |
| textiles (the material group) | 织物 | Core `Textiles.label` | The amount a toy takes is 织物用量, beside 工作量 |
| leather / wool | 皮革 / 毛料 | Core `Leathers.label`, `Wools.label` | Workshop page only. Not 羊毛, which is sheep wool alone (Core `WoolSheep.label`) |
| crafting spot / tailor bench | 手工加工点 / 裁缝台 | Core `CraftingSpot.label`, `HandTailoringBench.label` | |
| bill / Details | 清单 / 详细 | Core Keyed `TabBills`, `Details` | |
| unfinished | 未完成的 | Core `UnfinishedApparel.label` | |
| tainted | 死者衣物 | Core Keyed `WasWornByCorpse` | A noun, so "become tainted" is 算作死者衣物 |
| downed | 倒地 | Core Keyed `DownedLower` 已倒地 | |
| styling station | 梳妆台 | Ideology `StylingStation.label` | |
| pastel | 淡色 | Core `Structure_Pink` 淡粉, `Structure_YellowPastel` 淡黄 | |
| insectoids | 虫族 | Core `Insect.pawnsPlural` | |
| mechanoids / dryads / entities / drones | 机械族 / 树精 / 实体 / 无人机 | Core `Mechanoid.pawnsPlural`, Ideology `DryadPlural`, Anomaly `EntitiesSection`, Odyssey `Drone.label` | |
| fish | 鱼类 | Odyssey `Fish_*` species labels (鲈鱼) | Not `Fish.label` 渔获, which is the catch |
| raiders | 袭击者 | Biotech `Difficulty_ChildRaidersAllowed_Label` 儿童袭击者 | |
| cells, `{0}c` | 格 | Core `CrawlSpeed.formatString` {0}格/秒 | |
| Never / Any time | 从不 / 随时 | Core Keyed `Never`; 随时 is plain usage (Ideology has 任意时候) | |
| enabled / disabled | 启用 / 禁用 | Core Keyed `Enabled`, `DisabledLower` | |
| requires | 需要 | Anomaly `HoldingPlatformRequiresStrength` 需要{0} | |
| mod, mod settings | Mod, Mod 设置 | Core Keyed `ModSettings` | Vanilla Keyed prefers Mod over 模组 |
| shader | 着色器 | no vanilla term; the standard graphics word | |
| outfit stand | 服装架 | Odyssey `Building_OutfitStand.label` | |
| undiscovered entity / not discovered yet | 未发现的实体 / 尚未发现 | Anomaly Keyed `UndiscoveredEntity`, `UndiscoveredEntityDesc` | Label takes the first, prose the second |
| trait | 特性 | Core Keyed `Traits` | |
| childish (The Sims Traits' trait) | 孩子气 | coined; the mod ships English only | In curly quotes when cited as the trait, “孩子气”特性; bare in a label. Pending native review |
| put a toy away / back to storage | 收好玩偶 / 放回储存点 | 储存点 from Core Keyed `NoEmptyPlaceLower`, 放回 from Odyssey Keyed `SwapOutfitDesc`; 收好 is plain usage | |
| forced to wear | 强制穿戴 | Core Keyed `ForceWear` | |

## Phrasing decisions

- **Toy label `{0}玩偶`.** Plain apposition fits any label, untranslated ones
  included (`Militor玩偶`). `{0}毛绒玩具` was avoided because wool is a vanilla
  item: 雪牛毛绒玩具 can be read as a toy of 雪牛毛 (Core `WoolMuffalo.label`),
  and 羊驼, 野牛, 乳齿象 have the same problem. The statue pack composes the toy
  the same way (`一只[ANIMAL_label]玩偶`).
- **Named toy `{0}, {1}`** keeps the ASCII comma that
  `CompGeneratedNames.TransformLabel` hard-codes for persona weapons.
- **Toggle frame:** 启用后，… 禁用后，… 默认：{0}。
- **Suffixes** use full-width parentheses with no leading space, as in
  裁缝台（电力）.
- **Social log:** 自己的 replaces `[INITIATOR_possessive]`, because 他的 could
  mean either pawn. The verb list ends in 了 so each fits before 自己的.
- **Statue sentence:** `{0}{1}`, no space between Chinese sentences.
- **Quotes:** 「」 for anything the player clicks (「详细」, 「Mod 设置」,
  「任意动物」) and for DLC names on the page: bare 有文化DLC reads as "educated".
- **Workshop joke:** the lobster becomes 我奶茶里的珍珠太多了！ (too many pearls in
  my milk tea), a complaint nobody means.
- **Workshop removal line:** 不建议中途移除 is the community's usual wording.

## For a native reviewer

- 过家家 for toy play: is it clear enough without 玩偶 in the label?
- 老龄 (`PLT_LookOlder`), which also covers worn, century-old mechanoids.
- The milk tea joke.
- 孩子气 for The Sims Traits' childish trait.

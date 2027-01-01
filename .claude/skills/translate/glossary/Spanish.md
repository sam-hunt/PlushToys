# Spanish (Castilian), Plush Toys glossary

Machine-assisted pass, 2026-12-25, pending native review; revised after a
blind read of the Spanish alone. Shared mechanics and vocabulary are in
`l10n/languages/Spanish.md`. "Vanilla" keys are from the 1.7 Castilian tars.

## Terms

| English | Spanish | Grounding | Notes |
|---|---|---|---|
| plush toy, toy | peluche (m.) | Ideology `RulePacks_Ideo_Description` (`[Animal] de peluche`) attests the word | The one word for "toy" everywhere. `juguete` (Biotech `ToyBox.label`) only as the genus in the item description |
| Plush Toys! (title, settings category) | ¡Peluches! | coined: what a toy shop calls the aisle | Workshop line 1 = `PLT_SettingsCategory`. The opening ¡ is required in Spanish |
| {0} plush toy | peluche de {0} | coined | see Label composition |
| unfinished plush toy | peluche sin acabar | Core Keyed `UnfinishedItem` (`{0} sin acabar`) | Matches the label in play. Not `inacabado` (`UnfinishedApparel.label`) |
| ribbon | lazo | coined, no vanilla term | A tied bow. Not `cinta` (a strip), not `arco` (weapon) |
| toy play (label) | jugar con peluches | shaped on Biotech `Radiotalking.label` (`hablar por radio`), `PlayWithBaby.label` | Reused in `PLT_ToyBoxToyPlay` and the Workshop page |
| show off a plush toy | presumir de peluche | coined idiom | Verb label as Core `RomanceAttempt.label` (`coquetear`) |
| holding (a toy) | con un peluche en la mano; llevar | coined | Label shape as Core `EnvironmentCold` (`con frío`) |
| held (layer) | en la mano | coined | Vanilla layers name a place on the body (`piel`, `ojos`) |
| toys not being held | peluches que nadie lleva | coined | The tooltips name the ground and storage (`en el suelo o almacenado`). Not `peluches sueltos` (loose from what?) |
| toy types | categorías (the seven toggles, the section) / tipos (the counted kinds) | coined | One word for both contradicts itself in `PLT_ToyTypesSummaryNone` |
| older (a look) | con más años | coined | Needs no agreement and suits an animal or a machine. `mayor` also reads as "larger" |
| holder | portador | Core `Apparel_ArmorMarineHelmetPrestige.description` | |
| bill | proyecto | Core Keyed `TabBills`, `AddBill` | Counterintuitive; not `orden` or `factura` |
| crafting spot / tailor bench | punto de artesanía / mesa de sastrería | Core `CraftingSpot.label`, `HandTailoringBench.label` | |
| cloth | tela | Core `Cloth.label` | |
| textiles | textiles (m. pl.) | Core `Textiles.label` (ThingCategoryDef) | The material group; `tela` is one of them, so `tela u otros textiles` |
| leather / wool | cuero / lana | Core `Leathers.label` (`cueros`), `Wools.label` (`lanas`); singular as in `Leather_Light.label` (`cuero ligero`), `WoolSheep.label` (`lana de oveja`) | Mass singular in running text. Not `piel`, which vanilla uses for furs |
| styling station / dye | tocador / tinte, teñir | Ideology `StylingStation.label`, Core `Dye.label` | |
| tainted | mancillado | Core Keyed `WasWornByCorpse` | |
| downed | incapacitado | Core Keyed `DownedLower` | |
| manipulation / mood | manipulación / humor | Core `Manipulation.label`, `Mood.label` (NeedDef) | |
| rest rate bonus | Bonificación de tasa de reposo | Core `RestRateMultiplier.label` | |
| learning rate bonus / learning rate | Bonificación de tasa de aprendizaje / Tasa de aprendizaje; `ritmo de aprendizaje` in the activity's description | Biotech `SchoolDesk` statLabel, `Blackboard` inspectString and `Blackboard.description` | |
| preteen | preadolescente | Biotech `HumanlikePreTeenager.label` | |
| insectoids, mechanoids, dryads, entities, drones | insectoides, mecanoides, dríadas, entidades, drones | Biotech Keyed `MechsSection`, Ideology `DryadPlural`, Anomaly `EntitiesSection`, Odyssey `Drone.label` | |
| fish | peces | Odyssey `Fish.label` | Not `pescado`, which is fish as food |
| cells, `c` | casillas, `{0} c` | Core `MoveSpeed.description`, `MoveSpeed.formatString` (`{0} c/s`, spaced) | |
| raider / blunt weapon | asaltante / arma contundente | Ideology `Raider.label` (MemeDef), Core `Apparel_AdvancedHelmet.description` | |
| Rename / Misc / Default | Renombrar / Varios / Por defecto | Core Keyed `RenameAnimal`, `MiscRecordsCategory`, `Default` | |
| DLC names | English | Core `ExpansionDef` labels | |
| outfit stand | soporte de atuendo (pl. soportes de atuendo) | Odyssey `Building_OutfitStand.label`, Keyed `OutfitStandEmpty` | |
| undiscovered entity / discover | entidad no descubierta / descubrir | Anomaly Keyed `UndiscoveredEntity`, `UndiscoveredEntityDesc` | Not `sin descubrir` (`UndiscoveredItemLabel`, for items) |
| childish (The Sims Traits' trait) | infantil; `el rasgo "infantil"` in prose | coined, pending native review: the mod ships English only. The quoted frame is in `l10n/languages/Spanish.md` | The same form for any gender. Not `aniñado`, which mostly describes looks |
| put away / take back to storage | guardar / devolver al almacén | Core Keyed `DesignatorZoneCreateStorageResourcesDesc` (`guardarán`), `TabStorage` (`Almacén`) | |
| forced to wear (a toy) | forzado a llevarlo | Core Keyed `ForceWear` (`Forzar a vestir`), `ForcedApparel` (`forzadas`) | `llevar` in place of `vestir`: a toy is held, not worn as clothing |

## Phrasing decisions

- **Label composition:** `peluche de {0}` keeps a masculine singular head, so articles and
  agreement (`un peluche de vaca`, `mancillado`) are right for any animal, modded ones included.
  `{0} de peluche` is just as natural but takes the animal's gender, which the game gets wrong
  for every label missing from its gender tables. No WordInfo line is needed: a miss is
  masculine and the plural rule gives `peluches`.
- **Toggle frame:** `Cuando esté activado, ... Cuando esté desactivado, ... Por defecto: {0}.`,
  the frame of Core Keyed `SmoothCameraJumpsDesc`. The value words are `activado` / `desactivado`.
- **Social log:** `le enseñó su peluche a X`. No form agrees with a pawn's gender, and the
  possessive is written out as `su`.
- **Statue sentence:** `un peluche de [ANIMAL_label]`, never `[ANIMAL_indefinite]`, so
  `llamado [TOY_name]` always agrees.
- **Shown thought:** `me enseñó su peluche`, first person like Core's social memories
  (`me insultó`).
- **Workshop joke:** the buttery lobster is an Iberian ham that melts in the mouth too much. It
  keeps the `demasiado` of the two real complaints.

## For a native reviewer

- `presumir de peluche` as the interaction label and log line.
- `con más años` as the qualifier of an older look.
- `infantil` for the childish trait, and `Los adultos infantiles` in its toggle label.
- `achucharlo` in the baby's thought (peninsular, meant so).
- The ham joke and `¡Un peluche siempre a mano!` on the Workshop page.

# PLAN: Техническая архитектура и пайплайн разработки (Unity 6000.6.3f1 + Antigravity)

- **Спецификация-источник:** `sdd/spec.md`
- **Целевой движок:** Unity `6000.6.3f1` (или новее в ветке `6000.6.x`), Universal Render Pipeline (URP)
- **Среда разработки и автоматизации:** Google Antigravity + официальный плагин `unity-cli` 1.0 + пакет `com.unity.pipeline`
- **Пайплайн 3D-ассетов:** Blender 4.x (headless Python-скрипты `bpy` для генерации low-poly FBX/GLB моделей и простых UV-текстур)

---

## 1. Рабочий протокол ИИ-агента (Antigravity + Unity CLI 1.0)

### 1.1. Обязательная инициализация окружения
1. Версия CLI фиксируется в `ProjectSettings/UnityCliConfig.json` (`cli.version`) для воспроизводимости.
2. В проекте устанавливается пакет `com.unity.pipeline` (`unity pipeline install`), позволяющий агенту управлять запущенным редактором через локальный API.
3. Перед началом работы агент проверяет доступность редактора и доступные группы команд:
   ```bash
   unity status
   unity pipeline list
   unity command
   ```
4. **Правило верификации после каждой задачи:**
   - Агент НЕ считает задачу выполненной на основании одной генерации `.cs` файла.
   - После изменений кода агент обязан проверить компиляцию, прогнать затронутые тесты (`unity test --mode EditMode` / `--mode PlayMode`) и при изменении сцены/визуала сохранить сцену (`unity command scene save`) и снять проверочный кадр (`unity command capture game_view`).
   - Для создания ассетов (`ScriptableObject`, префабов, greybox-геометрии) агент использует идемпотентные Editor-скрипты с атрибутом `[CliCommand("mp.<name>", "...")]` из пространства имён `Unity.Pipeline.Commands`, чтобы любую сборку сцены можно было воспроизвести одной командой из терминала.

### 1.2. Пайплайн Blender Python (`tools/blender_gen/`)
Для быстрой и консистентной PS1-геометрии ассеты генерируются детерминированными Python-скриптами и экспортируются в `Assets/_Project/Art/Models/*.fbx`:
- **Лимиты геометрии:** пропы `<= 300` треугольников, стеллажи/касса `<= 600` треугольников, персонажи `<= 900` треугольников.
- **Текстуры:** генерируются процедурно (PIL / numpy или Blender procedural bake) в разрешении `128x128` или `256x256` PNG, импорт в Unity с `FilterMode.Point`, `Compression = None` (или несжатый для чётких пикселей), без mipmaps (`generateMipMaps = false`).
- **Команда запуска:**
  ```bash
  blender --background --python tools/blender_gen/generate_all_assets.py -- --out Assets/_Project/Art/Models
  ```
- **Обязательный набор ассетов FPV:**
  1. `SM_Shelf.fbx` (высокий стеллаж 2.1 м с 3 полками — перекрывает обзор).
  2. `SM_MeatCooler.fbx` (открытая мясная витрина).
  3. `SM_CheckoutCounter.fbx` (прилавок + касса + сканер).
  4. `SM_Mop_Standard.fbx` (прямоугольная насадка, сине-серая ручка) и `SM_Mop_Red.fbx` (треугольная насадка, ярко-красная ручка + знак креста).
  5. `SM_Item_Can.fbx` (обычный товар) и `SM_Item_MeatTray.fbx` (белый пенопластовый лоток с красным мясом под плёнкой).
  6. `SM_Customer_Normal.fbx` (нейтральный силуэт, светлая куртка) и `SM_Customer_BlackCoat.fbx` (высокий силуэт, длинное чёрное пальто, шляпа, выделенная пустышка `HeadTarget` для точного рейкаста).
  7. `SM_Notebook.fbx` (раскрытый блокнот для камеры рук) и `SM_LightSwitch.fbx`.

---

## 2. Структура репозитория и проекта Unity

```text
/
├── sdd/
│   ├── gdd.md
│   ├── spec.md
│   ├── plan.md
│   └── tasks.md
├── tools/
│   └── blender_gen/
│       ├── common_ps1.py
│       └── generate_all_assets.py
└── Assets/_Project/
    ├── Art/
    │   ├── Models/            # FBX из Blender
    │   ├── Textures/          # 128-256px Point-filtered PNG
    │   ├── Materials/         # PS1 URP материалы
    │   └── Shaders/           # PS1_Surface.shader, PS1_PostProcess.shader
    ├── Audio/
    │   ├── Ambient/
    │   ├── SFX/
    │   └── Mixer/             # MainAudioMixer (Master, SFX, Ambient)
    ├── Data/
    │   ├── Events/            # ScriptableObject Event Channels
    │   ├── Rules/             # RuleDefinition SO (R-01..R-05)
    │   └── Shifts/            # ShiftConfig SO (FPV_Shift01)
    ├── Prefabs/
    │   ├── Player/
    │   ├── Store/
    │   ├── Items/
    │   ├── Customers/
    │   └── UI/
    ├── Scenes/
    │   ├── MainMenu.unity
    │   └── Store_Shift01.unity
    ├── Scripts/
    │   ├── Core/              # EventChannels, GameState, ShiftManager
    │   ├── Player/            # FirstPersonController, Interaction, HandInventory, NotebookController
    │   ├── Store/             # ShelfSlot, CheckoutCounter, SpillSpot, LightSwitch, DoorController
    │   ├── AI/                # CustomerAgent, CustomerSpawner, StalkerEntity
    │   ├── Rules/             # RuleDefinitionSO, BaseRuleValidator, R01..R05 validators
    │   ├── Escalation/        # EscalationManager, AnomalyEffects
    │   ├── Audio/             # AudioOcclusionController, SubtitleEmitter
    │   ├── UI/                # HUDController, NotebookUI, SettingsMenu, EndShiftUI
    │   └── Editor/            # CliCommands ([CliCommand]), AssetPostprocessor (Point filter)
    └── Tests/
        ├── EditMode/          # Юнит-тесты логики правил, эскалации и математики взгляда
        └── PlayMode/          # Интеграционные тесты смены и окклюзии
```

---

## 3. Программная архитектура (Zero-Singleton Event-Driven)

### 3.1. Шина событий на ScriptableObject (`Core/Events/`)
Все игровые объекты **не знают** о существовании системы правил. Они только вызывают `Raise(...)` на назначенных в инспекторе Event Channel ассетах:

- `VoidEventChannelSO` — простые сигналы (`OnDoorOpened`, `OnStorageScreamStarted`, `OnShiftClosed`).
- `GenericEventChannelSO<T>` — типизированные каналы:
  - `ItemScannedEventChannelSO` (`CheckoutScanPayload`: `itemType`, `remainingOnBelt`)
  - `SpillCleanEventChannelSO` (`SpillCleanPayload`: `SpillType`, `MopType`)
  - `ShelfStockedEventChannelSO` (`ShelfStockPayload`: `ItemType`, `activeCustomersInHall`)
  - `RoomLightEventChannelSO` (`RoomLightPayload`: `RoomId`, `bool isOn`)
  - `RuleViolatedEventChannelSO` (`RuleViolationPayload`: `string ruleId`, `int severityDelta`, `Vector3 worldPos`)
  - `EscalationChangedEventChannelSO` (`int newLevel`)
  - `SubtitleEventChannelSO` (`SubtitlePayload`: `string text`, `float duration`)

### 3.2. Контракт модульной системы правил (`Rules/`)
- **`RuleDefinitionSO : ScriptableObject`**
  - `string RuleId` (`"R-01"` .. `"R-05"`)
  - `string HandwrittenText` (короткая формула `ЕСЛИ ... -> ...` для атмосферного вида)
  - `string AccessibleText` (чистая формулировка для режима доступности)
  - `Sprite MarginIcon` (пиктограмма на полях)
  - `int SeverityDelta` (`1` для обычного, `2` для критического)
  - `RuleValidatorType` (enum или фабрика/префаб компонента валидатора)
- **`IRuleValidator` / `RuleValidatorBase : MonoBehaviour`**
  - `Initialize(RuleDefinitionSO config, RuleViolatedEventChannelSO violationChannel)`
  - `EnableRule()` / `DisableRule()` (подписка/отписка от каналов событий)
  - `TickRule(float dt)` (только для непрерывных сенсоров вроде `R-01`, `R-02`, `R-03`)
- **`ShiftManager`** загружает `ShiftConfigSO`, инстанцирует активные валидаторы, передаёт список `RuleDefinitionSO` в `NotebookUI` и отслеживает прогресс квоты (`ServedCustomers`, `StockedItems`, `ClosingChecklist`).

### 3.3. Ключевые алгоритмы и физика

#### A. Детекция взгляда в глаза (`R-02`, `EyeContactRuleValidator`)
Чистая математика вынесена в статический хелпер `VisionMath` (для покрытия EditMode-тестами):
1. Проверить `sqrMagnitude(headPos - camPos) <= maxDistance * maxDistance` (`7.0 м`).
2. `dirToHead = (headPos - camPos).normalized`.
3. `playerDot = Vector3.Dot(camForward, dirToHead)` -> требуется `>= 0.95f`.
4. `npcDot = Vector3.Dot(npcForward, -dirToHead)` -> требуется `>= 0.30f`.
5. `Physics.Raycast(camPos, dirToHead, dist, occlusionMask)` (`Walls | Shelves | CustomerHead`): нарушение копится, только если луч попал в коллайдер `CustomerHead` этого NPC.
6. Таймер `gazeAccumulator`: при выполнении условий `+dt` (при отводе взгляда `-dt * 2f`, clamp `0..0.40s`). В диапазоне `0.10..0.40s` управляет интенсивностью предупреждающего звона и виньетки; при `>= 0.40s` вызывает `OnRuleViolated(+2)`.

#### B. Запрет оборачиваться на кассе (`R-01`, `CheckoutTurnRuleValidator`)
1. `CheckoutCounter` хранит `Transform facingReference` (вектор в сторону покупателя).
2. При `IsPlayerInCheckoutZone && HasUnscannedItems`:
   - проецировать `camForward` и `facingReference.forward` на плоскость `XZ`, нормализовать;
   - если `Vector3.Dot(flatCam, flatRef) < 0.20f`, накапливать `turnTimer += dt`;
   - при `turnTimer >= 0.35f` и отсутствии кулдауна -> `OnRuleViolated(+1)`.

#### C. Аудио-окклюзия кладовой (`AudioOcclusionController`)
- На `AudioSource` источника криков в кладовой висит компонент `AudioLowPassFilter`.
- `DoorController` сообщает состояние `isOpen` (или угол открытия двери `0..1`).
- Плавная интерполяция (`Mathf.Lerp`): закрытая дверь -> `cutoffFrequency = 650 Hz`, `volume = 0.45`; открытая дверь -> `cutoffFrequency = 22000 Hz`, `volume = 1.0`.

---

## 4. Графический стек PS1 (URP Unity 6)

1. **Низкое внутреннее разрешение:**
   - Основная `MainCamera` рендерит в `RenderTexture` `480x270` (`FilterMode.Point`, `No AA`), выводимую на полноэкранный `RawImage` (или URP Fullscreen Render Feature).
   - **Важное исключение для читаемости:** UI настроек, субтитры и опционально текст блокнота в режиме «Читаемый шрифт» рендерятся поверх в нативном разрешении через `Screen Space - Overlay` Canvas, чтобы текст никогда не превращался в нечитаемую пиксельную кашу.
2. **PS1 Surface Shader (`PS1_Surface.shader` для URP):**
   - `Screen-space vertex snapping`: округление `clip.xy / clip.w` по сетке `GridResolution`. Настройка `_PsxJitterAmount` действует на модели с разрешённым дрожанием. Маски материалов рук и блокнота отключают эффект. Пол, стены и потолок используют стабильную мировую проекцию `_WorldTile` с геометрией без округления вершин.
   - Все текстуры используют перспективно-корректную интерполяцию UV, чтобы прямые линии оставались прямыми при наклонных ракурсах.
   - `Vertex Lighting` (упрощённое освещение в вершинном шейдере) + экспоненциальный туман (`URP Fog`, цвет `#0E1110`, дистанция начала `6 м`, конец `18 м`).
3. **Постпроцессинг (`PS1_DitherPass` — URP `ScriptableRendererFeature`):**
   - 15-битное квантование цвета (32 градации на канал) + матрица упорядоченного дизеринга Bayer 4×4.
4. **Палитра и контраст:**
   - Торговый зал: выцветший жёлто-зелёный свет ламп (`#DCE4C8`), грязно-бежевые стены и серый линолеум.
   - Критические маркеры: чёрное пальто (`#0B0B0D` + высокий силуэт со шляпой), алая кровь и красная швабра (`#B81414` + треугольная форма/крест), синяя швабра (`#2E5E8A`).

---

## 5. Планировка уровня (`Store_Shift01.unity`, координаты в метрах)

Компактный прямоугольник `12 м (X) × 14 м (Z)`, высота потолка `3.0 м`:
- **Входная зона (`Z = 0`, `X = 2..4`):** стеклянная дверь с датчиком и замком; выпуклое зеркало над входом.
- **Кассовая зона (`X = 1..3.5`, `Z = 2.5..4.5`):** кассир стоит лицом к `Z = 0` (ко входу и клиенту), **спиной к центральному проходу и двери кладовой** (`Z = 10`).
- **Торговый зал (`X = 0..12`, `Z = 4.5..10.5`):** 3 параллельных стеллажа высотой `2.1 м` (создают слепые коридоры шириной `1.8 м`).
- **Мясной отдел (`X = 9.5..12`, `Z = 9.0..10.5`):** дальний правый тупик с единственным выходом вдоль правого стеллажа.
- **Кладовая (`X = 0..6`, `Z = 10.5..14.0`):** глухая стена с интерактивной дверью в точке `(X = 3.0, Z = 10.5)`, выключатель света сразу справа от входа внутрь, стойка с 2 швабрами и поддон с коробками товаров.

---

## 6. Инструменты автоматизации и верификации (`[CliCommand]`)

Агент создаёт в `Assets/_Project/Scripts/Editor/MidnightCliCommands.cs` набор CLI-команд для самопроверки:
- `mp.setup-assets` — генерирует все Event Channels, `RuleDefinitionSO` (`R-01`..`R-05`) и `FPV_Shift01.asset`.
- `mp.build-greybox` — собирает или обновляет базовую планировку `Store_Shift01.unity` с NavMesh (`NavMeshSurface`), коллайдерами, слоями и точками спавна.
- `mp.validate-scene` — проверяет, что на всех префабах и в сцене нет пустых ссылок (`Missing Reference`), выставлены нужные слои (`Walls`, `Shelves`, `CustomerHead`, `Interactable`), и возвращает JSON-отчёт.
- `mp.debug-trigger-rule --id R-03` — позволяет агенту в PlayMode принудительно запустить событие (например, крик в кладовой) для проверки реакции и снятия скриншота.

### Критерии готовности всего плана (Definition of Done)
1. Все EditMode и PlayMode тесты проходят со статусом `Passed` через `unity test`.
2. `unity projects audit --workflow urp --report` не содержит критических ошибок рендера/материалов.
3. Собран standalone-билд через `unity build` без ошибок компиляции.
# TASKS: План реализации First Playable Version (FPV)

- **Источники истины:** `sdd/spec.md`, `sdd/plan.md`
- **Правило выполнения для ИИ-агента:** выполнять задачи строго по порядку, не переходить к следующей задаче без прохождения пункта **Проверка (Verify)**. Статус отмечать `[x]`.

---

## Milestone 0: Инициализация проекта и CLI-контура

- [x] **T-00: Инициализация Unity-проекта и подключение `unity-cli` / Pipeline**
  - **Действия:**
    1. Создать проект Unity `6000.6.3f1` (шаблон URP 3D) или открыть существующий.
    2. Зафиксировать версию CLI в `ProjectSettings/UnityCliConfig.json`.
    3. Установить пакеты: `com.unity.pipeline`, `com.unity.ai.navigation`, `com.unity.textmeshpro`, `com.unity.inputsystem`, `com.unity.test-framework`.
    4. Создать структуру каталогов `Assets/_Project/...` из `sdd/plan.md` и настроить слои (`Walls`, `Shelves`, `CustomerHead`, `Interactable`, `Player`).
  - **Проверка (Verify):**
    ```bash
    unity status
    unity pipeline list
    unity command
    ```
    Редактор отвечает `ready`, слои и директории присутствуют.
  - **Результат:** Unity 6000.6.3f1 и Pipeline 1.0.1 в состоянии ready. В CLI 1.0.1 проверка Pipeline выполнена через unity pipeline editors. TextMesh Pro поставляется с com.unity.ugui 2.6.0. Редактор подтвердил все пять слоёв и каталоги Assets/_Project.

- [x] **T-01: Базовые Editor CLI-команды и AssetPostprocessor**
  - **Действия:**
    1. Создать `Assets/_Project/Scripts/Editor/Ps1TexturePostprocessor.cs` — автоматическая установка `FilterMode.Point`, `mipmapEnabled = false` для всех текстур в `Assets/_Project/Art/Textures/`.
    2. Создать `Assets/_Project/Scripts/Editor/MidnightCliCommands.cs` с командой `mp.validate-scene`, проверяющей отсутствие `Missing Scripts` и пустых критических ссылок.
  - **Проверка (Verify):**
    ```bash
    unity command mp.validate-scene
    ```
    Возвращается валидный JSON без ошибок компиляции.

---

## Milestone 1: Процедурные PS1-ассеты (Blender) и Greybox-сцена

- [x] **T-02: Python-генератор low-poly моделей в Blender**
  - **Действия:**
    1. Написать `tools/blender_gen/common_ps1.py` и `tools/blender_gen/generate_all_assets.py`.
    2. Сгенерировать все 11 ассетов из раздела 1.2 `sdd/plan.md` с простыми UV-развёртками, соблюдением лимитов полигонов (`<= 900` трисов) и чёткими различиями силуэтов (`RedMop` треугольная vs `StandardMop` прямоугольная; `BlackCoat` высокий со шляпой + пустышка `HeadTarget`).
    3. Сгенерировать базовые 128×128 текстуры (приглушённый зал + контрастные маркеры крови, мяса, швабр, пальто) в `Assets/_Project/Art/Textures/`.
    4. Экспортировать модели в `Assets/_Project/Art/Models/`.
  - **Проверка (Verify):**
    Запуск `blender --background --python tools/blender_gen/generate_all_assets.py` завершается с кодом `0`; в `Assets/_Project/Art/Models/` присутствуют все FBX и корректно импортируются Unity.

- [x] **T-03: Сборка базовой сцены `Store_Shift01.unity` и запекание NavMesh**
  - **Действия:**
    1. Реализовать CLI-команду `mp.build-greybox`, создающую `Assets/_Project/Scenes/Store_Shift01.unity` по координатам из раздела 5 `sdd/plan.md` (зал 12×14 м, касса лицом к `Z=0`, 3 стеллажа 2.1 м, мясная витрина в тупике, кладовая с дверью и выключателем).
    2. Расставить слои (`Walls`, `Shelves`), коллайдеры, `NavMeshSurface` и запечь NavMesh.
    3. Сохранить сцену.
  - **Проверка (Verify):**
    ```bash
    unity command mp.build-greybox
    unity command mp.validate-scene
    unity command scene save
    ```

---

## Milestone 2: Шина событий, игрок и базовая рутина магазина

- [x] **T-04: Ядро шины событий (`ScriptableObject` Event Channels)**
  - **Действия:**
    1. Реализовать `VoidEventChannelSO`, `GenericEventChannelSO<T>` и все типизированные каналы + payload-структуры из раздела 3.1 `sdd/plan.md`.
    2. Добавить в `mp.setup-assets` автоматическое создание ассетов каналов в `Assets/_Project/Data/Events/`.
  - **Проверка (Verify):**
    EditMode-тест `EventChannelTests.cs` проверяет подписку, доставку payload и отписку; `unity test --mode EditMode` -> `Passed`.

- [x] **T-05: Контроллер от первого лица, луч взаимодействия и инвентарь рук**
  - **Действия:**
    1. Реализовать `FirstPersonController` (`CharacterController`, `WASD`, `Mouse Look`, модификатор скорости `0.5x` при открытом блокноте).
    2. Реализовать `IInteractable`, `PlayerInteractor` (луч `2.2 м`, подсказка прицела) и `HandInventory` (удержание 1 предмета, визуальный якорь в правой руке, подбор/сброс `E`/`G`).
    3. Собрать префаб `Player.prefab` и разместить на стартовой позиции у кассы.
  - **Проверка (Verify):**
    PlayMode-тест подтверждает перемещение игрока, подбор предмета `StandardMop` и его передачу в `HandInventory`.

- [x] **T-06: Интерактивные объекты магазина (Полки, Швабры, Пятна, Дверь, Выключатель, Касса)**
  - **Действия:**
    1. `ShelfSlot`: принимает только `AllowedItemType`, отправляет `OnShelfStocked`.
    2. `SpillSpot` (`Dirt` / `Blood`): очищается удержанием `2.0 сек`, при контакте со шваброй отправляет `OnSpillCleanAttempt`.
    3. `DoorController` (кладовая и вход с замком) и `LightSwitch` (зал и кладовая): меняют состояние освещения и отправляют `OnRoomLightToggled`.
    4. `CheckoutCounter` + `CheckoutZone`: принимает товары покупателя, позволяет сканировать каждый по клику, отправляет `OnItemScanned` и завершает обслуживание.
  - **Проверка (Verify):**
    PlayMode-тест проверяет выкладку товара, уборку пятна и сканирование 2 товаров на кассе с публикацией событий в Event Channels.

- [x] **T-07: ИИ покупателей и спавнер смены**
  - **Действия:**
    1. Реализовать `CustomerAgent` (`NavMeshAgent`, конечный автомат `Enter -> Shelf -> Pick -> Register -> Wait -> Exit`, свойство `CustomerType`, дочерний `HeadTarget` на слое `CustomerHead`).
    2. Реализовать `CustomerSpawner` и трекер `HallOccupancyTracker` (точное число покупателей в зале).
    3. Настроить спавн 6 покупателей за смену (минимум 2 с типом `BlackCoat`) и таймер нетерпения на кассе (`45 сек`).
  - **Проверка (Verify):**
    PlayMode-тест: заспавненный покупатель доходит по NavMesh до полки, затем до кассы, выкладывает товары и после сканирования покидает магазин.

---

## Milestone 3: Система правил (R-01 .. R-05) и Диегетический блокнот

- [x] **T-08: Контракты правил и 5 валидаторов (`R-01` .. `R-05`)**
  - **Действия:**
    1. Реализовать `RuleDefinitionSO`, `RuleValidatorBase`, `VisionMath` (чистая векторная математика) и все 5 валидаторов строго по разделу FR-03 `sdd/spec.md`:
       - `R01_NoTurnAtRegisterValidator`
       - `R02_NoEyeContactBlackCoatValidator` (с буфером прощения `0.40 сек` и предупреждающим сигналом с `0.10 сек`)
       - `R03_StorageScreamLightValidator` (`12 сек` на выключение, `5 сек` удержания в `OFF`)
       - `R04_BloodRedMopValidator`
       - `R05_MeatEmptyStoreValidator`
    2. Расширить `mp.setup-assets` для создания 5 ассетов правил и `FPV_Shift01.asset`.
  - **Проверка (Verify):**
    Написать полный набор EditMode-тестов `RuleValidatorsTests.cs` (включая AC-02 и AC-03: окклюзия стеллажом, быстрый взгляд `< 0.30 с`, правильная/неправильная швабра, выкладка мяса при `occupancy == 0` и `> 0`).
    ```bash
    unity test --mode EditMode
    ```
    Все тесты зелёные.

- [x] **T-09: Диегетический блокнот правил и переключатель доступности**
  - **Действия:**
    1. Реализовать `NotebookController` (`Tab` плавно поднимает/опускает `SM_Notebook` в левой руке, блокирует бег, режет скорость до `0.5x`, НЕ ставит `Time.timeScale = 0`).
    2. Реализовать `NotebookUI`: заполняется динамически из `ShiftConfigSO.Rules` + отображает список задач закрытия на последней строке.
    3. Добавить поддержку двух режимов отображения: рукописный шрифт (по умолчанию) и высококонтрастный печатный гротеск (`>= 28px @ 1080p`) через настройки.
  - **Проверка (Verify):**
    В PlayMode переключить `Tab`, снять скриншот `unity command capture game_view` в обоих режимах шрифта и проверить читаемость.

---

## Milestone 4: Эскалация, Охота, Ритуал закрытия и `ShiftManager`

- [x] **T-10: `EscalationManager` и `StalkerEntity`**
  - **Действия:**
    1. Реализовать `EscalationManager`, подписанный на `OnRuleViolated`, управляющий переходами `0 -> 1 -> 2 -> 3`.
    2. Реализовать эффекты Уровня 1 (мерцание 2 ламп, шёпот, физический сброс 2 банок с полок) и Уровня 2 (отключение 50% света, обрыв гула на 15 сек, появление дальнего силуэта на 3 сек).
    3. Реализовать `StalkerEntity` (Уровень 3): преследование по NavMesh, окно спасения `4.5 сек` в тёмной закрытой кладовой (1 раз за смену с откатом на Уровень 2), экран поражения при контакте `<= 1.2 м`.
  - **Проверка (Verify):**
    EditMode-тест переходов эскалации + PlayMode-тест через CLI `mp.debug-trigger-rule` проверяет переход `0 -> 1 -> 2 -> 3` и механику спасения в кладовой.

- [x] **T-11: `ShiftManager`, режиссёр событий смены и ритуал закрытия**
  - **Действия:**
    1. Реализовать `ShiftManager`: ведёт квоту (6 покупателей + 4 выкладки включая мясо), синхронизирует настенные часы (`23:00`..`05:00`), по расписанию спавнит 4 пятна (`2 Dirt`, `2 Blood`) и запускает 2 события `StorageScream`.
    2. Реализовать фазу закрытия (закрыть кассу -> выключить свет в зале -> запереть входную дверь) и UI экранов `Shift Complete` / `Shift Failed` с быстрым рестартом (`< 1.5 сек`).
    3. Реализовать минимальное главное меню `MainMenu.unity` (`Начать смену`, `Настройки`, `Выход`) и меню паузы `Esc` (настройки из FR-06).
  - **Проверка (Verify):**
    PlayMode-тест сквозного прохождения: от старта смены до `Shift Complete` и рестарта без исключений в консоли.

---

## Milestone 5: Графика PS1, 3D-аудио с окклюзией и полировка

- [x] **T-12: Шейдер PS1, 480×270 рендер и URP Dither Feature**
  - **Действия:**
    1. Реализовать `PS1_Surface.shader` (URP: screen-space vertex snapping через `_PsxJitterAmount`, мягкий affine mapping `0.35`, vertex lighting, URP Fog).
    2. Настроить рендер камеры в `RenderTexture 480x270` (`Point`) + URP `PS1_DitherPass` (15-bit + Bayer 4×4).
    3. Исключить джиттер на руках игрока и блокноте; вывести UI меню, субтитров и печатного режима блокнота поверх в нативном разрешении.
    4. Привязать слайдер `PS1 Vertex Jitter` из настроек к `Shader.SetGlobalFloat("_PsxJitterAmount", ...)`.
  - **Проверка (Verify):**
    ```bash
    unity projects audit --workflow urp --report
    unity command capture game_view
    ```
    Отчёт URP без критических ошибок; на скриншоте различимы чёрное пальто, красная/синяя швабра и лужа крови на дистанции 6 м.

- [x] **T-13: 4-слойное аудио, окклюзия кладовой и субтитры**
  - **Действия:**
    1. Сгенерировать/подключить процедурные или CC0 аудиоклипы: гул холодильников (30–60 Гц), треск ламп, звонок двери, писк сканера, звук швабры (обычный и вязкий для крови), крики из кладовой, шёпот, предупреждающий звон `R-02`, шаги сущности.
    2. Настроить `MainAudioMixer` (`Master`, `SFX`, `Ambient`) и привязать к меню настроек.
    3. Реализовать `AudioOcclusionController` с `AudioLowPassFilter` на источнике криков (`650 Hz` закрыто / `22000 Hz` открыто).
    4. Реализовать `SubtitleUI`, отображающий значимые фоновые звуки при включённой опции доступности.
  - **Проверка (Verify):**
    PlayMode-тест AC-04: при закрытой двери `AudioLowPassFilter.cutoffFrequency <= 800 Hz`, после вызова `DoorController.Open()` -> `>= 18000 Hz`.

---

## Milestone 6: Сквозная верификация и сборка билда

- [x] **T-14: Автоматический прогон всех тестов, аудит и сборка FPV-билда**
  - **Действия:**
    1. Запустить валидацию сцен, все EditMode и PlayMode тесты.
    2. Убедиться, что в Build Settings добавлены `MainMenu.unity` (0) и `Store_Shift01.unity` (1).
    3. Собрать standalone-билд для целевой ОС.
  - **Проверка (Verify):**
    ```bash
    unity command mp.validate-scene
    unity test --mode EditMode
    unity test --mode PlayMode
    unity build --target StandaloneWindows64
    ```
    Все тесты пройдены, билд собран без ошибок, ручной смоук-тест подтверждает AC-01..AC-06.

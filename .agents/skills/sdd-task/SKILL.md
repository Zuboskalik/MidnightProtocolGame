---
name: sdd-task
description: Executes a single SDD task (T-00 to T-14) from sdd/tasks.md for the MidnightProtocol Unity project following sdd/spec.md, sdd/plan.md, and GEMINI.md constraints. Use when the user asks to execute or implement a specific task ID like T-04 or /sdd-task T-04.
---

# Выполнение задачи SDD по номеру (T-xx)

Когда пользователь передаёт номер задачи (например, `T-04`), выполни строго следующий протокол:

1. **Чтение контекста:**
   * Найди задачу `T-xx` в `sdd/tasks.md`.
   * Прочитай только те разделы `sdd/spec.md` и `sdd/plan.md` (и при необходимости `sdd/gdd.md`), на которые ссылается задача.
   * Проверь фактическое состояние уже созданных файлов в `Assets/_Project/` и `tools/blender_gen/`.
   * Если задача затрагивает редактор, сцены, скрипты или ассеты Unity, проверь подключение к редактору через `unity status` и список доступных команд через `unity command`.

2. **Краткий план перед правками:**
   * Определи точный список файлов в `Assets/_Project/` (скрипты, тесты, шейдеры, префабы, сцены, `ScriptableObject`) и/или `tools/blender_gen/`, которые нужно создать или изменить.
   * Убедись, что решение не нарушает `GEMINI.md`, соблюдает архитектурные ограничения из `sdd/plan.md` (Zero-Singleton Event Channels, лимиты полигонов PS1, слои физики, идемпотентные `[CliCommand]`) и не выходит за границы текущей задачи `T-xx`.

3. **Реализация:**
   * Напиши полный рабочий код (C#, URP ShaderLab, Blender Python) и требуемые тесты (EditMode / PlayMode) без заглушек (если заглушки явно не предусмотрены самой задачей).
   * Для генерации `ScriptableObject`, префабов и сборки сцен используй идемпотентные Editor-скрипты с `[CliCommand("mp.<name>", "...")]`, а не ручное редактирование YAML-файлов `.unity`/`.prefab`.
   * При использовании API Unity 6 (`6000.6.3f1+`), URP, Input System или `com.unity.pipeline` предварительно проверь актуальные сигнатуры в `Library/PackageCache/` или через `unity pipeline list`.

4. **Верификация:**
   * Выполни все проверки из поля **«Проверка (Verify)»** для задачи `T-xx` в `sdd/tasks.md`, а также профильные проверки затронутой части:
     * для C#-скриптов и игровой логики: убедись в отсутствии ошибок компиляции в консоли Unity и запусти `unity test --mode EditMode` (а также `unity test --mode PlayMode`, если затронуты сцены или runtime-поведение);
     * для сцен, префабов и ассетов: `unity command mp.validate-scene` и `unity command scene save`;
     * для визуала, UI и шейдеров URP: `unity command capture game_view` (и `unity projects audit --workflow urp --report`, если менялись материалы или рендер-пайплайн);
     * для генератора 3D-ассетов в `tools/blender_gen/`: `blender --background --python tools/blender_gen/generate_all_assets.py -- --out Assets/_Project/Art/Models` с кодом возврата `0` и проверкой корректного импорта в Unity.
   * Не считай задачу выполненной на основании одной генерации `.cs` файла. Исправляй ошибки до 100% зелёного результата.

5. **Завершение и остановка:**
   * Отметь задачу `- [x] **T-xx**` в `sdd/tasks.md` только после прохождения всех проверок.
   * Создай git-коммит с номером и кратким названием текущей задачи (например, `T-04: ScriptableObject Event Channels`) без выполнения `git push`.
   * Выдай краткий отчёт:
     * Список изменённых/созданных файлов;
     * Запущенные команды и их статус;
     * Ручные шаги в Unity Editor (если требуются).
   * Не переходи к следующей задаче без явной команды пользователя.
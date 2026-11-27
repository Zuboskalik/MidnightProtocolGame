using System;
using MidnightProtocol.Events;
using MidnightProtocol.Player;
using MidnightProtocol.UI;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;
using static MidnightProtocol.Editor.PlayerPrefabBuilder;

namespace MidnightProtocol.Editor
{
    internal static class SessionMenuLayout
    {
        private static readonly Color Backdrop = new Color32(16, 13, 18, 244);
        private static readonly Color Ink = new Color32(250, 231, 212, 255);
        private static readonly Color Muted = new Color32(224, 199, 186, 255);
        private static readonly Color ButtonColor = new Color32(75, 42, 49, 255);
        private static readonly Color Accent = new Color32(222, 155, 122, 255);

        internal static void Build(Transform root, bool mainMenu, FirstPersonController player = null,
            VoidEventChannelSO closed = null, VoidEventChannelSO failed = null)
        {
            var ui = Child(root, "SessionMenu", rectTransform: true);
            EnsureCanvas(ui, 40);
            Ensure<GraphicRaycaster>(ui.gameObject);
            var overlay = Rect(ui, "Overlay", 0f, 0f, 1f, 1f);
            Paint(overlay, Backdrop);
            var actions = Rect(overlay, "Actions", 0.26f, 0.14f, 0.74f, 0.90f);
            var shell = Rect(overlay, "Settings", 0.23f, 0.10f, 0.77f, 0.93f);
            Label(actions, "Title", 0f, 0.67f, 1f, 0.91f, mainMenu ? "MIDNIGHT PROTOCOL" : "Пауза",
                mainMenu ? 72 : 76, Ink);
            var primary = MakeButton(actions, "Primary", 0.17f, 0.52f, 0.83f, 0.64f,
                mainMenu ? "Начать смену" : "Продолжить", out _);
            var openSettings = MakeButton(actions, "OpenSettings", 0.17f, 0.36f, 0.83f, 0.48f, "Настройки", out _);
            var exit = MakeButton(actions, "Exit", 0.17f, 0.20f, 0.83f, 0.32f,
                mainMenu ? "Выход" : "В главное меню", out _);
            Label(shell, "Title", 0f, 0.86f, 1f, 1f, "Настройки", 64, Ink);

            var font = Row(shell, "Font", 0, "Шрифт блокнота");
            var fontToggle = MakeButton(font, "Control", 0.62f, 0.12f, 0.99f, 0.88f, "Рукописный", out var fontValue);
            var captions = Row(shell, "Subtitles", 1, "Субтитры фоновых звуков");
            var subtitles = MakeButton(captions, "Control", 0.62f, 0.12f, 0.99f, 0.88f, "Вкл", out var subtitlesValue);
            var jitter = MakeSlider(Row(shell, "Jitter", 2, "Дрожание вершин PS1"));
            var master = MakeSlider(Row(shell, "Master", 3, "Общая громкость"));
            var sfx = MakeSlider(Row(shell, "Sfx", 4, "Звуковые эффекты"));
            var ambient = MakeSlider(Row(shell, "Ambient", 5, "Фоновые звуки"));
            var back = MakeButton(shell, "Back", 0.31f, 0.02f, 0.69f, 0.12f, "Назад", out _);
            shell.gameObject.SetActive(false);
            actions.gameObject.SetActive(true);

            var input = Child(root, "SessionEventSystem").gameObject;
            var inputSystem = Ensure<EventSystem>(input);
            inputSystem.firstSelectedGameObject = primary.gameObject;
            Ensure<InputSystemUIInputModule>(input);
            input.SetActive(mainMenu);
            overlay.gameObject.SetActive(mainMenu);

            Set(Ensure<SessionMenu>(ui.gameObject), p =>
            {
                p.FindProperty("mainMenu").boolValue = mainMenu;
                SetReference(p, "player", player);
                SetReference(p, "onShiftClosed", closed);
                SetReference(p, "onShiftFailed", failed);
                SetReference(p, "overlay", overlay.gameObject);
                SetReference(p, "actions", actions.gameObject);
                SetReference(p, "settings", shell.gameObject);
                SetReference(p, "input", inputSystem);
                SetReference(p, "primary", primary);
                SetReference(p, "settingsButton", openSettings);
                SetReference(p, "exit", exit);
                SetReference(p, "back", back);
                SetReference(p, "notebookFont", fontToggle);
                SetReference(p, "subtitles", subtitles);
                SetReference(p, "fontValue", fontValue);
                SetReference(p, "subtitlesValue", subtitlesValue);
                SetReference(p, "jitter", jitter);
                SetReference(p, "master", master);
                SetReference(p, "sfx", sfx);
                SetReference(p, "ambient", ambient);
            });
        }

        private static RectTransform Row(Transform panel, string name, int index, string title)
        {
            var top = 0.82f - index * 0.107f;
            var row = Rect(panel, name, 0.06f, top - 0.096f, 0.94f, top);
            var label = Label(row, "Label", 0f, 0f, 0.60f, 1f, title, 32, Muted);
            label.alignment = TextAnchor.MiddleLeft;
            return row;
        }

        private static Slider MakeSlider(Transform row)
        {
            var control = Rect(row, "Control", 0.62f, 0.12f, 0.99f, 0.88f);
            Paint(Rect(control, "Track", 0.03f, 0.44f, 0.97f, 0.56f), ButtonColor);
            var fillArea = Rect(control, "FillArea", 0.03f, 0.44f, 0.97f, 0.56f);
            var fill = Paint(Rect(fillArea, "Fill", 0f, 0f, 1f, 1f), Accent);
            fill.raycastTarget = false;
            var handleArea = Rect(control, "HandleArea", 0.05f, 0.12f, 0.95f, 0.88f);
            var handle = Paint(Rect(handleArea, "Handle", 0f, 0f, 0f, 1f), Ink);
            handle.rectTransform.sizeDelta = new Vector2(16f, 0f);
            var slider = Ensure<Slider>(control.gameObject);
            slider.fillRect = fill.rectTransform;
            slider.handleRect = handle.rectTransform;
            slider.targetGraphic = handle;
            slider.minValue = 0f;
            slider.maxValue = 1f;
            return slider;
        }

        private static Button MakeButton(Transform root, string name, float left, float bottom, float right, float top,
            string text, out Text label)
        {
            var rect = Rect(root, name, left, bottom, right, top);
            var image = Paint(rect, ButtonColor);
            var button = Ensure<Button>(rect.gameObject);
            button.targetGraphic = image;
            var colors = button.colors;
            colors.highlightedColor = new Color(1f, 0.88f, 0.8f);
            colors.selectedColor = colors.highlightedColor;
            button.colors = colors;
            label = Label(rect, "Label", 0.03f, 0f, 0.97f, 1f, text, 34, Ink);
            return button;
        }

        internal static Canvas EnsureCanvas(Transform root, int sorting)
        {
            var canvas = Ensure<Canvas>(root.gameObject);
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = sorting;
            var scaler = Ensure<CanvasScaler>(root.gameObject);
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            return canvas;
        }

        internal static RectTransform Rect(Transform root, string name, float left, float bottom, float right, float top)
        {
            var rect = (RectTransform)Child(root, name, rectTransform: true);
            rect.anchorMin = new Vector2(left, bottom);
            rect.anchorMax = new Vector2(right, top);
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            return rect;
        }

        internal static Text Label(Transform root, string name, float left, float bottom, float right, float top,
            string value, int size, Color color)
        {
            var text = Ensure<Text>(Rect(root, name, left, bottom, right, top).gameObject);
            text.text = value;
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.fontSize = size;
            text.resizeTextMaxSize = Mathf.Max(size, 40);
            text.alignment = TextAnchor.MiddleCenter;
            text.color = color;
            text.raycastTarget = false;
            return text;
        }

        internal static Image Paint(RectTransform rect, Color color)
        {
            var image = Ensure<Image>(rect.gameObject);
            image.color = color;
            return image;
        }

        internal static void Set(UnityEngine.Object component, Action<SerializedObject> configure)
        {
            using var data = new SerializedObject(component);
            configure(data);
            data.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}

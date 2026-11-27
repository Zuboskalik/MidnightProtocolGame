using System;
using MidnightProtocol.Player;
using MidnightProtocol.Rules;
using MidnightProtocol.UI;
using Unity.Pipeline.Commands;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace MidnightProtocol.Editor
{
    internal static class NotebookPrefabBuilder
    {
        private const string PlayerPath = "Assets/_Project/Prefabs/Player/Player.prefab";
        private const string ModelPath = "Assets/_Project/Art/Models/SM_Notebook.fbx";
        private const string FontPath = "Assets/_Project/Art/Fonts/Caveat/Caveat.ttf";
        private const string ShiftPath = "Assets/_Project/Data/Shifts/FPV_Shift01.asset";

        [CliCommand("mp.setup-notebook", "Добавляет блокнот и настройки его шрифта в префаб игрока.",
            Effect = CommandEffect.Idempotent)]
        internal static object Build()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Сборка блокнота доступна в режиме редактирования.");

            var model = Load<GameObject>(ModelPath);
            var handwritten = Load<Font>(FontPath);
            var readable = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var shift = Load<ShiftConfigSO>(ShiftPath);
            var player = PrefabUtility.LoadPrefabContents(PlayerPath);
            try
            {
                var view = player.transform.Find("FirstPersonCamera").GetComponent<Camera>();
                var hand = PlayerPrefabBuilder.Child(view.transform, "LeftHandAnchor");
                var book = hand.Find("SM_Notebook");
                if (book == null)
                {
                    book = ((GameObject)PrefabUtility.InstantiatePrefab(model, hand)).transform;
                    book.name = "SM_Notebook";
                }

                book.localPosition = Vector3.zero;
                book.localRotation = Quaternion.identity;
                var mesh = book.GetComponentInChildren<MeshFilter>(includeInactive: true);
                var meshRotation = Quaternion.Inverse(hand.rotation) * mesh.transform.rotation;
                book.localRotation = Quaternion.Euler(0f, 180f, 0f) * Quaternion.Inverse(meshRotation);
                var renderer = mesh.GetComponent<MeshRenderer>();
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.receiveShadows = false;
                var meshSize = mesh.sharedMesh.bounds.size;
                hand.gameObject.SetActive(false);

                var controller = PlayerPrefabBuilder.Ensure<NotebookController>(player);
                using (var properties = new SerializedObject(controller))
                {
                    PlayerPrefabBuilder.SetReference(properties, "view", view);
                    PlayerPrefabBuilder.SetReference(properties, "leftHand", hand);
                    properties.FindProperty("modelSize").vector2Value = new Vector2(meshSize.x, meshSize.y);
                    properties.ApplyModifiedPropertiesWithoutUndo();
                }

                BuildCanvas(player.transform, controller, shift, handwritten, readable);
                PrefabUtility.SaveAsPrefabAsset(player, PlayerPath, out var saved);
                if (!saved)
                    throw new InvalidOperationException($"Не удалось сохранить {PlayerPath}.");
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(player);
            }

            return new { prefab = PlayerPath };
        }

        private static void BuildCanvas(Transform player, NotebookController controller, ShiftConfigSO shift,
            Font handwritten, Font readable)
        {
            var canvasRoot = PlayerPrefabBuilder.Child(player, "NotebookCanvas", rectTransform: true);
            var canvas = PlayerPrefabBuilder.Ensure<Canvas>(canvasRoot.gameObject);
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 25;
            var scaler = PlayerPrefabBuilder.Ensure<CanvasScaler>(canvasRoot.gameObject);
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            var area = NotebookController.OpenViewport;
            var spread = Panel(canvasRoot, "Spread", area.min, area.max);
            var left = Paper(spread, "LeftPage", new(0.027f, 0.047f), new(0.492f, 0.953f),
                new Color32(232, 215, 178, 255));
            var right = Paper(spread, "RightPage", new(0.508f, 0.047f), new(0.973f, 0.953f),
                new Color32(241, 223, 185, 255));
            var heading = Label(left, "Heading", new(0.082f, 0.79f), new(0.918f, 0.93f), handwritten);
            heading.text = "Правила смены";
            var leftRules = Label(left, "Rules", new(0.082f, 0.115f), new(0.918f, 0.76f), handwritten);
            var rightRules = Label(right, "Rules", new(0.082f, 0.36f), new(0.918f, 0.79f), handwritten);
            var closing = Label(right, "ClosingChecklist", new(0.082f, 0.055f), new(0.918f, 0.33f), handwritten);
            spread.gameObject.SetActive(false);

            var settingsPanel = Paper(canvasRoot, "NotebookSettings", new(0.20f, 0.82f), new(0.80f, 0.977f),
                new Color32(34, 30, 29, 255));
            var settings = Label(settingsPanel, "FontMode", new(0.045f, 0.13f), new(0.955f, 0.87f), readable);
            settings.alignment = TextAnchor.MiddleCenter;
            settings.fontSize = 30;
            settings.color = new Color32(255, 243, 222, 255);
            settingsPanel.gameObject.SetActive(false);

            using var properties = new SerializedObject(PlayerPrefabBuilder.Ensure<NotebookUI>(canvasRoot.gameObject));
            PlayerPrefabBuilder.SetReference(properties, "controller", controller);
            PlayerPrefabBuilder.SetReference(properties, "shift", shift);
            PlayerPrefabBuilder.SetReference(properties, "spread", spread);
            PlayerPrefabBuilder.SetReference(properties, "heading", heading);
            PlayerPrefabBuilder.SetReference(properties, "leftRules", leftRules);
            PlayerPrefabBuilder.SetReference(properties, "rightRules", rightRules);
            PlayerPrefabBuilder.SetReference(properties, "closing", closing);
            PlayerPrefabBuilder.SetReference(properties, "settings", settings);
            PlayerPrefabBuilder.SetReference(properties, "handwrittenFont", handwritten);
            PlayerPrefabBuilder.SetReference(properties, "readableFont", readable);
            properties.ApplyModifiedPropertiesWithoutUndo();
        }

        private static RectTransform Panel(Transform parent, string name, Vector2 minimum, Vector2 maximum)
        {
            var rect = (RectTransform)PlayerPrefabBuilder.Child(parent, name, rectTransform: true);
            rect.anchorMin = minimum;
            rect.anchorMax = maximum;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            return rect;
        }

        private static RectTransform Paper(Transform parent, string name, Vector2 minimum, Vector2 maximum, Color color)
        {
            var rect = Panel(parent, name, minimum, maximum);
            var image = PlayerPrefabBuilder.Ensure<Image>(rect.gameObject);
            image.color = color;
            image.raycastTarget = false;
            return rect;
        }

        private static Text Label(Transform parent, string name, Vector2 minimum, Vector2 maximum, Font font)
        {
            var rect = Panel(parent, name, minimum, maximum);
            var text = PlayerPrefabBuilder.Ensure<Text>(rect.gameObject);
            text.font = font;
            text.alignment = TextAnchor.UpperLeft;
            text.lineSpacing = 1.05f;
            text.raycastTarget = false;
            return text;
        }

        private static T Load<T>(string path) where T : Object =>
            AssetDatabase.LoadAssetAtPath<T>(path) ?? throw new InvalidOperationException($"Отсутствует {path}.");
    }
}

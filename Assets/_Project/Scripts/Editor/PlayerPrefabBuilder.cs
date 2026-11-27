using System;
using System.Linq;
using MidnightProtocol.Player;
using Unity.Pipeline.Commands;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace MidnightProtocol.Editor
{
    internal static class PlayerPrefabBuilder
    {
        private const string PrefabPath = "Assets/_Project/Prefabs/Player/Player.prefab";
        private const string ScenePath = "Assets/_Project/Scenes/Store_Shift01.unity";
        private const string InputPath = "Assets/InputSystem_Actions.inputactions";

        [CliCommand("mp.setup-player", "Создаёт префаб игрока и ставит его на стартовую позицию у кассы.")]
        internal static object Build()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Сборка игрока доступна в режиме редактирования.");

            var playerLayer = LayerMask.NameToLayer("Player");
            if (playerLayer < 0)
                throw new InvalidOperationException("Отсутствует слой Player.");
            var inputs = AssetDatabase.LoadAssetAtPath<InputActionAsset>(InputPath) ??
                throw new InvalidOperationException($"Отсутствует карта управления {InputPath}.");
            var scene = SceneManager.GetSceneByPath(ScenePath);
            if (!scene.isLoaded)
                scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);

            var greybox = scene.GetRootGameObjects().Single(go => go.name == "Greybox").transform;
            var spawn = RequireChild(greybox, "Checkout/PlayerSpawn");
            var standard = RequireChild(greybox, "Storage/StandardMop");
            var red = RequireChild(greybox, "Storage/RedMop");

            var prefab = BuildPrefab(inputs, playerLayer);
            var player = scene.GetRootGameObjects()
                .SingleOrDefault(go => PrefabUtility.GetCorrespondingObjectFromSource(go) == prefab);
            if (player == null)
                player = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
            player.transform.SetPositionAndRotation(spawn.position, spawn.rotation);
            PrefabUtility.RecordPrefabInstancePropertyModifications(player.transform);

            SetupPickup(standard.gameObject, HandItemKind.StandardMop, "Взять обычную швабру");
            SetupPickup(red.gameObject, HandItemKind.RedMop, "Взять красную швабру");
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene))
                throw new InvalidOperationException($"Не удалось сохранить {ScenePath}.");
            SceneManager.SetActiveScene(scene);

            return new { scene = ScenePath, prefab = PrefabPath, spawn = "Checkout/PlayerSpawn" };
        }

        private static GameObject BuildPrefab(InputActionAsset inputs, int layer)
        {
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath) != null;
            var preview = existing ? default : EditorSceneManager.NewPreviewScene();
            var root = existing ? PrefabUtility.LoadPrefabContents(PrefabPath) : new GameObject("Player");
            if (!existing)
                SceneManager.MoveGameObjectToScene(root, preview);

            try
            {
                root.layer = layer;
                var character = Ensure<CharacterController>(root);
                character.height = 1.76f;
                character.radius = 0.28f;
                character.center = new(0f, 0.88f, 0f);
                character.stepOffset = 0.25f;
                character.skinWidth = 0.035f;
                character.minMoveDistance = 0f;

                var view = Child(root.transform, "FirstPersonCamera");
                view.localPosition = new(0f, 1.64f, 0f);
                view.tag = "MainCamera";
                var camera = Ensure<Camera>(view.gameObject);
                camera.fieldOfView = 65f;
                camera.nearClipPlane = 0.04f;
                camera.farClipPlane = 50f;
                Ensure<AudioListener>(view.gameObject);
                var hand = Child(view, "RightHandAnchor");
                hand.localPosition = new(0.34f, -0.48f, 0.82f);

                var (crosshair, prompt) = BuildHud(root.transform);
                using var controller = new SerializedObject(Ensure<FirstPersonController>(root));
                SetReference(controller, "inputActions", inputs);
                SetReference(controller, "view", view);
                controller.ApplyModifiedPropertiesWithoutUndo();

                using var inventory = new SerializedObject(Ensure<HandInventory>(root));
                SetReference(inventory, "rightHand", hand);
                inventory.ApplyModifiedPropertiesWithoutUndo();

                using var interactor = new SerializedObject(Ensure<PlayerInteractor>(root));
                SetReference(interactor, "view", view);
                SetReference(interactor, "crosshair", crosshair);
                SetReference(interactor, "prompt", prompt);
                interactor.FindProperty("raycastMask").intValue = Physics.DefaultRaycastLayers & ~(1 << layer);
                interactor.ApplyModifiedPropertiesWithoutUndo();

                var prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath, out var saved);
                return saved && prefab != null ? prefab :
                    throw new InvalidOperationException($"Не удалось сохранить {PrefabPath}.");
            }
            finally
            {
                if (existing)
                    PrefabUtility.UnloadPrefabContents(root);
                else
                    EditorSceneManager.ClosePreviewScene(preview);
            }
        }

        private static (Image, Text) BuildHud(Transform root)
        {
            var canvasRoot = Child(root, "InteractionHud", rectTransform: true);
            var canvas = Ensure<Canvas>(canvasRoot.gameObject);
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.pixelPerfect = true;
            canvas.sortingOrder = 20;

            var crosshair = Ensure<Image>(Child(canvasRoot, "Crosshair", rectTransform: true).gameObject);
            crosshair.raycastTarget = false;
            CenterRect(crosshair.rectTransform, Vector2.zero, new(4f, 4f));

            var prompt = Ensure<Text>(Child(canvasRoot, "Prompt", rectTransform: true).gameObject);
            prompt.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            prompt.alignment = TextAnchor.MiddleCenter;
            prompt.fontSize = 18;
            prompt.text = string.Empty;
            prompt.color = Color.white;
            prompt.raycastTarget = false;
            CenterRect(prompt.rectTransform, new(0f, -23f), new(420f, 30f));
            Ensure<Outline>(prompt.gameObject).effectDistance = new(1f, -1f);
            return (crosshair, prompt);
        }

        private static void CenterRect(RectTransform rect, Vector2 offset, Vector2 size)
        {
            rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.one * 0.5f;
            rect.anchoredPosition = offset;
            rect.sizeDelta = size;
        }

        internal static void SetupPickup(GameObject obj, HandItemKind kind, string prompt)
        {
            var pickup = Ensure<PickupItem>(obj);
            var body = obj.GetComponent<Rigidbody>();
            body.isKinematic = true;
            body.useGravity = true;
            PrefabUtility.RecordPrefabInstancePropertyModifications(body);

            using var serialized = new SerializedObject(pickup);
            serialized.FindProperty("kind").intValue = (int)kind;
            serialized.FindProperty("pickupPrompt").stringValue = prompt;
            serialized.FindProperty("heldEulerAngles").vector3Value = new(18f, 0f, 13f);
            serialized.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.RecordPrefabInstancePropertyModifications(pickup);
        }

        internal static Transform Child(Transform parent, string name, bool rectTransform = false)
        {
            var child = parent.Find(name);
            if (child != null)
                return child;

            var obj = rectTransform ? new GameObject(name, typeof(RectTransform)) : new GameObject(name);
            obj.layer = parent.gameObject.layer;
            SceneManager.MoveGameObjectToScene(obj, parent.gameObject.scene);
            obj.transform.SetParent(parent, false);
            return obj.transform;
        }

        private static Transform RequireChild(Transform parent, string name) =>
            parent.Find(name) ?? throw new InvalidOperationException($"В сцене отсутствует {name}.");

        internal static T Ensure<T>(GameObject obj) where T : Component =>
            obj.TryGetComponent<T>(out var component) ? component : obj.AddComponent<T>();

        internal static void SetReference(SerializedObject component, string field, Object value)
        {
            using var property = component.FindProperty(field);
            property.objectReferenceValue = value;
        }
    }
}

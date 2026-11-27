using System;
using System.Linq;
using MidnightProtocol.AI;
using MidnightProtocol.Escalation;
using MidnightProtocol.Events;
using MidnightProtocol.Player;
using MidnightProtocol.Rules;
using MidnightProtocol.Store;
using Unity.AI.Navigation;
using Unity.Pipeline.Commands;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;
using static MidnightProtocol.Editor.PlayerPrefabBuilder;

namespace MidnightProtocol.Editor
{
    internal static class EscalationSetupBuilder
    {
        internal const string ScenePath = "Assets/_Project/Scenes/Store_Shift01.unity";
        private const string ShiftPath = "Assets/_Project/Data/Shifts/FPV_Shift01.asset";
        private const string Models = "Assets/_Project/Art/Models/";

        [CliCommand("mp.setup-escalation", "Подключает последствия правил, охоту и экран поражения.",
            Effect = CommandEffect.Idempotent)]
        internal static object Build()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Сборка эскалации доступна в режиме редактирования.");

            var scene = SceneManager.GetSceneByPath(ScenePath);
            if (!scene.isLoaded)
                scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
            var greybox = scene.GetRootGameObjects().Single(go => go.name == "Greybox").transform;
            var player = scene.GetRootGameObjects().Select(go => go.GetComponent<FirstPersonController>())
                .Single(controller => controller != null);
            var shift = Load<ShiftConfigSO>(ShiftPath);
            var violations = Event<RuleViolatedEventChannelSO>("OnRuleViolated");
            var failed = Event<VoidEventChannelSO>("OnShiftFailed");
            var hall = greybox.Find("Checkout/SalesFloorLightSwitch").GetComponent<LightSwitch>();
            var storage = greybox.Find("Storage/StorageLightSwitch").GetComponent<LightSwitch>();
            var storageDoor = greybox.Find("Storage/StorageDoor").GetComponent<DoorController>();
            var root = Child(greybox, "Escalation");
            var shelter = At(root, "StorageShelter", new Vector3(3f, 1.35f, 12.36f));
            var storageVolume = Ensure<BoxCollider>(shelter.gameObject);
            storageVolume.isTrigger = true;
            storageVolume.size = new Vector3(5.65f, 2.7f, 3.39f);
            Ensure<NavMeshModifier>(shelter.gameObject).ignoreFromBuild = true;
            var knockPoint = At(root, "StorageKnockPoint", new Vector3(3f, 0f, 9.97f));
            var stalker = BuildStalker(root, greybox.GetComponent<NavMeshSurface>().agentTypeID);
            var effects = BuildEffects(root, greybox, hall);
            SetFields(Ensure<EscalationManager>(root.gameObject), p =>
            {
                SetReference(p, "onRuleViolated", violations);
                SetReference(p, "onEscalationChanged", Event<EscalationChangedEventChannelSO>("OnEscalationChanged"));
                SetReference(p, "onShiftFailed", failed);
                SetReference(p, "stalker", stalker);
                SetReference(p, "effects", effects);
                SetReference(p, "player", player.transform);
                SetReference(p, "storageVolume", storageVolume);
                SetReference(p, "storageLight", storage);
                SetReference(p, "storageDoor", storageDoor);
                SetReference(p, "knockPoint", knockPoint);
            });
            BuildRules(root, greybox, player.GetComponent<PlayerInteractor>(), storage, shift, violations);
            BuildFailureScreen(root, player, failed);

            if (!EditorBuildSettings.scenes.Any(entry => entry.enabled && entry.path == ScenePath))
            {
                EditorBuildSettings.scenes = EditorBuildSettings.scenes.Where(entry => entry.path != ScenePath)
                    .Append(new EditorBuildSettingsScene(ScenePath, true)).ToArray();
            }

            if (!EditorSceneManager.SaveScene(scene))
                throw new InvalidOperationException($"Не удалось сохранить {ScenePath}.");

            return new { scene = ScenePath, handler = root.name, navMesh = true };
        }

        [CliCommand("mp.debug-trigger-rule", "В PlayMode запускает событие правила или применяет его штраф.",
            Effect = CommandEffect.Additive)]
        internal static object TriggerRule(
            [CliArg("id", "Идентификатор правила, например R-01.", Required = true)] string id,
            [CliArg("violate", "Для R-03 применить штраф вместо начала крика.")] bool violate = false)
        {
            if (!EditorApplication.isPlaying)
                throw new InvalidOperationException("Отладка правил доступна в PlayMode.");

            var manager = Object.FindAnyObjectByType<EscalationManager>() ??
                throw new InvalidOperationException("В сцене отсутствует EscalationManager.");
            var rule = Load<ShiftConfigSO>(ShiftPath).Rules.SingleOrDefault(entry => entry.RuleId == id) ??
                throw new ArgumentException($"Правило {id} отсутствует в первой смене.");

            if (rule.ValidatorType == RuleValidatorType.StorageScreamLightOff && !violate)
                Event<VoidEventChannelSO>("OnStorageScreamStarted").Raise();
            else
                Event<RuleViolatedEventChannelSO>("OnRuleViolated")
                    .Raise(new RuleViolationPayload(rule.RuleId, rule.SeverityDelta, manager.transform.position));

            return new { rule = id, level = manager.Level, escapeUsed = manager.EscapeUsed, failed = manager.IsFailed };
        }

        private static StalkerEntity BuildStalker(Transform root, int agentType)
        {
            var body = At(root, "StalkerEntity", new Vector3(10.55f, 0f, 9.6f));
            var model = Model(body, "Silhouette", "SM_Customer_BlackCoat");
            model.localScale = new Vector3(0.86f, 1.08f, 0.86f);
            model.gameObject.SetActive(false);

            var agent = Ensure<NavMeshAgent>(body.gameObject);
            agent.agentTypeID = agentType;
            agent.radius = 0.25f;
            agent.height = 2.25f;
            agent.speed = 4.1f;
            agent.acceleration = 13f;
            agent.angularSpeed = 540f;
            agent.stoppingDistance = 0.2f;
            agent.avoidancePriority = 20;
            agent.enabled = false;

            var routes = Child(root, "StalkerRoutes");
            var markers = new[]
            {
                At(routes, "FarAisle", new Vector3(10.55f, 0f, 9.6f)),
                At(routes, "WestAisle", new Vector3(3.12f, 0f, 9.7f)),
                At(routes, "Entrance", new Vector3(3.06f, 0f, 2.32f))
            };
            var stalker = Ensure<StalkerEntity>(body.gameObject);
            SetFields(stalker, p =>
            {
                SetReference(p, "model", model.gameObject);
                SetArray(p, "spawnPoints", markers);
                p.FindProperty("contactBlockers").intValue = LayerMask.GetMask("Walls", "Shelves", "Interactable");
            });
            return stalker;
        }

        private static AnomalyEffects BuildEffects(Transform root, Transform greybox, LightSwitch hall)
        {
            var lights = new[] { "EntranceLight", "WestAislesLight", "EastAislesLight", "MeatLight" };
            var fixtures = lights.Select(name => greybox.Find("Lighting/" + name).GetComponent<Light>()).ToArray();
            var stock = Child(root, "FallingStock");
            var cans = new Transform[4];
            for (var index = 0; index < cans.Length; index++)
            {
                var mark = At(stock, $"Can{index + 1:D2}",
                    new Vector3(3.81f + 2.45f * (index / 2), 1.10f, 6.35f + 2.55f * (index % 2)));
                mark.localRotation = Quaternion.Euler(0f, 180f, 0f);
                Model(mark, "Can", "SM_Item_Can");
                cans[index] = mark;
            }

            var hum = Source(Child(root, "CoolerHum"), 0f, 0.22f);
            hum.loop = true;
            var cues = Source(Child(root, "AnomalyCues"), 0f, 0.65f);
            var knocks = Source(At(root, "StorageKnocks", new Vector3(3f, 1.24f, 10.50f)), 1f, 0.9f);
            var effects = Ensure<AnomalyEffects>(root.gameObject);
            SetFields(effects, p =>
            {
                SetReference(p, "hallSwitch", hall);
                SetArray(p, "hallLights", fixtures);
                SetArray(p, "cans", cans);
                SetReference(p, "ambience", hum);
                SetReference(p, "cues", cues);
                SetReference(p, "storageKnocks", knocks);
                SetReference(p, "knockClip", Load<AudioClip>("Assets/_Project/Audio/SFX/CustomerImpatientKnock.wav"));
            });
            return effects;
        }

        private static void BuildRules(Transform root, Transform greybox, PlayerInteractor player,
            LightSwitch storage, ShiftConfigSO shift, RuleViolatedEventChannelSO violations)
        {
            SetFields(Ensure<ShiftRuleRunner>(root.gameObject), p =>
            {
                SetReference(p, "shift", shift);
                SetReference(p, "player", player);
                SetReference(p, "checkout", greybox.Find("Checkout/CheckoutCounter").GetComponent<CheckoutCounter>());
                SetReference(p, "customers", greybox.GetComponentInChildren<CustomerSpawner>(true));
                SetReference(p, "storageLight", storage);
                SetReference(p, "onStorageScreamStarted", Event<VoidEventChannelSO>("OnStorageScreamStarted"));
                SetReference(p, "onRoomLightToggled", Event<RoomLightEventChannelSO>("OnRoomLightToggled"));
                SetReference(p, "onSpillCleanAttempt", Event<SpillCleanEventChannelSO>("OnSpillCleanAttempt"));
                SetReference(p, "onShelfStocked", Event<ShelfStockedEventChannelSO>("OnShelfStocked"));
                SetReference(p, "onRuleViolated", violations);
            });
        }

        private static void BuildFailureScreen(Transform root, FirstPersonController player, VoidEventChannelSO failed)
        {
            var ui = Child(root, "ShiftFailureUI", rectTransform: true);
            var canvas = Ensure<Canvas>(ui.gameObject);
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 50;
            var scaler = Ensure<CanvasScaler>(ui.gameObject);
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            Ensure<GraphicRaycaster>(ui.gameObject);

            var flash = Surface(ui, "AttackFlash", Vector2.zero, Vector2.one, new Color32(82, 10, 13, 255));
            var flashGroup = Ensure<CanvasGroup>(flash.gameObject);
            flashGroup.alpha = 0f;
            flash.raycastTarget = false;
            flash.gameObject.SetActive(false);

            var panel = Surface(ui, "FailurePanel", Vector2.zero, Vector2.one, new Color32(16, 12, 15, 255));
            Label(panel.transform, "Title", new Vector2(0.1f, 0.55f), new Vector2(0.9f, 0.71f),
                "Смена провалена", 64, new Color32(255, 229, 208, 255));
            var buttonSurface = Surface(panel.transform, "Restart", new Vector2(0.38f, 0.37f), new Vector2(0.62f, 0.48f),
                new Color32(118, 43, 45, 255));
            var button = Ensure<Button>(buttonSurface.gameObject);
            button.targetGraphic = buttonSurface;
            Label(button.transform, "Label", Vector2.zero, Vector2.one, "Сыграть ещё раз", 32, Color.white);
            panel.gameObject.SetActive(false);

            var input = Child(root, "FailureEventSystem").gameObject;
            input.SetActive(false);
            Ensure<EventSystem>(input).firstSelectedGameObject = button.gameObject;
            Ensure<InputSystemUIInputModule>(input);

            SetFields(Ensure<ShiftFailureScreen>(ui.gameObject), p =>
            {
                SetReference(p, "onShiftFailed", failed);
                SetReference(p, "player", player);
                SetReference(p, "flash", flashGroup);
                SetReference(p, "panel", panel.gameObject);
                SetReference(p, "restart", button);
                SetReference(p, "eventSystem", input);
            });
        }

        private static Image Surface(Transform parent, string name, Vector2 min, Vector2 max, Color color)
        {
            var image = Ensure<Image>(Rect(parent, name, min, max).gameObject);
            image.color = color;
            return image;
        }

        private static void Label(Transform parent, string name, Vector2 min, Vector2 max, string message,
            int size, Color color)
        {
            var text = Ensure<Text>(Rect(parent, name, min, max).gameObject);
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.text = message;
            text.fontSize = size;
            text.alignment = TextAnchor.MiddleCenter;
            text.color = color;
            text.raycastTarget = false;
        }

        private static RectTransform Rect(Transform parent, string name, Vector2 min, Vector2 max)
        {
            var rect = (RectTransform)Child(parent, name, rectTransform: true);
            rect.anchorMin = min;
            rect.anchorMax = max;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            return rect;
        }

        private static Transform Model(Transform parent, string name, string modelName)
        {
            var instance = parent.Find(name);
            if (instance != null)
                return instance;
            instance = ((GameObject)PrefabUtility.InstantiatePrefab(Load<GameObject>(Models + modelName + ".fbx"), parent)).transform;
            instance.name = name;
            instance.localPosition = Vector3.zero;
            return instance;
        }

        private static Transform At(Transform parent, string name, Vector3 point)
        {
            var transform = Child(parent, name);
            transform.localPosition = point;
            return transform;
        }

        private static AudioSource Source(Transform parent, float spatialBlend, float volume)
        {
            var source = Ensure<AudioSource>(parent.gameObject);
            source.playOnAwake = false;
            source.spatialBlend = spatialBlend;
            source.volume = volume;
            return source;
        }

        private static T Event<T>(string name) where T : ScriptableObject =>
            Load<T>($"Assets/_Project/Data/Events/{name}.asset");

        private static T Load<T>(string path) where T : Object =>
            AssetDatabase.LoadAssetAtPath<T>(path) ?? throw new InvalidOperationException($"Отсутствует {path}.");

        private static void SetFields(Component component, Action<SerializedObject> configure)
        {
            using var properties = new SerializedObject(component);
            configure(properties);
            properties.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetArray(SerializedObject component, string field, Object[] values)
        {
            using var property = component.FindProperty(field);
            property.arraySize = values.Length;
            for (var index = 0; index < values.Length; index++)
                property.GetArrayElementAtIndex(index).objectReferenceValue = values[index];
        }
    }
}

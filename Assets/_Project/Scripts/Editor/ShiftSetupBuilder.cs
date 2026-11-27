using System;
using System.Linq;
using MidnightProtocol.AI;
using MidnightProtocol.Escalation;
using MidnightProtocol.Events;
using MidnightProtocol.Player;
using MidnightProtocol.Rules;
using MidnightProtocol.Shift;
using MidnightProtocol.Store;
using MidnightProtocol.UI;
using Unity.AI.Navigation;
using Unity.Pipeline.Commands;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using static MidnightProtocol.Editor.PlayerPrefabBuilder;
using static MidnightProtocol.Editor.SessionMenuLayout;

namespace MidnightProtocol.Editor
{
    internal static class ShiftSetupBuilder
    {
        internal const string MenuPath = "Assets/_Project/Scenes/MainMenu.unity";
        internal const string StorePath = "Assets/_Project/Scenes/Store_Shift01.unity";

        [CliCommand("mp.setup-shift", "Собирает первую смену, ритуал закрытия и меню.",
            Effect = CommandEffect.Idempotent)]
        internal static object Build()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Сборка смены доступна в режиме редактирования.");

            NotebookPrefabBuilder.Build();
            var scene = SceneManager.GetSceneByPath(StorePath);
            if (!scene.isLoaded)
                scene = EditorSceneManager.OpenScene(StorePath, OpenSceneMode.Additive);

            var roots = scene.GetRootGameObjects();
            var greybox = roots.Single(go => go.name == "Greybox").transform;
            var player = roots.Select(go => go.GetComponent<FirstPersonController>()).Single(value => value != null);
            var shiftRoot = Child(greybox, "Shift");
            var subtitles = Channel<SubtitleEventChannelSO>("OnSubtitleRequested");
            var complete = Channel<VoidEventChannelSO>("OnShiftClosed");
            var failed = Channel<VoidEventChannelSO>("OnShiftFailed");
            var customers = greybox.GetComponentInChildren<CustomerSpawner>();
            Set(customers, p => SetReference(p, "onSubtitleRequested", subtitles));

            var management = Ensure<ShiftManager>(shiftRoot.gameObject);
            BuildRegisterButton(greybox.Find("Checkout"), management);
            var clock = BuildClock(shiftRoot);
            var spillRoot = greybox.Find("SalesFloor/Spills");
            var spills = new[] { "Dirt01", "Blood01", "Dirt02", "Blood02" }
                .Select(name => spillRoot.Find(name).GetComponent<SpillSpot>()).ToArray();
            for (var index = 0; index < spills.Length; index++)
                spills[index].gameObject.SetActive(index == 0);

            var audio = Ensure<AudioSource>(Child(greybox.Find("Storage"), "ScreamAudio").gameObject);
            audio.transform.localPosition = new Vector3(3.13f, 1.10f, 12.6f);
            audio.playOnAwake = false;
            audio.spatialBlend = 1f;
            audio.minDistance = 1.25f;
            audio.maxDistance = 15f;
            audio.volume = 0.84f;

            var result = greybox.GetComponentInChildren<ShiftFailureScreen>(true);
            BuildResult(result, complete);
            BuildSubtitles(shiftRoot, subtitles);
            SessionMenuLayout.Build(shiftRoot, mainMenu: false, player, complete, failed);

            Set(management, p =>
            {
                SetReference(p, "config", Load<ShiftConfigSO>("Assets/_Project/Data/Shifts/FPV_Shift01.asset"));
                SetReference(p, "checkout", greybox.Find("Checkout/CheckoutCounter").GetComponent<CheckoutCounter>());
                SetReference(p, "customers", customers);
                SetReference(p, "entrance", greybox.Find("Entrance/EntryGlassDoor").GetComponent<DoorController>());
                SetReference(p, "entranceLock", greybox.GetComponentInChildren<DoorLock>());
                SetReference(p, "storageDoor", greybox.Find("Storage/StorageDoor").GetComponent<DoorController>());
                SetReference(p, "storageLight", greybox.Find("Storage/StorageLightSwitch").GetComponent<LightSwitch>());
                SetReference(p, "screamAudio", audio);
                SetReference(p, "notebook", player.GetComponentInChildren<NotebookUI>());
                SetReference(p, "clock", clock);
                SetReference(p, "result", result);
                SetReference(p, "escalation", greybox.GetComponentInChildren<EscalationManager>());
                SetReference(p, "rules", greybox.GetComponentInChildren<ShiftRuleRunner>());
                SetReference(p, "onShelfStocked", Channel<ShelfStockedEventChannelSO>("OnShelfStocked"));
                SetReference(p, "onRoomLightToggled", Channel<RoomLightEventChannelSO>("OnRoomLightToggled"));
                SetReference(p, "onRuleViolated", Channel<RuleViolatedEventChannelSO>("OnRuleViolated"));
                SetReference(p, "onEscalationChanged", Channel<EscalationChangedEventChannelSO>("OnEscalationChanged"));
                SetReference(p, "onStorageScreamStarted", Channel<VoidEventChannelSO>("OnStorageScreamStarted"));
                SetReference(p, "onShiftClosed", complete);
                SetReference(p, "onShiftFailed", failed);
                SetReference(p, "onSubtitleRequested", subtitles);
                var array = p.FindProperty("spills");
                array.arraySize = spills.Length;
                for (var index = 0; index < spills.Length; index++)
                    array.GetArrayElementAtIndex(index).objectReferenceValue = spills[index];
            });

            Save(scene, StorePath);
            BuildMainMenu();
            RegisterScenes();
            return new { store = StorePath, menu = MenuPath, spills = spills.Length };
        }

        private static void BuildRegisterButton(Transform checkout, ShiftManager shift)
        {
            var button = checkout.Find("CloseShiftButton");
            if (button == null)
            {
                var cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
                cube.name = "CloseShiftButton";
                SceneManager.MoveGameObjectToScene(cube, checkout.gameObject.scene);
                cube.transform.SetParent(checkout, false);
                button = cube.transform;
            }

            button.gameObject.layer = LayerMask.NameToLayer("Interactable");
            button.localPosition = new Vector3(2.43f, 1.025f, 3.745f);
            button.localScale = new Vector3(0.22f, 0.055f, 0.16f);
            Ensure<NavMeshModifier>(button.gameObject).ignoreFromBuild = true;
            Set(Ensure<CloseShiftRegister>(button.gameObject), p => SetReference(p, "shift", shift));
        }

        private static Text BuildClock(Transform root)
        {
            var clock = (RectTransform)Child(root, "WallClock", rectTransform: true);
            clock.localPosition = new Vector3(2.25f, 2.43f, 0.16f);
            clock.localRotation = Quaternion.Euler(0f, 180f, 0f);
            clock.localScale = Vector3.one * 0.0026f;
            clock.sizeDelta = new Vector2(256f, 86f);
            var canvas = Ensure<Canvas>(clock.gameObject);
            canvas.renderMode = RenderMode.WorldSpace;
            var face = Paint(Rect(clock, "Face", 0f, 0f, 1f, 1f), new Color32(29, 14, 20, 255));
            face.raycastTarget = false;
            return Label(clock, "Digits", 0.05f, 0f, 0.95f, 1f, "23:00", 64, new Color32(255, 142, 103, 255));
        }

        private static void BuildResult(ShiftFailureScreen result, VoidEventChannelSO complete)
        {
            var panel = result.transform.Find("FailurePanel");
            var title = panel.Find("Title").GetComponent<Text>();
            var summary = Label(panel, "CompletionSummary", 0.18f, 0.48f, 0.82f, 0.58f, "", 32,
                new Color32(244, 225, 213, 255));
            summary.gameObject.SetActive(false);
            Set(result, p =>
            {
                SetReference(p, "onShiftClosed", complete);
                SetReference(p, "title", title);
                SetReference(p, "completionSummary", summary);
            });
        }

        private static void BuildSubtitles(Transform root, SubtitleEventChannelSO channel)
        {
            var ui = Child(root, "SubtitleCanvas", rectTransform: true);
            EnsureCanvas(ui, 30);
            var text = Label(ui, "Caption", 0.15f, 0.11f, 0.85f, 0.18f, "", 34, Color.white);
            Ensure<Outline>(text.gameObject).effectDistance = new Vector2(2f, -2f);
            text.enabled = false;
            Set(Ensure<AmbientSubtitles>(ui.gameObject), p =>
            {
                SetReference(p, "channel", channel);
                SetReference(p, "caption", text);
            });
        }

        private static void BuildMainMenu()
        {
            var menu = SceneManager.GetSceneByPath(MenuPath);
            var alreadyOpen = menu.isLoaded;
            if (!alreadyOpen)
            {
                menu = AssetDatabase.LoadAssetAtPath<SceneAsset>(MenuPath) == null
                    ? EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive)
                    : EditorSceneManager.OpenScene(MenuPath, OpenSceneMode.Additive);
            }

            var root = menu.GetRootGameObjects().SingleOrDefault(go => go.name == "MainMenu");
            if (root == null)
            {
                root = new GameObject("MainMenu");
                SceneManager.MoveGameObjectToScene(root, menu);
            }

            var camera = Ensure<Camera>(Child(root.transform, "MenuCamera").gameObject);
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color32(16, 13, 18, 255);
            camera.cullingMask = 0;
            SessionMenuLayout.Build(root.transform, mainMenu: true);
            Save(menu, MenuPath);
            if (!alreadyOpen)
                EditorSceneManager.CloseScene(menu, removeScene: true);
        }

        private static void RegisterScenes()
        {
            var scenes = new[] { new EditorBuildSettingsScene(MenuPath, true), new EditorBuildSettingsScene(StorePath, true) }
                .Concat(EditorBuildSettings.scenes.Where(entry => entry.path != MenuPath && entry.path != StorePath));
            EditorBuildSettings.scenes = scenes.ToArray();
        }

        private static void Save(Scene scene, string path)
        {
            if (!EditorSceneManager.SaveScene(scene, path))
                throw new InvalidOperationException($"Не удалось сохранить {path}.");
        }

        private static T Channel<T>(string name) where T : ScriptableObject =>
            Load<T>($"Assets/_Project/Data/Events/{name}.asset");

        private static T Load<T>(string path) where T : UnityEngine.Object =>
            AssetDatabase.LoadAssetAtPath<T>(path) ?? throw new InvalidOperationException($"Отсутствует {path}.");
    }
}

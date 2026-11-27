using System;
using System.Linq;
using MidnightProtocol.AI;
using MidnightProtocol.Audio;
using MidnightProtocol.Escalation;
using MidnightProtocol.Events;
using MidnightProtocol.Player;
using MidnightProtocol.Rules;
using MidnightProtocol.Shift;
using MidnightProtocol.Store;
using MidnightProtocol.UI;
using Unity.Pipeline.Commands;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.SceneManagement;
using static MidnightProtocol.Editor.PlayerPrefabBuilder;
using static MidnightProtocol.Editor.SessionMenuLayout;

namespace MidnightProtocol.Editor
{
    internal static class AudioSetupBuilder
    {
        private const string Root = "Assets/_Project/Audio/";
        private const string MixerPath = Root + "Mixer/MainAudioMixer.mixer";

        [CliCommand("mp.setup-audio", "Подключает четыре слоя звука, микшер, окклюзию и субтитры.",
            Effect = CommandEffect.Idempotent)]
        internal static object Build()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Сборка аудио доступна в режиме редактирования.");

            var mixer = AssetDatabase.LoadAssetAtPath<AudioMixer>(MixerPath) ??
                throw new InvalidOperationException($"Отсутствует {MixerPath}.");
            var ambient = Group(mixer, "Master/Ambient", "Ambient");
            var interactions = Group(mixer, "SFX/Interactions", "Interactions");
            var anomalies = Group(mixer, "SFX/Anomalies", "Anomalies");
            var threat = Group(mixer, "SFX/Threat", "Threat");

            AudioCueAssets.Generate();
            RouteCustomerPrefab("CustomerNormal", interactions);
            RouteCustomerPrefab("CustomerBlackCoat", interactions);
            ConfigureScene(ShiftSetupBuilder.StorePath, scene =>
            {
                var roots = scene.GetRootGameObjects();
                var store = roots.Single(root => root.name == "Greybox").transform;
                var player = roots.Select(root => root.GetComponent<FirstPersonController>()).Single(value => value != null);
                var subtitles = Channel<SubtitleEventChannelSO>("OnSubtitleRequested");
                ConfigureAmbience(store, ambient);
                ConfigureInteractions(store, interactions);
                ConfigureAnomalies(store, anomalies, subtitles);
                ConfigureThreat(store, player, threat, subtitles);
                ConfigureMenu(roots, mixer);
            });
            ConfigureScene(ShiftSetupBuilder.MenuPath, scene => ConfigureMenu(scene.GetRootGameObjects(), mixer));
            AssetDatabase.SaveAssets();
            return new { mixer = MixerPath, layers = new[] { ambient.name, interactions.name, anomalies.name, threat.name } };
        }

        private static void ConfigureAmbience(Transform store, AudioMixerGroup group)
        {
            var cooler = store.Find("SalesFloor/MeatDepartment/MeatCooler");
            var hum = store.Find("Escalation/CoolerHum").GetComponent<AudioSource>();
            hum.transform.position = cooler.position + Vector3.up * 0.65f;
            ConfigureSource(hum, group, 1f, 0.36f);
            hum.minDistance = 4f;
            hum.loop = true;

            var fixtures = store.Find("Lighting");
            var crackle = Source(Child(fixtures.Find("WestAislesLight"), "CrackleAudio"), group, 1f, 0.34f,
                Clip("Ambient/FluorescentCrackle"));
            crackle.loop = true;
            crackle.playOnAwake = true;
            crackle.minDistance = 3f;
            Set(Ensure<FluorescentAmbience>(crackle.gameObject), p =>
            {
                var lights = fixtures.GetComponentsInChildren<Light>().Where(light => light.name != "StorageLight").ToArray();
                var lamps = p.FindProperty("lamps");
                lamps.arraySize = lights.Length;
                for (var index = 0; index < lights.Length; index++)
                    lamps.GetArrayElementAtIndex(index).objectReferenceValue = lights[index];
            });
        }

        private static void ConfigureInteractions(Transform store, AudioMixerGroup group)
        {
            var counter = store.Find("Checkout/CheckoutCounter");
            var scanner = Source(Child(counter, "ScannerAudio"), group, 1f, 0.55f, Clip("SFX/ScannerBeep"));
            scanner.transform.localPosition = Vector3.up * 1.05f;
            Set(counter.GetComponent<CheckoutCounter>(), p => SetReference(p, "scannerAudio", scanner));

            var dirt = Clip("SFX/MopDirt");
            var blood = Clip("SFX/MopBlood");
            foreach (var spill in store.Find("SalesFloor/Spills").GetComponentsInChildren<SpillSpot>(true))
            {
                var source = Source(spill.transform, group, 1f, 0.76f, spill.SpillType == SpillType.Blood ? blood : dirt);
                Set(spill, p => SetReference(p, "mopAudio", source));
            }
        }

        private static void ConfigureAnomalies(Transform store, AudioMixerGroup group, SubtitleEventChannelSO subtitles)
        {
            var whisper = Source(Child(store.Find("Escalation"), "WhisperAudio"), group, 0f, 0.64f);
            Set(store.GetComponentInChildren<AnomalyEffects>(), p =>
            {
                SetReference(p, "whisperAudio", whisper);
                SetReference(p, "subtitles", subtitles);
            });

            var storage = store.Find("Storage");
            var door = storage.Find("StorageDoor").GetComponent<DoorController>();
            var source = Source(Child(storage, "ScreamAudio"), group, 1f, 1f);
            source.transform.localPosition = new Vector3(3.13f, 1.10f, 12.6f);
            source.minDistance = 1.25f;
            Ensure<AudioLowPassFilter>(source.gameObject).cutoffFrequency = 22000f;
            Set(Ensure<AudioOcclusionController>(source.gameObject), p => SetReference(p, "door", door));
            Set(Ensure<StorageScreamAudio>(source.gameObject), p =>
            {
                SetReference(p, "door", door);
                SetReference(p, "storageLight", storage.Find("StorageLightSwitch").GetComponent<LightSwitch>());
                SetReference(p, "onScream", Channel<VoidEventChannelSO>("OnStorageScreamStarted"));
                SetReference(p, "onClosed", Channel<VoidEventChannelSO>("OnShiftClosed"));
                SetReference(p, "onFailed", Channel<VoidEventChannelSO>("OnShiftFailed"));
                SetReference(p, "onLightChanged", Channel<RoomLightEventChannelSO>("OnRoomLightToggled"));
                SetReference(p, "subtitles", subtitles);
            });

            var caption = store.GetComponentInChildren<SubtitleUI>(true).transform.Find("Caption").GetComponent<RectTransform>();
            caption.anchorMin = new Vector2(0.15f, 0.10f);
            caption.anchorMax = new Vector2(0.85f, 0.19f);
            caption.offsetMin = caption.offsetMax = Vector2.zero;
        }

        private static void ConfigureThreat(Transform store, FirstPersonController player, AudioMixerGroup group,
            SubtitleEventChannelSO subtitles)
        {
            var warning = Source(Child(player.transform, "GazeWarningAudio"), group, 0f, 0.6f, Clip("SFX/GazeWarning"));
            warning.loop = true;
            Set(store.GetComponentInChildren<ShiftRuleRunner>(), p =>
            {
                SetReference(p, "gazeWarning", warning);
                SetReference(p, "subtitles", subtitles);
            });

            var escalation = store.Find("Escalation");
            ConfigureSource(escalation.Find("AnomalyCues").GetComponent<AudioSource>(), group, 0f, 0.65f);
            ConfigureSource(escalation.Find("StorageKnocks").GetComponent<AudioSource>(), group, 1f, 0.9f);
            var stalker = escalation.GetComponentInChildren<StalkerEntity>();
            var steps = Source(Child(stalker.transform, "FootstepAudio"), group, 1f, 0.8f, Clip("SFX/StalkerStep"));
            Set(stalker, p =>
            {
                SetReference(p, "footsteps", steps);
                SetReference(p, "subtitles", subtitles);
            });
        }

        private static void ConfigureMenu(GameObject[] roots, AudioMixer mixer)
        {
            var menu = roots.Select(root => root.GetComponentInChildren<SessionMenu>(true)).Single(value => value != null);
            Set(menu, p => SetReference(p, "audioMixer", mixer));
        }

        private static void RouteCustomerPrefab(string name, AudioMixerGroup group)
        {
            var path = $"Assets/_Project/Prefabs/Customers/{name}.prefab";
            var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                root.GetComponent<AudioSource>().outputAudioMixerGroup = group;
                PrefabUtility.SaveAsPrefabAsset(root, path, out var saved);
                if (!saved)
                    throw new InvalidOperationException($"Не удалось сохранить {path}.");
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static void ConfigureScene(string path, Action<Scene> configure)
        {
            var scene = SceneManager.GetSceneByPath(path);
            var opened = !scene.isLoaded;
            if (opened)
                scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
            configure(scene);
            if (!EditorSceneManager.SaveScene(scene))
                throw new InvalidOperationException($"Не удалось сохранить {path}.");
            if (opened)
                EditorSceneManager.CloseScene(scene, removeScene: true);
        }

        private static AudioSource Source(Transform node, AudioMixerGroup group, float space, float volume,
            AudioClip clip = null)
        {
            var source = Ensure<AudioSource>(node.gameObject);
            ConfigureSource(source, group, space, volume);
            source.clip = clip;
            return source;
        }

        private static void ConfigureSource(AudioSource source, AudioMixerGroup group, float space, float volume)
        {
            source.outputAudioMixerGroup = group;
            source.playOnAwake = false;
            source.spatialBlend = space;
            source.dopplerLevel = 0f;
            source.maxDistance = 15f;
            source.volume = volume;
        }

        private static AudioMixerGroup Group(AudioMixer mixer, string path, string name) =>
            mixer.FindMatchingGroups(path).Single(group => group.name == name);

        private static AudioClip Clip(string name) =>
            AssetDatabase.LoadAssetAtPath<AudioClip>(Root + name + ".wav");

        private static T Channel<T>(string name) where T : ScriptableObject =>
            AssetDatabase.LoadAssetAtPath<T>($"Assets/_Project/Data/Events/{name}.asset");
    }
}

#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using MidnightProtocol.AI;
using MidnightProtocol.Escalation;
using MidnightProtocol.Events;
using MidnightProtocol.Player;
using MidnightProtocol.Store;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace MidnightProtocol.Tests
{
    public sealed class EscalationTests
    {
        private const string ScenePath = "Assets/_Project/Scenes/Store_Shift01.unity";

        private Scene testScene;
        private GameObject[] originalRoots = Array.Empty<GameObject>();
        private GameObject player;
        private Transform greybox;
        private EscalationManager manager;
        private StalkerEntity stalker;
        private DoorController door;
        private LightSwitch storageLight;

        [UnitySetUp]
        public IEnumerator LoadStore()
        {
            var original = SceneManager.GetSceneByPath(ScenePath);
            if (original.isLoaded)
            {
                originalRoots = original.GetRootGameObjects().Where(root => root.activeSelf).ToArray();
                foreach (var root in originalRoots)
                    root.SetActive(false);
            }

            var count = SceneManager.sceneCount;
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(
                ScenePath, new LoadSceneParameters(LoadSceneMode.Additive));
            testScene = SceneManager.GetSceneAt(count);
            var roots = testScene.GetRootGameObjects();
            player = roots.Single(root => root.GetComponent<FirstPersonController>() != null);
            greybox = roots.Single(root => root.name == "Greybox").transform;
            manager = greybox.GetComponentInChildren<EscalationManager>();
            stalker = greybox.GetComponentInChildren<StalkerEntity>();
            door = greybox.Find("Storage/StorageDoor").GetComponent<DoorController>();
            storageLight = greybox.Find("Storage/StorageLightSwitch").GetComponent<LightSwitch>();
            yield return null;
        }

        [UnityTest]
        public IEnumerator RuleCallbacksRaiseLevelsAndTheShelterOnlySavesOnce()
        {
            List<int> levels = new();
            var changes = Channel<EscalationChangedEventChannelSO>("OnEscalationChanged");
            changes.Raised += levels.Add;
            try
            {
                Assert.That(manager.Level, Is.Zero);
                var stocked = Channel<ShelfStockedEventChannelSO>("OnShelfStocked");
                stocked.Raise(new ShelfStockPayload(ItemType.MeatTray, 0));
                Assert.That(manager.Level, Is.Zero);
                stocked.Raise(new ShelfStockPayload(ItemType.MeatTray, 1));
                Assert.That(manager.Level, Is.EqualTo(1));
                var cans = greybox.Find("Escalation/FallingStock").GetComponentsInChildren<Rigidbody>();
                Assert.That(cans, Has.Length.EqualTo(2));

                Violate();
                Assert.That(manager.Level, Is.EqualTo(2));
                Assert.That(stalker.IsVisible, Is.True);
                var hum = greybox.Find("Escalation/CoolerHum").GetComponent<AudioSource>();
                Assert.That(hum.mute, Is.True);
                var lights = greybox.Find("Lighting").GetComponentsInChildren<Light>()
                    .Where(light => light.name != "StorageLight");
                Assert.That(lights.Count(light => light.enabled), Is.EqualTo(2));

                MovePlayer(new Vector3(2.65f, 0f, 11.7f));
                door.TrySetOpen(true);
                storageLight.SetOn(true);
                Violate();
                Assert.That(manager.Level, Is.EqualTo(3));
                Assert.That(stalker.IsHunting, Is.True);
                yield return null;
                Assert.That(manager.EscapeUsed, Is.False);

                door.TrySetOpen(false);
                yield return null;
                Assert.That(manager.EscapeUsed, Is.False);
                storageLight.SetOn(false);
                yield return null;
                yield return null;
                Assert.That(manager.EscapeUsed, Is.True);
                Assert.That(stalker.IsHunting, Is.False);
                Assert.That(stalker.IsVisible, Is.True);
                yield return new WaitForSeconds(3.08f);
                Assert.That(stalker.IsVisible, Is.False);
                Assert.That(manager.Level, Is.EqualTo(2));
                Assert.That(manager.IsFailed, Is.False);

                Violate();
                Assert.That(manager.IsFailed, Is.True);
                Assert.That(levels, Is.EqualTo(new[] { 1, 2, 3, 2, 3 }));
                yield return new WaitForSecondsRealtime(0.45f);
                Assert.That(FailurePanelActive(), Is.True);
            }
            finally
            {
                changes.Raised -= levels.Add;
            }
        }

        [UnityTest]
        public IEnumerator StalkerMovesOnNavMeshAndContactFailsShift()
        {
            MovePlayer(new Vector3(2.25f, 0f, 4.42f));
            Violate(2);
            Violate();
            Assert.That(manager.Level, Is.EqualTo(3));
            var start = stalker.transform.position;
            yield return new WaitForSeconds(0.8f);
            var agent = stalker.GetComponent<NavMeshAgent>();
            Assert.That(agent.isOnNavMesh, Is.True);
            Assert.That(Vector3.Distance(stalker.transform.position, start), Is.GreaterThan(0.1f));
            MovePlayer(stalker.transform.position);
            yield return null;
            yield return null;
            Assert.That(manager.IsFailed, Is.True);
            Assert.That(stalker.IsVisible, Is.False);
            yield return new WaitForSecondsRealtime(0.45f);
            Assert.That(FailurePanelActive(), Is.True);
        }

        [UnityTest]
        public IEnumerator ClosedDarkStorageDoesNotSaveAfterTheDeadline()
        {
            MovePlayer(new Vector3(2.65f, 0f, 11.7f));
            door.TrySetOpen(false);
            storageLight.SetOn(true);
            Violate(2);
            Violate();
            var timeScale = Time.timeScale;
            try
            {
                Time.timeScale = 6f;
                yield return new WaitForSeconds(4.6f);
                storageLight.SetOn(false);
                yield return null;
                yield return null;
                Assert.That(manager.EscapeUsed, Is.False);
                Assert.That(manager.IsFailed, Is.False);
                Assert.That(stalker.IsHunting, Is.True);
            }
            finally
            {
                Time.timeScale = timeScale;
            }
        }

        [UnityTest]
        public IEnumerator StorageDoorFiltersScreamsAndAccessibilityControlsCaptions()
        {
            const string subtitlesKey = "MidnightProtocol.Settings.Subtitles";
            var oldValue = PlayerPrefs.GetInt(subtitlesKey, -1);
            try
            {
                PlayerPrefs.SetInt(subtitlesKey, 1);
                var emitter = greybox.Find("Storage/ScreamAudio");
                var filter = emitter.GetComponent<AudioLowPassFilter>();
                var source = emitter.GetComponent<AudioSource>();
                var caption = greybox.Find("Shift/SubtitleCanvas/Caption").GetComponent<Text>();

                door.TrySetOpen(false);
                Assert.That(filter.cutoffFrequency, Is.LessThanOrEqualTo(800f));
                yield return new WaitForSecondsRealtime(0.12f);
                Assert.That(filter.cutoffFrequency, Is.EqualTo(650f).Within(1f));
                Assert.That(source.volume, Is.EqualTo(0.45f).Within(0.001f));

                storageLight.SetOn(true);
                Channel<VoidEventChannelSO>("OnStorageScreamStarted").Raise();
                Assert.That(source.isPlaying, Is.True);
                Assert.That(source.outputAudioMixerGroup.name, Is.EqualTo("Anomalies"));
                Assert.That(caption.enabled, Is.True);
                Assert.That(caption.text, Does.Contain("[Приглушённые крики из кладовой]"));
                Violate();
                Assert.That(caption.text, Does.Contain("[Тихий шёпот]"));
                Assert.That(caption.text, Does.Contain("[Приглушённые крики из кладовой]"));

                Assert.That(door.TrySetOpen(true), Is.True);
                Assert.That(filter.cutoffFrequency, Is.GreaterThanOrEqualTo(18000f));
                yield return new WaitForSecondsRealtime(0.12f);
                Assert.That(filter.cutoffFrequency, Is.EqualTo(22000f).Within(1f));
                Assert.That(source.volume, Is.EqualTo(1f).Within(0.001f));

                storageLight.SetOn(false);
                Assert.That(source.isPlaying, Is.False);
                PlayerPrefs.SetInt(subtitlesKey, 0);
                yield return null;
                Assert.That(caption.enabled, Is.False);
            }
            finally
            {
                if (oldValue == -1)
                    PlayerPrefs.DeleteKey(subtitlesKey);
                else
                    PlayerPrefs.SetInt(subtitlesKey, oldValue);
            }
        }

        private bool FailurePanelActive() =>
            greybox.Find("Escalation/ShiftFailureUI/FailurePanel").gameObject.activeInHierarchy;

        private void MovePlayer(Vector3 position)
        {
            var character = player.GetComponent<CharacterController>();
            character.enabled = false;
            player.transform.position = position;
            character.enabled = true;
        }

        private static void Violate(int severity = 1) => Channel<RuleViolatedEventChannelSO>("OnRuleViolated")
            .Raise(new RuleViolationPayload("R-01", severity, Vector3.zero));

        private static T Channel<T>(string name) where T : ScriptableObject =>
            AssetDatabase.LoadAssetAtPath<T>($"Assets/_Project/Data/Events/{name}.asset");

        [UnityTearDown]
        public IEnumerator RestoreStore()
        {
            if (testScene.isLoaded)
                yield return SceneManager.UnloadSceneAsync(testScene);
            foreach (var root in originalRoots)
                if (root != null)
                    root.SetActive(true);
        }
    }
}
#endif

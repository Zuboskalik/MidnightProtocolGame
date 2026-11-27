#if UNITY_EDITOR
using System;
using System.Collections;
using System.Linq;
using MidnightProtocol.AI;
using MidnightProtocol.Escalation;
using MidnightProtocol.Events;
using MidnightProtocol.Player;
using MidnightProtocol.Shift;
using MidnightProtocol.Store;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Audio;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace MidnightProtocol.Tests
{
    public sealed class ShiftCycleTests
    {
        private const string MenuPath = "Assets/_Project/Scenes/MainMenu.unity";
        private const string StorePath = "Assets/_Project/Scenes/Store_Shift01.unity";
        private const string JitterKey = "MidnightProtocol.Settings.Jitter";

        [UnityTest]
        public IEnumerator FirstShiftStartsFromMenuAndRestartsAfterOrderedClosing()
        {
            yield return SceneManager.LoadSceneAsync(MenuPath, LoadSceneMode.Single);
            var menu = SceneManager.GetActiveScene().GetRootGameObjects().Single(go => go.name == "MainMenu").transform;
            var overlay = menu.Find("SessionMenu/Overlay");
            Click(overlay, "Actions/OpenSettings");
            var settings = overlay.Find("Settings");
            Assert.That(settings.gameObject.activeInHierarchy, Is.True);
            CheckSettingsWiring(settings);
            Click(settings, "Back");
            Click(overlay, "Actions/Primary");
            yield return Until(() => SceneManager.GetActiveScene().path == StorePath, "загрузка магазина");
            yield return null;

            var scene = SceneManager.GetActiveScene();
            var root = scene.GetRootGameObjects().Single(go => go.name == "Greybox").transform;
            var player = scene.GetRootGameObjects().Select(go => go.GetComponent<PlayerInteractor>())
                .Single(interactor => interactor != null);
            var manager = root.GetComponentInChildren<ShiftManager>();
            var clock = root.Find("Shift/WallClock/Digits").GetComponent<Text>();
            Assert.That(clock.text, Is.EqualTo("23:00"));
            Assert.That(manager.TryCloseRegister(), Is.False);
            var entrance = root.Find("Entrance/EntryGlassDoor").GetComponent<DoorController>();
            entrance.TrySetOpen(false);

            yield return CompleteScheduledEvents(root, manager, player);
            var inventory = player.Inventory;
            var stock = root.Find("Storage");
            var slots = root.GetComponentsInChildren<ShelfSlot>();
            var regular = slots.Where(slot => slot.AllowedItemType == ItemType.RegularGoods).Take(2).ToArray();
            var meat = slots.Where(slot => slot.AllowedItemType == ItemType.MeatTray).ToArray();
            Stock(inventory, player, stock.Find("GoodsBox"), regular[0]);
            Stock(inventory, player, stock.Find("GoodsBoxSpare"), regular[1]);
            Stock(inventory, player, stock.Find("MeatBox"), meat[0]);
            Stock(inventory, player, stock.Find("MeatBoxSpare"), meat[1]);
            Assert.That(manager.StockedItems, Is.EqualTo(4));
            Assert.That(manager.StockedMeat, Is.EqualTo(2));
            Assert.That(manager.Phase, Is.EqualTo(ShiftPhase.Work));

            MovePlayer(player, root.Find("Checkout/PlayerSpawn").position);
            var checkout = root.GetComponentInChildren<CheckoutCounter>();
            var belt = root.Find("Checkout/CheckoutBelt");
            var spawner = root.GetComponentInChildren<CustomerSpawner>();
            entrance.TrySetOpen(true);
            for (var index = 0; index < 6; index++)
            {
                var customer = spawner.ActiveCustomer;
                if (customer == null)
                {
                    Assert.That(spawner.TrySpawnNext(), Is.True);
                    customer = spawner.ActiveCustomer;
                }
                Assert.That(customer.CustomerType, Is.EqualTo(spawner.ScheduledType(index)));
                var agent = customer.GetComponent<NavMeshAgent>();
                agent.speed = 15f;
                agent.acceleration = 60f;
                yield return Until(() => customer.State == CustomerState.Wait, $"покупатель {index + 1} у кассы");
                ScanBelt(belt, player);
                Assert.That(checkout.ServedCustomers, Is.EqualTo(index + 1));
                if (index < 5)
                    yield return Until(() => spawner.ActiveCustomer == null, $"выход покупателя {index + 1}");
            }
            Assert.That(spawner.SpawnedCount, Is.EqualTo(6));
            Assert.That(checkout.ServedCustomers, Is.EqualTo(6));
            Assert.That(clock.text, Is.EqualTo("05:00"));
            Assert.That(manager.Phase, Is.EqualTo(ShiftPhase.CloseRegister));
            Assert.That(spawner.AdmissionClosed, Is.True);
            Assert.That(spawner.TrySpawnNext(), Is.False);

            var register = root.GetComponentInChildren<CloseShiftRegister>();
            var hall = root.Find("Checkout/SalesFloorLightSwitch").GetComponent<LightSwitch>();
            var entranceLock = root.GetComponentInChildren<DoorLock>();
            var checklist = player.transform.Find("NotebookCanvas/Spread/RightPage/ClosingChecklist").GetComponent<Text>();
            Assert.That(checklist.enabled, Is.True);
            Assert.That(checklist.text, Does.Contain("[ ]"));
            hall.SetOn(false);
            entranceLock.Interact(player);
            Assert.That(manager.Phase, Is.EqualTo(ShiftPhase.CloseRegister));
            register.Interact(player);
            Assert.That(manager.Phase, Is.EqualTo(ShiftPhase.TurnOffLights));
            Assert.That(checkout.IsClosed, Is.True);
            Assert.That(checkout.TryBeginService(new[] { ItemType.RegularGoods, ItemType.RegularGoods }), Is.False);
            Assert.That(checklist.text, Does.Contain("[x]"));
            entranceLock.Interact(player);
            Assert.That(manager.Phase, Is.EqualTo(ShiftPhase.TurnOffLights));
            hall.SetOn(true);
            hall.SetOn(false);
            Assert.That(manager.Phase, Is.EqualTo(ShiftPhase.LockEntrance));
            entranceLock.Interact(player);
            Assert.That(manager.Phase, Is.EqualTo(ShiftPhase.LockEntrance));
            yield return Until(() => spawner.ActiveCustomer == null && !entrance.IsOpen, "выход последнего покупателя");
            entranceLock.Interact(player);
            Assert.That(manager.Phase, Is.EqualTo(ShiftPhase.Complete));
            Assert.That(manager.Violations, Is.Zero);
            var panel = root.Find("Escalation/ShiftFailureUI/FailurePanel");
            Assert.That(panel.gameObject.activeInHierarchy, Is.True);
            Assert.That(panel.Find("Title").GetComponent<Text>().text, Is.EqualTo("Смена завершена"));
            Assert.That(panel.Find("CompletionSummary").GetComponent<Text>().text, Does.Contain("Нарушения   0"));
            Assert.That(player.enabled, Is.False);
            root.GetComponentInChildren<ShiftFailureScreen>().SetCompletionSummary(3661f, 0);
            Assert.That(panel.Find("CompletionSummary").GetComponent<Text>().text, Does.Contain("61:01"));

            var start = Time.realtimeSinceStartupAsDouble;
            var loadDuration = -1d;
            void RecordRestart(Scene loaded, LoadSceneMode mode)
            {
                if (loaded.path == StorePath)
                    loadDuration = Time.realtimeSinceStartupAsDouble - start;
            }

            SceneManager.sceneLoaded += RecordRestart;
            try
            {
                Click(panel, "Restart");
                yield return Until(() => loadDuration >= 0d, "перезапуск магазина");
                Assert.That(loadDuration, Is.LessThan(1.5d));
                var restarted = UnityEngine.Object.FindAnyObjectByType<ShiftManager>();
                Assert.That(restarted, Is.Not.SameAs(manager));
                Assert.That(restarted.Phase, Is.EqualTo(ShiftPhase.Work));
                Assert.That(restarted.StockedItems, Is.Zero);
                Assert.That(restarted.Violations, Is.Zero);
            }
            finally
            {
                SceneManager.sceneLoaded -= RecordRestart;
            }
        }

        private static IEnumerator CompleteScheduledEvents(Transform root, ShiftManager manager, PlayerInteractor player)
        {
            using (var properties = new SerializedObject(manager))
            {
                SetTimes(properties, "spillTimes", 0f, 0.04f, 0.08f, 0.12f);
                SetTimes(properties, "screamTimes", manager.Elapsed + 0.22f, manager.Elapsed + 7.5f);
                properties.ApplyModifiedPropertiesWithoutUndo();
            }

            var light = root.Find("Storage/StorageLightSwitch").GetComponent<LightSwitch>();
            var oldScale = Time.timeScale;
            try
            {
                Time.timeScale = 8f;
                for (var index = 1; index <= 2; index++)
                {
                    yield return Until(() => manager.ScreamsStarted >= index, "крики из кладовой");
                    light.SetOn(false);
                    yield return new WaitForSeconds(5.2f);
                    light.SetOn(true);
                }
            }
            finally
            {
                Time.timeScale = oldScale;
            }

            Assert.That(manager.ScreamsStarted, Is.EqualTo(2));
            var spots = root.Find("SalesFloor/Spills").GetComponentsInChildren<SpillSpot>();
            Assert.That(spots.Count(spot => spot.SpillType == SpillType.Dirt), Is.EqualTo(2));
            Assert.That(spots.Count(spot => spot.SpillType == SpillType.Blood), Is.EqualTo(2));
            MovePlayer(player, new Vector3(5.32f, 0f, 5.30f));
            foreach (var kind in new[] { "StandardMop", "RedMop" })
            {
                var mop = root.Find("Storage/" + kind).GetComponent<PickupItem>();
                Assert.That(player.Inventory.TryPickUp(mop), Is.True);
                var matches = kind == "RedMop" ? SpillType.Blood : SpillType.Dirt;
                foreach (var spot in spots.Where(spot => spot.SpillType == matches))
                {
                    spot.OnHoldContact(player);
                    spot.Interact(player);
                    Assert.That(spot.gameObject.activeSelf, Is.False);
                }
                Assert.That(player.Inventory.TryDrop(), Is.True);
                MovePlayer(player, new Vector3(5.32f, 0f, 4.0f));
            }
        }

        private static void CheckSettingsWiring(Transform settings)
        {
            var slider = settings.Find("Jitter/Control").GetComponent<Slider>();
            var original = PlayerPrefs.GetFloat(JitterKey, 0.5f);
            var existed = PlayerPrefs.HasKey(JitterKey);
            try
            {
                slider.value = original == 0.23f ? 0.24f : 0.23f;
                Assert.That(PlayerPrefs.GetFloat(JitterKey), Is.EqualTo(slider.value));
                Assert.That(Shader.GetGlobalFloat("_PsxJitterAmount"), Is.EqualTo(slider.value));
                Assert.That(settings.GetComponentsInChildren<Slider>(), Has.Length.EqualTo(4));
            }
            finally
            {
                slider.value = original;
                if (!existed)
                    PlayerPrefs.DeleteKey(JitterKey);
            }

            var mixer = AssetDatabase.LoadAssetAtPath<AudioMixer>("Assets/_Project/Audio/Mixer/MainAudioMixer.mixer");
            CheckVolumeSlider(settings, mixer, "Master", "MasterVolume");
            CheckVolumeSlider(settings, mixer, "Sfx", "SFXVolume");
            CheckVolumeSlider(settings, mixer, "Ambient", "AmbientVolume");
        }

        private static void CheckVolumeSlider(Transform settings, AudioMixer mixer, string row, string parameter)
        {
            var slider = settings.Find(row + "/Control").GetComponent<Slider>();
            var key = "MidnightProtocol.Settings." + row;
            var existed = PlayerPrefs.HasKey(key);
            var original = slider.value;
            try
            {
                slider.value = original == 0.5f ? 0.25f : 0.5f;
                Assert.That(PlayerPrefs.GetFloat(key), Is.EqualTo(slider.value));
                Assert.That(mixer.GetFloat(parameter, out var decibels), Is.True);
                Assert.That(decibels, Is.EqualTo(20f * Mathf.Log10(slider.value)).Within(0.01f));
            }
            finally
            {
                slider.value = original;
                if (!existed)
                    PlayerPrefs.DeleteKey(key);
            }
        }

        private static void SetTimes(SerializedObject properties, string field, params float[] times)
        {
            var array = properties.FindProperty(field);
            array.arraySize = times.Length;
            for (var index = 0; index < times.Length; index++)
                array.GetArrayElementAtIndex(index).floatValue = times[index];
        }

        private static void Stock(HandInventory inventory, PlayerInteractor player, Transform pickup, ShelfSlot shelf)
        {
            Assert.That(inventory.TryPickUp(pickup.GetComponent<PickupItem>()), Is.True);
            Assert.That(shelf.CanInteract(player), Is.True);
            shelf.Interact(player);
            Assert.That(shelf.IsStocked, Is.True);
        }

        private static void ScanBelt(Transform belt, PlayerInteractor player)
        {
            foreach (var item in belt.GetComponentsInChildren<CheckoutItem>())
            {
                Assert.That(item.CanInteract(player), Is.True);
                item.Interact(player);
            }
        }

        private static void MovePlayer(PlayerInteractor player, Vector3 location)
        {
            var controller = player.GetComponent<CharacterController>();
            controller.enabled = false;
            player.transform.position = location;
            controller.enabled = true;
        }

        private static void Click(Transform root, string relativePath) =>
            root.Find(relativePath).GetComponent<Button>().onClick.Invoke();

        private static IEnumerator Until(Func<bool> condition, string milestone)
        {
            var deadline = Time.realtimeSinceStartupAsDouble + 4d;
            while (!condition() && Time.realtimeSinceStartupAsDouble < deadline)
                yield return null;
            Assert.That(condition(), Is.True, milestone);
        }
    }
}
#endif

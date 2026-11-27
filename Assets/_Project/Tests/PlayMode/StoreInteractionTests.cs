#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using MidnightProtocol.Events;
using MidnightProtocol.Player;
using MidnightProtocol.Store;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace MidnightProtocol.Tests
{
    public sealed class StoreInteractionTests
    {
        private const string ScenePath = "Assets/_Project/Scenes/Store_Shift01.unity";
        private Keyboard keyboard;
        private Mouse mouse;
        private TestInputFocus inputFocus;
        private PlayerInteractor player;
        private Transform view;
        private GameObject[] originalRoots = Array.Empty<GameObject>();
        private Scene testScene;

        [UnityTest]
        public IEnumerator PlayerStocksCleansAndScansTwoItemsUsingSceneChannels()
        {
            var original = SceneManager.GetSceneByPath(ScenePath);
            if (original.isLoaded)
            {
                originalRoots = original.GetRootGameObjects().Where(root => root.activeSelf).ToArray();
                foreach (var rootObject in originalRoots)
                    rootObject.SetActive(false);
            }
            var previousCount = SceneManager.sceneCount;
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(
                ScenePath, new LoadSceneParameters(LoadSceneMode.Additive));
            testScene = SceneManager.GetSceneAt(previousCount);
            inputFocus = new TestInputFocus();
            keyboard = InputSystem.AddDevice<Keyboard>();
            mouse = InputSystem.AddDevice<Mouse>();
            player = testScene.GetRootGameObjects().Select(go => go.GetComponent<PlayerInteractor>()).Single(value => value != null);
            view = player.transform.Find("FirstPersonCamera");
            var root = testScene.GetRootGameObjects().Single(go => go.name == "Greybox").transform;
            yield return null;

            var stocked = Channel<ShelfStockedEventChannelSO>("OnShelfStocked");
            var cleaned = Channel<SpillCleanEventChannelSO>("OnSpillCleanAttempt");
            var scanned = Channel<ItemScannedEventChannelSO>("OnItemScanned");
            var lights = Channel<RoomLightEventChannelSO>("OnRoomLightToggled");
            var opened = Channel<VoidEventChannelSO>("OnDoorOpened");
            var products = new List<ShelfStockPayload>();
            var attempts = new List<SpillCleanPayload>();
            var scans = new List<CheckoutScanPayload>();
            var toggles = new List<RoomLightPayload>();
            var doorOpened = 0;
            Action countOpen = () => doorOpened++;
            var counter = root.Find("Checkout/CheckoutCounter").GetComponent<CheckoutCounter>();
            var completionCount = 0;
            Action complete = () => completionCount++;
            stocked.Raised += products.Add;
            cleaned.Raised += attempts.Add;
            scanned.Raised += scans.Add;
            lights.Raised += toggles.Add;
            opened.Raised += countOpen;
            counter.ServiceCompleted += complete;

            try
            {
                var occupancy = root.Find("SalesFloor").GetComponent<HallOccupancyTracker>();
                var visitor = new GameObject("ShelfOccupancyFixture").transform;
                visitor.SetParent(root.Find("SalesFloor"), false);
                visitor.localPosition = new Vector3(5.5f, 0f, 7f);
                occupancy.Register(visitor);
                var box = root.Find("Storage/GoodsBox").GetComponent<PickupItem>();
                yield return Aim(new Vector3(4.67f, 0f, 11.75f), box.transform.position);
                yield return TapE();
                Assert.That(player.Inventory.HeldItem, Is.SameAs(box));
                var slot = root.Find("SalesFloor/ShelfRow01/StockSlot01").GetComponent<ShelfSlot>();
                var meatSlot = root.Find("SalesFloor/MeatDepartment/MeatStockSlot01").GetComponent<ShelfSlot>();
                Assert.That(meatSlot.CanInteract(player), Is.False);
                var initialStock = slot.StockCount;
                Assert.That(initialStock, Is.GreaterThan(0));
                var display = slot.transform.Find("Display");
                var can = display.GetChild(0).GetComponentInChildren<MeshRenderer>().bounds;
                Assert.That(can.min.y, Is.EqualTo(0.99f).Within(0.015f));
                Assert.That(can.max.x, Is.LessThan(slot.transform.parent.position.x + 0.31f));
                var prompt = player.transform.Find("InteractionHud/Prompt").GetComponent<Text>();
                yield return Aim(new Vector3(5.45f, 0f, slot.transform.position.z), slot.transform.position + Vector3.up * 0.35f);
                Assert.That(prompt.text, Is.EqualTo("[E] Пополнить полку"));
                yield return TapE();
                Assert.That(slot.IsStocked, Is.True);
                Assert.That(slot.StockCount, Is.GreaterThan(initialStock));
                Assert.That(display.childCount, Is.EqualTo(slot.StockCount));
                Assert.That(player.Inventory.HeldItem, Is.Null);
                Assert.That(products, Has.Count.EqualTo(1));
                Assert.That(products[0].ItemType, Is.EqualTo(ItemType.RegularGoods));
                Assert.That(products[0].ActiveCustomersInHall, Is.EqualTo(1));

                var mop = root.Find("Storage/StandardMop").GetComponent<PickupItem>();
                Assert.That(player.Inventory.TryPickUp(mop), Is.True);
                var spill = root.Find("SalesFloor/Spills/Dirt01").GetComponent<SpillSpot>();
                yield return Aim(new Vector3(5.25f, 0f, 5.85f), spill.transform.position);
                yield return TapE();
                Assert.That(spill.gameObject.activeSelf, Is.True);
                Assert.That(attempts, Is.Empty);
                InputSystem.QueueStateEvent(mouse, new MouseState().WithButton(MouseButton.Left));
                yield return new WaitForSeconds(1.0f);
                Assert.That(spill.gameObject.activeSelf, Is.True);
                Assert.That(attempts, Has.Count.EqualTo(1));
                yield return new WaitForSeconds(1.1f);
                Assert.That(spill.gameObject.activeSelf, Is.False);
                Assert.That(attempts, Has.Count.EqualTo(1));
                Assert.That(attempts[0].SpillType, Is.EqualTo(SpillType.Dirt));
                Assert.That(attempts[0].MopType, Is.EqualTo(MopType.StandardMop));
                InputSystem.QueueStateEvent(mouse, new MouseState());
                yield return null;

                Assert.That(counter.TryBeginService(new[] { ItemType.RegularGoods, ItemType.MeatTray }), Is.True);
                var first = root.Find("Checkout/CheckoutBelt/Product01");
                var second = root.Find("Checkout/CheckoutBelt/Product02");
                yield return Aim(new Vector3(1.91f, 0f, 2.8f), first.position + Vector3.up * 0.075f);
                yield return TapE();
                Assert.That(scans, Is.Empty);

                var register = new Vector3(2.25f, 0f, 4.42f);
                yield return Aim(register, first.position + Vector3.up * 0.075f);
                InputSystem.QueueStateEvent(mouse, new MouseState().WithButton(MouseButton.Left));
                yield return null;
                yield return null;
                InputSystem.QueueStateEvent(mouse, new MouseState());
                yield return null;
                Assert.That(counter.RemainingOnBelt, Is.EqualTo(1));
                Assert.That(completionCount, Is.Zero);
                yield return Aim(register, second.position + Vector3.up * 0.075f);
                yield return TapE();
                Assert.That(scans.Select(scan => scan.ItemType), Is.EqualTo(new[] { ItemType.RegularGoods, ItemType.MeatTray }));
                Assert.That(scans.Select(scan => scan.RemainingOnBelt), Is.EqualTo(new[] { 1, 0 }));
                Assert.That(counter.ServedCustomers, Is.EqualTo(1));
                Assert.That(completionCount, Is.EqualTo(1));

                var entry = root.Find("Entrance/EntryGlassDoor").GetComponent<DoorController>();
                Assert.That(entry.TrySetLocked(true), Is.True);
                Assert.That(entry.IsOpen, Is.False);
                Assert.That(entry.TrySetOpen(true), Is.False);
                Assert.That(entry.TrySetLocked(false), Is.True);
                Assert.That(entry.TrySetOpen(true), Is.True);
                Assert.That(doorOpened, Is.EqualTo(1));
                var light = root.Find("Storage/StorageLightSwitch").GetComponent<LightSwitch>();
                light.SetOn(false);
                Assert.That(root.Find("Lighting/StorageLight").GetComponent<Light>().enabled, Is.False);
                Assert.That(toggles.Single().RoomId, Is.EqualTo(RoomId.Storage));
                Assert.That(toggles.Single().IsOn, Is.False);
                light.SetOn(true);
            }
            finally
            {
                stocked.Raised -= products.Add;
                cleaned.Raised -= attempts.Add;
                scanned.Raised -= scans.Add;
                lights.Raised -= toggles.Add;
                opened.Raised -= countOpen;
                counter.ServiceCompleted -= complete;
            }
        }

        private IEnumerator Aim(Vector3 feet, Vector3 target)
        {
            var delta = target - (feet + Vector3.up * 1.64f);
            var horizontal = new Vector3(delta.x, 0f, delta.z);
            var character = player.GetComponent<CharacterController>();
            character.enabled = false;
            player.transform.SetPositionAndRotation(feet, Quaternion.LookRotation(horizontal));
            character.enabled = true;
            var desired = Mathf.Atan2(-delta.y, horizontal.magnitude) * Mathf.Rad2Deg;
            var pitch = Mathf.DeltaAngle(0f, view.localEulerAngles.x);
            InputSystem.QueueStateEvent(mouse, new MouseState { delta = new Vector2(0f, (pitch - desired) / 0.12f) });
            yield return null;
            yield return null;
        }

        private IEnumerator TapE()
        {
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.E));
            yield return null;
            yield return null;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator Cleanup()
        {
            if (keyboard != null)
                InputSystem.RemoveDevice(keyboard);
            if (mouse != null)
                InputSystem.RemoveDevice(mouse);
            inputFocus?.Dispose();
            if (testScene.isLoaded)
                yield return SceneManager.UnloadSceneAsync(testScene);
            foreach (var root in originalRoots)
            {
                if (root != null)
                    root.SetActive(true);
            }
        }

        private static T Channel<T>(string name) where T : ScriptableObject =>
            AssetDatabase.LoadAssetAtPath<T>($"Assets/_Project/Data/Events/{name}.asset");
    }
}
#endif

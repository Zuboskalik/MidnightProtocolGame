using System;
using System.Linq;
using MidnightProtocol.AI;
using MidnightProtocol.Events;
using MidnightProtocol.Player;
using MidnightProtocol.Store;
using Unity.AI.Navigation;
using Unity.Pipeline.Commands;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace MidnightProtocol.Editor
{
    internal static class StoreInteractionBuilder
    {
        private const string ScenePath = "Assets/_Project/Scenes/Store_Shift01.unity";
        private const string Art = "Assets/_Project/Art/";
        private const string Events = "Assets/_Project/Data/Events/";

        [CliCommand("mp.setup-shelves", "Настраивает запас, выкладку и забор товаров с полок.",
            Effect = CommandEffect.Idempotent)]
        internal static object BuildShelves()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Настройка полок доступна в режиме редактирования.");
            var scene = SceneManager.GetSceneByPath(ScenePath);
            if (!scene.isLoaded)
                scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
            var root = scene.GetRootGameObjects().Single(go => go.name == "Greybox").transform;
            SetupShelves(root, Load<GameObject>(Art + "Models/SM_Item_Can.fbx"),
                Load<GameObject>(Art + "Models/SM_Item_MeatTray.fbx"), LayerMask.NameToLayer("Interactable"));
            AssetDatabase.SaveAssets();
            if (!EditorSceneManager.SaveScene(scene))
                throw new InvalidOperationException($"Не удалось сохранить {ScenePath}.");
            return new { scene = ScenePath };
        }

        [CliCommand("mp.setup-store", "Подключает интерактивные объекты магазина и каналы событий.")]
        internal static object Build()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Настройка магазина доступна в режиме редактирования.");

            var layer = LayerMask.NameToLayer("Interactable");
            if (layer < 0)
                throw new InvalidOperationException("Отсутствует слой Interactable.");
            var regular = Load<GameObject>(Art + "Models/SM_Item_Can.fbx");
            var meat = Load<GameObject>(Art + "Models/SM_Item_MeatTray.fbx");
            var scene = SceneManager.GetSceneByPath(ScenePath);
            if (!scene.isLoaded)
                scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
            var root = scene.GetRootGameObjects().Single(go => go.name == "Greybox").transform;
            SetupStock(root.Find("Storage"), layer);
            SetupShelves(root, regular, meat, layer);
            SetupSpills(root.Find("SalesFloor"), layer);
            SetupDoors(root);
            SetupLights(root, layer);
            SetupCheckout(root.Find("Checkout"), regular, meat, layer);

            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene))
                throw new InvalidOperationException($"Не удалось сохранить {ScenePath}.");
            SceneManager.SetActiveScene(scene);
            return new { scene = ScenePath };
        }

        private static void SetupStock(Transform storage, int layer)
        {
            var regular = storage.Find("GoodsBox").gameObject;
            var meat = storage.Find("MeatBox").gameObject;
            SetupSupply(regular, HandItemKind.BoxRegular, layer);
            SetupSupply(meat, HandItemKind.BoxMeat, layer);
            var extraRegular = Child(storage, "GoodsBoxSpare", PrimitiveType.Cube);
            extraRegular.localPosition = new Vector3(4.67f, 0.13f, 13.48f);
            extraRegular.localScale = new Vector3(0.40f, 0.26f, 0.48f);
            SetupSupply(extraRegular.gameObject, HandItemKind.BoxRegular, layer);
            var extraMeat = Child(storage, "MeatBoxSpare", PrimitiveType.Cube);
            extraMeat.localPosition = new Vector3(5.20f, 0.11f, 13.48f);
            extraMeat.localScale = new Vector3(0.40f, 0.22f, 0.48f);
            SetupSupply(extraMeat.gameObject, HandItemKind.BoxMeat, layer);
        }

        private static void SetupSupply(GameObject supply, HandItemKind kind, int layer)
        {
            supply.layer = layer;
            PlayerPrefabBuilder.SetupPickup(supply, kind, kind == HandItemKind.BoxMeat
                ? "Взять коробку с мясом" : "Взять коробку с товаром");
            Change(Ensure<PickupItem>(supply.transform), s => s.FindProperty("heldEulerAngles").vector3Value = Vector3.zero);
        }

        private static void SetupShelves(Transform root, GameObject regular, GameObject meat, int layer)
        {
            var sales = root.Find("SalesFloor");
            var occupancy = Ensure<HallOccupancyTracker>(sales);
            var channel = Load<ShelfStockedEventChannelSO>(Events + "OnShelfStocked.asset");
            var marker = PS1Materials.Solid("PS1_ShelfRefill", new Color32(228, 182, 61, 255));
            var tierHeights = new[] { 0f, 0.64f, -0.64f };
            var regularPositions = Enumerable.Range(0, 18)
                .Select(index => new Vector3(0f, tierHeights[index / 6], -0.45f + 0.18f * (index % 6)))
                .ToArray();
            for (var row = 0; row < 3; row++)
            {
                var shelf = sales.Find($"ShelfRow{row + 1:D2}");
                ConfigureBay("StockSlot01", 1, 10, canRestock: true);
                ConfigureBay("StockSlot02", 2, 8, canRestock: true);
                ConfigureBay("FrontStock", 0, 7, canRestock: false);
                ConfigureBay("BackStock", 3, 9, canRestock: false);

                void ConfigureBay(string name, int module, int initial, bool canRestock)
                {
                    var z = shelf.Find($"Module{module + 1:D2}").localPosition.z;
                    var slot = SetupSlot(shelf, name, new Vector3(0.37f, 1.27f, z),
                        new Vector3(-0.19f, -0.28f, 0f), ItemType.RegularGoods, regular, occupancy,
                        channel, layer, canRestock, initial, regularPositions);
                    if (!canRestock)
                        return;

                    var label = Child(slot, "RefillStripe", PrimitiveType.Cube);
                    label.localPosition = new Vector3(-0.023f, -0.31f, 0f);
                    label.localScale = new Vector3(0.025f, 0.065f, 1.1f);
                    label.GetComponent<MeshRenderer>().sharedMaterial = marker;
                    if (label.TryGetComponent<Collider>(out var collider))
                        Object.DestroyImmediate(collider);
                }
            }

            var department = sales.Find("MeatDepartment");
            SetupSlot(department, "MeatStockSlot01", new Vector3(11.06f, 0.89f, 9.38f),
                new Vector3(0.22f, -0.05f, 0f), ItemType.MeatTray, meat, occupancy, channel, layer,
                true, 0, new[] { Vector3.zero });
            SetupSlot(department, "MeatStockSlot02", new Vector3(11.06f, 0.89f, 10.00f),
                new Vector3(0.22f, -0.05f, 0f), ItemType.MeatTray, meat, occupancy, channel, layer,
                true, 0, new[] { Vector3.zero });

            var spawner = root.GetComponentInChildren<CustomerSpawner>();
            if (spawner != null)
                CustomerSetupBuilder.ConfigureShelfStock(spawner, root);
        }

        private static Transform SetupSlot(Transform parent, string name, Vector3 position, Vector3 displayOffset,
            ItemType type, GameObject product, HallOccupancyTracker occupancy, ShelfStockedEventChannelSO channel,
            int layer, bool restockable, int initialStock, Vector3[] productPositions)
        {
            var slot = Child(parent, name);
            slot.gameObject.layer = layer;
            slot.localPosition = position;
            if (restockable)
            {
                Ensure<BoxCollider>(slot).size = type == ItemType.RegularGoods
                    ? new Vector3(0.10f, 1.08f, 1.20f)
                    : new Vector3(0.12f, 0.29f, 0.53f);
                Ensure<NavMeshModifier>(slot).ignoreFromBuild = true;
            }
            var display = Child(slot, "Display");
            display.localPosition = displayOffset;
            Change(Ensure<ShelfSlot>(slot), s =>
            {
                s.FindProperty("allowedItemType").intValue = (int)type;
                s.FindProperty("restockable").boolValue = restockable;
                s.FindProperty("initialStock").intValue = initialStock;
                Vectors(s, "productPositions", productPositions);
                Ref(s, "display", display);
                Ref(s, "productModel", product);
                Ref(s, "occupancy", occupancy);
                Ref(s, "onShelfStocked", channel);
            });
            return slot;
        }

        private static void SetupSpills(Transform sales, int layer)
        {
            var group = Child(sales, "Spills");
            var material = Load<Material>(Art + "Materials/GreyboxGlass.mat");
            var bloodTexture = Load<Texture2D>(Art + "Textures/TX_Blood.png");
            var channel = Load<SpillCleanEventChannelSO>(Events + "OnSpillCleanAttempt.asset");
            var locations = new Vector3[]
            {
                new(5.25f, 0.012f, 6.8f), new(7.68f, 0.012f, 8.25f),
                new(5.36f, 0.012f, 9.25f), new(10.2f, 0.012f, 7.35f)
            };
            for (var index = 0; index < locations.Length; index++)
            {
                var dirt = index < 2;
                var spot = Child(group, dirt ? $"Dirt{index + 1:D2}" : $"Blood{index - 1:D2}", PrimitiveType.Quad);
                spot.gameObject.layer = layer;
                spot.SetLocalPositionAndRotation(locations[index], Quaternion.Euler(90f, 0f, index * 19f));
                spot.localScale = new Vector3(0.68f, 0.55f, 1f);
                if (spot.TryGetComponent<MeshCollider>(out var meshCollider))
                    Object.DestroyImmediate(meshCollider);
                Ensure<BoxCollider>(spot).size = new Vector3(1f, 1f, 0.012f);
                var renderer = spot.GetComponent<Renderer>();
                renderer.sharedMaterial = material;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                Change(Ensure<SpillSpot>(spot), s =>
                {
                    s.FindProperty("spillType").intValue = (int)(dirt ? SpillType.Dirt : SpillType.Blood);
                    Ref(s, "onSpillCleanAttempt", channel);
                    Ref(s, "spillTexture", dirt ? null : bloodTexture);
                    s.FindProperty("tint").colorValue = dirt ? new Color(0.34f, 0.27f, 0.15f, 0.82f) : Color.white;
                });
            }
        }

        private static void SetupDoors(Transform root)
        {
            var opened = Load<VoidEventChannelSO>(Events + "OnDoorOpened.asset");
            var storage = root.Find("Storage");
            var hinge = storage.Find("StorageDoor");
            var storageBlocker = DoorBlocker(storage, "StorageDoorBlocker", new Vector3(3f, 1.03f, 10.5f),
                new Vector3(1.45f, 2.06f, 0.12f));
            Change(Ensure<DoorController>(hinge), s =>
            {
                Ref(s, "onDoorOpened", opened);
                Ref(s, "closedObstacle", storageBlocker);
                Refs(s, "movingParts", hinge);
            });

            SetupEntryDoor(root);
        }

        internal static void SetupEntryDoor(Transform root)
        {
            var entry = root.Find("Entrance/EntryGlassDoor");
            var left = entry.Find("LeftLeaf");
            var right = entry.Find("RightLeaf");
            var player = root.gameObject.scene.GetRootGameObjects()
                .SingleOrDefault(obj => obj.GetComponent<FirstPersonController>() != null);
            var opened = Load<VoidEventChannelSO>(Events + "OnDoorOpened.asset");
            var entryBlocker = DoorBlocker(entry, "EntryDoorBlocker", new Vector3(3f, 1.1f, 0.075f),
                new Vector3(1.90f, 2.20f, 0.12f));
            var entryDoor = Ensure<DoorController>(entry);
            Change(entryDoor, s =>
            {
                Ref(s, "onDoorOpened", opened);
                Ref(s, "closedObstacle", entryBlocker);
                Ref(s, "automaticSensor", entry.Find("EntrySensor"));
                Ref(s, "automaticPlayer", player != null ? player.transform : null);
                Refs(s, "movingParts", left, right);
                Vectors(s, "openLocalPositions", new Vector3(1.51f, 1.1f, -0.035f), new Vector3(4.49f, 1.1f, -0.035f));
                Vectors(s, "closedLocalPositions", left.localPosition, right.localPosition);
                s.FindProperty("sliding").boolValue = true;
                s.FindProperty("lockable").boolValue = true;
            });
            Change(Ensure<DoorLock>(entry.Find("EntryLock")), s => Ref(s, "door", entryDoor));
        }

        private static NavMeshObstacle DoorBlocker(Transform parent, string name, Vector3 position, Vector3 size)
        {
            var blocker = Child(parent, name);
            blocker.localPosition = position;
            var obstacle = Ensure<NavMeshObstacle>(blocker);
            obstacle.shape = NavMeshObstacleShape.Box;
            obstacle.size = size;
            obstacle.carving = true;
            obstacle.carveOnlyStationary = false;
            obstacle.enabled = false;
            return obstacle;
        }

        private static void SetupLights(Transform root, int layer)
        {
            var channel = Load<RoomLightEventChannelSO>(Events + "OnRoomLightToggled.asset");
            var fixtures = root.Find("Lighting");
            var storage = fixtures.Find("StorageLight").GetComponent<Light>();
            SetupLightSwitch(root.Find("Storage/StorageLightSwitch"), RoomId.Storage, channel, storage);

            var checkout = root.Find("Checkout");
            var toggle = checkout.Find("SalesFloorLightSwitch");
            if (toggle == null)
            {
                var model = Load<GameObject>(Art + "Models/SM_LightSwitch.fbx");
                var instance = (GameObject)PrefabUtility.InstantiatePrefab(model, root.gameObject.scene);
                instance.name = "SalesFloorLightSwitch";
                toggle = instance.transform;
                toggle.SetParent(checkout, false);
            }
            toggle.gameObject.layer = layer;
            toggle.SetLocalPositionAndRotation(new Vector3(0.165f, 1.10f, 3.98f), Quaternion.Euler(0f, 90f, 0f));
            var collider = Ensure<BoxCollider>(toggle);
            collider.center = new Vector3(0f, 0.06f, 0.01f);
            collider.size = new Vector3(0.10f, 0.13f, 0.07f);
            var hallLights = fixtures.GetComponentsInChildren<Light>().Where(light => light != storage).ToArray();
            SetupLightSwitch(toggle, RoomId.SalesFloor, channel, hallLights);
        }

        private static void SetupLightSwitch(
            Transform toggle, RoomId room, RoomLightEventChannelSO channel, params Light[] lights)
        {
            if (lights.Length == 0)
                throw new InvalidOperationException($"Для {room} отсутствуют светильники.");
            Change(Ensure<LightSwitch>(toggle), s =>
            {
                s.FindProperty("roomId").intValue = (int)room;
                Ref(s, "onRoomLightToggled", channel);
                Refs(s, "lights", lights);
            });
        }

        private static void SetupCheckout(Transform root, GameObject regular, GameObject meat, int layer)
        {
            var zone = Child(root, "CheckoutZone");
            zone.localPosition = new Vector3(2.25f, 0f, 4.42f);
            var bounds = Ensure<BoxCollider>(zone);
            bounds.center = new Vector3(0f, 0.85f, 0f);
            bounds.size = new Vector3(1.65f, 1.9f, 1.20f);
            bounds.isTrigger = true;
            var checkout = Ensure<CheckoutCounter>(root.Find("CheckoutCounter"));
            var points = Child(root, "CheckoutBelt");
            var belt = new CheckoutItem[3];
            for (var index = 0; index < belt.Length; index++)
            {
                var point = Child(points, $"Product{index + 1:D2}");
                point.gameObject.layer = layer;
                point.localPosition = new Vector3(1.91f + 0.30f * index, 0.981f, 3.53f);
                belt[index] = Ensure<CheckoutItem>(point);
                Change(belt[index], s => Ref(s, "counter", checkout));
                point.gameObject.SetActive(false);
            }
            Change(checkout, s =>
            {
                Ref(s, "zone", Ensure<CheckoutZone>(zone));
                Ref(s, "regularProduct", regular);
                Ref(s, "meatProduct", meat);
                Ref(s, "onItemScanned", Load<ItemScannedEventChannelSO>(Events + "OnItemScanned.asset"));
                Refs(s, "belt", belt);
            });
        }

        private static Transform Child(Transform parent, string name, PrimitiveType? shape = null)
        {
            var existing = parent.Find(name);
            if (existing != null)
                return existing;
            var child = shape.HasValue ? GameObject.CreatePrimitive(shape.Value) : new GameObject(name);
            child.name = name;
            if (child.scene != parent.gameObject.scene)
                SceneManager.MoveGameObjectToScene(child, parent.gameObject.scene);
            child.transform.SetParent(parent, false);
            return child.transform;
        }

        private static T Load<T>(string path) where T : Object =>
            AssetDatabase.LoadAssetAtPath<T>(path) ?? throw new InvalidOperationException($"Отсутствует {path}.");

        private static T Ensure<T>(Transform obj) where T : Component =>
            obj.TryGetComponent<T>(out var existing) ? existing : obj.gameObject.AddComponent<T>();

        private static void Change(Component component, Action<SerializedObject> configure)
        {
            using var s = new SerializedObject(component);
            configure(s);
            s.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.RecordPrefabInstancePropertyModifications(component);
        }

        private static void Ref(SerializedObject s, string field, Object value) =>
            s.FindProperty(field).objectReferenceValue = value;

        private static void Refs(SerializedObject s, string field, params Object[] values)
        {
            var array = s.FindProperty(field);
            array.arraySize = values.Length;
            for (var index = 0; index < values.Length; index++)
                array.GetArrayElementAtIndex(index).objectReferenceValue = values[index];
        }

        private static void Vectors(SerializedObject s, string field, params Vector3[] values)
        {
            var array = s.FindProperty(field);
            array.arraySize = values.Length;
            for (var index = 0; index < values.Length; index++)
                array.GetArrayElementAtIndex(index).vector3Value = values[index];
        }
    }
}

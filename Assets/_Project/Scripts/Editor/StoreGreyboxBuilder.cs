using System;
using System.Linq;
using System.Threading.Tasks;
using Unity.AI.Navigation;
using Unity.Pipeline.Commands;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace MidnightProtocol.Editor
{
    internal static class StoreGreyboxBuilder
    {
        private const string ScenePath = "Assets/_Project/Scenes/Store_Shift01.unity";
        private const string NavMeshPath = "Assets/_Project/Scenes/Store_Shift01_NavMesh.asset";
        private const string GlassPath = "Assets/_Project/Art/Materials/GreyboxGlass.mat";
        private const string ModelFolder = "Assets/_Project/Art/Models/";
        private static bool building;

        [CliCommand("mp.build-greybox", "Собирает и сохраняет Store_Shift01 с запечённым NavMesh.")]
        internal static async Task<object> Build()
        {
            if (building || EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Сборка уже идёт или редактор переключается в Play Mode.");

            building = true;
            try
            {
                var walls = RequireLayer("Walls");
                var shelves = RequireLayer("Shelves");
                var interactable = RequireLayer("Interactable");
                var shelfModel = LoadModel("SM_Shelf");
                var counterModel = LoadModel("SM_CheckoutCounter");
                var coolerModel = LoadModel("SM_MeatCooler");
                var switchModel = LoadModel("SM_LightSwitch");
                var standardMop = LoadModel("SM_Mop_Standard");
                var redMop = LoadModel("SM_Mop_Red");
                var glass = LoadGlassMaterial();

                var scene = OpenStoreScene();
                var layout = GetRoot(scene);
                BuildShell(Child(layout, "Shell"), walls);
                BuildEntrance(Child(layout, "Entrance"), glass, walls, interactable);
                BuildCheckout(Child(layout, "Checkout"), counterModel, interactable);
                BuildSalesFloor(Child(layout, "SalesFloor"), shelfModel, coolerModel, shelves, interactable);
                BuildStorage(Child(layout, "Storage"), switchModel, standardMop, redMop, interactable);
                BuildLighting(Child(layout, "Lighting"));
                Place(Child(layout, "CustomerSpawn"), new(3f, 0f, -1.15f));
                Place(Child(layout, "CustomerExit"), new(3.45f, 0f, -1.12f), 180f);

                var surface = Ensure<NavMeshSurface>(layout);
                surface.agentTypeID = NavMesh.GetSettingsByIndex(0).agentTypeID;
                surface.collectObjects = CollectObjects.Children;
                surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
                surface.layerMask = (1 << walls) | (1 << shelves) | (1 << interactable) | 1;
                surface.overrideVoxelSize = true;
                surface.voxelSize = 0.08f;
                await Bake(surface);

                EditorSceneManager.MarkSceneDirty(scene);
                if (!EditorSceneManager.SaveScene(scene, ScenePath))
                    throw new InvalidOperationException($"Не удалось сохранить {ScenePath}.");
                SceneManager.SetActiveScene(scene);
                return new { scene = ScenePath, navMesh = NavMeshPath };
            }
            finally
            {
                building = false;
            }
        }

        private static Scene OpenStoreScene()
        {
            var loaded = SceneManager.GetSceneByPath(ScenePath);
            if (loaded.isLoaded)
                return loaded;

            return AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) != null
                ? EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive)
                : EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
        }

        private static Transform GetRoot(Scene scene)
        {
            var existing = scene.GetRootGameObjects().SingleOrDefault(root => root.name == "Greybox");
            if (existing != null)
                return existing.transform;

            var layout = new GameObject("Greybox");
            SceneManager.MoveGameObjectToScene(layout, scene);
            return layout.transform;
        }

        private static void BuildShell(Transform parent, int walls)
        {
            Block(parent, "Floor", new(6f, -0.075f, 7f), new(12f, 0.15f, 14f));
            Block(parent, "EntranceApproach", new(3f, -0.075f, -0.9f), new(2.5f, 0.15f, 1.8f));
            Wall(parent, "Ceiling", new(6f, 3.075f, 7f), new(12f, 0.15f, 14f), walls);
            Wall(parent, "WestWall", new(0.075f, 1.5f, 7.0f), new(0.15f, 3f, 14f), walls);
            Wall(parent, "EastWall", new(11.925f, 1.5f, 5.25f), new(0.15f, 3f, 10.5f), walls);
            Wall(parent, "NorthWall", new(3f, 1.5f, 13.925f), new(6f, 3f, 0.15f), walls);
            Wall(parent, "FrontLeft", new(1f, 1.5f, 0.075f), new(2f, 3f, 0.15f), walls);
            Wall(parent, "FrontRight", new(8f, 1.5f, 0.075f), new(8f, 3f, 0.15f), walls);
            Wall(parent, "EntranceLintel", new(3f, 2.65f, 0.075f), new(2f, 0.7f, 0.15f), walls);
            Wall(parent, "ServiceBlock", new(9f, 1.5f, 12.25f), new(6f, 3f, 3.5f), walls);
            Wall(parent, "StorageWallLeft", new(1.125f, 1.5f, 10.5f), new(2.25f, 3f, 0.15f), walls);
            Wall(parent, "StorageWallRight", new(4.875f, 1.5f, 10.5f), new(2.25f, 3f, 0.15f), walls);
            Wall(parent, "StorageLintel", new(3f, 2.57f, 10.5f), new(1.50f, 0.86f, 0.15f), walls);
        }

        private static void BuildEntrance(Transform parent, Material glass, int walls, int interactable)
        {
            var door = Child(parent, "EntryGlassDoor", interactable);
            Block(door, "LeftPane", new(1.57f, 1.1f, -0.035f), new(0.91f, 2.17f, 0.035f), interactable)
                .GetComponent<Renderer>().sharedMaterial = glass;
            Block(door, "RightPane", new(4.43f, 1.1f, -0.035f), new(0.91f, 2.17f, 0.035f), interactable)
                .GetComponent<Renderer>().sharedMaterial = glass;
            Wall(door, "LeftFrame", new(2f, 1.15f, 0.075f), new(0.065f, 2.3f, 0.18f), walls);
            Wall(door, "RightFrame", new(4f, 1.15f, 0.075f), new(0.065f, 2.3f, 0.18f), walls);
            Block(door, "EntryLock", new(4.08f, 1.12f, 0.19f), new(0.13f, 0.21f, 0.07f), interactable);

            var sensor = Child(door, "EntrySensor", interactable);
            Place(sensor, new(3f, 1.1f, 0.15f));
            var trigger = Ensure<BoxCollider>(sensor);
            trigger.size = new(1.75f, 2.2f, 0.45f);
            trigger.isTrigger = true;
            Ensure<NavMeshModifier>(sensor).ignoreFromBuild = true;

            var mirror = Primitive(parent, "ConvexMirror", PrimitiveType.Sphere, walls);
            Place(mirror, new(3f, 2.61f, 0.23f), 0f, new Vector3(0.54f, 0.54f, 0.16f));
            if (mirror.TryGetComponent<Collider>(out var collider))
                UnityEngine.Object.DestroyImmediate(collider);
        }

        private static void BuildCheckout(Transform parent, GameObject counter, int interactable)
        {
            var station = Model(parent, "CheckoutCounter", counter, new(2.25f, 0f, 3.45f), 180f, interactable);
            Solid(station, new(0f, 0.485f, 0f), new(1.88f, 0.97f, 0.84f));
            Place(Child(parent, "PlayerSpawn"), new(2.25f, 0f, 4.42f), 180f);
            Place(Child(parent, "CustomerCheckout"), new(2.25f, 0f, 2.45f));
        }

        private static void BuildSalesFloor(
            Transform parent, GameObject shelf, GameObject cooler, int shelves, int interactable)
        {
            const int modules = 4;
            const float moduleLength = 1.285f;
            const float rowLength = modules * moduleLength;
            for (var row = 0; row < 3; row++)
            {
                var shelfRow = Child(parent, $"ShelfRow{row + 1:D2}", shelves);
                Place(shelfRow, new(4.10f + row * 2.45f, 0f, 10.5f - rowLength / 2f));
                Solid(shelfRow, new(0f, 1.05f, 0f), new(0.65f, 2.10f, rowLength));
                for (var module = 0; module < modules; module++)
                {
                    var z = (module + 0.5f) * moduleLength - rowLength / 2f;
                    Model(shelfRow, $"Module{module + 1:D2}", shelf, new(0f, 0f, z), 90f, shelves);
                }
            }

            var meat = Child(parent, "MeatDepartment");
            var display = Model(meat, "MeatCooler", cooler, new(11.53f, 0f, 9.75f), -90f, interactable);
            display.localScale = new(0.90f, 1f, 1f);
            Solid(display, new(0f, 0.56f, 0f), new(1.60f, 1.12f, 0.84f));
            Place(Child(meat, "MeatApproach"), new(10.45f, 0f, 9.70f), 90f);
        }

        private static void BuildStorage(
            Transform parent, GameObject lightSwitch, GameObject standardMop, GameObject redMop, int interactable)
        {
            var hinge = Child(parent, "StorageDoor", interactable);
            Place(hinge, new(2.30f, 0f, 10.5f), -90f);
            var leaf = Block(hinge, "DoorLeaf", new(0.71f, 1.06f, 0f), new(1.42f, 2.10f, 0.07f), interactable);
            Block(hinge, "DoorHandle", new(1.30f, 1.05f, -0.08f), new(0.08f, 0.043f, 0.12f), interactable);
            MarkBlocked(leaf);

            var toggle = Model(parent, "StorageLightSwitch", lightSwitch, new(3.92f, 1.10f, 10.59f), 0f, interactable);
            Solid(toggle, new(0f, 0.059f, 0.001f), new(0.09f, 0.125f, 0.064f));
            var rack = Block(parent, "MopRack", new(0.51f, 0.065f, 12.75f), new(0.72f, 0.13f, 0.56f));
            MarkBlocked(rack);
            var standard = Model(parent, "StandardMop", standardMop, new(0.35f, 0.13f, 12.76f), 0f, interactable);
            var red = Model(parent, "RedMop", redMop, new(0.69f, 0.13f, 12.76f), 0f, interactable);
            Solid(standard, new(0f, 0.69f, 0.06f), new(0.32f, 1.38f, 0.27f));
            Solid(red, new(0f, 0.69f, 0.06f), new(0.32f, 1.38f, 0.27f));

            var pallet = Block(parent, "StockPallet", new(4.95f, 0.075f, 12.88f), new(1.1f, 0.15f, 0.90f));
            MarkBlocked(pallet);
            MarkBlocked(Block(parent, "GoodsBox", new(4.67f, 0.39f, 12.88f), new(0.47f, 0.48f, 0.59f)));
            MarkBlocked(Block(parent, "MeatBox", new(5.20f, 0.33f, 12.88f), new(0.47f, 0.36f, 0.59f)));
        }

        private static void BuildLighting(Transform parent)
        {
            CeilingLight(parent, "EntranceLight", new(3f, 2.85f, 2.7f), 6f);
            CeilingLight(parent, "WestAislesLight", new(3.15f, 2.85f, 7.3f), 6f);
            CeilingLight(parent, "EastAislesLight", new(7.8f, 2.85f, 7.35f), 6f);
            CeilingLight(parent, "MeatLight", new(10.7f, 2.85f, 9.5f), 4f);
            CeilingLight(parent, "StorageLight", new(3.1f, 2.85f, 12.3f), 5f);
        }

        private static void CeilingLight(Transform parent, string name, Vector3 position, float range)
        {
            var fixture = Child(parent, name);
            Place(fixture, position);
            var light = Ensure<Light>(fixture);
            light.type = LightType.Point;
            light.range = range;
            light.intensity = 2.4f;
            light.color = new Color(0.88f, 0.94f, 1f);
        }

        private static async Task Bake(NavMeshSurface surface)
        {
            var data = AssetDatabase.LoadAssetAtPath<NavMeshData>(NavMeshPath);
            var isNew = data == null;
            if (isNew)
                data = new NavMeshData(surface.agentTypeID) { name = "Store_Shift01_NavMesh" };

            await Awaitable.FromAsyncOperation(surface.UpdateNavMesh(data));
            if (data.sourceBounds.size.sqrMagnitude == 0f)
                throw new InvalidOperationException("NavMesh не содержит геометрии для Store_Shift01.");
            if (isNew)
                AssetDatabase.CreateAsset(data, NavMeshPath);
            else
                EditorUtility.SetDirty(data);
            AssetDatabase.SaveAssetIfDirty(data);

            surface.RemoveData();
            surface.navMeshData = data;
            surface.AddData();
        }

        private static Transform Child(Transform parent, string name, int layer = 0) =>
            PlaceChild(parent, parent.Find(name)?.gameObject ?? new GameObject(name), name, layer);

        private static Transform Primitive(Transform parent, string name, PrimitiveType shape, int layer) =>
            PlaceChild(parent, parent.Find(name)?.gameObject ?? GameObject.CreatePrimitive(shape), name, layer);

        private static Transform PlaceChild(Transform parent, GameObject obj, string name, int layer)
        {
            obj.name = name;
            obj.layer = layer;
            if (obj.transform.parent != parent)
            {
                if (obj.scene != parent.gameObject.scene)
                    SceneManager.MoveGameObjectToScene(obj, parent.gameObject.scene);
                obj.transform.SetParent(parent, false);
            }
            return obj.transform;
        }

        private static void Place(Transform obj, Vector3 position, float yaw = 0f, Vector3? scale = null)
        {
            obj.SetLocalPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
            obj.localScale = scale ?? Vector3.one;
        }

        private static Transform Block(Transform parent, string name, Vector3 center, Vector3 size, int layer = 0)
        {
            var block = Primitive(parent, name, PrimitiveType.Cube, layer);
            Place(block, center);
            block.localScale = size;
            return block;
        }

        private static void Wall(Transform parent, string name, Vector3 center, Vector3 size, int layer) =>
            MarkBlocked(Block(parent, name, center, size, layer));

        private static void MarkBlocked(Transform obj)
        {
            var modifier = Ensure<NavMeshModifier>(obj);
            modifier.overrideArea = true;
            modifier.area = NavMesh.GetAreaFromName("Not Walkable");
        }

        private static void Solid(Transform obj, Vector3 center, Vector3 size)
        {
            var collider = Ensure<BoxCollider>(obj);
            collider.center = center;
            collider.size = size;
            MarkBlocked(obj);
        }

        private static Transform Model(
            Transform parent, string name, GameObject asset, Vector3 position, float yaw, int layer)
        {
            var existing = parent.Find(name);
            var instance = existing != null
                ? existing.gameObject
                : (GameObject)PrefabUtility.InstantiatePrefab(asset, parent.gameObject.scene);
            var model = PlaceChild(parent, instance, name, layer);
            Place(model, position, yaw);
            foreach (var child in model.GetComponentsInChildren<Transform>(true))
                child.gameObject.layer = layer;
            return model;
        }

        private static GameObject LoadModel(string name) =>
            AssetDatabase.LoadAssetAtPath<GameObject>($"{ModelFolder}{name}.fbx") ??
            throw new InvalidOperationException($"Модель {name} отсутствует в {ModelFolder}.");

        private static int RequireLayer(string name)
        {
            var layer = LayerMask.NameToLayer(name);
            return layer >= 0 ? layer : throw new InvalidOperationException($"Слой {name} отсутствует.");
        }

        private static T Ensure<T>(Transform obj) where T : Component =>
            obj.TryGetComponent<T>(out var component) ? component : obj.gameObject.AddComponent<T>();

        private static Material LoadGlassMaterial()
        {
            var existing = AssetDatabase.LoadAssetAtPath<Material>(GlassPath);
            if (existing != null)
                return existing;

            var shader = Shader.Find("Universal Render Pipeline/Unlit") ??
                throw new InvalidOperationException("Шейдер URP Unlit отсутствует.");
            var glass = new Material(shader) { color = new Color(0.42f, 0.66f, 0.70f, 0.27f) };
            glass.SetOverrideTag("RenderType", "Transparent");
            glass.SetFloat("_Surface", 1f);
            glass.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            glass.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            glass.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
            glass.SetFloat("_ZWrite", 0f);
            glass.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            glass.renderQueue = (int)RenderQueue.Transparent;
            glass.SetShaderPassEnabled("DepthOnly", false);
            glass.SetShaderPassEnabled("ShadowCaster", false);
            AssetDatabase.CreateAsset(glass, GlassPath);
            return glass;
        }
    }
}

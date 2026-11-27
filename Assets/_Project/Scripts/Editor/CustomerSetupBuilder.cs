using System;
using System.IO;
using System.Linq;
using System.Text;
using MidnightProtocol.AI;
using MidnightProtocol.Store;
using Unity.AI.Navigation;
using Unity.Pipeline.Commands;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace MidnightProtocol.Editor
{
    internal static class CustomerSetupBuilder
    {
        private const string ScenePath = "Assets/_Project/Scenes/Store_Shift01.unity";
        private const string Prefabs = "Assets/_Project/Prefabs/Customers/";
        private const string Models = "Assets/_Project/Art/Models/";
        private const string Audio = "Assets/_Project/Audio/SFX/";

        [CliCommand("mp.setup-customers", "Создаёт префабы покупателей и настраивает их маршрут на смену.")]
        internal static object Setup()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Настройка покупателей доступна в режиме редактирования.");
            var headLayer = LayerMask.NameToLayer("CustomerHead");
            if (headLayer < 0)
                throw new InvalidOperationException("Отсутствует слой CustomerHead.");
            var scene = SceneManager.GetSceneByPath(ScenePath);
            if (!scene.isLoaded)
                scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
            var root = scene.GetRootGameObjects().Single(go => go.name == "Greybox").transform;
            var agentType = root.GetComponent<NavMeshSurface>().agentTypeID;
            var counter = Require<CheckoutCounter>(root, "Checkout/CheckoutCounter");
            var occupancy = Require<HallOccupancyTracker>(root, "SalesFloor");
            var door = Require<DoorController>(root, "Entrance/EntryGlassDoor");
            var chime = CreateCue("DoorChime", 0.45f, Chime);
            var knock = CreateCue("CustomerImpatientKnock", 0.30f, Knock);
            var normal = BuildPrefab("CustomerNormal", "SM_Customer_Normal", CustomerType.Normal, agentType, headLayer, chime, knock);
            var black = BuildPrefab("CustomerBlackCoat", "SM_Customer_BlackCoat", CustomerType.BlackCoat, agentType, headLayer, chime, knock);

            var routes = Child(root, "CustomerRoutes");
            var entrance = Waypoint(routes, "Entrance", new Vector3(3f, 0f, 0.90f));
            var westShelf = Waypoint(routes, "WestShelf", new Vector3(5.30f, 0f, 6.90f));
            var eastShelf = Waypoint(routes, "EastShelf", new Vector3(7.78f, 0f, 7.40f));
            var spawner = Ensure<CustomerSpawner>(routes.gameObject);
            using var settings = new SerializedObject(spawner);
            Ref(settings, "normal", normal);
            Ref(settings, "blackCoat", black);
            Ref(settings, "counter", counter);
            Ref(settings, "occupancy", occupancy);
            Ref(settings, "entranceDoor", door);
            Ref(settings, "spawnPoint", RequireChild(root, "CustomerSpawn"));
            Ref(settings, "entrancePoint", entrance);
            Ref(settings, "registerPoint", RequireChild(root, "Checkout/CustomerCheckout"));
            Ref(settings, "exitPoint", RequireChild(root, "CustomerExit"));
            var shelves = settings.FindProperty("shelfPoints");
            shelves.arraySize = 2;
            shelves.GetArrayElementAtIndex(0).objectReferenceValue = westShelf;
            shelves.GetArrayElementAtIndex(1).objectReferenceValue = eastShelf;
            var lineup = new[] { CustomerType.Normal, CustomerType.BlackCoat, CustomerType.Normal,
                CustomerType.Normal, CustomerType.BlackCoat, CustomerType.Normal };
            var schedule = settings.FindProperty("schedule");
            schedule.arraySize = lineup.Length;
            for (var index = 0; index < lineup.Length; index++)
                schedule.GetArrayElementAtIndex(index).intValue = (int)lineup[index];
            settings.ApplyModifiedPropertiesWithoutUndo();
            ConfigureShelfStock(spawner, root);

            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene))
                throw new InvalidOperationException($"Не удалось сохранить {ScenePath}.");
            SceneManager.SetActiveScene(scene);
            return new { scene = ScenePath, customers = lineup.Length, blackCoats = 2 };
        }

        internal static void ConfigureShelfStock(CustomerSpawner spawner, Transform root)
        {
            using var settings = new SerializedObject(spawner);
            var stock = settings.FindProperty("shelfStock");
            stock.arraySize = 2;
            for (var index = 0; index < stock.arraySize; index++)
                stock.GetArrayElementAtIndex(index).objectReferenceValue =
                    Require<ShelfSlot>(root, $"SalesFloor/ShelfRow{index + 1:D2}/StockSlot01");
            settings.ApplyModifiedPropertiesWithoutUndo();
        }

        private static CustomerAgent BuildPrefab(string name, string modelName, CustomerType type,
            int agentType, int headLayer, AudioClip chime, AudioClip knock)
        {
            var path = Prefabs + name + ".prefab";
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(path) != null;
            var preview = existing ? default : EditorSceneManager.NewPreviewScene();
            var root = existing ? PrefabUtility.LoadPrefabContents(path) : new GameObject(name);
            if (!existing)
                SceneManager.MoveGameObjectToScene(root, preview);
            try
            {
                var model = root.transform.Find("Model");
                if (model == null)
                {
                    var source = AssetDatabase.LoadAssetAtPath<GameObject>(Models + modelName + ".fbx") ??
                        throw new InvalidOperationException($"Отсутствует модель {modelName}.");
                    var instance = (GameObject)PrefabUtility.InstantiatePrefab(source, root.scene);
                    instance.name = "Model";
                    model = instance.transform;
                    model.SetParent(root.transform, false);
                }
                var head = model.GetComponentsInChildren<Transform>(true).SingleOrDefault(t => t.name == "HeadTarget");
                if (head == null)
                    head = Waypoint(model, "HeadTarget", new Vector3(0f, 1.667f, 0.095f));
                head.gameObject.layer = headLayer;
                Ensure<SphereCollider>(head.gameObject).radius = 0.085f;

                var agent = Ensure<NavMeshAgent>(root);
                agent.agentTypeID = agentType;
                agent.speed = 2.25f;
                agent.acceleration = 8f;
                agent.angularSpeed = 420f;
                agent.stoppingDistance = 0.12f;
                agent.height = type == CustomerType.BlackCoat ? 2.25f : 1.79f;
                agent.radius = 0.35f;
                var audio = Ensure<AudioSource>(root);
                audio.playOnAwake = false;
                audio.spatialBlend = 1f;
                audio.volume = 0.7f;
                var customer = Ensure<CustomerAgent>(root);
                using var settings = new SerializedObject(customer);
                settings.FindProperty("customerType").intValue = (int)type;
                Ref(settings, "model", model);
                Ref(settings, "headTarget", head);
                Ref(settings, "doorChime", chime);
                Ref(settings, "impatientKnock", knock);
                settings.ApplyModifiedPropertiesWithoutUndo();
                var prefab = PrefabUtility.SaveAsPrefabAsset(root, path, out var saved);
                return saved && prefab != null ? prefab.GetComponent<CustomerAgent>() :
                    throw new InvalidOperationException($"Не удалось сохранить {path}.");
            }
            finally
            {
                if (existing)
                    PrefabUtility.UnloadPrefabContents(root);
                else
                    EditorSceneManager.ClosePreviewScene(preview);
            }
        }

        private static AudioClip CreateCue(string name, float duration, Func<double, double> signal)
        {
            var path = Audio + name + ".wav";
            var existing = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
            if (existing != null)
                return existing;

            const int rate = 22050;
            var frames = (int)Math.Round(rate * duration);
            using (var writer = new BinaryWriter(new FileStream(path, FileMode.CreateNew)))
            {
                writer.Write(Encoding.ASCII.GetBytes("RIFF"));
                writer.Write(36 + frames * 2);
                writer.Write(Encoding.ASCII.GetBytes("WAVEfmt "));
                writer.Write(16);
                writer.Write((short)1);
                writer.Write((short)1);
                writer.Write(rate);
                writer.Write(rate * 2);
                writer.Write((short)2);
                writer.Write((short)16);
                writer.Write(Encoding.ASCII.GetBytes("data"));
                writer.Write(frames * 2);
                for (var frame = 0; frame < frames; frame++)
                    writer.Write((short)(Math.Clamp(signal((double)frame / rate), -1, 1) * short.MaxValue));
            }
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            return AssetDatabase.LoadAssetAtPath<AudioClip>(path) ??
                throw new InvalidOperationException($"Не удалось импортировать {path}.");
        }

        private static double Chime(double time) =>
            Pulse(time, 660, 9, 0.27) + Pulse(time - 0.14, 880, 12, 0.25);

        private static double Knock(double time) =>
            Pulse(time, 160, 37, 0.46) + Pulse(time, 430, 67, 0.18) +
            Pulse(time - 0.11, 175, 38, 0.40);

        private static double Pulse(double time, double frequency, double decay, double amplitude) => time < 0 ? 0 :
            amplitude * Math.Sin(time * 2 * Math.PI * frequency) * Math.Exp(-time * decay) * Math.Min(1, time * 400);

        private static Transform Waypoint(Transform parent, string name, Vector3 localPosition)
        {
            var point = Child(parent, name);
            point.localPosition = localPosition;
            return point;
        }

        private static Transform Child(Transform parent, string name)
        {
            var existing = parent.Find(name);
            if (existing != null)
                return existing;
            var child = new GameObject(name);
            if (child.scene != parent.gameObject.scene)
                SceneManager.MoveGameObjectToScene(child, parent.gameObject.scene);
            child.transform.SetParent(parent, false);
            return child.transform;
        }

        private static Transform RequireChild(Transform parent, string path) =>
            parent.Find(path) ?? throw new InvalidOperationException($"В сцене отсутствует {path}.");

        private static T Require<T>(Transform root, string path) where T : Component =>
            RequireChild(root, path).GetComponent<T>() ??
                throw new InvalidOperationException($"Отсутствует {typeof(T).Name} на {path}.");

        private static T Ensure<T>(GameObject obj) where T : Component =>
            obj.TryGetComponent<T>(out var component) ? component : obj.AddComponent<T>();

        private static void Ref(SerializedObject settings, string field, Object value) =>
            settings.FindProperty(field).objectReferenceValue = value;
    }
}

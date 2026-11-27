#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using NUnit.Framework;
using Unity.AI.Navigation;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace MidnightProtocol.Tests
{
    public sealed class StoreGreyboxNavigationTests
    {
        private const string ScenePath = "Assets/_Project/Scenes/Store_Shift01.unity";
        private Scene scene;
        private bool loadedForTest;

        [UnityTest]
        public IEnumerator BakedNavMeshConnectsCheckoutAndRespectsStoreGeometry()
        {
            scene = SceneManager.GetSceneByPath(ScenePath);
            if (!scene.isLoaded)
            {
                var operation = EditorSceneManager.LoadSceneAsyncInPlayMode(
                    ScenePath, new LoadSceneParameters(LoadSceneMode.Additive));
                Assert.That(operation, Is.Not.Null);
                yield return operation;
                scene = SceneManager.GetSceneByPath(ScenePath);
                loadedForTest = true;
            }

            var store = scene.GetRootGameObjects().Single(root => root.name == "Greybox").transform;
            var surface = store.GetComponent<NavMeshSurface>();
            Assert.That(surface.navMeshData, Is.Not.Null);
            Assert.That(surface.collectObjects, Is.EqualTo(CollectObjects.Children));
            Assert.That(surface.useGeometry, Is.EqualTo(NavMeshCollectGeometry.PhysicsColliders));

            var floor = store.Find("Shell/Floor").GetComponent<BoxCollider>();
            Assert.That(floor.bounds.size.x, Is.EqualTo(12f).Within(0.001f));
            Assert.That(floor.bounds.size.z, Is.EqualTo(14f).Within(0.001f));
            var firstShelf = store.Find("SalesFloor/ShelfRow01").GetComponent<BoxCollider>();
            var secondShelf = store.Find("SalesFloor/ShelfRow02").GetComponent<BoxCollider>();
            Assert.That(firstShelf.gameObject.layer, Is.EqualTo(LayerMask.NameToLayer("Shelves")));
            Assert.That(firstShelf.bounds.size.y, Is.EqualTo(2.1f).Within(0.001f));
            Assert.That(secondShelf.bounds.min.x - firstShelf.bounds.max.x, Is.EqualTo(1.8f).Within(0.001f));
            Assert.That(store.Find("Checkout/PlayerSpawn").forward.z, Is.EqualTo(-1f).Within(0.001f));

            var entry = Sample(store.Find("CustomerSpawn").position);
            var checkout = Sample(store.Find("Checkout/CustomerCheckout").position);
            var storage = Sample(new Vector3(3.2f, 0f, 11.8f));
            var meat = Sample(store.Find("SalesFloor/MeatDepartment/MeatApproach").position);
            var middleAisle = Sample(new Vector3(7.75f, 0f, 9.6f));
            AssertCompletePath(entry, checkout);
            AssertCompletePath(checkout, storage);
            Assert.That(NavMesh.Raycast(meat, middleAisle, out _, NavMesh.AllAreas), Is.True);
            var detour = AssertCompletePath(meat, middleAisle);
            Assert.That(detour.corners.Min(point => point.z), Is.LessThan(5.36f));
        }

        [UnityTearDown]
        public IEnumerator CloseTestScene()
        {
            if (loadedForTest && scene.isLoaded)
                yield return SceneManager.UnloadSceneAsync(scene);
        }

        private static Vector3 Sample(Vector3 position)
        {
            Assert.That(NavMesh.SamplePosition(position, out var hit, 0.25f, NavMesh.AllAreas),
                Is.True, $"Нет NavMesh рядом с {position}.");
            return hit.position;
        }

        private static NavMeshPath AssertCompletePath(Vector3 from, Vector3 to)
        {
            var path = new NavMeshPath();
            Assert.That(NavMesh.CalculatePath(from, to, NavMesh.AllAreas, path), Is.True);
            Assert.That(path.status, Is.EqualTo(NavMeshPathStatus.PathComplete), $"{from} -> {to}");
            return path;
        }
    }
}
#endif

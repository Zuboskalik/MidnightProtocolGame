#if UNITY_EDITOR
using System;
using System.Collections;
using System.Linq;
using MidnightProtocol.AI;
using MidnightProtocol.Player;
using MidnightProtocol.Store;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace MidnightProtocol.Tests
{
    public sealed class CustomerFlowTests
    {
        private const string ScenePath = "Assets/_Project/Scenes/Store_Shift01.unity";
        private GameObject[] originalRoots = Array.Empty<GameObject>();
        private Scene testScene;

        [UnityTest]
        public IEnumerator CustomerWalksToShelfAndCheckoutThenLeavesAfterScanning()
        {
            var original = SceneManager.GetSceneByPath(ScenePath);
            if (original.isLoaded)
            {
                originalRoots = original.GetRootGameObjects().Where(root => root.activeSelf).ToArray();
                foreach (var root in originalRoots)
                    root.SetActive(false);
            }
            var previousCount = SceneManager.sceneCount;
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(
                ScenePath, new LoadSceneParameters(LoadSceneMode.Additive));
            testScene = SceneManager.GetSceneAt(previousCount);
            var roots = testScene.GetRootGameObjects();
            var greybox = roots.Single(root => root.name == "Greybox").transform;
            var player = roots.Select(root => root.GetComponent<PlayerInteractor>()).Single(value => value != null);
            var spawner = greybox.GetComponentInChildren<CustomerSpawner>();
            var occupancy = greybox.GetComponentInChildren<HallOccupancyTracker>();
            var counter = greybox.GetComponentInChildren<CheckoutCounter>();
            var entry = greybox.Find("Entrance/EntryGlassDoor").GetComponent<DoorController>();
            yield return null;

            Assert.That(spawner.ScheduledCount, Is.EqualTo(6));
            Assert.That(Enumerable.Range(0, 6).Count(index => spawner.ScheduledType(index) == CustomerType.BlackCoat),
                Is.GreaterThanOrEqualTo(2));
            Assert.That(entry.TrySetLocked(true), Is.True);
            Assert.That(spawner.TrySpawnNext(), Is.False);
            Assert.That(entry.TrySetLocked(false), Is.True);
            Assert.That(entry.TrySetOpen(true), Is.True);
            yield return null;
            yield return null;
            Assert.That(spawner.TrySpawnNext(), Is.True);
            Assert.That(spawner.TrySpawnNext(), Is.False);
            var customer = spawner.ActiveCustomer;
            Assert.That(customer.State, Is.EqualTo(CustomerState.Enter));
            Assert.That(occupancy.ActiveCustomersInHall, Is.Zero);
            var agent = customer.GetComponent<NavMeshAgent>();
            agent.speed = 9f;
            agent.acceleration = 22f;

            yield return Until(() => customer.State == CustomerState.Pick, "полка");
            Assert.That(occupancy.ActiveCustomersInHall, Is.EqualTo(1));
            Assert.That(Vector3.Distance(customer.transform.position, greybox.Find("CustomerRoutes/WestShelf").position),
                Is.LessThan(0.4f));
            yield return Until(() => customer.State == CustomerState.Wait, "касса");
            Assert.That(occupancy.ActiveCustomersInHall, Is.Zero);
            Assert.That(counter.RemainingOnBelt, Is.EqualTo(2));

            var previousScale = Time.timeScale;
            try
            {
                Time.timeScale = 30f;
                yield return Until(() => customer.IsImpatient, "стук после 45 секунд");
                Assert.That(customer.CheckoutWaitSeconds, Is.GreaterThanOrEqualTo(45f));
            }
            finally
            {
                Time.timeScale = previousScale;
            }

            var belt = greybox.Find("Checkout/CheckoutBelt");
            foreach (var item in belt.GetComponentsInChildren<CheckoutItem>())
            {
                Assert.That(item.CanInteract(player), Is.True);
                item.Interact(player);
            }
            Assert.That(counter.ServedCustomers, Is.EqualTo(1));
            Assert.That(customer.State, Is.EqualTo(CustomerState.Exit));
            yield return Until(() => customer == null, "выход из магазина");
            Assert.That(occupancy.ActiveCustomersInHall, Is.Zero);
            if (spawner.ActiveCustomer == null)
                Assert.That(spawner.TrySpawnNext(), Is.True);
            Assert.That(spawner.SpawnedCount, Is.EqualTo(2));
            var blackCoat = spawner.ActiveCustomer;
            Assert.That(blackCoat.CustomerType, Is.EqualTo(CustomerType.BlackCoat));
            Assert.That(blackCoat.HeadTarget.gameObject.layer, Is.EqualTo(LayerMask.NameToLayer("CustomerHead")));
            Assert.That(blackCoat.HeadTarget.GetComponent<SphereCollider>().isTrigger, Is.False);
        }

        [UnityTearDown]
        public IEnumerator Cleanup()
        {
            if (testScene.isLoaded)
                yield return SceneManager.UnloadSceneAsync(testScene);
            foreach (var root in originalRoots)
            {
                if (root != null)
                    root.SetActive(true);
            }
        }

        private static IEnumerator Until(Func<bool> condition, string stage)
        {
            var deadline = Time.realtimeSinceStartup + 7f;
            while (!condition() && Time.realtimeSinceStartup < deadline)
                yield return null;
            Assert.That(condition(), Is.True, $"Покупатель не завершил этап: {stage}.");
        }
    }
}
#endif

using MidnightProtocol.Events;
using MidnightProtocol.Store;
using UnityEngine;
using UnityEngine.AI;

namespace MidnightProtocol.AI
{
    public sealed class CustomerSpawner : MonoBehaviour
    {
        [SerializeField, RequiredReference] private CustomerAgent normal;
        [SerializeField, RequiredReference] private CustomerAgent blackCoat;
        [SerializeField, RequiredReference] private CheckoutCounter counter;
        [SerializeField, RequiredReference] private HallOccupancyTracker occupancy;
        [SerializeField, RequiredReference] private DoorController entranceDoor;
        [SerializeField, RequiredReference] private Transform spawnPoint;
        [SerializeField, RequiredReference] private Transform entrancePoint;
        [SerializeField, RequiredReference] private Transform registerPoint;
        [SerializeField, RequiredReference] private Transform exitPoint;
        [SerializeField] private Transform[] shelfPoints;
        [SerializeField] private ShelfSlot[] shelfStock = System.Array.Empty<ShelfSlot>();
        [SerializeField] private CustomerType[] schedule;
        [SerializeField] private SubtitleEventChannelSO onSubtitleRequested;
        [SerializeField, Min(0f)] private float spawnInterval = 8f;

        private float nextSpawn;
        public int SpawnedCount { get; private set; }
        public bool AdmissionClosed { get; private set; }
        public CustomerAgent ActiveCustomer { get; private set; }
        public int ScheduledCount => schedule.Length;
        public CustomerType ScheduledType(int index) => schedule[index];

        private void Start() => nextSpawn = Time.time + spawnInterval;

        private void Update()
        {
            if (!AdmissionClosed && Time.time >= nextSpawn && ActiveCustomer == null && SpawnedCount < ScheduledCount)
            {
                if (!TrySpawnNext())
                    nextSpawn = Time.time + 0.5f;
            }
        }

        public bool TrySpawnNext()
        {
            if (AdmissionClosed || ActiveCustomer != null || SpawnedCount >= ScheduledCount || !entranceDoor.IsOpen)
                return false;

            var desiredCount = SpawnedCount % 2 == 0 ? 2 : 3;
            var shelfIndex = FindStockedShelf(desiredCount);
            if (shelfIndex < 0)
                return false;

            var prefab = schedule[SpawnedCount] == CustomerType.BlackCoat ? blackCoat : normal;
            var navigation = prefab.GetComponent<NavMeshAgent>();
            var filter = new NavMeshQueryFilter { agentTypeID = navigation.agentTypeID, areaMask = navigation.areaMask };
            if (!NavMesh.SamplePosition(spawnPoint.position, out var spawn, 0.45f, filter))
                return false;

            var customer = Instantiate(prefab, spawn.position, spawnPoint.rotation, transform);
            customer.SetSubtitleChannel(onSubtitleRequested);
            if (!customer.TryStart(counter, occupancy, entrancePoint.position, shelfPoints[shelfIndex].position,
                    registerPoint.position, exitPoint.position, shelfStock[shelfIndex], desiredCount))
            {
                Destroy(customer.gameObject);
                return false;
            }

            ActiveCustomer = customer;
            entranceDoor.SetAutomaticVisitor(customer.transform);
            SpawnedCount++;
            nextSpawn = Time.time + spawnInterval;
            return true;
        }

        private int FindStockedShelf(int desiredCount)
        {
            for (var offset = 0; offset < shelfStock.Length; offset++)
            {
                var index = (SpawnedCount + offset) % shelfStock.Length;
                if (shelfStock[index].StockCount >= desiredCount)
                    return index;
            }
            return -1;
        }

        public void StopAdmission() => AdmissionClosed = true;
    }
}

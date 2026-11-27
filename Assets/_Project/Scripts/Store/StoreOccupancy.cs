using UnityEngine;

namespace MidnightProtocol.Store
{
    public sealed class StoreOccupancy : MonoBehaviour
    {
        public int ActiveCustomersInHall { get; private set; }

        public void SetActiveCustomersInHall(int count) => ActiveCustomersInHall = Mathf.Max(0, count);
    }
}

using System.Collections.Generic;
using UnityEngine;

namespace MidnightProtocol.Store
{
    public sealed class HallOccupancyTracker : MonoBehaviour
    {
        [SerializeField] private Bounds hall = new(new Vector3(6f, 1.5f, 7.5f), new Vector3(12f, 3f, 6f));
        private readonly HashSet<Transform> customers = new();

        public int ActiveCustomersInHall
        {
            get
            {
                var count = 0;
                foreach (var customer in customers)
                {
                    if (customer != null && hall.Contains(transform.InverseTransformPoint(customer.position)))
                        count++;
                }
                return count;
            }
        }

        public void Register(Transform customer) => customers.Add(customer);
        public void Unregister(Transform customer) => customers.Remove(customer);
    }
}

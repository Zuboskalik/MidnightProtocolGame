using MidnightProtocol.Player;
using UnityEngine;

namespace MidnightProtocol.Store
{
    [RequireComponent(typeof(BoxCollider))]
    public sealed class CheckoutZone : MonoBehaviour
    {
        public bool Contains(PlayerInteractor player)
        {
            var trigger = GetComponent<BoxCollider>();
            var feet = transform.InverseTransformPoint(player.transform.position);
            var offset = feet - trigger.center;
            var half = trigger.size * 0.5f;
            return Mathf.Abs(offset.x) <= half.x && Mathf.Abs(offset.y) <= half.y &&
                Mathf.Abs(offset.z) <= half.z;
        }
    }
}

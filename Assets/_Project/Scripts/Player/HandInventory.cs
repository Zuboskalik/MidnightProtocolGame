using UnityEngine;

namespace MidnightProtocol.Player
{
    public sealed class HandInventory : MonoBehaviour
    {
        [SerializeField, RequiredReference] private Transform rightHand;

        public PickupItem HeldItem { get; private set; }

        public bool TryPickUp(PickupItem item)
        {
            if (HeldItem != null || item == null || item.IsHeld)
                return false;

            item.AttachTo(rightHand);
            HeldItem = item;
            return true;
        }

        public bool TryDrop()
        {
            var item = HeldItem;
            if (item == null)
                return false;

            var position = transform.position + transform.forward * 1.05f + Vector3.up * 0.35f;
            var rotation = transform.rotation;
            if (!item.CanDropAt(position, rotation))
                return false;

            item.ReleaseAt(position, rotation);
            HeldItem = null;
            return true;
        }

        public bool TryConsume(PickupItem expected)
        {
            if (expected == null || HeldItem != expected)
                return false;

            HeldItem = null;
            expected.gameObject.SetActive(false);
            Destroy(expected.gameObject);
            return true;
        }
    }
}

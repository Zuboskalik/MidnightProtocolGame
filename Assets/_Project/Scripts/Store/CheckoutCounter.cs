using System;
using System.Collections.Generic;
using MidnightProtocol.Events;
using MidnightProtocol.Player;
using UnityEngine;

namespace MidnightProtocol.Store
{
    public sealed class CheckoutCounter : MonoBehaviour
    {
        [SerializeField, RequiredReference] private CheckoutZone zone;
        [SerializeField, RequiredReference] private GameObject regularProduct;
        [SerializeField, RequiredReference] private GameObject meatProduct;
        [SerializeField, RequiredReference] private ItemScannedEventChannelSO onItemScanned;
        [SerializeField] private CheckoutItem[] belt;
        [SerializeField] private AudioSource scannerAudio;
        private readonly HashSet<CheckoutItem> pending = new();

        public event Action ServiceCompleted;
        public int ServedCustomers { get; private set; }
        public bool IsClosed { get; private set; }
        public int RemainingOnBelt => pending.Count;
        public Vector3 CheckoutForward => transform.position - zone.transform.position;

        public bool ContainsPlayer(PlayerInteractor player) => zone.Contains(player);

        public bool TryBeginService(IReadOnlyList<ItemType> items)
        {
            if (IsClosed || pending.Count != 0 || items == null || items.Count < 2 || items.Count > belt.Length)
                return false;

            for (var index = 0; index < items.Count; index++)
            {
                if (items[index] is not (ItemType.RegularGoods or ItemType.MeatTray))
                    return false;
            }

            for (var index = 0; index < items.Count; index++)
            {
                var type = items[index];
                belt[index].Show(type, type == ItemType.MeatTray ? meatProduct : regularProduct);
                pending.Add(belt[index]);
            }
            return true;
        }

        public void Close() => IsClosed = true;

        internal bool CanScan(CheckoutItem item, PlayerInteractor interactor) =>
            pending.Contains(item) && ContainsPlayer(interactor);

        public void CancelService()
        {
            foreach (var item in pending)
                item.Hide();
            pending.Clear();
        }

        internal void TryScan(CheckoutItem item, PlayerInteractor interactor)
        {
            if (!CanScan(item, interactor))
                return;

            pending.Remove(item);
            item.Hide();
            if (scannerAudio != null)
                scannerAudio.PlayOneShot(scannerAudio.clip);
            var remaining = pending.Count;
            if (remaining == 0)
                ServedCustomers++;

            onItemScanned.Raise(new CheckoutScanPayload(item.ItemType, remaining));
            if (remaining == 0)
                ServiceCompleted?.Invoke();
        }
    }
}

using System.Collections.Generic;
using MidnightProtocol.Events;
using MidnightProtocol.Player;
using UnityEngine;

namespace MidnightProtocol.Store
{
    public sealed class ShelfSlot : MonoBehaviour, IInteractable
    {
        [SerializeField] private ItemType allowedItemType;
        [SerializeField, RequiredReference] private Transform display;
        [SerializeField, RequiredReference] private GameObject productModel;
        [SerializeField, RequiredReference] private HallOccupancyTracker occupancy;
        [SerializeField, RequiredReference] private ShelfStockedEventChannelSO onShelfStocked;
        [SerializeField] private bool restockable = true;
        [SerializeField, Min(0)] private int initialStock;
        [SerializeField] private Vector3[] productPositions = { Vector3.zero };

        private readonly List<GameObject> products = new();

        public ItemType AllowedItemType => allowedItemType;
        public int StockCount => products.Count;
        public bool IsStocked => StockCount >= productPositions.Length;
        public string InteractionPrompt => allowedItemType == ItemType.MeatTray ? "Выложить мясо" : "Пополнить полку";

        private void Awake() => FillTo(Mathf.Min(initialStock, productPositions.Length));

        public bool CanInteract(PlayerInteractor interactor)
        {
            var item = interactor.Inventory.HeldItem;
            return restockable && !IsStocked && item != null &&
                item.Kind == (allowedItemType == ItemType.MeatTray ? HandItemKind.BoxMeat : HandItemKind.BoxRegular);
        }

        public void Interact(PlayerInteractor interactor)
        {
            if (!CanInteract(interactor) || !interactor.Inventory.TryConsume(interactor.Inventory.HeldItem))
                return;

            FillTo(productPositions.Length);
            onShelfStocked.Raise(new ShelfStockPayload(
                allowedItemType, occupancy.ActiveCustomersInHall, display.position));
        }

        public bool TryTake(int count, out ItemType[] basket)
        {
            basket = null;
            if (count <= 0 || StockCount < count)
                return false;

            basket = new ItemType[count];
            for (var index = 0; index < count; index++)
            {
                var last = products.Count - 1;
                var product = products[last];
                products.RemoveAt(last);
                product.SetActive(false);
                Destroy(product);
                basket[index] = allowedItemType;
            }
            return true;
        }

        public GameObject CreateProductVisual(Transform parent) => Instantiate(productModel, parent, false);

        private void FillTo(int count)
        {
            while (products.Count < count)
            {
                var product = CreateProductVisual(display);
                product.transform.localPosition = productPositions[products.Count];
                products.Add(product);
            }
        }
    }
}

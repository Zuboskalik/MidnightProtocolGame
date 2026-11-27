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

        public ItemType AllowedItemType => allowedItemType;
        public bool IsStocked { get; private set; }
        public string InteractionPrompt => "Выложить товар";

        public bool CanInteract(PlayerInteractor interactor)
        {
            var item = interactor.Inventory.HeldItem;
            return !IsStocked && item != null &&
                item.Kind == (allowedItemType == ItemType.MeatTray ? HandItemKind.BoxMeat : HandItemKind.BoxRegular);
        }

        public void Interact(PlayerInteractor interactor)
        {
            if (!CanInteract(interactor) || !interactor.Inventory.TryConsume(interactor.Inventory.HeldItem))
                return;

            Instantiate(productModel, display);
            IsStocked = true;
            onShelfStocked.Raise(new ShelfStockPayload(
                allowedItemType, occupancy.ActiveCustomersInHall, display.position));
        }
    }
}

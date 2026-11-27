using MidnightProtocol.Player;
using UnityEngine;

namespace MidnightProtocol.Store
{
    public sealed class DoorLock : MonoBehaviour, IInteractable
    {
        [SerializeField, RequiredReference] private DoorController door;

        public string InteractionPrompt => door.IsLocked ? "Отпереть вход" : "Запереть вход";
        public bool CanInteract(PlayerInteractor interactor) => door.Lockable;
        public void Interact(PlayerInteractor interactor) => door.TrySetLocked(!door.IsLocked);
    }
}

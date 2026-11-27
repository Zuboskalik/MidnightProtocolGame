using System;
using MidnightProtocol.Player;
using UnityEngine;

namespace MidnightProtocol.Store
{
    public sealed class DoorLock : MonoBehaviour, IInteractable
    {
        [SerializeField, RequiredReference] private DoorController door;
        private Func<bool> canLock;

        public string InteractionPrompt => door.IsLocked ? "Отпереть вход" : "Запереть вход";
        public void SetLockCondition(Func<bool> condition) => canLock = condition;

        public bool CanInteract(PlayerInteractor interactor) =>
            door.Lockable && (door.IsLocked || canLock?.Invoke() != false);

        public void Interact(PlayerInteractor interactor)
        {
            if (CanInteract(interactor))
                door.TrySetLocked(!door.IsLocked);
        }
    }
}

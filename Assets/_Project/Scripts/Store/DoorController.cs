using System;
using MidnightProtocol.Events;
using MidnightProtocol.Player;
using UnityEngine;
using UnityEngine.AI;

namespace MidnightProtocol.Store
{
    public sealed class DoorController : MonoBehaviour, IInteractable
    {
        [SerializeField, RequiredReference] private VoidEventChannelSO onDoorOpened;
        [SerializeField, RequiredReference] private NavMeshObstacle closedObstacle;
        [SerializeField] private Transform[] movingParts;
        [SerializeField] private Vector3[] closedLocalPositions;
        [SerializeField] private Vector3[] openLocalPositions;
        [SerializeField] private bool sliding;
        [SerializeField] private bool lockable;
        [SerializeField] private bool initiallyOpen = true;

        public bool IsOpen { get; private set; }
        public bool IsLocked { get; private set; }
        public bool Lockable => lockable;
        public event Action<bool> LockChanged;
        public event Action<bool> OpenChanged;
        public string InteractionPrompt => IsOpen ? "Закрыть дверь" : "Открыть дверь";

        private void Awake()
        {
            IsOpen = initiallyOpen;
            ApplyState();
        }

        public bool CanInteract(PlayerInteractor interactor) => !IsLocked;
        public void Interact(PlayerInteractor interactor) => TrySetOpen(!IsOpen);

        public bool TrySetOpen(bool open)
        {
            if (IsOpen == open || (open && IsLocked))
                return false;

            IsOpen = open;
            ApplyState();
            OpenChanged?.Invoke(open);
            if (open)
                onDoorOpened.Raise();
            return true;
        }

        public bool TrySetLocked(bool locked)
        {
            if (!lockable || IsLocked == locked)
                return false;

            IsLocked = locked;
            if (locked)
                TrySetOpen(false);
            LockChanged?.Invoke(locked);
            return true;
        }

        private void ApplyState()
        {
            if (sliding)
            {
                var positions = IsOpen ? openLocalPositions : closedLocalPositions;
                for (var index = 0; index < movingParts.Length; index++)
                    movingParts[index].localPosition = positions[index];
            }
            else
                movingParts[0].localRotation = Quaternion.Euler(0f, IsOpen ? -90f : 0f, 0f);

            closedObstacle.enabled = !IsOpen;
        }
    }
}

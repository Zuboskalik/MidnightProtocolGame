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
        [SerializeField] private Transform automaticSensor;
        [SerializeField] private Transform automaticPlayer;

        private Transform automaticVisitor;
        private float slide;

        // У автоматического входа это разрешение прохода, створки двигаются по датчику.
        public bool IsOpen { get; private set; }
        public bool IsLocked { get; private set; }
        public bool Lockable => lockable;
        public event Action<bool> LockChanged;
        public event Action<bool> OpenChanged;
        public string InteractionPrompt => automaticSensor != null
            ? (IsOpen ? "Выключить автоматику двери" : "Включить автоматику двери")
            : (IsOpen ? "Закрыть дверь" : "Открыть дверь");

        private void Awake()
        {
            IsOpen = initiallyOpen;
            if (sliding && automaticSensor != null)
                SetSlide(0f);
            ApplyState();
        }

        public void SetAutomaticVisitor(Transform visitor) => automaticVisitor = visitor;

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
            if (!sliding)
                movingParts[0].localRotation = Quaternion.Euler(0f, IsOpen ? -90f : 0f, 0f);
            else if (automaticSensor == null || !IsOpen)
                SetSlide(IsOpen ? 1f : 0f);

            closedObstacle.enabled = !IsOpen;
        }

        private void Update()
        {
            if (automaticSensor == null || !IsOpen)
                return;

            var detected = IsNearEntrance(automaticVisitor) || IsNearEntrance(automaticPlayer);
            var next = Mathf.MoveTowards(slide, detected ? 1f : 0f, Time.deltaTime / (detected ? 0.28f : 0.48f));
            if (next != slide)
                SetSlide(next);
        }

        private bool IsNearEntrance(Transform actor)
        {
            if (actor == null || !actor.gameObject.activeInHierarchy)
                return false;

            var offset = automaticSensor.InverseTransformPoint(actor.position);
            return Mathf.Abs(offset.x) <= 1.42f && Mathf.Abs(offset.z) <= 1.58f;
        }

        private void SetSlide(float value)
        {
            slide = value;
            for (var index = 0; index < movingParts.Length; index++)
                movingParts[index].localPosition = Vector3.Lerp(closedLocalPositions[index], openLocalPositions[index], slide);
        }
    }
}

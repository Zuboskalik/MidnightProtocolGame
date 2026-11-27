using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace MidnightProtocol.Player
{
    [DefaultExecutionOrder(10)]
    [RequireComponent(typeof(FirstPersonController), typeof(HandInventory))]
    public sealed class PlayerInteractor : MonoBehaviour
    {
        public const float Reach = 2.2f;

        [SerializeField, RequiredReference] private Transform view;
        [SerializeField, RequiredReference] private Image crosshair;
        [SerializeField, RequiredReference] private Text prompt;
        [SerializeField] private LayerMask raycastMask = Physics.DefaultRaycastLayers;

        private InputAction interact;
        private InputAction drop;

        public HandInventory Inventory { get; private set; }

        private void Start()
        {
            Inventory = GetComponent<HandInventory>();
            var controller = GetComponent<FirstPersonController>();
            interact = controller.FindAction("Interact");
            drop = controller.FindAction("Drop");
        }

        private void Update()
        {
            if (drop.WasPressedThisFrame())
                Inventory.TryDrop();

            var target = FindTarget();
            if (target != null && interact.WasPressedThisFrame())
            {
                target.Interact(this);
                target = FindTarget();
            }

            var hasTarget = target != null;
            crosshair.rectTransform.sizeDelta = Vector2.one * (hasTarget ? 6f : 4f);
            crosshair.color = hasTarget ? new Color(1f, 0.83f, 0.47f) : Color.white;
            prompt.text = hasTarget ? $"[E] {target.InteractionPrompt}" : string.Empty;
        }

        private IInteractable FindTarget()
        {
            if (!Physics.Raycast(view.position, view.forward, out var hit, Reach, raycastMask,
                    QueryTriggerInteraction.Ignore))
                return null;

            var target = hit.collider.GetComponentInParent<IInteractable>();
            return target != null && target.CanInteract(this) ? target : null;
        }
    }
}

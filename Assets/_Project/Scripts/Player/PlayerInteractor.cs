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

        private FirstPersonController controller;
        private InputAction interact;
        private InputAction primaryClick;
        private InputAction drop;
        private IHoldInteractable holdTarget;
        private InputAction holdAction;
        private float holdStarted;
        private bool holdContactMade;

        public HandInventory Inventory { get; private set; }
        public Transform View => view;

        private void Start()
        {
            Inventory = GetComponent<HandInventory>();
            controller = GetComponent<FirstPersonController>();
            interact = controller.FindAction("Interact");
            primaryClick = controller.FindAction("Attack");
            drop = controller.FindAction("Drop");
        }

        private void OnDisable() => CancelHold();

        private void Update()
        {
            if (drop.WasPressedThisFrame())
                Inventory.TryDrop();

            var target = FindTarget();
            if (ApplyInteraction(target))
                target = FindTarget();

            var hasTarget = target != null;
            crosshair.enabled = prompt.enabled = !controller.IsNotebookOpen;
            crosshair.rectTransform.sizeDelta = Vector2.one * (hasTarget ? 6f : 4f);
            crosshair.color = hasTarget ? new Color(1f, 0.83f, 0.47f) : Color.white;
            var binding = target is IPrimaryClickInteractable ? "[E / ЛКМ]" : "[E]";
            prompt.text = hasTarget ? $"{binding} {target.InteractionPrompt}" : Inventory.HeldItem?.Kind switch
            {
                HandItemKind.BoxRegular => "Наведитесь на жёлтую метку на стеллаже и нажмите E",
                HandItemKind.BoxMeat => "Наведитесь на свободное место на мясной витрине и нажмите E",
                _ => string.Empty
            };
        }

        private bool ApplyInteraction(IInteractable target)
        {
            if (holdTarget != null)
            {
                if (!ReferenceEquals(holdTarget, target) || !holdAction.IsPressed())
                    CancelHold();
                else
                {
                    var elapsed = Time.time - holdStarted;
                    if (!holdContactMade && elapsed >= holdTarget.ContactDelay)
                    {
                        holdContactMade = true;
                        holdTarget.OnHoldContact(this);
                    }

                    if (holdTarget != null && elapsed >= holdTarget.HoldDuration)
                    {
                        var completed = holdTarget;
                        CancelHold();
                        completed.Interact(this);
                        return true;
                    }
                }
            }

            var pressed = interact.WasPressedThisFrame() ? interact :
                target is IPrimaryClickInteractable && primaryClick.WasPressedThisFrame() ? primaryClick : null;
            if (target == null || pressed == null || holdTarget != null)
                return false;

            if (target is IHoldInteractable held)
            {
                holdTarget = held;
                holdAction = pressed;
                holdStarted = Time.time;
                holdContactMade = false;
            }
            else
                target.Interact(this);

            return true;
        }

        private void CancelHold()
        {
            holdTarget = null;
            holdAction = null;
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

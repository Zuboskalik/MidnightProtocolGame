using UnityEngine;

namespace MidnightProtocol.Player
{
    public enum HandItemKind
    {
        BoxRegular,
        BoxMeat,
        StandardMop,
        RedMop
    }

    [RequireComponent(typeof(BoxCollider), typeof(Rigidbody))]
    public sealed class PickupItem : MonoBehaviour, IInteractable
    {
        [SerializeField] private HandItemKind kind;
        [SerializeField] private string pickupPrompt;
        [SerializeField] private Vector3 heldEulerAngles;

        private BoxCollider itemCollider;
        private Rigidbody body;
        private Renderer[] renderers;
        private MaterialPropertyBlock renderProperties;
        private static readonly int JitterMask = Shader.PropertyToID("_PsxJitterMask");

        public HandItemKind Kind => kind;
        public bool IsHeld { get; private set; }
        public string InteractionPrompt => pickupPrompt;

        private void Awake()
        {
            itemCollider = GetComponent<BoxCollider>();
            body = GetComponent<Rigidbody>();
            renderers = GetComponentsInChildren<Renderer>(true);
            renderProperties = new MaterialPropertyBlock();
        }

        public bool CanInteract(PlayerInteractor interactor) => !IsHeld && interactor.Inventory.HeldItem == null;
        public void Interact(PlayerInteractor interactor) => interactor.Inventory.TryPickUp(this);

        internal void AttachTo(Transform hand)
        {
            body.isKinematic = true;
            itemCollider.enabled = false;
            transform.SetParent(hand, worldPositionStays: true);
            transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.Euler(heldEulerAngles));
            IsHeld = true;
            SetJitterMask(0f);
        }

        internal bool CanDropAt(Vector3 position, Quaternion rotation)
        {
            var scale = transform.lossyScale;
            var center = position + rotation * Vector3.Scale(itemCollider.center, scale);
            var halfSize = Vector3.Scale(itemCollider.size * 0.5f, scale);
            return !Physics.CheckBox(center, halfSize, rotation, Physics.DefaultRaycastLayers,
                QueryTriggerInteraction.Ignore);
        }

        internal void ReleaseAt(Vector3 position, Quaternion rotation)
        {
            transform.SetParent(null, worldPositionStays: true);
            transform.SetPositionAndRotation(position, rotation);
            itemCollider.enabled = true;
            body.isKinematic = false;
            IsHeld = false;
            SetJitterMask(1f);
        }

        private void SetJitterMask(float amount)
        {
            foreach (var renderer in renderers)
            {
                renderer.GetPropertyBlock(renderProperties);
                renderProperties.SetFloat(JitterMask, amount);
                renderer.SetPropertyBlock(renderProperties);
            }
        }
    }
}

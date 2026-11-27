using MidnightProtocol.Events;
using MidnightProtocol.Player;
using UnityEngine;

namespace MidnightProtocol.Store
{
    [RequireComponent(typeof(BoxCollider))]
    public sealed class CheckoutItem : MonoBehaviour, IPrimaryClickInteractable
    {
        [SerializeField, RequiredReference] private CheckoutCounter counter;
        private GameObject model;

        public ItemType ItemType { get; private set; }
        public string InteractionPrompt => "Сканировать товар";
        public bool CanInteract(PlayerInteractor interactor) => counter.CanScan(this, interactor);
        public void Interact(PlayerInteractor interactor) => counter.TryScan(this, interactor);

        internal void Show(ItemType type, GameObject product)
        {
            ItemType = type;
            model = Instantiate(product, transform);
            var collider = GetComponent<BoxCollider>();
            collider.center = new Vector3(0f, 0.075f, 0f);
            collider.size = new Vector3(0.22f, 0.16f, 0.20f);
            gameObject.SetActive(true);
        }

        internal void Hide()
        {
            gameObject.SetActive(false);
            Destroy(model);
            model = null;
        }
    }
}

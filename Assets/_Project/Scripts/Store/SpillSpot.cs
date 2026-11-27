using MidnightProtocol.Events;
using MidnightProtocol.Player;
using UnityEngine;

namespace MidnightProtocol.Store
{
    public sealed class SpillSpot : MonoBehaviour, IHoldInteractable
    {
        [SerializeField] private SpillType spillType;
        [SerializeField, RequiredReference] private SpillCleanEventChannelSO onSpillCleanAttempt;
        [SerializeField] private Texture2D spillTexture;
        [SerializeField] private Color tint = Color.white;
        [SerializeField] private AudioSource mopAudio;

        public SpillType SpillType => spillType;
        public float HoldDuration => 2f;
        public float ContactDelay => 0.25f;
        public string InteractionPrompt => "Удерживайте, чтобы вытереть пятно";

        private void Awake()
        {
            var properties = new MaterialPropertyBlock();
            properties.SetColor("_BaseColor", tint);
            if (spillTexture != null)
                properties.SetTexture("_BaseMap", spillTexture);
            GetComponent<Renderer>().SetPropertyBlock(properties);
        }

        public bool CanInteract(PlayerInteractor interactor) =>
            isActiveAndEnabled && interactor.Inventory.HeldItem != null &&
            interactor.Inventory.HeldItem.Kind is HandItemKind.StandardMop or HandItemKind.RedMop;

        public void OnHoldContact(PlayerInteractor interactor)
        {
            if (!CanInteract(interactor))
                return;

            var mop = interactor.Inventory.HeldItem.Kind == HandItemKind.RedMop ? MopType.RedMop : MopType.StandardMop;
            if (mopAudio != null)
                mopAudio.PlayOneShot(mopAudio.clip);
            onSpillCleanAttempt.Raise(new SpillCleanPayload(spillType, mop, transform.position));
        }

        public void Interact(PlayerInteractor interactor)
        {
            if (CanInteract(interactor))
                gameObject.SetActive(false);
        }
    }
}

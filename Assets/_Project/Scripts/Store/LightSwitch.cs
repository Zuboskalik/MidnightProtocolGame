using MidnightProtocol.Events;
using MidnightProtocol.Player;
using UnityEngine;

namespace MidnightProtocol.Store
{
    public sealed class LightSwitch : MonoBehaviour, IInteractable
    {
        [SerializeField] private RoomId roomId;
        [SerializeField] private Light[] lights;
        [SerializeField, RequiredReference] private RoomLightEventChannelSO onRoomLightToggled;

        public bool IsOn { get; private set; }
        public string InteractionPrompt => IsOn ? "Выключить свет" : "Включить свет";

        private void Awake() => IsOn = lights[0].enabled;

        public bool CanInteract(PlayerInteractor interactor) => true;
        public void Interact(PlayerInteractor interactor) => SetOn(!IsOn);

        public void SetOn(bool on)
        {
            if (IsOn == on)
                return;

            IsOn = on;
            foreach (var light in lights)
                light.enabled = on;
            onRoomLightToggled.Raise(new RoomLightPayload(roomId, on));
        }
    }
}

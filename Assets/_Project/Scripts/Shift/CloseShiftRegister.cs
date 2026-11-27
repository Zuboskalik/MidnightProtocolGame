using MidnightProtocol.Player;
using UnityEngine;

namespace MidnightProtocol.Shift
{
    public sealed class CloseShiftRegister : MonoBehaviour, IPrimaryClickInteractable
    {
        [SerializeField, RequiredReference] private ShiftManager shift;

        public string InteractionPrompt => "Закрыть смену";
        public bool CanInteract(PlayerInteractor interactor) => shift.Phase == ShiftPhase.CloseRegister;
        public void Interact(PlayerInteractor interactor) => shift.TryCloseRegister();
    }
}

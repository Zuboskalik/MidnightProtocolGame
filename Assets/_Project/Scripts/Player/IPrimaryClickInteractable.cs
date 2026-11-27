namespace MidnightProtocol.Player
{
    public interface IPrimaryClickInteractable : IInteractable
    {
    }

    public interface IHoldInteractable : IPrimaryClickInteractable
    {
        float HoldDuration { get; }
        void BeginHold(PlayerInteractor interactor);
    }
}

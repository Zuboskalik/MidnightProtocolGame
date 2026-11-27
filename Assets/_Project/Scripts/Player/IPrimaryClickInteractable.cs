namespace MidnightProtocol.Player
{
    public interface IPrimaryClickInteractable : IInteractable
    {
    }

    public interface IHoldInteractable : IPrimaryClickInteractable
    {
        float HoldDuration { get; }
        float ContactDelay { get; }
        void OnHoldContact(PlayerInteractor interactor);
    }
}

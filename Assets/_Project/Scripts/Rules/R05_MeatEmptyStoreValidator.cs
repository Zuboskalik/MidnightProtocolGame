using MidnightProtocol.Events;

namespace MidnightProtocol.Rules
{
    public sealed class R05_MeatEmptyStoreValidator : RuleValidatorBase
    {
        private ShelfStockedEventChannelSO shelfStocked;

        public void Configure(ShelfStockedEventChannelSO onShelfStocked) => shelfStocked = onShelfStocked;

        protected override void Subscribe() => shelfStocked.Raised += OnStocked;
        protected override void Unsubscribe() => shelfStocked.Raised -= OnStocked;

        private void OnStocked(ShelfStockPayload stocked)
        {
            if (stocked.ItemType == ItemType.MeatTray && stocked.ActiveCustomersInHall > 0)
                Violate(stocked.WorldPosition);
        }
    }
}

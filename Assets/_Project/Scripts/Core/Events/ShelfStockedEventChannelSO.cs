using UnityEngine;

namespace MidnightProtocol.Events
{
    [CreateAssetMenu(menuName = "Midnight Protocol/Events/Shelf Stocked")]
    public sealed class ShelfStockedEventChannelSO : GenericEventChannelSO<ShelfStockPayload>
    {
    }
}

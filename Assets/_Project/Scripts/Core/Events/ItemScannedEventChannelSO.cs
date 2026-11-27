using UnityEngine;

namespace MidnightProtocol.Events
{
    [CreateAssetMenu(menuName = "Midnight Protocol/Events/Item Scanned")]
    public sealed class ItemScannedEventChannelSO : GenericEventChannelSO<CheckoutScanPayload>
    {
    }
}

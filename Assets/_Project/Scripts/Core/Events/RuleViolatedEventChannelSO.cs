using UnityEngine;

namespace MidnightProtocol.Events
{
    [CreateAssetMenu(menuName = "Midnight Protocol/Events/Rule Violated")]
    public sealed class RuleViolatedEventChannelSO : GenericEventChannelSO<RuleViolationPayload>
    {
    }
}

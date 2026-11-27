using System;
using UnityEngine;

namespace MidnightProtocol.Events
{
    [CreateAssetMenu(menuName = "Midnight Protocol/Events/Void")]
    public sealed class VoidEventChannelSO : ScriptableObject
    {
        public event Action Raised;

        public void Raise() => Raised?.Invoke();
    }
}

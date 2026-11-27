using System;
using UnityEngine;

namespace MidnightProtocol.Events
{
    public abstract class GenericEventChannelSO<T> : ScriptableObject
    {
        public event Action<T> Raised;

        public void Raise(T payload) => Raised?.Invoke(payload);
    }
}

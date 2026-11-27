using UnityEngine;

namespace MidnightProtocol.Audio
{
    [RequireComponent(typeof(AudioSource))]
    public sealed class FluorescentAmbience : MonoBehaviour
    {
        [SerializeField] private Light[] lamps;
        private AudioSource source;

        private void Awake() => source = GetComponent<AudioSource>();

        private void LateUpdate()
        {
            foreach (var lamp in lamps)
            {
                if (!lamp.enabled)
                    continue;
                source.mute = false;
                return;
            }

            source.mute = true;
        }
    }
}

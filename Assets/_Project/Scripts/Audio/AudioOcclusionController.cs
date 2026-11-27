using MidnightProtocol.Store;
using UnityEngine;

namespace MidnightProtocol.Audio
{
    [RequireComponent(typeof(AudioSource), typeof(AudioLowPassFilter))]
    public sealed class AudioOcclusionController : MonoBehaviour
    {
        private const float TransitionDuration = 0.045f;

        [SerializeField, RequiredReference] private DoorController door;

        private AudioSource source;
        private AudioLowPassFilter filter;
        private float baseVolume;
        private float cutoff;
        private float gain;
        private float startCutoff;
        private float startVolume;
        private float elapsed;

        private void Awake()
        {
            source = GetComponent<AudioSource>();
            filter = GetComponent<AudioLowPassFilter>();
            baseVolume = source.volume;
        }

        private void OnEnable()
        {
            door.OpenChanged += OnDoorChanged;
            SnapToDoor();
        }

        private void Start() => SnapToDoor();

        private void OnDisable() => door.OpenChanged -= OnDoorChanged;

        private void OnDoorChanged(bool open)
        {
            cutoff = open ? 22000f : 650f;
            gain = open ? 1f : 0.45f;
            filter.cutoffFrequency = open
                ? Mathf.Max(filter.cutoffFrequency, 18000f)
                : Mathf.Min(filter.cutoffFrequency, 800f);
            startCutoff = filter.cutoffFrequency;
            startVolume = source.volume;
            elapsed = 0f;
        }

        private void SnapToDoor()
        {
            OnDoorChanged(door.IsOpen);
            filter.cutoffFrequency = cutoff;
            source.volume = baseVolume * gain;
            elapsed = TransitionDuration;
        }

        private void Update()
        {
            if (elapsed >= TransitionDuration)
                return;

            elapsed += Time.deltaTime;
            var blend = Mathf.Clamp01(elapsed / TransitionDuration);
            filter.cutoffFrequency = Mathf.Lerp(startCutoff, cutoff, blend);
            source.volume = Mathf.Lerp(startVolume, baseVolume * gain, blend);
        }
    }
}

using MidnightProtocol.Events;
using MidnightProtocol.Store;
using UnityEngine;

namespace MidnightProtocol.Shift
{
    [RequireComponent(typeof(AudioSource))]
    public sealed class StorageScreamAudio : MonoBehaviour
    {
        [SerializeField, RequiredReference] private DoorController door;
        [SerializeField, RequiredReference] private LightSwitch storageLight;
        [SerializeField, RequiredReference] private VoidEventChannelSO onScream;
        [SerializeField, RequiredReference] private VoidEventChannelSO onClosed;
        [SerializeField, RequiredReference] private VoidEventChannelSO onFailed;
        [SerializeField, RequiredReference] private RoomLightEventChannelSO onLightChanged;
        [SerializeField, RequiredReference] private SubtitleEventChannelSO subtitles;

        private AudioSource source;
        private AudioClip clip;
        private bool ended;

        private void Awake()
        {
            source = GetComponent<AudioSource>();
            clip = Create();
            source.clip = clip;
        }

        private void OnEnable()
        {
            onScream.Raised += Play;
            onClosed.Raised += EndShift;
            onFailed.Raised += EndShift;
            onLightChanged.Raised += StopWhenDark;
        }

        private void OnDisable()
        {
            onScream.Raised -= Play;
            onClosed.Raised -= EndShift;
            onFailed.Raised -= EndShift;
            onLightChanged.Raised -= StopWhenDark;
            source.Stop();
        }

        private void Play()
        {
            if (ended || !storageLight.IsOn)
                return;

            source.Play();
            var caption = door.IsOpen ? "[Крики в кладовой]" : "[Приглушённые крики из кладовой]";
            subtitles.Raise(new SubtitlePayload(caption, 3.5f));
        }

        private void StopWhenDark(RoomLightPayload light)
        {
            if (light.RoomId == RoomId.Storage && !light.IsOn)
                source.Stop();
        }

        private void EndShift()
        {
            ended = true;
            source.Stop();
        }

        private void OnDestroy() => Destroy(clip);

        private static AudioClip Create()
        {
            const int rate = 24000;
            const float duration = 12f;
            var data = new float[(int)(rate * duration)];
            var random = new System.Random(41);
            var phase = 0f;
            for (var sample = 0; sample < data.Length; sample++)
            {
                var time = sample / (float)rate;
                var phrase = time % 1.9f;
                var envelope = Mathf.Clamp01(phrase * 7f) * Mathf.Clamp01((1.45f - phrase) * 3f)
                    * Mathf.Clamp01((duration - time) * 3f);
                var pitch = 384f + 92f * Mathf.Sin(phrase * 2.8f) + 22f * Mathf.Sin(time * 29f);
                phase += 2f * Mathf.PI * pitch / rate;
                var voice = 0.42f * Mathf.Sin(phase) + 0.28f * Mathf.Sin(phase * 2f) + 0.13f * Mathf.Sin(phase * 3f);
                var breath = ((float)random.NextDouble() - 0.5f) * 0.24f;
                data[sample] = (voice + breath) * envelope * 0.66f;
            }
            var clip = AudioClip.Create("Крики из кладовой", data.Length, 1, rate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}

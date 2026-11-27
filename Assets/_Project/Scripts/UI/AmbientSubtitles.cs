using MidnightProtocol.Events;
using UnityEngine;
using UnityEngine.UI;

namespace MidnightProtocol.UI
{
    public sealed class AmbientSubtitles : MonoBehaviour
    {
        [SerializeField, RequiredReference] private SubtitleEventChannelSO channel;
        [SerializeField, RequiredReference] private Text caption;

        private float hideAt;

        private void OnEnable() => channel.Raised += OnSubtitle;
        private void OnDisable() => channel.Raised -= OnSubtitle;

        private void OnSubtitle(SubtitlePayload message)
        {
            if (!GamePreferences.Subtitles)
                return;
            caption.text = message.Text;
            hideAt = Time.time + message.Duration;
            caption.enabled = true;
        }

        private void Update()
        {
            if (caption.enabled && (!GamePreferences.Subtitles || Time.time >= hideAt))
                caption.enabled = false;
        }
    }
}

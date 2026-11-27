using MidnightProtocol.Events;
using UnityEngine;
using UnityEngine.UI;

namespace MidnightProtocol.UI
{
    public sealed class SubtitleUI : MonoBehaviour
    {
        [SerializeField, RequiredReference] private SubtitleEventChannelSO channel;
        [SerializeField, RequiredReference] private Text caption;

        private readonly string[] lines = new string[2];
        private readonly float[] hideAt = new float[2];

        private void OnEnable() => channel.Raised += OnSubtitle;
        private void OnDisable()
        {
            channel.Raised -= OnSubtitle;
            Clear();
        }

        private void OnSubtitle(SubtitlePayload message)
        {
            if (!GamePreferences.Subtitles)
                return;
            var index = System.Array.IndexOf(lines, message.Text);
            if (index == -1)
                index = lines[0] == null ? 0 : lines[1] == null ? 1 : hideAt[0] <= hideAt[1] ? 0 : 1;

            lines[index] = message.Text;
            hideAt[index] = Time.time + message.Duration;
            Refresh();
        }

        private void Update()
        {
            if (!caption.enabled)
                return;
            if (!GamePreferences.Subtitles)
            {
                Clear();
                return;
            }

            var changed = false;
            for (var index = 0; index < lines.Length; index++)
            {
                if (lines[index] == null || Time.time < hideAt[index])
                    continue;
                lines[index] = null;
                changed = true;
            }
            if (changed)
                Refresh();
        }

        private void Clear()
        {
            System.Array.Clear(lines, 0, lines.Length);
            Refresh();
        }

        private void Refresh()
        {
            caption.text = lines[0] == null || lines[1] == null
                ? lines[0] ?? lines[1] ?? string.Empty
                : lines[0] + "\n" + lines[1];
            caption.enabled = caption.text.Length > 0;
        }
    }
}

using UnityEngine;

namespace MidnightProtocol.Shift
{
    internal static class StorageScreamAudio
    {
        public static AudioClip Create()
        {
            const int rate = 16000;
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
                var breath = ((float)random.NextDouble() - 0.5f) * 0.19f;
                data[sample] = (voice + breath) * envelope * 0.66f;
            }
            var clip = AudioClip.Create("Крики из кладовой", data.Length, 1, rate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}

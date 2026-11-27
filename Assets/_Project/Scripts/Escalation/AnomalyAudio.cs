using System;
using UnityEngine;

namespace MidnightProtocol.Escalation
{
    internal static class AnomalyAudio
    {
        private const int SampleRate = 24000;

        public static AudioClip CreateHum() => Create("Гул холодильников", 2f, t =>
            Wave(t, 50f) * 0.24f + Wave(t, 100f) * (0.09f + 0.045f * Wave(t, 0.5f)));

        public static AudioClip CreateWhisper()
        {
            var noise = new System.Random(46);
            var previous = 0f;
            return Create("Шёпот", 2.3f, t =>
            {
                var sample = ((float)noise.NextDouble() - 0.5f) * 2f;
                previous = Mathf.Lerp(previous, sample, 0.23f);
                var breath = Mathf.Pow(Mathf.Max(0f, Wave(t + 0.05f, 1.85f)), 2f);
                return Fade(t, 2.3f) * breath * (sample - previous) * 0.25f;
            });
        }

        public static AudioClip CreateGrowl(string name, float duration, float pitch) => Create(name, duration, t =>
        {
            var time = t + 0.01f * Wave(t, 6f);
            var wave = Wave(time, pitch) + 0.52f * Wave(time, pitch * 2.1f) + 0.23f * Wave(time, pitch * 3.37f);
            return Fade(t, duration) * Mathf.Clamp(wave * 0.63f, -0.68f, 0.68f);
        });

        public static AudioClip CreateImpact() => Create("Падение банки", 0.34f, t =>
            Mathf.Exp(-16f * t) * (0.36f * Wave(t, 560f) + 0.23f * Wave(t, 761f) + 0.14f * Wave(t, 1237f)));

        private static float Fade(float time, float duration) =>
            Mathf.Clamp01(time / 0.08f) * Mathf.Clamp01((duration - time) / 0.22f);

        private static float Wave(float time, float frequency) => Mathf.Sin(2f * Mathf.PI * frequency * time);

        private static AudioClip Create(string name, float seconds, Func<float, float> sample)
        {
            var data = new float[Mathf.RoundToInt(SampleRate * seconds)];
            for (var index = 0; index < data.Length; index++)
                data[index] = sample(index / (float)SampleRate);
            var clip = AudioClip.Create(name, data.Length, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}

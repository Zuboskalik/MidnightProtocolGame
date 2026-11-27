using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace MidnightProtocol.Editor
{
    internal static class AudioCueAssets
    {
        private const int Rate = 24000;
        private const string Root = "Assets/_Project/Audio/";

        internal static void Generate()
        {
            Write("Ambient/FluorescentCrackle", 4f, 116, (t, noise) =>
            {
                var pulse = Mathf.Exp(-82f * ((t + 0.31f) % 0.71f))
                    + 0.45f * Mathf.Exp(-110f * ((t + 0.12f) % 1.21f));
                return (0.034f * Wave(100f, t) + noise * (0.025f + 0.34f * pulse)) * Fade(t, 4f, 0.04f);
            });
            Write("SFX/ScannerBeep", 0.155f, 2, (t, _) =>
                (0.54f * Wave(1760f, t) + 0.16f * Wave(2640f, t)) * Fade(t, 0.155f, 0.015f));
            Write("SFX/MopDirt", 0.48f, 7, (t, noise) =>
                (noise * 0.46f + 0.08f * Wave(430f, t)) * Brush(t, 0.48f));
            Write("SFX/MopBlood", 0.62f, 8, (t, noise) =>
                (noise * 0.30f + 0.30f * Wave(102f + 33f * Wave(8f, t), t) * Wave(23f, t)) * Brush(t, 0.62f));
            Write("SFX/GazeWarning", 1f, 12, (t, _) =>
                (0.31f + 0.14f * Wave(6f, t)) * (Wave(2520f, t) + 0.28f * Wave(3035f, t)));
            Write("SFX/StalkerStep", 0.37f, 9, (t, noise) =>
                Mathf.Exp(-13f * t) * (0.46f * Wave(70f, t) + 0.24f * Wave(113f, t))
                    + noise * 0.26f * Mathf.Exp(-28f * t) * Fade(t, 0.37f, 0.012f));
        }

        private static float Wave(float hz, float time) => Mathf.Sin(2f * Mathf.PI * hz * time);

        private static float Fade(float time, float length, float edge) =>
            Mathf.Clamp01(time / edge) * Mathf.Clamp01((length - time) / edge);

        private static float Brush(float time, float length) =>
            (0.72f + 0.28f * Wave(9f, time)) * Fade(time, length, 0.095f);

        private static void Write(string name, float seconds, int seed, Func<float, float, float> signal)
        {
            var samples = Mathf.RoundToInt(seconds * Rate);
            using var stream = new MemoryStream();
            using var writer = new BinaryWriter(stream);
            writer.Write(new byte[] { 82, 73, 70, 70 });
            writer.Write(36 + samples * 2);
            writer.Write(new byte[] { 87, 65, 86, 69, 102, 109, 116, 32 });
            writer.Write(16);
            writer.Write((short)1);
            writer.Write((short)1);
            writer.Write(Rate);
            writer.Write(Rate * 2);
            writer.Write((short)2);
            writer.Write((short)16);
            writer.Write(new byte[] { 100, 97, 116, 97 });
            writer.Write(samples * 2);

            var random = new System.Random(seed);
            for (var index = 0; index < samples; index++)
            {
                var noise = (float)(2d * random.NextDouble() - 1d);
                var signalLevel = Mathf.Clamp(signal(index / (float)Rate, noise), -1f, 1f);
                writer.Write((short)Mathf.RoundToInt(signalLevel * short.MaxValue));
            }

            var path = Root + name + ".wav";
            var data = stream.ToArray();
            if (File.Exists(path) && File.ReadAllBytes(path).SequenceEqual(data))
                return;

            File.WriteAllBytes(path, data);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
        }
    }
}

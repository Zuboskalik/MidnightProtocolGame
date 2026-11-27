using UnityEngine;

namespace MidnightProtocol
{
    public static class GamePreferences
    {
        public const string NotebookKey = "MidnightProtocol.Notebook.ReadableFont";
        private const string Prefix = "MidnightProtocol.Settings.";

        private static readonly int JitterProperty = Shader.PropertyToID("_PsxJitterAmount");

        public static bool ReadableNotebook
        {
            get => PlayerPrefs.GetInt(NotebookKey) != 0;
            set => PlayerPrefs.SetInt(NotebookKey, value ? 1 : 0);
        }

        public static bool Subtitles
        {
            get => PlayerPrefs.GetInt(Prefix + "Subtitles", 1) != 0;
            set => PlayerPrefs.SetInt(Prefix + "Subtitles", value ? 1 : 0);
        }

        public static float Jitter
        {
            get => PlayerPrefs.GetFloat(Prefix + "Jitter", 0.5f);
            set
            {
                PlayerPrefs.SetFloat(Prefix + "Jitter", Mathf.Clamp01(value));
                Shader.SetGlobalFloat(JitterProperty, Jitter);
            }
        }

        public static float Master
        {
            get => PlayerPrefs.GetFloat(Prefix + "Master", 1f);
            set
            {
                PlayerPrefs.SetFloat(Prefix + "Master", Mathf.Clamp01(value));
                AudioListener.volume = Master;
            }
        }

        public static float Sfx
        {
            get => PlayerPrefs.GetFloat(Prefix + "Sfx", 1f);
            set => PlayerPrefs.SetFloat(Prefix + "Sfx", Mathf.Clamp01(value));
        }

        public static float Ambient
        {
            get => PlayerPrefs.GetFloat(Prefix + "Ambient", 1f);
            set => PlayerPrefs.SetFloat(Prefix + "Ambient", Mathf.Clamp01(value));
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Apply()
        {
            AudioListener.volume = Master;
            Shader.SetGlobalFloat(JitterProperty, Jitter);
        }
    }
}

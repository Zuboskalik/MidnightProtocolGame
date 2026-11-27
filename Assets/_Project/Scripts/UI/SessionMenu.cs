using MidnightProtocol.Events;
using MidnightProtocol.Player;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace MidnightProtocol.UI
{
    public sealed class SessionMenu : MonoBehaviour
    {
        [SerializeField] private bool mainMenu;
        [SerializeField] private FirstPersonController player;
        [SerializeField] private VoidEventChannelSO onShiftClosed;
        [SerializeField] private VoidEventChannelSO onShiftFailed;
        [SerializeField, RequiredReference] private GameObject overlay;
        [SerializeField, RequiredReference] private GameObject actions;
        [SerializeField, RequiredReference] private GameObject settings;
        [SerializeField, RequiredReference] private EventSystem input;
        [SerializeField, RequiredReference] private Button primary;
        [SerializeField, RequiredReference] private Button settingsButton;
        [SerializeField, RequiredReference] private Button exit;
        [SerializeField, RequiredReference] private Button back;
        [SerializeField, RequiredReference] private Button notebookFont;
        [SerializeField, RequiredReference] private Button subtitles;
        [SerializeField, RequiredReference] private Text fontValue;
        [SerializeField, RequiredReference] private Text subtitlesValue;
        [SerializeField, RequiredReference] private Slider jitter;
        [SerializeField, RequiredReference] private Slider master;
        [SerializeField, RequiredReference] private Slider sfx;
        [SerializeField, RequiredReference] private Slider ambient;
        [SerializeField] private AudioMixer audioMixer;

        private const string StorePath = "Assets/_Project/Scenes/Store_Shift01.unity";
        private const string MenuPath = "Assets/_Project/Scenes/MainMenu.unity";
        private bool paused;
        private bool finished;
        private bool changingScene;
        private float previousTimeScale;
        private bool previousAudioPause;

        private void Awake()
        {
            primary.onClick.AddListener(PrimaryAction);
            settingsButton.onClick.AddListener(ShowSettings);
            exit.onClick.AddListener(Exit);
            back.onClick.AddListener(ShowActions);
            notebookFont.onClick.AddListener(ToggleNotebookFont);
            subtitles.onClick.AddListener(ToggleSubtitles);
            jitter.onValueChanged.AddListener(value => GamePreferences.Jitter = value);
            master.onValueChanged.AddListener(value =>
            {
                GamePreferences.Master = value;
                SetGain("MasterVolume", GamePreferences.Master);
            });
            sfx.onValueChanged.AddListener(value =>
            {
                GamePreferences.Sfx = value;
                SetGain("SFXVolume", GamePreferences.Sfx);
            });
            ambient.onValueChanged.AddListener(value =>
            {
                GamePreferences.Ambient = value;
                SetGain("AmbientVolume", GamePreferences.Ambient);
            });
            overlay.SetActive(mainMenu);
            input.gameObject.SetActive(mainMenu);
            if (mainMenu)
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }
        }

        private void Start()
        {
            SetGain("MasterVolume", GamePreferences.Master);
            SetGain("SFXVolume", GamePreferences.Sfx);
            SetGain("AmbientVolume", GamePreferences.Ambient);
        }

        private void SetGain(string parameter, float linear)
        {
            if (audioMixer != null)
                audioMixer.SetFloat(parameter, 20f * Mathf.Log10(Mathf.Max(0.0001f, linear)));
        }

        private void OnEnable()
        {
            if (onShiftClosed != null)
                onShiftClosed.Raised += EndShift;
            if (onShiftFailed != null)
                onShiftFailed.Raised += EndShift;
        }

        private void OnDisable()
        {
            if (onShiftClosed != null)
                onShiftClosed.Raised -= EndShift;
            if (onShiftFailed != null)
                onShiftFailed.Raised -= EndShift;
            RestoreTime();
        }

        private void Update()
        {
            if (finished || changingScene || Keyboard.current?.escapeKey.wasPressedThisFrame != true)
                return;

            if (settings.activeSelf)
                ShowActions();
            else if (!mainMenu)
            {
                if (paused)
                    Resume();
                else
                    Pause();
            }
        }

        private void Pause()
        {
            previousTimeScale = Time.timeScale;
            previousAudioPause = AudioListener.pause;
            Time.timeScale = 0f;
            AudioListener.pause = true;
            paused = true;
            player.GetComponent<PlayerInteractor>().enabled = false;
            player.enabled = false;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            overlay.SetActive(true);
            input.gameObject.SetActive(true);
            ShowActions();
        }

        private void Resume()
        {
            RestoreTime();
            overlay.SetActive(false);
            input.gameObject.SetActive(false);
            player.enabled = true;
            player.GetComponent<PlayerInteractor>().enabled = true;
        }

        private void RestoreTime()
        {
            if (!paused)
                return;
            paused = false;
            Time.timeScale = previousTimeScale;
            AudioListener.pause = previousAudioPause;
        }

        private void EndShift()
        {
            finished = true;
            RestoreTime();
            overlay.SetActive(false);
            input.gameObject.SetActive(false);
        }

        private void PrimaryAction()
        {
            if (mainMenu)
                Load(StorePath);
            else
                Resume();
        }

        private void Exit()
        {
            if (!mainMenu)
            {
                RestoreTime();
                Load(MenuPath);
                return;
            }

#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        private void Load(string path)
        {
            if (changingScene)
                return;
            changingScene = true;
            PlayerPrefs.Save();
            SceneManager.LoadSceneAsync(path, LoadSceneMode.Single);
        }

        private void ShowActions()
        {
            PlayerPrefs.Save();
            settings.SetActive(false);
            actions.SetActive(true);
            input.SetSelectedGameObject(primary.gameObject);
        }

        private void ShowSettings()
        {
            RefreshToggles();
            jitter.SetValueWithoutNotify(GamePreferences.Jitter);
            master.SetValueWithoutNotify(GamePreferences.Master);
            sfx.SetValueWithoutNotify(GamePreferences.Sfx);
            ambient.SetValueWithoutNotify(GamePreferences.Ambient);
            actions.SetActive(false);
            settings.SetActive(true);
            input.SetSelectedGameObject(notebookFont.gameObject);
        }

        private void ToggleNotebookFont()
        {
            GamePreferences.ReadableNotebook = !GamePreferences.ReadableNotebook;
            RefreshToggles();
        }

        private void ToggleSubtitles()
        {
            GamePreferences.Subtitles = !GamePreferences.Subtitles;
            RefreshToggles();
        }

        private void RefreshToggles()
        {
            fontValue.text = GamePreferences.ReadableNotebook ? "Печатный" : "Рукописный";
            subtitlesValue.text = GamePreferences.Subtitles ? "Вкл" : "Выкл";
        }
    }
}

using MidnightProtocol.Events;
using MidnightProtocol.Player;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace MidnightProtocol.Escalation
{
    public sealed class ShiftFailureScreen : MonoBehaviour
    {
        [SerializeField, RequiredReference] private VoidEventChannelSO onShiftFailed;
        [SerializeField] private VoidEventChannelSO onShiftClosed;
        [SerializeField, RequiredReference] private FirstPersonController player;
        [SerializeField, RequiredReference] private GameObject panel;
        [SerializeField, RequiredReference] private Button restart;
        [SerializeField, RequiredReference] private GameObject eventSystem;
        [SerializeField, RequiredReference] private CanvasGroup flash;
        [SerializeField] private Text title;
        [SerializeField] private Text completionSummary;

        private const float AttackDuration = 0.38f;
        private float failedAt;
        private bool failing;
        private bool restarting;

        private void OnEnable()
        {
            onShiftFailed.Raised += BeginFailure;
            if (onShiftClosed != null)
                onShiftClosed.Raised += BeginCompletion;
            restart.onClick.AddListener(Restart);
        }

        private void OnDisable()
        {
            onShiftFailed.Raised -= BeginFailure;
            if (onShiftClosed != null)
                onShiftClosed.Raised -= BeginCompletion;
            restart.onClick.RemoveListener(Restart);
        }

        private void BeginFailure()
        {
            if (BeginEnding())
                flash.gameObject.SetActive(true);
        }

        public void SetCompletionSummary(float seconds, int violations)
        {
            var elapsed = System.TimeSpan.FromSeconds(seconds);
            completionSummary.text = $"Время смены   {(int)elapsed.TotalMinutes:00}:{elapsed.Seconds:00}\nНарушения   {violations}";
        }

        private void BeginCompletion()
        {
            if (!BeginEnding())
                return;
            title.text = "Смена завершена";
            completionSummary.gameObject.SetActive(true);
            ShowPanel();
        }

        private bool BeginEnding()
        {
            if (failing)
                return false;

            failing = true;
            failedAt = Time.unscaledTime;
            player.GetComponent<NotebookController>().enabled = false;
            player.GetComponent<PlayerInteractor>().enabled = false;
            player.enabled = false;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            return true;
        }

        private void Update()
        {
            if (!failing)
                return;

            var elapsed = Time.unscaledTime - failedAt;
            if (!panel.activeSelf)
            {
                flash.alpha = Mathf.Clamp01(elapsed / AttackDuration);
                if (elapsed < AttackDuration)
                    return;

                ShowPanel();
            }

            if (Keyboard.current?.enterKey.wasPressedThisFrame == true)
                Restart();
        }

        private void ShowPanel()
        {
            flash.gameObject.SetActive(false);
            panel.SetActive(true);
            eventSystem.SetActive(true);
        }

        private void Restart()
        {
            if (restarting)
                return;
            restarting = true;
            SceneManager.LoadSceneAsync(gameObject.scene.path, LoadSceneMode.Single);
        }
    }
}

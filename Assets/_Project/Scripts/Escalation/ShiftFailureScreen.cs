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
        [SerializeField, RequiredReference] private FirstPersonController player;
        [SerializeField, RequiredReference] private GameObject panel;
        [SerializeField, RequiredReference] private Button restart;
        [SerializeField, RequiredReference] private GameObject eventSystem;
        [SerializeField, RequiredReference] private CanvasGroup flash;

        private const float AttackDuration = 0.38f;
        private float failedAt;
        private bool failing;
        private bool restarting;

        private void OnEnable()
        {
            onShiftFailed.Raised += BeginFailure;
            restart.onClick.AddListener(Restart);
        }

        private void OnDisable()
        {
            onShiftFailed.Raised -= BeginFailure;
            restart.onClick.RemoveListener(Restart);
        }

        private void BeginFailure()
        {
            if (failing)
                return;

            failing = true;
            failedAt = Time.unscaledTime;
            player.GetComponent<NotebookController>().enabled = false;
            player.GetComponent<PlayerInteractor>().enabled = false;
            player.enabled = false;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            flash.gameObject.SetActive(true);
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

                flash.gameObject.SetActive(false);
                panel.SetActive(true);
                eventSystem.SetActive(true);
            }

            if (Keyboard.current?.enterKey.wasPressedThisFrame == true)
                Restart();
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

using UnityEngine;
using UnityEngine.InputSystem;

namespace MidnightProtocol.Player
{
    [RequireComponent(typeof(CharacterController))]
    public sealed class FirstPersonController : MonoBehaviour
    {
        [SerializeField, RequiredReference] private InputActionAsset inputActions;
        [SerializeField, RequiredReference] private Transform view;
        [SerializeField, Min(0f)] private float walkSpeed = 3.4f;
        [SerializeField, Min(1f)] private float sprintMultiplier = 1.5f;
        [SerializeField, Min(0f)] private float mouseSensitivity = 0.12f;
        [SerializeField, Min(0f)] private float stickLookSpeed = 140f;

        private CharacterController character;
        private InputActionMap actions;
        private InputAction move;
        private InputAction look;
        private InputAction sprint;
        private float pitch;
        private float verticalSpeed;
        private CursorLockMode previousLock;
        private bool previousCursorVisibility;

        public bool IsNotebookOpen { get; private set; }
        public float MovementSpeed => walkSpeed * (IsNotebookOpen ? 0.5f : sprint.IsPressed() ? sprintMultiplier : 1f);

        public void SetNotebookOpen(bool isOpen) => IsNotebookOpen = isOpen;

        private void Awake()
        {
            character = GetComponent<CharacterController>();
            actions = inputActions.FindActionMap("Player", throwIfNotFound: true).Clone();
            move = FindAction("Move");
            look = FindAction("Look");
            sprint = FindAction("Sprint");
        }

        private void OnEnable()
        {
            actions.Enable();
            previousLock = Cursor.lockState;
            previousCursorVisibility = Cursor.visible;
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }

        private void OnDisable()
        {
            actions.Disable();
            Cursor.lockState = previousLock;
            Cursor.visible = previousCursorVisibility;
        }

        private void OnDestroy() => actions?.Dispose();

        internal InputAction FindAction(string name) => actions.FindAction(name, throwIfNotFound: true);

        private void Update()
        {
            var delta = look.ReadValue<Vector2>();
            delta *= look.activeControl?.device is Pointer ? mouseSensitivity : stickLookSpeed * Time.deltaTime;
            transform.Rotate(0f, delta.x, 0f);
            pitch = Mathf.Clamp(pitch - delta.y, -85f, 85f);
            view.localRotation = Quaternion.Euler(pitch, 0f, 0f);

            var input = Vector2.ClampMagnitude(move.ReadValue<Vector2>(), 1f);
            var horizontal = (transform.right * input.x + transform.forward * input.y) * MovementSpeed;
            verticalSpeed = character.isGrounded && verticalSpeed < 0f
                ? -2f
                : verticalSpeed + Physics.gravity.y * Time.deltaTime;
            character.Move((horizontal + Vector3.up * verticalSpeed) * Time.deltaTime);
        }
    }
}

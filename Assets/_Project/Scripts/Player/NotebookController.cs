using UnityEngine;
using UnityEngine.InputSystem;

namespace MidnightProtocol.Player
{
    [DefaultExecutionOrder(-5)]
    [RequireComponent(typeof(FirstPersonController))]
    public sealed class NotebookController : MonoBehaviour
    {
        public const string ReadableFontPreference = "MidnightProtocol.Notebook.ReadableFont";
        public static readonly Rect OpenViewport = new(0.11f, 0.035f, 0.78f, 0.76f);

        [SerializeField, RequiredReference] private Camera view;
        [SerializeField, RequiredReference] private Transform leftHand;
        [SerializeField] private Vector2 modelSize;
        [SerializeField, Min(0.01f)] private float liftDuration = 0.28f;

        private static readonly Vector2 LoweredOffset = new(-0.15f, -0.84f);
        private const float ModelDepth = 0.15f;

        private FirstPersonController movement;
        private InputAction notebookAction;
        private InputAction settingsAction;
        private InputAction changeFontAction;
        private float lift;

        public bool IsOpen { get; private set; }
        public bool SettingsOpen { get; private set; }
        public bool ReadableFont { get; private set; }
        public float Lift => lift;
        public Vector2 ViewportOffset => LoweredOffset * (1f - Mathf.SmoothStep(0f, 1f, lift));

        private void Awake()
        {
            movement = GetComponent<FirstPersonController>();
            ReadableFont = PlayerPrefs.GetInt(ReadableFontPreference) != 0;
        }

        private void Start()
        {
            notebookAction = movement.FindAction("Notebook");
            settingsAction = movement.FindAction("NotebookSettings");
            changeFontAction = movement.FindAction("NotebookFont");
        }

        private void Update()
        {
            if (notebookAction.WasPressedThisFrame())
                IsOpen = !IsOpen;
            if (settingsAction.WasPressedThisFrame())
                SettingsOpen = !SettingsOpen;
            if (SettingsOpen && changeFontAction.WasPressedThisFrame())
                ChangeFont();

            lift = Mathf.MoveTowards(lift, IsOpen ? 1f : 0f, Time.unscaledDeltaTime / liftDuration);
            movement.SetNotebookOpen(IsOpen || lift > 0f);
        }

        private void LateUpdate()
        {
            leftHand.gameObject.SetActive(lift > 0f);
            if (lift <= 0f)
                return;

            var center = OpenViewport.center + ViewportOffset;
            leftHand.position = view.ViewportToWorldPoint(new Vector3(center.x, center.y, ModelDepth));
            var bottom = view.ViewportToWorldPoint(new Vector3(0f, 0f, ModelDepth));
            var top = view.ViewportToWorldPoint(new Vector3(0f, OpenViewport.height, ModelDepth));
            var right = view.ViewportToWorldPoint(new Vector3(OpenViewport.width, 0f, ModelDepth));
            leftHand.localScale = new Vector3(
                Vector3.Distance(bottom, right) / modelSize.x,
                Vector3.Distance(bottom, top) / modelSize.y, 0.20f);
        }

        private void ChangeFont()
        {
            ReadableFont = !ReadableFont;
            PlayerPrefs.SetInt(ReadableFontPreference, ReadableFont ? 1 : 0);
            PlayerPrefs.Save();
        }

        private void OnDisable()
        {
            IsOpen = false;
            SettingsOpen = false;
            lift = 0f;
            movement.SetNotebookOpen(false);
            leftHand.gameObject.SetActive(false);
        }
    }
}

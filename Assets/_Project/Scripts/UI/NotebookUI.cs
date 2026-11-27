using System.Text;
using MidnightProtocol.Player;
using MidnightProtocol.Rules;
using UnityEngine;
using UnityEngine.UI;

namespace MidnightProtocol.UI
{
    public sealed class NotebookUI : MonoBehaviour
    {
        [SerializeField, RequiredReference] private NotebookController controller;
        [SerializeField, RequiredReference] private ShiftConfigSO shift;
        [SerializeField, RequiredReference] private RectTransform spread;
        [SerializeField, RequiredReference] private Text heading;
        [SerializeField, RequiredReference] private Text leftRules;
        [SerializeField, RequiredReference] private Text rightRules;
        [SerializeField, RequiredReference] private Text closing;
        [SerializeField, RequiredReference] private Text settings;
        [SerializeField, RequiredReference] private Font handwrittenFont;
        [SerializeField, RequiredReference] private Font readableFont;

        private static readonly Color HandwrittenInk = new(0.22f, 0.16f, 0.14f);
        private static readonly Color ReadableInk = new(0.08f, 0.07f, 0.055f);
        private bool renderedReadable;

        private void Start() => RefreshText();

        public void SetShift(ShiftConfigSO config)
        {
            shift = config;
            RefreshText();
        }

        private void LateUpdate()
        {
            spread.gameObject.SetActive(controller.Lift > 0f);
            var bounds = NotebookController.OpenViewport;
            var offset = controller.ViewportOffset;
            spread.anchorMin = bounds.min + offset;
            spread.anchorMax = bounds.max + offset;
            settings.transform.parent.gameObject.SetActive(controller.SettingsOpen);

            if (renderedReadable != controller.ReadableFont)
                RefreshText();
        }

        private void RefreshText()
        {
            renderedReadable = controller.ReadableFont;
            var font = renderedReadable ? readableFont : handwrittenFont;
            var ink = renderedReadable ? ReadableInk : HandwrittenInk;
            SetTypography(heading, font, ink, renderedReadable ? 46 : 60);
            SetTypography(leftRules, font, ink, renderedReadable ? 32 : 42);
            SetTypography(rightRules, font, ink, renderedReadable ? 32 : 42);
            SetTypography(closing, font, ink, renderedReadable ? 30 : 38);

            var left = new StringBuilder();
            var right = new StringBuilder();
            var leftCount = (shift.Rules.Count + 1) / 2;
            for (var index = 0; index < shift.Rules.Count; index++)
            {
                var rule = shift.Rules[index];
                var page = index < leftCount ? left : right;
                if (page.Length > 0)
                    page.Append("\n\n");
                page.Append(rule.RuleId).Append("   ")
                    .Append(renderedReadable ? rule.AccessibleText : rule.HandwrittenText);
            }
            leftRules.text = left.ToString();
            rightRules.text = right.ToString();

            var checklist = new StringBuilder("Закрытие смены");
            for (var index = 0; index < shift.ClosingChecklist.Count; index++)
                checklist.Append('\n').Append(index + 1).Append(". ").Append(shift.ClosingChecklist[index]);
            closing.text = checklist.ToString();

            var mode = renderedReadable ? "Печатный (читаемый)" : "Рукописный (атмосферный)";
            settings.text = $"Шрифт блокнота   /   {mode}\nEnter - сменить   ·   Esc - закрыть";
        }

        private static void SetTypography(Text text, Font font, Color color, int size)
        {
            text.font = font;
            text.color = color;
            text.fontSize = size;
        }
    }
}

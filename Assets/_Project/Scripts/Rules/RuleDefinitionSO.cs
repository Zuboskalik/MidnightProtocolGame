using UnityEngine;

namespace MidnightProtocol.Rules
{
    public enum RuleValidatorType
    {
        NoTurnAtRegister,
        NoEyeContactBlackCoat,
        StorageScreamLightOff,
        BloodRedMopOnly,
        MeatOnlyWhenEmpty
    }

    public sealed class RuleDefinitionSO : ScriptableObject
    {
        [SerializeField] private string ruleId;
        [SerializeField, TextArea] private string handwrittenText;
        [SerializeField, TextArea] private string accessibleText;
        [SerializeField] private Sprite marginIcon;
        [SerializeField, Min(1)] private int severityDelta = 1;
        [SerializeField] private RuleValidatorType validatorType;

        public string RuleId => ruleId;
        public string HandwrittenText => handwrittenText;
        public string AccessibleText => accessibleText;
        public Sprite MarginIcon => marginIcon;
        public int SeverityDelta => severityDelta;
        public RuleValidatorType ValidatorType => validatorType;
    }
}

using System.Collections.Generic;
using UnityEngine;

namespace MidnightProtocol.Rules
{
    public sealed class ShiftConfigSO : ScriptableObject
    {
        [SerializeField] private RuleDefinitionSO[] rules;
        [SerializeField, Min(0)] private int requiredServedCustomers;
        [SerializeField, Min(0)] private int requiredStockedItems;
        [SerializeField, Min(0)] private int requiredStockedMeat;
        [SerializeField, Min(0)] private int storageScreamCount;
        [SerializeField] private string[] closingChecklist;

        public IReadOnlyList<RuleDefinitionSO> Rules => rules;
        public int RequiredServedCustomers => requiredServedCustomers;
        public int RequiredStockedItems => requiredStockedItems;
        public int RequiredStockedMeat => requiredStockedMeat;
        public int StorageScreamCount => storageScreamCount;
        public IReadOnlyList<string> ClosingChecklist => closingChecklist;
    }
}

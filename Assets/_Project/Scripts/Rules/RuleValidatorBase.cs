using System;
using MidnightProtocol.Events;
using UnityEngine;

namespace MidnightProtocol.Rules
{
    public abstract class RuleValidatorBase : MonoBehaviour
    {
        private RuleDefinitionSO definition;
        private RuleViolatedEventChannelSO violations;
        private bool enabledForShift;
        private bool listening;

        public void Initialize(RuleDefinitionSO config, RuleViolatedEventChannelSO violationChannel)
        {
            if (config == null)
                throw new ArgumentNullException(nameof(config));
            if (violationChannel == null)
                throw new ArgumentNullException(nameof(violationChannel));

            DisableRule();
            definition = config;
            violations = violationChannel;
        }

        public void EnableRule()
        {
            if (definition == null)
                throw new InvalidOperationException("Сначала настройте валидатор правила.");

            enabledForShift = true;
            OnEnable();
        }

        public void DisableRule()
        {
            enabledForShift = false;
            OnDisable();
        }

        public void TickRule(float dt)
        {
            if (listening && dt > 0f)
                OnTick(dt);
        }

        private void LateUpdate() => TickRule(Time.deltaTime);

        protected void OnEnable()
        {
            if (!enabledForShift || listening || !isActiveAndEnabled)
                return;

            Subscribe();
            listening = true;
        }

        protected void OnDisable()
        {
            if (!listening)
                return;

            listening = false;
            Unsubscribe();
        }

        protected virtual void Subscribe() { }
        protected virtual void Unsubscribe() { }
        protected virtual void OnTick(float dt) { }

        protected void Violate(Vector3 position) =>
            violations.Raise(new RuleViolationPayload(definition.RuleId, definition.SeverityDelta, position));
    }
}

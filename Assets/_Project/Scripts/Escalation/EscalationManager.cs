using MidnightProtocol.AI;
using MidnightProtocol.Events;
using MidnightProtocol.Store;
using UnityEngine;

namespace MidnightProtocol.Escalation
{
    public sealed class EscalationManager : MonoBehaviour
    {
        private const float EscapeWindow = 4.5f;
        private const float KnockDuration = 3f;

        [SerializeField, RequiredReference] private RuleViolatedEventChannelSO onRuleViolated;
        [SerializeField, RequiredReference] private EscalationChangedEventChannelSO onEscalationChanged;
        [SerializeField, RequiredReference] private VoidEventChannelSO onShiftFailed;
        [SerializeField, RequiredReference] private StalkerEntity stalker;
        [SerializeField, RequiredReference] private AnomalyEffects effects;
        [SerializeField, RequiredReference] private Transform player;
        [SerializeField, RequiredReference] private BoxCollider storageVolume;
        [SerializeField, RequiredReference] private DoorController storageDoor;
        [SerializeField, RequiredReference] private LightSwitch storageLight;
        [SerializeField, RequiredReference] private Transform knockPoint;

        private readonly EscalationProgress progress = new();
        private float huntStarted;
        private float escapedAt;
        private bool escaping;
        private bool ended;

        public int Level => progress.Level;
        public bool EscapeUsed => progress.EscapeUsed;
        public bool IsFailed => progress.IsFailed;

        private void OnEnable() => onRuleViolated.Raised += OnViolation;
        private void OnDisable() => onRuleViolated.Raised -= OnViolation;

        private void OnViolation(RuleViolationPayload violation)
        {
            if (ended || !progress.ApplyPenalty(violation.SeverityDelta))
                return;

            if (Level == 3 && EscapeUsed)
            {
                onEscalationChanged.Raise(Level);
                FailShift();
                return;
            }

            effects.ApplyLevel(Level);
            if (Level == 2)
                stalker.ShowSilhouette(player);
            else if (Level == 3)
            {
                huntStarted = Time.time;
                stalker.StartHunt(player);
            }

            onEscalationChanged.Raise(Level);
        }

        private void Update()
        {
            if (ended || Level != 3 || IsFailed)
                return;

            if (escaping)
            {
                if (Time.time - escapedAt < KnockDuration)
                    return;

                escaping = false;
                stalker.Hide();
                progress.CompleteEscape();
                effects.ApplyLevel(Level, recovered: true);
                onEscalationChanged.Raise(Level);
                return;
            }

            var feet = storageVolume.transform.InverseTransformPoint(player.position) - storageVolume.center;
            var half = storageVolume.size * 0.5f;
            var inside = Mathf.Abs(feet.x) <= half.x && Mathf.Abs(feet.y) <= half.y && Mathf.Abs(feet.z) <= half.z;
            if (Time.time - huntStarted <= EscapeWindow && inside && !storageDoor.IsOpen && !storageLight.IsOn &&
                progress.TrySecureEscape())
            {
                escaping = true;
                escapedAt = Time.time;
                stalker.WaitAtDoor(knockPoint);
                effects.KnockOnStorage();
            }
            else if (stalker.HasReachedPlayer())
                FailShift();
        }

        public void EndShift()
        {
            ended = true;
            stalker.Hide();
            effects.EndShift();
        }

        private void FailShift()
        {
            if (!progress.Fail())
                return;

            stalker.Hide();
            effects.PlayAttack();
            onShiftFailed.Raise();
        }
    }
}

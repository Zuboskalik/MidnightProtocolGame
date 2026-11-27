using System;
using MidnightProtocol.AI;
using MidnightProtocol.Events;
using MidnightProtocol.Player;
using MidnightProtocol.Store;
using UnityEngine;

namespace MidnightProtocol.Rules
{
    public sealed class ShiftRuleRunner : MonoBehaviour
    {
        [SerializeField, RequiredReference] private ShiftConfigSO shift;
        [SerializeField, RequiredReference] private PlayerInteractor player;
        [SerializeField, RequiredReference] private CheckoutCounter checkout;
        [SerializeField, RequiredReference] private CustomerSpawner customers;
        [SerializeField, RequiredReference] private LightSwitch storageLight;
        [SerializeField, RequiredReference] private VoidEventChannelSO onStorageScreamStarted;
        [SerializeField, RequiredReference] private RoomLightEventChannelSO onRoomLightToggled;
        [SerializeField, RequiredReference] private SpillCleanEventChannelSO onSpillCleanAttempt;
        [SerializeField, RequiredReference] private ShelfStockedEventChannelSO onShelfStocked;
        [SerializeField, RequiredReference] private RuleViolatedEventChannelSO onRuleViolated;
        [SerializeField] private AudioSource gazeWarning;
        [SerializeField] private SubtitleEventChannelSO subtitles;

        private void Start()
        {
            foreach (var definition in shift.Rules)
            {
                var rule = CreateRule(definition.ValidatorType);
                rule.Initialize(definition, onRuleViolated);
                rule.EnableRule();
            }
        }

        public void StopRules()
        {
            foreach (var rule in GetComponents<RuleValidatorBase>())
                rule.DisableRule();
        }

        private RuleValidatorBase CreateRule(RuleValidatorType type)
        {
            switch (type)
            {
                case RuleValidatorType.NoTurnAtRegister:
                    var turn = gameObject.AddComponent<R01_NoTurnAtRegisterValidator>();
                    turn.Configure(player, checkout);
                    return turn;
                case RuleValidatorType.NoEyeContactBlackCoat:
                    var gaze = gameObject.AddComponent<R02_NoEyeContactBlackCoatValidator>();
                    gaze.Configure(player.View, () => customers.ActiveCustomer);
                    if (gazeWarning != null)
                        gaze.WarningChanged += UpdateGazeWarning;
                    return gaze;
                case RuleValidatorType.StorageScreamLightOff:
                    var scream = gameObject.AddComponent<R03_StorageScreamLightValidator>();
                    scream.Configure(storageLight, onStorageScreamStarted, onRoomLightToggled);
                    return scream;
                case RuleValidatorType.BloodRedMopOnly:
                    var mop = gameObject.AddComponent<R04_BloodRedMopValidator>();
                    mop.Configure(onSpillCleanAttempt);
                    return mop;
                case RuleValidatorType.MeatOnlyWhenEmpty:
                    var meat = gameObject.AddComponent<R05_MeatEmptyStoreValidator>();
                    meat.Configure(onShelfStocked);
                    return meat;
                default:
                    throw new ArgumentOutOfRangeException(nameof(type));
            }
        }

        private void UpdateGazeWarning(float intensity)
        {
            if (intensity <= 0f)
            {
                gazeWarning.Stop();
                return;
            }

            gazeWarning.volume = Mathf.Lerp(0.04f, 0.60f, intensity);
            if (!gazeWarning.isPlaying)
            {
                gazeWarning.Play();
                subtitles?.Raise(new SubtitlePayload("[Пронзительный звон]", 1.5f));
            }
        }
    }
}

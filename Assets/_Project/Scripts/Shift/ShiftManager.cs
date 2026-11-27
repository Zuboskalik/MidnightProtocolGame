using MidnightProtocol.AI;
using MidnightProtocol.Escalation;
using MidnightProtocol.Events;
using MidnightProtocol.Rules;
using MidnightProtocol.Store;
using MidnightProtocol.UI;
using UnityEngine;
using UnityEngine.UI;

namespace MidnightProtocol.Shift
{
    public enum ShiftPhase { Work, CloseRegister, TurnOffLights, LockEntrance, Complete, Failed }

    public sealed class ShiftManager : MonoBehaviour
    {
        [SerializeField, RequiredReference] private ShiftConfigSO config;
        [SerializeField, RequiredReference] private CheckoutCounter checkout;
        [SerializeField, RequiredReference] private CustomerSpawner customers;
        [SerializeField, RequiredReference] private DoorController entrance;
        [SerializeField, RequiredReference] private DoorLock entranceLock;
        [SerializeField, RequiredReference] private DoorController storageDoor;
        [SerializeField, RequiredReference] private LightSwitch storageLight;
        [SerializeField, RequiredReference] private AudioSource screamAudio;
        [SerializeField, RequiredReference] private NotebookUI notebook;
        [SerializeField, RequiredReference] private Text clock;
        [SerializeField, RequiredReference] private ShiftFailureScreen result;
        [SerializeField, RequiredReference] private EscalationManager escalation;
        [SerializeField, RequiredReference] private ShiftRuleRunner rules;
        [SerializeField, RequiredReference] private ShelfStockedEventChannelSO onShelfStocked;
        [SerializeField, RequiredReference] private RoomLightEventChannelSO onRoomLightToggled;
        [SerializeField, RequiredReference] private RuleViolatedEventChannelSO onRuleViolated;
        [SerializeField, RequiredReference] private EscalationChangedEventChannelSO onEscalationChanged;
        [SerializeField, RequiredReference] private VoidEventChannelSO onStorageScreamStarted;
        [SerializeField, RequiredReference] private VoidEventChannelSO onShiftClosed;
        [SerializeField, RequiredReference] private VoidEventChannelSO onShiftFailed;
        [SerializeField, RequiredReference] private SubtitleEventChannelSO onSubtitleRequested;
        [SerializeField] private SpillSpot[] spills;
        [SerializeField] private float[] spillTimes = { 0f, 22f, 48f, 73f };
        [SerializeField] private float[] screamTimes = { 28f, 62f };
        [SerializeField, Min(1f)] private float clockLength = 240f;

        private int nextSpill;
        private int clockMinute = -1;
        private AudioClip scream;
        private float screamVolume;

        public ShiftPhase Phase { get; private set; }
        public int StockedItems { get; private set; }
        public int StockedMeat { get; private set; }
        public int Violations { get; private set; }
        public int ScreamsStarted { get; private set; }
        public float Elapsed { get; private set; }

        private void Awake()
        {
            foreach (var spill in spills)
                spill.gameObject.SetActive(false);
            scream = StorageScreamAudio.Create();
            screamVolume = screamAudio.volume;
            SetClock(23 * 60);
        }

        private void OnEnable()
        {
            entranceLock.SetLockCondition(CanLockEntrance);
            checkout.ServiceCompleted += CheckQuotas;
            entrance.LockChanged += OnLockChanged;
            onShelfStocked.Raised += OnStocked;
            onRoomLightToggled.Raised += OnLightChanged;
            onRuleViolated.Raised += OnViolation;
            onEscalationChanged.Raised += OnEscalationChanged;
            onShiftFailed.Raised += OnFailed;
        }

        private void OnDisable()
        {
            entranceLock.SetLockCondition(null);
            checkout.ServiceCompleted -= CheckQuotas;
            entrance.LockChanged -= OnLockChanged;
            onShelfStocked.Raised -= OnStocked;
            onRoomLightToggled.Raised -= OnLightChanged;
            onRuleViolated.Raised -= OnViolation;
            onEscalationChanged.Raised -= OnEscalationChanged;
            onShiftFailed.Raised -= OnFailed;
        }

        private void Start()
        {
            notebook.SetShift(config);
            AdvanceSchedule();
        }

        private void Update()
        {
            if (Phase is ShiftPhase.Complete or ShiftPhase.Failed)
                return;

            Elapsed += Time.deltaTime;
            AdvanceSchedule();
            if (screamAudio.isPlaying)
                UpdateScreamVolume();
            if (Phase == ShiftPhase.Work)
                SetClock(23 * 60 + Mathf.Min(359, Mathf.FloorToInt(Elapsed / clockLength * 360f)));
            else if (customers.ActiveCustomer == null && entrance.IsOpen)
                entrance.TrySetOpen(false);
        }

        public bool TryCloseRegister()
        {
            if (Phase != ShiftPhase.CloseRegister)
                return false;

            checkout.Close();
            Phase = ShiftPhase.TurnOffLights;
            notebook.SetClosingStep(1);
            return true;
        }

        private bool CanLockEntrance() => Phase == ShiftPhase.Work ||
            (Phase == ShiftPhase.LockEntrance && customers.ActiveCustomer == null);

        private void CheckQuotas()
        {
            if (Phase != ShiftPhase.Work || checkout.ServedCustomers < config.RequiredServedCustomers ||
                StockedItems < config.RequiredStockedItems || StockedMeat < config.RequiredStockedMeat)
                return;

            Phase = ShiftPhase.CloseRegister;
            customers.StopAdmission();
            SetClock(5 * 60);
            notebook.SetClosingStep(0);
        }

        private void OnStocked(ShelfStockPayload item)
        {
            if (Phase != ShiftPhase.Work)
                return;

            StockedItems++;
            if (item.ItemType == ItemType.MeatTray)
                StockedMeat++;
            CheckQuotas();
        }

        private void OnLightChanged(RoomLightPayload light)
        {
            if (light.RoomId == RoomId.Storage && !light.IsOn)
                screamAudio.Stop();

            if (light.RoomId != RoomId.SalesFloor)
                return;
            if (Phase == ShiftPhase.TurnOffLights && !light.IsOn)
            {
                Phase = ShiftPhase.LockEntrance;
                notebook.SetClosingStep(2);
            }
            else if (Phase == ShiftPhase.LockEntrance && light.IsOn)
            {
                Phase = ShiftPhase.TurnOffLights;
                notebook.SetClosingStep(1);
            }
        }

        private void OnLockChanged(bool isLocked)
        {
            if (!isLocked || Phase != ShiftPhase.LockEntrance || customers.ActiveCustomer != null)
                return;

            Phase = ShiftPhase.Complete;
            notebook.SetClosingStep(3);
            screamAudio.Stop();
            rules.StopRules();
            escalation.EndShift();
            result.SetCompletionSummary(Elapsed, Violations);
            onShiftClosed.Raise();
        }

        private void OnViolation(RuleViolationPayload violation)
        {
            if (Phase is not (ShiftPhase.Complete or ShiftPhase.Failed))
                Violations++;
        }

        private void OnFailed()
        {
            if (Phase == ShiftPhase.Complete)
                return;
            Phase = ShiftPhase.Failed;
            screamAudio.Stop();
            rules.StopRules();
        }

        private void OnEscalationChanged(int level)
        {
            if (level == 3 && !escalation.EscapeUsed)
                onSubtitleRequested.Raise(new SubtitlePayload("[Шаги в проходе]", 2.5f));
        }

        private void AdvanceSchedule()
        {
            while (nextSpill < spills.Length && Elapsed >= spillTimes[nextSpill])
                spills[nextSpill++].gameObject.SetActive(true);

            if (ScreamsStarted >= config.StorageScreamCount || ScreamsStarted >= screamTimes.Length ||
                Elapsed < screamTimes[ScreamsStarted])
                return;

            ScreamsStarted++;
            onStorageScreamStarted.Raise();
            if (!storageLight.IsOn)
                return;
            UpdateScreamVolume();
            screamAudio.PlayOneShot(scream, GamePreferences.Sfx);
            var message = storageDoor.IsOpen ? "[Крики в кладовой]" : "[Приглушённые крики из кладовой]";
            onSubtitleRequested.Raise(new SubtitlePayload(message, 3.5f));
        }

        private void UpdateScreamVolume() =>
            screamAudio.volume = screamVolume * (storageDoor.IsOpen ? 1f : 0.45f);

        private void SetClock(int minute)
        {
            minute %= 24 * 60;
            if (minute == clockMinute)
                return;
            clockMinute = minute;
            clock.text = $"{minute / 60:00}:{minute % 60:00}";
        }

        private void OnDestroy() => Destroy(scream);
    }
}

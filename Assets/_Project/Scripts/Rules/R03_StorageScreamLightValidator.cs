using MidnightProtocol.Events;
using MidnightProtocol.Store;

namespace MidnightProtocol.Rules
{
    public sealed class R03_StorageScreamLightValidator : RuleValidatorBase
    {
        private enum Phase { Idle, WaitingForOff, HoldingOff }

        private LightSwitch storageSwitch;
        private VoidEventChannelSO screamStarted;
        private RoomLightEventChannelSO lightToggled;
        private Phase phase;
        private float elapsed;

        public void Configure(LightSwitch lightSwitch, VoidEventChannelSO onScreamStarted,
            RoomLightEventChannelSO onLightToggled)
        {
            storageSwitch = lightSwitch;
            screamStarted = onScreamStarted;
            lightToggled = onLightToggled;
        }

        protected override void Subscribe()
        {
            screamStarted.Raised += OnScreamStarted;
            lightToggled.Raised += OnLightToggled;
        }

        protected override void Unsubscribe()
        {
            screamStarted.Raised -= OnScreamStarted;
            lightToggled.Raised -= OnLightToggled;
            phase = Phase.Idle;
        }

        protected override void OnTick(float dt)
        {
            if (phase == Phase.Idle)
                return;

            elapsed += dt;
            if (phase == Phase.WaitingForOff && elapsed >= 12f)
                Fail();
            else if (phase == Phase.HoldingOff && elapsed >= 5f)
                phase = Phase.Idle;
        }

        private void OnScreamStarted()
        {
            if (phase != Phase.Idle)
                return;

            elapsed = 0f;
            phase = storageSwitch.IsOn ? Phase.WaitingForOff : Phase.HoldingOff;
        }

        private void OnLightToggled(RoomLightPayload light)
        {
            if (light.RoomId != RoomId.Storage)
                return;

            if (phase == Phase.WaitingForOff && !light.IsOn)
            {
                elapsed = 0f;
                phase = Phase.HoldingOff;
            }
            else if (phase == Phase.HoldingOff && light.IsOn)
                Fail();
        }

        private void Fail()
        {
            phase = Phase.Idle;
            Violate(storageSwitch.transform.position);
        }
    }
}

using MidnightProtocol.Player;
using MidnightProtocol.Store;
using UnityEngine;

namespace MidnightProtocol.Rules
{
    public sealed class R01_NoTurnAtRegisterValidator : RuleValidatorBase
    {
        private PlayerInteractor player;
        private CheckoutCounter checkout;
        private float turnedFor;
        private float cooldown;
        private bool reportedTurn;

        public void Configure(PlayerInteractor interactor, CheckoutCounter counter)
        {
            player = interactor;
            checkout = counter;
        }

        protected override void OnTick(float dt)
        {
            cooldown = Mathf.Max(0f, cooldown - dt);
            if (checkout.RemainingOnBelt == 0 || !checkout.ContainsPlayer(player) ||
                !VisionMath.IsTurnedAway(player.View.forward, checkout.CheckoutForward))
            {
                turnedFor = 0f;
                reportedTurn = false;
                return;
            }

            turnedFor += dt;
            if (reportedTurn || cooldown > 0f || turnedFor < 0.35f)
                return;

            reportedTurn = true;
            cooldown = 5f;
            Violate(player.transform.position);
        }

        protected override void Unsubscribe()
        {
            turnedFor = 0f;
            cooldown = 0f;
            reportedTurn = false;
        }
    }
}

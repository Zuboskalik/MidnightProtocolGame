using MidnightProtocol.Events;

namespace MidnightProtocol.Rules
{
    public sealed class R04_BloodRedMopValidator : RuleValidatorBase
    {
        private SpillCleanEventChannelSO spillCleanAttempt;

        public void Configure(SpillCleanEventChannelSO onSpillCleanAttempt) =>
            spillCleanAttempt = onSpillCleanAttempt;

        protected override void Subscribe() => spillCleanAttempt.Raised += OnAttempt;
        protected override void Unsubscribe() => spillCleanAttempt.Raised -= OnAttempt;

        private void OnAttempt(SpillCleanPayload attempt)
        {
            if ((attempt.SpillType == SpillType.Blood && attempt.MopType == MopType.StandardMop) ||
                (attempt.SpillType == SpillType.Dirt && attempt.MopType == MopType.RedMop))
                Violate(attempt.WorldPosition);
        }
    }
}

using System;

namespace MidnightProtocol.Escalation
{
    public sealed class EscalationProgress
    {
        public int Level { get; private set; }
        public bool EscapeUsed { get; private set; }
        public bool IsFailed { get; private set; }

        public bool ApplyPenalty(int severity)
        {
            if (IsFailed || Level == 3 || severity <= 0)
                return false;

            Level += Math.Min(severity, 3 - Level);
            return true;
        }

        public bool TrySecureEscape()
        {
            if (IsFailed || Level != 3 || EscapeUsed)
                return false;

            EscapeUsed = true;
            return true;
        }

        public void CompleteEscape()
        {
            if (!IsFailed && Level == 3 && EscapeUsed)
                Level = 2;
        }

        public bool Fail()
        {
            if (IsFailed)
                return false;
            IsFailed = true;
            return true;
        }
    }
}

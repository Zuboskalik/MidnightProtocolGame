using MidnightProtocol.Escalation;
using NUnit.Framework;

namespace MidnightProtocol.Tests
{
    public sealed class EscalationProgressTests
    {
        [Test]
        public void OrdinaryPenaltiesAdvanceThroughEachLevelAndSaturate()
        {
            var state = new EscalationProgress();
            Assert.That(state.Level, Is.Zero);
            Assert.That(state.ApplyPenalty(0), Is.False);
            Assert.That(state.ApplyPenalty(-1), Is.False);
            for (var level = 1; level <= 3; level++)
            {
                Assert.That(state.ApplyPenalty(1), Is.True);
                Assert.That(state.Level, Is.EqualTo(level));
            }
            Assert.That(state.ApplyPenalty(1), Is.False);
        }

        [Test]
        public void SeverePenaltySkipsLevelAndEscapeCanOnlyBeSecuredOnce()
        {
            var state = new EscalationProgress();
            Assert.That(state.TrySecureEscape(), Is.False);
            state.ApplyPenalty(2);
            Assert.That(state.Level, Is.EqualTo(2));
            state.ApplyPenalty(int.MaxValue);
            Assert.That(state.Level, Is.EqualTo(3));
            Assert.That(state.TrySecureEscape(), Is.True);
            Assert.That(state.Level, Is.EqualTo(3));
            state.CompleteEscape();
            Assert.That(state.Level, Is.EqualTo(2));
            Assert.That(state.EscapeUsed, Is.True);
            state.ApplyPenalty(1);
            Assert.That(state.TrySecureEscape(), Is.False);
            Assert.That(state.Fail(), Is.True);
            Assert.That(state.Fail(), Is.False);
            state.CompleteEscape();
            Assert.That(state.ApplyPenalty(1), Is.False);
            Assert.That(state.Level, Is.EqualTo(3));
        }
    }
}

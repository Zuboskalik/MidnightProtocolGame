using System;
using System.Collections.Generic;
using MidnightProtocol.Events;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace MidnightProtocol.Tests
{
    public sealed class EventChannelTests
    {
        [Test]
        public void VoidChannelNotifiesOnlyItsCurrentSubscribers()
        {
            var door = ScriptableObject.CreateInstance<VoidEventChannelSO>();
            var shift = ScriptableObject.CreateInstance<VoidEventChannelSO>();
            try
            {
                var firstCalls = 0;
                var secondCalls = 0;
                var shiftCalls = 0;
                Action first = () => firstCalls++;
                door.Raised += first;
                door.Raised += () => secondCalls++;
                shift.Raised += () => shiftCalls++;

                door.Raise();
                Assert.That((firstCalls, secondCalls, shiftCalls), Is.EqualTo((1, 1, 0)));

                door.Raised -= first;
                door.Raise();
                Assert.That((firstCalls, secondCalls, shiftCalls), Is.EqualTo((1, 2, 0)));
            }
            finally
            {
                Object.DestroyImmediate(door);
                Object.DestroyImmediate(shift);
            }
        }

        [Test]
        public void ItemScannedDeliversPayload() =>
            AssertDelivery<ItemScannedEventChannelSO, CheckoutScanPayload>(new(ItemType.MeatTray, 2));

        [Test]
        public void SpillCleanDeliversPayload() =>
            AssertDelivery<SpillCleanEventChannelSO, SpillCleanPayload>(new(SpillType.Blood, MopType.RedMop));

        [Test]
        public void ShelfStockedDeliversPayload() =>
            AssertDelivery<ShelfStockedEventChannelSO, ShelfStockPayload>(new(ItemType.MeatTray, 3));

        [Test]
        public void RoomLightDeliversPayload() =>
            AssertDelivery<RoomLightEventChannelSO, RoomLightPayload>(new(RoomId.Storage, true));

        [Test]
        public void RuleViolatedDeliversPayload() =>
            AssertDelivery<RuleViolatedEventChannelSO, RuleViolationPayload>(new("R-02", 2, new(1f, 2f, 3f)));

        [Test]
        public void EscalationChangedDeliversNewLevel() =>
            AssertDelivery<EscalationChangedEventChannelSO, int>(3);

        [Test]
        public void SubtitleDeliversPayload() =>
            AssertDelivery<SubtitleEventChannelSO, SubtitlePayload>(new("Звонок двери", 1.5f));

        private static void AssertDelivery<TChannel, TPayload>(TPayload payload)
            where TChannel : GenericEventChannelSO<TPayload>
        {
            var channel = ScriptableObject.CreateInstance<TChannel>();
            try
            {
                var received = new List<TPayload>();
                channel.Raised += received.Add;
                channel.Raise(payload);
                Assert.That(received, Is.EqualTo(new[] { payload }));

                channel.Raised -= received.Add;
                channel.Raise(default);
                Assert.That(received, Is.EqualTo(new[] { payload }));
            }
            finally
            {
                Object.DestroyImmediate(channel);
            }
        }
    }
}

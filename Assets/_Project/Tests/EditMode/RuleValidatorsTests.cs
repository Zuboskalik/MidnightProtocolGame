using System.Collections.Generic;
using MidnightProtocol.AI;
using MidnightProtocol.Events;
using MidnightProtocol.Player;
using MidnightProtocol.Rules;
using MidnightProtocol.Store;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace MidnightProtocol.Tests
{
    public sealed class RuleValidatorsTests
    {
        private readonly List<Object> objects = new();
        private readonly List<RuleViolationPayload> violations = new();

        [TearDown]
        public void Cleanup()
        {
            for (var index = objects.Count - 1; index >= 0; index--)
                Object.DestroyImmediate(objects[index]);
            objects.Clear();
            violations.Clear();
        }

        [Test]
        public void FirstShiftAssetContainsFiveRulesAndClosingQuotas()
        {
            const string path = "Assets/_Project/Data/Shifts/FPV_Shift01.asset";
            var shift = AssetDatabase.LoadAssetAtPath<ShiftConfigSO>(path);
            Assert.That(shift, Is.Not.Null);
            Assert.That(shift.Rules.Count, Is.EqualTo(5));
            for (var index = 0; index < shift.Rules.Count; index++)
            {
                var rule = shift.Rules[index];
                Assert.That(rule.RuleId, Is.EqualTo($"R-{index + 1:00}"));
                Assert.That(rule.ValidatorType, Is.EqualTo((RuleValidatorType)index));
                Assert.That(rule.SeverityDelta, Is.EqualTo(index == 1 ? 2 : 1));
                Assert.That(rule.HandwrittenText, Is.Not.Empty);
                Assert.That(rule.AccessibleText, Is.Not.Empty);
            }

            Assert.That(shift.RequiredServedCustomers, Is.EqualTo(6));
            Assert.That(shift.RequiredStockedItems, Is.EqualTo(4));
            Assert.That(shift.RequiredStockedMeat, Is.EqualTo(1));
            Assert.That(shift.StorageScreamCount, Is.EqualTo(2));
            Assert.That(shift.ClosingChecklist.Count, Is.EqualTo(3));
        }

        [Test]
        public void R01_RequiresPendingItemsZoneAndContinuousTurnAndAppliesCooldown()
        {
            var checkout = CreateObject("Касса", Vector3.back).AddComponent<CheckoutCounter>();
            var zone = CreateObject("Зона кассы").AddComponent<CheckoutZone>();
            var product = CreateObject("Товар");
            var player = CreateObject("Игрок").AddComponent<PlayerInteractor>();
            var camera = CreateObject("Камера").transform;
            SetReference(player, "view", camera);
            SetReference(checkout, "zone", zone);
            SetReference(checkout, "regularProduct", product);
            using (var editable = new SerializedObject(checkout))
            {
                var belt = editable.FindProperty("belt");
                belt.arraySize = 2;
                for (var index = 0; index < belt.arraySize; index++)
                    belt.GetArrayElementAtIndex(index).objectReferenceValue =
                        CreateObject("Товар на кассе").AddComponent<CheckoutItem>();
                editable.ApplyModifiedPropertiesWithoutUndo();
            }

            var rule = CreateRule<R01_NoTurnAtRegisterValidator>("R-01", 1);
            rule.Configure(player, checkout);
            rule.EnableRule();
            rule.TickRule(1f);
            Assert.That(violations, Is.Empty);

            Assert.That(checkout.TryBeginService(new[] { ItemType.RegularGoods, ItemType.RegularGoods }), Is.True);
            player.transform.position = Vector3.right * 2f;
            rule.TickRule(1f);
            player.transform.position = Vector3.zero;
            rule.TickRule(0.25f);
            camera.forward = Vector3.back;
            rule.TickRule(0.01f);
            camera.forward = Vector3.forward;
            rule.TickRule(0.25f);
            Assert.That(violations, Is.Empty);
            rule.TickRule(0.11f);
            AssertViolation("R-01", 1, Vector3.zero);

            camera.forward = Vector3.back;
            rule.TickRule(0.25f);
            camera.forward = Vector3.forward;
            rule.TickRule(0.5f);
            Assert.That(violations, Has.Count.EqualTo(1));
            rule.TickRule(5f);
            Assert.That(violations, Has.Count.EqualTo(2));
            rule.TickRule(6f);
            Assert.That(violations, Has.Count.EqualTo(2));
        }

        [TestCase("Shelves")]
        [TestCase("Walls")]
        public void R02_OcclusionAndBriefGlanceAreSafeAndSustainedGazeWarnsThenViolates(string layer)
        {
            var camera = CreateObject("Камера", new Vector3(71f, 1f, 71f)).transform;
            var headPosition = camera.position + Vector3.forward * 5f;
            var customer = CreateObject("Покупатель", headPosition).AddComponent<CustomerAgent>();
            customer.transform.forward = Vector3.back;
            var head = CreateObject("Глаза", headPosition);
            head.transform.SetParent(customer.transform);
            head.layer = LayerMask.NameToLayer("CustomerHead");
            head.AddComponent<SphereCollider>().radius = 0.08f;
            SetReference(customer, "headTarget", head.transform);
            using (var editable = new SerializedObject(customer))
            {
                editable.FindProperty("customerType").intValue = (int)CustomerType.BlackCoat;
                editable.ApplyModifiedPropertiesWithoutUndo();
            }

            var blocker = CreateObject("Препятствие", camera.position + Vector3.forward * 2f);
            blocker.layer = LayerMask.NameToLayer(layer);
            blocker.AddComponent<BoxCollider>();
            Physics.SyncTransforms();

            var warning = new List<float>();
            var rule = CreateRule<R02_NoEyeContactBlackCoatValidator>("R-02", 2);
            rule.Configure(camera, () => customer);
            rule.WarningChanged += warning.Add;
            rule.EnableRule();
            rule.TickRule(1f);
            Assert.That(violations, Is.Empty);
            Assert.That(warning, Is.Empty);

            blocker.SetActive(false);
            Physics.SyncTransforms();
            rule.TickRule(0.09f);
            Assert.That(warning, Is.Empty);
            rule.TickRule(0.20f);
            Assert.That(rule.WarningIntensity, Is.InRange(0.01f, 0.99f));
            Assert.That(warning, Has.Count.EqualTo(1));
            Assert.That(violations, Is.Empty);
            camera.forward = Vector3.right;
            rule.TickRule(0.15f);
            Assert.That(warning[^1], Is.Zero);

            camera.forward = Vector3.forward;
            customer.transform.forward = Vector3.forward;
            rule.TickRule(0.5f);
            Assert.That(violations, Is.Empty);
            customer.transform.forward = Vector3.back;
            rule.TickRule(0.39f);
            Assert.That(violations, Is.Empty);
            rule.TickRule(0.02f);
            AssertViolation("R-02", 2, headPosition);
            rule.TickRule(1f);
            Assert.That(violations, Has.Count.EqualTo(1));
            rule.DisableRule();
            Assert.That(rule.WarningIntensity, Is.Zero);
        }

        [TestCase(7f, true)]
        [TestCase(7.01f, false)]
        [TestCase(0f, false)]
        public void VisionMath_UsesDistanceAndBothFacingVectors(float distance, bool expected)
        {
            var head = Vector3.forward * distance;
            Assert.That(VisionMath.IsEyeContactCandidate(Vector3.zero, Vector3.forward, head, Vector3.back),
                Is.EqualTo(expected));
            Assert.That(VisionMath.IsEyeContactCandidate(Vector3.zero, Vector3.right, head, Vector3.back), Is.False);
            Assert.That(VisionMath.IsEyeContactCandidate(Vector3.zero, Vector3.forward, head, Vector3.forward), Is.False);
            Assert.That(VisionMath.IsTurnedAway(Vector3.up, Vector3.forward), Is.False);
            Assert.That(VisionMath.IsTurnedAway(new Vector3(0f, 3f, 1f), Vector3.forward), Is.False);
        }

        [TestCase(0)]
        [TestCase(1)]
        [TestCase(2)]
        [TestCase(3)]
        public void R03_RequiresTimelyOffAndFiveSecondsOfDarkness(int scenario)
        {
            var scream = CreateAsset<VoidEventChannelSO>();
            var lightToggled = CreateAsset<RoomLightEventChannelSO>();
            var storage = CreateObject("Кладовая", Vector3.right).AddComponent<LightSwitch>();
            SetReference(storage, "onRoomLightToggled", lightToggled);
            using (var editable = new SerializedObject(storage))
            {
                editable.FindProperty("roomId").intValue = (int)RoomId.Storage;
                editable.FindProperty("lights").arraySize = 0;
                editable.ApplyModifiedPropertiesWithoutUndo();
            }

            if (scenario != 3)
                storage.SetOn(true);

            var rule = CreateRule<R03_StorageScreamLightValidator>("R-03", 1);
            rule.Configure(storage, scream, lightToggled);
            rule.EnableRule();
            scream.Raise();
            if (scenario == 3)
                rule.TickRule(5f);
            else
            {
                rule.TickRule(11.75f);
                lightToggled.Raise(new RoomLightPayload(RoomId.SalesFloor, false));
                Assert.That(violations, Is.Empty);

                if (scenario != 2)
                {
                    storage.SetOn(false);
                    rule.TickRule(scenario == 0 ? 5f : 4.75f);
                    storage.SetOn(true);
                }
                else
                    rule.TickRule(0.25f);
            }

            rule.TickRule(15f);
            if (scenario is 0 or 3)
                Assert.That(violations, Is.Empty);
            else
                AssertViolation("R-03", 1, storage.transform.position);
        }

        [TestCase(SpillType.Blood, MopType.RedMop, false)]
        [TestCase(SpillType.Blood, MopType.StandardMop, true)]
        [TestCase(SpillType.Dirt, MopType.RedMop, true)]
        [TestCase(SpillType.Dirt, MopType.StandardMop, false)]
        public void R04_EnforcesMatchingMopAndUnsubscribes(SpillType spill, MopType mop, bool violation)
        {
            var attempts = CreateAsset<SpillCleanEventChannelSO>();
            var rule = CreateRule<R04_BloodRedMopValidator>("R-04", 1);
            var payload = new SpillCleanPayload(spill, mop, Vector3.up);
            rule.Configure(attempts);
            rule.EnableRule();
            rule.EnableRule();
            attempts.Raise(payload);
            rule.DisableRule();
            rule.DisableRule();
            attempts.Raise(payload);
            if (violation)
                AssertViolation("R-04", 1, Vector3.up);
            else
                Assert.That(violations, Is.Empty);
        }

        [TestCase(ItemType.MeatTray, 0, false)]
        [TestCase(ItemType.MeatTray, 1, true)]
        [TestCase(ItemType.RegularGoods, 1, false)]
        public void R05_OnlyMeatRequiresEmptyHall(ItemType item, int occupancy, bool violation)
        {
            var stocked = CreateAsset<ShelfStockedEventChannelSO>();
            var rule = CreateRule<R05_MeatEmptyStoreValidator>("R-05", 1);
            rule.Configure(stocked);
            rule.EnableRule();
            stocked.Raise(new ShelfStockPayload(item, occupancy, Vector3.left));
            if (violation)
                AssertViolation("R-05", 1, Vector3.left);
            else
                Assert.That(violations, Is.Empty);
        }

        private T CreateRule<T>(string ruleId, int severity) where T : RuleValidatorBase
        {
            var definition = CreateAsset<RuleDefinitionSO>();
            using var editable = new SerializedObject(definition);
            editable.FindProperty("ruleId").stringValue = ruleId;
            editable.FindProperty("severityDelta").intValue = severity;
            editable.ApplyModifiedPropertiesWithoutUndo();
            var channel = CreateAsset<RuleViolatedEventChannelSO>();
            channel.Raised += violations.Add;
            var validator = CreateObject(ruleId).AddComponent<T>();
            validator.Initialize(definition, channel);
            return validator;
        }

        private T CreateAsset<T>() where T : ScriptableObject
        {
            var asset = ScriptableObject.CreateInstance<T>();
            objects.Add(asset);
            return asset;
        }

        private GameObject CreateObject(string name, Vector3 position = default)
        {
            var instance = new GameObject(name);
            instance.transform.position = position;
            objects.Add(instance);
            return instance;
        }

        private static void SetReference(Object target, string field, Object reference)
        {
            using var editable = new SerializedObject(target);
            editable.FindProperty(field).objectReferenceValue = reference;
            editable.ApplyModifiedPropertiesWithoutUndo();
        }

        private void AssertViolation(string id, int severity, Vector3 position)
        {
            Assert.That(violations, Has.Count.EqualTo(1));
            Assert.That(violations[0].RuleId, Is.EqualTo(id));
            Assert.That(violations[0].SeverityDelta, Is.EqualTo(severity));
            Assert.That(violations[0].WorldPos, Is.EqualTo(position));
        }
    }
}

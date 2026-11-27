using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using MidnightProtocol.Events;
using MidnightProtocol.Rules;
using Unity.Pipeline.Commands;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MidnightProtocol.Editor
{
    internal static class MidnightCliCommands
    {
        private const string EventFolder = "Assets/_Project/Data/Events";
        private const string RuleFolder = "Assets/_Project/Data/Rules";
        private const string ShiftFolder = "Assets/_Project/Data/Shifts";

        private static readonly string[] RequiredLayers =
            { "Walls", "Shelves", "CustomerHead", "Interactable", "Player" };

        [CliCommand("mp.setup-assets", "Создаёт каналы событий, правила и настройки первой смены.",
            Effect = CommandEffect.Idempotent)]
        internal static object SetupAssets()
        {
            var channels = new (string Name, Type Type)[]
            {
                ("OnDoorOpened", typeof(VoidEventChannelSO)),
                ("OnStorageScreamStarted", typeof(VoidEventChannelSO)),
                ("OnShiftClosed", typeof(VoidEventChannelSO)),
                ("OnShiftFailed", typeof(VoidEventChannelSO)),
                ("OnItemScanned", typeof(ItemScannedEventChannelSO)),
                ("OnSpillCleanAttempt", typeof(SpillCleanEventChannelSO)),
                ("OnShelfStocked", typeof(ShelfStockedEventChannelSO)),
                ("OnRoomLightToggled", typeof(RoomLightEventChannelSO)),
                ("OnRuleViolated", typeof(RuleViolatedEventChannelSO)),
                ("OnEscalationChanged", typeof(EscalationChangedEventChannelSO)),
                ("OnSubtitleRequested", typeof(SubtitleEventChannelSO))
            };

            var rules = new (string Id, RuleValidatorType Validator, int Severity, string Note, string Accessible)[]
            {
                ("R-01", RuleValidatorType.NoTurnAtRegister, 1,
                    "ЕСЛИ НА КАССЕ ЕСТЬ ТОВАР - НЕ ОБОРАЧИВАЙСЯ",
                    "Пока на кассе есть непробитые товары, смотри в сторону покупателя."),
                ("R-02", RuleValidatorType.NoEyeContactBlackCoat, 2,
                    "ЕСЛИ ПАЛЬТО ЧЁРНОЕ - НЕ СМОТРИ В ГЛАЗА",
                    "Отводи взгляд от глаз покупателя в чёрном пальто. Если услышишь звон, отвернись сразу."),
                ("R-03", RuleValidatorType.StorageScreamLightOff, 1,
                    "ЕСЛИ КРИЧАТ В КЛАДОВОЙ - ВЫКЛЮЧИ СВЕТ",
                    "При крике из кладовой выключи там свет за 12 секунд и оставь его выключенным на 5 секунд."),
                ("R-04", RuleValidatorType.BloodRedMopOnly, 1,
                    "ЕСЛИ КРОВЬ - БЕРИ КРАСНУЮ ШВАБРУ",
                    "Вытирай кровь красной шваброй, а обычную грязь стандартной."),
                ("R-05", RuleValidatorType.MeatOnlyWhenEmpty, 1,
                    "ЕСЛИ В ЗАЛЕ КТО-ТО ЕСТЬ - НЕ ВЫКЛАДЫВАЙ МЯСО",
                    "Выкладывай мясо на витрину только когда в торговом зале нет покупателей.")
            };

            foreach (var folder in new[] { "Events", "Rules", "Shifts" })
            {
                const string dataFolder = "Assets/_Project/Data";
                if (!AssetDatabase.IsValidFolder($"{dataFolder}/{folder}"))
                    AssetDatabase.CreateFolder(dataFolder, folder);
            }

            var shiftPath = $"{ShiftFolder}/FPV_Shift01.asset";
            var assets = channels.Select(channel => (Path: $"{EventFolder}/{channel.Name}.asset", channel.Type))
                .Concat(rules.Select(rule => (Path: $"{RuleFolder}/{rule.Id}.asset", Type: typeof(RuleDefinitionSO))))
                .Append((Path: shiftPath, Type: typeof(ShiftConfigSO)));
            var missing = new List<(string Path, Type Type)>();
            foreach (var (path, type) in assets)
            {
                var existing = AssetDatabase.LoadMainAssetAtPath(path);
                if (existing == null && !File.Exists(path) && !Directory.Exists(path))
                    missing.Add((path, type));
                else if (existing == null || existing.GetType() != type)
                    throw new InvalidOperationException($"Путь {path} занят. Ожидается ассет типа {type.Name}.");
            }

            foreach (var (path, type) in missing)
            {
                var asset = ScriptableObject.CreateInstance(type);
                if (asset is RuleDefinitionSO ruleAsset)
                {
                    var rule = rules.Single(entry => entry.Id == Path.GetFileNameWithoutExtension(path));
                    using var properties = new SerializedObject(ruleAsset);
                    properties.FindProperty("ruleId").stringValue = rule.Id;
                    properties.FindProperty("validatorType").intValue = (int)rule.Validator;
                    properties.FindProperty("severityDelta").intValue = rule.Severity;
                    properties.FindProperty("handwrittenText").stringValue = rule.Note;
                    properties.FindProperty("accessibleText").stringValue = rule.Accessible;
                    properties.ApplyModifiedPropertiesWithoutUndo();
                }
                else if (asset is ShiftConfigSO shift)
                    ConfigureFirstShift(shift, rules.Select(rule => rule.Id).ToArray());

                AssetDatabase.CreateAsset(asset, path);
            }

            AssetDatabase.SaveAssets();
            return new { folder = EventFolder, created = missing.Count, existing = channels.Length + rules.Length + 1 - missing.Count };
        }

        private static void ConfigureFirstShift(ShiftConfigSO shift, string[] ruleIds)
        {
            using var properties = new SerializedObject(shift);
            var rules = properties.FindProperty("rules");
            rules.arraySize = ruleIds.Length;
            for (var index = 0; index < ruleIds.Length; index++)
                rules.GetArrayElementAtIndex(index).objectReferenceValue =
                    AssetDatabase.LoadAssetAtPath<RuleDefinitionSO>($"{RuleFolder}/{ruleIds[index]}.asset");

            properties.FindProperty("requiredServedCustomers").intValue = 6;
            properties.FindProperty("requiredStockedItems").intValue = 4;
            properties.FindProperty("requiredStockedMeat").intValue = 1;
            properties.FindProperty("storageScreamCount").intValue = 2;
            var tasks = properties.FindProperty("closingChecklist");
            tasks.arraySize = 3;
            tasks.GetArrayElementAtIndex(0).stringValue = "Нажать «Закрыть смену» на кассе.";
            tasks.GetArrayElementAtIndex(1).stringValue = "Выключить свет в торговом зале.";
            tasks.GetArrayElementAtIndex(2).stringValue = "Запереть входную дверь на засов.";
            properties.ApplyModifiedPropertiesWithoutUndo();
        }

        [CliCommand("mp.validate-scene", "Проверяет открытые сцены, префабы проекта и слои.")]
        internal static object ValidateScene()
        {
            var issues = new List<ValidationIssue>();
            var sceneCount = 0;
            var prefabCount = 0;

            foreach (var layer in RequiredLayers)
            {
                if (LayerMask.NameToLayer(layer) < 0)
                    issues.Add(new("MissingLayer", "ProjectSettings/TagManager.asset", "", "", layer));
            }

            for (var index = 0; index < SceneManager.sceneCount; index++)
            {
                var scene = SceneManager.GetSceneAt(index);
                if (!scene.isLoaded || EditorSceneManager.IsPreviewScene(scene))
                    continue;

                sceneCount++;
                var source = string.IsNullOrEmpty(scene.path) ? scene.name : scene.path;
                foreach (var root in scene.GetRootGameObjects())
                    ValidateHierarchy(root, source, issues);
            }

            var prefabPaths = AssetDatabase.FindAssets("t:Prefab", new[] { "Assets" })
                .Select(AssetDatabase.GUIDToAssetPath)
                .Where(path => path.EndsWith(".prefab", StringComparison.OrdinalIgnoreCase))
                .OrderBy(path => path, StringComparer.Ordinal);

            foreach (var path in prefabPaths)
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (prefab == null)
                {
                    issues.Add(new("UnavailablePrefab", path, "", "", "Префаб не загрузился."));
                    continue;
                }

                prefabCount++;
                ValidateHierarchy(prefab, path, issues);
            }

            return new { valid = issues.Count == 0, sceneCount, prefabCount, issues };
        }

        private static void ValidateHierarchy(GameObject root, string source, List<ValidationIssue> issues)
        {
            foreach (var child in root.GetComponentsInChildren<Transform>(true))
            {
                var gameObject = child.gameObject;
                var objectPath = AnimationUtility.CalculateTransformPath(child, root.transform);
                objectPath = string.IsNullOrEmpty(objectPath) ? root.name : root.name + "/" + objectPath;
                var components = gameObject.GetComponents<Component>();

                for (var index = 0; index < components.Length; index++)
                {
                    var component = components[index];
                    if (component == null)
                    {
                        issues.Add(new("MissingScript", source, objectPath, "", $"m_Component.Array.data[{index}]"));
                        continue;
                    }

                    ValidateReferences(component, source, objectPath, issues);
                }
            }
        }

        private static void ValidateReferences(
            Component component, string source, string objectPath, List<ValidationIssue> issues)
        {
            var componentType = component.GetType();
            var componentName = componentType.FullName;
            using var serialized = new SerializedObject(component);
            using var property = serialized.GetIterator();

            while (property.Next(true))
            {
                if (property.propertyType == SerializedPropertyType.ObjectReference &&
                    property.objectReferenceValue == null && property.objectReferenceEntityIdValue != EntityId.None)
                {
                    issues.Add(new("MissingReference", source, objectPath, componentName, property.propertyPath));
                }
            }

            for (var type = componentType; typeof(MonoBehaviour).IsAssignableFrom(type) && type != typeof(MonoBehaviour);
                 type = type.BaseType)
            {
                foreach (var field in type.GetFields(BindingFlags.Instance | BindingFlags.Public |
                                                    BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
                {
                    if (!field.IsDefined(typeof(RequiredReferenceAttribute), false))
                        continue;

                    using var required = serialized.FindProperty(field.Name);
                    if (required?.propertyType != SerializedPropertyType.ObjectReference)
                    {
                        issues.Add(new("InvalidRequiredReference", source, objectPath, componentName, field.Name));
                    }
                    else if (required.objectReferenceValue == null &&
                             required.objectReferenceEntityIdValue == EntityId.None)
                    {
                        issues.Add(new("MissingRequiredReference", source, objectPath, componentName, field.Name));
                    }
                }
            }
        }

        private sealed class ValidationIssue
        {
            public string kind { get; }
            public string source { get; }
            public string objectPath { get; }
            public string component { get; }
            public string detail { get; }

            public ValidationIssue(string kind, string source, string objectPath, string component, string detail)
            {
                this.kind = kind;
                this.source = source;
                this.objectPath = objectPath;
                this.component = component;
                this.detail = detail;
            }
        }
    }
}

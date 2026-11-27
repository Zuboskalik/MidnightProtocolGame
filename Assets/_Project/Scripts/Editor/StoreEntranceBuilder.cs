using System;
using Unity.AI.Navigation;
using Unity.Pipeline.Commands;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace MidnightProtocol.Editor
{
    internal static partial class StoreGreyboxBuilder
    {
        [CliCommand("mp.setup-entrance", "Обновляет автоматику дверей и ночную улицу перед магазином.",
            Effect = CommandEffect.Idempotent)]
        internal static object SetupEntrance()
        {
            if (UnityEditor.EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Настройка входа доступна в режиме редактирования.");

            var scene = OpenStoreScene();
            var root = GetRoot(scene);
            BuildEntrance(Child(root, "Entrance"), LoadGlassMaterial(), RequireLayer("Walls"), RequireLayer("Interactable"));
            StoreInteractionBuilder.SetupEntryDoor(root);
            if (!EditorSceneManager.SaveScene(scene))
                throw new InvalidOperationException($"Не удалось сохранить {ScenePath}.");
            return new { scene = ScenePath };
        }

        private static void BuildEntranceDetails(Transform entrance, Transform door, Material glass, int interactable)
        {
            var metal = PS1Materials.Solid("PS1_EntranceMetal", new Color32(104, 127, 128, 255));
            var rubber = PS1Materials.Solid("PS1_Rubber", new Color32(32, 40, 41, 255));
            var marker = PS1Materials.Solid("PS1_EntranceStripe", new Color32(173, 154, 100, 255));
            BuildLeaf(door, "Left", 2.52f, glass, metal, marker, interactable);
            BuildLeaf(door, "Right", 3.48f, glass, metal, marker, interactable);

            foreach (var name in new[] { "LeftFrame", "RightFrame" })
                door.Find(name).GetComponent<MeshRenderer>().sharedMaterial = metal;
            Detail(door, "Header", new(3f, 2.23f, 0f), new(2.09f, 0.17f, 0.24f), metal);
            Detail(door, "DoorTrack", new(3f, 0.018f, 0.01f), new(1.92f, 0.036f, 0.26f), rubber);
            BuildStreet(entrance, metal, rubber, marker);
        }

        private static void BuildLeaf(Transform door, string side, float x, Material glass, Material metal,
            Material marker, int interactable)
        {
            var leaf = Child(door, side + "Leaf", interactable);
            Place(leaf, new(x, 1.1f, -0.035f));
            Ensure<NavMeshModifier>(leaf).ignoreFromBuild = true;
            var existingPane = door.Find(side + "Pane");
            if (existingPane != null)
                existingPane.SetParent(leaf, worldPositionStays: false);
            var pane = Block(leaf, side + "Pane", Vector3.zero, new(0.96f, 2.18f, 0.035f), interactable);
            var glassRenderer = pane.GetComponent<MeshRenderer>();
            glassRenderer.sharedMaterial = glass;
            glassRenderer.shadowCastingMode = ShadowCastingMode.Off;
            Detail(leaf, "OuterStile", new(-0.449f, 0f, 0f), new(0.062f, 2.2f, 0.075f), metal);
            Detail(leaf, "InnerStile", new(0.449f, 0f, 0f), new(0.062f, 2.2f, 0.075f), metal);
            Detail(leaf, "TopRail", new(0f, 1.06f, 0f), new(0.96f, 0.08f, 0.075f), metal);
            Detail(leaf, "KickPlate", new(0f, -0.97f, 0f), new(0.96f, 0.26f, 0.075f), metal);
            Detail(leaf, "SafetyStripe", new(0f, 0.20f, 0f), new(0.89f, 0.055f, 0.055f), marker);
        }

        private static void BuildStreet(Transform entrance, Material metal, Material rubber, Material marker)
        {
            var street = Child(entrance, "NightStreet");
            Ensure<NavMeshModifier>(street).ignoreFromBuild = true;
            var paving = PS1Materials.Solid("PS1_ExteriorPaving", new Color32(74, 80, 84, 255));
            var road = PS1Materials.Solid("PS1_ExteriorRoad", new Color32(31, 39, 49, 255));
            var facade = PS1Materials.Solid("PS1_ExteriorFacade", new Color32(57, 66, 82, 255));
            var window = PS1Materials.Solid("PS1_ExteriorWindows", new Color32(28, 34, 51, 255));
            var van = PS1Materials.Solid("PS1_ExteriorVan", new Color32(79, 92, 104, 255));
            var red = PS1Materials.Solid("PS1_ExteriorTailLight", new Color32(146, 55, 49, 255));
            var walls = RequireLayer("Walls");

            Detail(street, "Pavement", new(3f, -0.13f, -1.62f), new(15f, 0.18f, 3.3f), paving, walls);
            Detail(street, "Asphalt", new(3f, -0.21f, -6.65f), new(17f, 0.18f, 6.8f), road, walls);
            Detail(street, "Kerb", new(3f, -0.073f, -3.21f), new(15f, 0.14f, 0.24f), paving, walls);
            for (var i = 0; i < 6; i++)
                Detail(street, $"RoadMark{i}", new(-3.25f + 2.5f * i, -0.115f, -6.55f),
                    new(1.25f, 0.008f, 0.10f), marker);

            Detail(street, "BuildingOpposite", new(3f, 2.65f, -10.25f), new(18f, 5.6f, 0.6f), facade, walls);
            Detail(street, "BuildingCornice", new(3f, 5.32f, -9.91f), new(18f, 0.25f, 0.24f), metal);
            for (var i = 0; i < 4; i++)
            {
                var x = -3.65f + i * 4.40f;
                Detail(street, $"ShopShutter{i}", new(x, 1.26f, -9.91f), new(3.10f, 2.56f, 0.12f), window);
                Detail(street, $"UpperWindow{i}", new(x, 3.78f, -9.92f), new(2.20f, 1.25f, 0.11f),
                    i == 1 ? marker : window);
            }
            Detail(street, "WestEnclosure", new(-4.52f, 1.2f, -5.06f), new(0.22f, 2.8f, 10.2f), facade, walls);
            Detail(street, "EastEnclosure", new(10.52f, 1.2f, -5.06f), new(0.22f, 2.8f, 10.2f), facade, walls);

            var parked = Child(street, "ParkedVan");
            Place(parked, new(-0.07f, 0f, -7.95f));
            Detail(parked, "Body", new(0f, 0.96f, 0f), new(4.36f, 1.24f, 1.65f), van, walls);
            Detail(parked, "CargoRoof", new(-0.42f, 1.70f, 0f), new(3.04f, 0.69f, 1.63f), van);
            Detail(parked, "CabWindows", new(1.37f, 1.62f, 0f), new(0.92f, 0.48f, 1.58f), window);
            Detail(parked, "Bumper", new(-2.19f, 0.44f, 0f), new(0.13f, 0.19f, 1.72f), rubber);
            for (var i = 0; i < 2; i++)
            {
                var z = i == 0 ? 0.71f : -0.71f;
                Detail(parked, $"RearWheel{i}", new(-1.35f, 0.32f, z), new(0.60f, 0.62f, 0.33f), rubber);
                Detail(parked, $"FrontWheel{i}", new(1.38f, 0.32f, z), new(0.60f, 0.62f, 0.33f), rubber);
                Detail(parked, $"TailLight{i}", new(-2.19f, 0.94f, z), new(0.07f, 0.23f, 0.17f), red);
            }

            Detail(street, "LampPost", new(5.2f, 1.9f, -3.04f), new(0.10f, 3.8f, 0.10f), metal);
            Detail(street, "LampArm", new(5.2f, 3.73f, -3.39f), new(0.13f, 0.12f, 0.83f), metal);
            Detail(street, "LampShade", new(5.2f, 3.68f, -3.8f), new(0.34f, 0.14f, 0.48f), marker);
            var lamp = Child(street, "StreetLight");
            Place(lamp, new(5.2f, 3.55f, -3.8f));
            var light = Ensure<Light>(lamp);
            light.type = LightType.Point;
            light.color = new Color32(255, 186, 119, 255);
            light.intensity = 3f;
            light.range = 8f;
            light.shadows = LightShadows.None;
            Ensure<UniversalAdditionalLightData>(lamp);
        }

        private static void Detail(Transform parent, string name, Vector3 center, Vector3 size, Material material,
            int physicsLayer = -1)
        {
            var part = Block(parent, name, center, size, Mathf.Max(0, physicsLayer));
            part.GetComponent<MeshRenderer>().sharedMaterial = material;
            if (part.TryGetComponent<Collider>(out var collider) && physicsLayer < 0)
                UnityEngine.Object.DestroyImmediate(collider);
        }
    }
}

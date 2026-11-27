using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace MidnightProtocol.Editor
{
    internal static class PS1Materials
    {
        private const string Art = "Assets/_Project/Art";
        private const string Materials = Art + "/Materials/PS1";
        private const string ShaderPath = Art + "/Shaders/PS1_Surface.shader";

        private static readonly Dictionary<string, Color32> ModelColors = new()
        {
            ["PS1_Steel"] = new(81, 94, 93, 255), ["PS1_Shelf"] = new(120, 132, 122, 255),
            ["PS1_Trim"] = new(154, 165, 148, 255), ["PS1_Rubber"] = new(32, 40, 41, 255),
            ["PS1_ColdInterior"] = new(152, 177, 172, 255), ["PS1_ColdLight"] = new(149, 217, 196, 255),
            ["PS1_Counter"] = new(92, 62, 46, 255), ["PS1_CounterTop"] = new(151, 135, 110, 255),
            ["PS1_Scan"] = new(219, 76, 56, 255), ["PS1_BlueGrip"] = new(46, 94, 138, 255),
            ["PS1_RedGrip"] = new(184, 20, 20, 255), ["PS1_Cross"] = new(245, 218, 174, 255),
            ["PS1_Aluminium"] = new(162, 167, 164, 255), ["PS1_CanStripe"] = new(94, 119, 92, 255),
            ["PS1_Foam"] = new(230, 221, 199, 255), ["PS1_Marbling"] = new(216, 133, 124, 255),
            ["PS1_Film"] = new(236, 210, 183, 255), ["PS1_Jacket"] = new(173, 175, 150, 255),
            ["PS1_Shirt"] = new(110, 125, 117, 255), ["PS1_Denim"] = new(72, 80, 91, 255),
            ["PS1_Skin"] = new(190, 142, 116, 255), ["PS1_Hair"] = new(58, 43, 38, 255),
            ["PS1_Lapel"] = new(48, 45, 52, 255), ["PS1_PaleSkin"] = new(175, 170, 152, 255),
            ["PS1_HatBand"] = new(65, 51, 53, 255), ["PS1_Cover"] = new(71, 53, 44, 255),
            ["PS1_Binding"] = new(100, 89, 71, 255), ["PS1_SwitchPlate"] = new(189, 184, 159, 255),
            ["PS1_Rocker"] = new(221, 211, 182, 255)
        };

        internal static int ConfigureModels()
        {
            var shader = AssetDatabase.LoadAssetAtPath<Shader>(ShaderPath);
            var models = AssetDatabase.FindAssets("t:Model", new[] { Art + "/Models" })
                .Select(AssetDatabase.GUIDToAssetPath).OrderBy(path => path, System.StringComparer.Ordinal).ToArray();
            var replacements = new Dictionary<string, Material>();
            var assignments = new Dictionary<string, string[]>();

            foreach (var path in models)
            {
                var model = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                var sources = model.GetComponentsInChildren<MeshRenderer>(true).SelectMany(r => r.sharedMaterials)
                    .Where(material => material != null && material.name.StartsWith("PS1_", System.StringComparison.Ordinal))
                    .GroupBy(material => material.name).Select(group => group.First()).ToArray();
                foreach (var source in sources)
                {
                    if (replacements.ContainsKey(source.name))
                        continue;

                    var material = Get(source.name, shader, source.color);
                    ConfigureVariant(material);
                    replacements.Add(source.name, material);
                }
                assignments.Add(path, sources.Select(source => source.name).ToArray());
            }

            AssetDatabase.SaveAssets();
            foreach (var path in models)
            {
                var importer = (ModelImporter)AssetImporter.GetAtPath(path);
                var remaps = importer.GetExternalObjectMap();
                var changed = PS1PropModelPostprocessor.AppliesTo(path) && importer.bakeAxisConversion;
                if (changed)
                    importer.bakeAxisConversion = false;
                foreach (var name in assignments[path])
                {
                    var key = new AssetImporter.SourceAssetIdentifier(typeof(Material), name);
                    if (remaps.TryGetValue(key, out var current) && current == replacements[name])
                        continue;

                    importer.AddRemap(key, replacements[name]);
                    changed = true;
                }
                if (changed)
                    importer.SaveAndReimport();
            }
            return replacements.Count;
        }

        internal static Material DitherMaterial() => Get("PS1_Dither",
            AssetDatabase.LoadAssetAtPath<Shader>(Art + "/Shaders/PS1_Dither.shader"), Color.white);

        internal static void ConfigureStore(Transform root)
        {
            var shader = AssetDatabase.LoadAssetAtPath<Shader>(ShaderPath);
            var floor = Textured("PS1_Floor", "TX_Store_Floor", shader, 0.8f);
            var walls = Textured("PS1_Wall", "TX_Store_Wall", shader, 1.15f);
            var spill = Get("PS1_Spill", shader, Color.white);
            spill.SetFloat("_Cutoff", 0.18f);
            EditorUtility.SetDirty(spill);

            foreach (var renderer in root.Find("Shell").GetComponentsInChildren<MeshRenderer>())
                renderer.sharedMaterial = renderer.name is "Floor" or "EntranceApproach" ? floor : walls;

            foreach (var renderer in root.Find("SalesFloor/Spills").GetComponentsInChildren<MeshRenderer>(true))
                renderer.sharedMaterial = spill;

            var door = Get("PS1_Door", shader, new Color32(103, 88, 71, 255));
            root.Find("Storage/StorageDoor/DoorLeaf").GetComponent<MeshRenderer>().sharedMaterial = door;

            root.Find("Checkout/CloseShiftButton").GetComponent<MeshRenderer>().sharedMaterial =
                Get("PS1_CloseButton", shader, new Color32(184, 32, 20, 255));
            var carton = Get("PS1_Carton", shader, new Color32(135, 104, 67, 255));
            foreach (var name in new[] { "GoodsBox", "GoodsBoxSpare", "MeatBox", "MeatBoxSpare", "StockPallet" })
                root.Find("Storage/" + name).GetComponent<MeshRenderer>().sharedMaterial = carton;
        }

        private static Material Textured(string name, string texture, Shader shader, float repeats)
        {
            var material = Get(name, shader, Color.white);
            material.SetTexture("_BaseMap", Texture(texture));
            material.SetFloat("_WorldTile", repeats);
            EditorUtility.SetDirty(material);
            return material;
        }

        internal static Material Solid(string name, Color color) =>
            Get(name, AssetDatabase.LoadAssetAtPath<Shader>(ShaderPath), color);

        private static Material Get(string name, Shader shader, Color color)
        {
            if (shader == null)
                throw new System.InvalidOperationException($"Шейдер для материала {name} не найден.");

            if (!AssetDatabase.IsValidFolder(Materials))
                AssetDatabase.CreateFolder(Art + "/Materials", "PS1");

            var path = $"{Materials}/{name}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material != null)
                return material;

            material = new Material(shader) { name = name };
            if (material.HasProperty("_BaseColor"))
                material.color = color;
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        private static void ConfigureVariant(Material material)
        {
            var texture = material.name switch
            {
                "PS1_BluePad" => "TX_Mop_Standard",
                "PS1_RedPad" => "TX_Mop_Red",
                "PS1_Coat" => "TX_BlackCoat",
                "PS1_CanLabel" => "TX_CanLabel",
                "PS1_Meat" => "TX_Meat",
                "PS1_Paper" => "TX_Notebook",
                _ => null
            };
            if (texture != null)
            {
                material.color = Color.white;
                material.SetTexture("_BaseMap", Texture(texture));
            }
            else if (ModelColors.TryGetValue(material.name, out var color))
                material.color = color;

            var notebook = material.name is "PS1_Cover" or "PS1_Paper" or "PS1_Binding";
            material.SetFloat("_PsxJitterMask", notebook ? 0f : 1f);
            EditorUtility.SetDirty(material);
        }

        private static Texture2D Texture(string name) =>
            AssetDatabase.LoadAssetAtPath<Texture2D>($"{Art}/Textures/{name}.png");
    }
}

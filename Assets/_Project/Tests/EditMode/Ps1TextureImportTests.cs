using System.IO;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace MidnightProtocol.Tests
{
    public sealed class Ps1TextureImportTests
    {
        [TestCase("Assets/_Project/Art/Textures", FilterMode.Point, false, TextureImporterCompression.Uncompressed)]
        [TestCase("Assets/_Project/Art", FilterMode.Trilinear, true, TextureImporterCompression.Compressed)]
        public void ReimportAppliesSettingsOnlyInTextureFolder(
            string folder, FilterMode expectedFilter, bool expectedMipmaps,
            TextureImporterCompression expectedCompression)
        {
            var path = AssetDatabase.GenerateUniqueAssetPath(folder + "/Ps1TextureImportTest.png");
            var image = new Texture2D(4, 4, TextureFormat.RGBA32, false);
            try
            {
                File.WriteAllBytes(path, image.EncodeToPNG());
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
                var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                importer.filterMode = FilterMode.Trilinear;
                importer.mipmapEnabled = true;
                importer.textureCompression = TextureImporterCompression.Compressed;
                importer.SaveAndReimport();

                var importedTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
                Assert.That(importedTexture.filterMode, Is.EqualTo(expectedFilter));
                Assert.That(importedTexture.mipmapCount > 1, Is.EqualTo(expectedMipmaps));
                Assert.That(((TextureImporter)AssetImporter.GetAtPath(path)).textureCompression,
                    Is.EqualTo(expectedCompression));
            }
            finally
            {
                Object.DestroyImmediate(image);
                AssetDatabase.DeleteAsset(path);
            }
        }
    }
}

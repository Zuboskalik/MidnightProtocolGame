using System;
using UnityEditor;
using UnityEngine;

namespace MidnightProtocol.Editor
{
    internal sealed class Ps1TexturePostprocessor : AssetPostprocessor
    {
        private const string TextureFolder = "Assets/_Project/Art/Textures/";

        private void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(TextureFolder, StringComparison.Ordinal) ||
                assetImporter is not TextureImporter importer)
            {
                return;
            }

            importer.filterMode = FilterMode.Point;
            importer.mipmapEnabled = false;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
        }
    }
}

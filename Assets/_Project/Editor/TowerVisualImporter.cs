using System;
using UnityEditor;
using UnityEngine;

namespace MedievalDefense.Editor
{
    public static class TowerVisualImporter
    {
        private const string Root = "Assets/_Project/Art/Towers/Resources/TowerVisuals/";

        public static void ConfigureAll()
        {
            M11PrototypeArtImporter.Configure();
            Configure();
        }

        [MenuItem("MedievalDefense/M11/Configure Tower Sprites")]
        public static void Configure()
        {
            foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { Root }))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                if (!path.EndsWith(".png", StringComparison.OrdinalIgnoreCase)) continue;
                var importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (importer == null) throw new InvalidOperationException("Missing tower art: " + path);
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spritePixelsPerUnit = 256;
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = false;
                importer.filterMode = FilterMode.Bilinear;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.maxTextureSize = 512;
                importer.textureCompression = TextureImporterCompression.Compressed;
                importer.SaveAndReimport();
            }
            AssetDatabase.SaveAssets();
            Debug.Log("M11 tower sprites configured.");
        }
    }
}

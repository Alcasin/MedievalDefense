using System;
using UnityEditor;
using UnityEngine;

namespace MedievalDefense.Editor
{
    public static class EnemyCombatVisualImporter
    {
        private const string Root = "Assets/_Project/Art/Enemies/Resources/EnemyCombatVisuals/";
        private static readonly string[] Names =
        {
            "skeleton", "armored_orc", "stone_golem", "troll", "dark_shaman", "ogre_warlord",
            "Cannonball", "Bomb", "BallistaBolt", "TeslaSpark", "FrostBurst", "FireImpact"
        };

        [MenuItem("MedievalDefense/M11/Configure Enemy and Combat Sprites")]
        public static void Configure()
        {
            foreach (var name in Names)
            {
                string path = Root + name + ".png";
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
                var importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (importer == null) throw new InvalidOperationException("Missing image: " + path);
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
            Debug.Log("M11-C enemy and combat sprites configured.");
        }
    }
}

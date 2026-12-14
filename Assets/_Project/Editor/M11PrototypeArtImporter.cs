using System;
using UnityEditor;
using UnityEngine;

namespace MedievalDefense.Editor
{
    public static class M11PrototypeArtImporter
    {
        private const string Root = "Assets/_Project/Art/Prototype/Resources/M11Prototype/";
        private static readonly string[] Names =
        {
            "Grass", "Road", "Castle", "Entrance", "Tree", "Flowers", "Rock",
            "ArcherTower", "Goblin", "Arrow"
        };

        [MenuItem("MedievalDefense/M11/Configure Prototype Sprites")]
        public static void Configure()
        {
            foreach (var name in Names)
            {
                string path = Root + name + ".png";
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
                var importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (importer == null) throw new InvalidOperationException("Missing prototype image: " + path);
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spritePixelsPerUnit = 256;
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = false;
                importer.filterMode = FilterMode.Bilinear;
                importer.wrapMode = name == "Grass" || name == "Road" ?
                    TextureWrapMode.Repeat : TextureWrapMode.Clamp;
                importer.maxTextureSize = 512;
                importer.textureCompression = TextureImporterCompression.Compressed;
                if (name == "Grass")
                {
                    var settings = new TextureImporterSettings();
                    importer.ReadTextureSettings(settings);
                    settings.spriteMeshType = SpriteMeshType.FullRect;
                    importer.SetTextureSettings(settings);
                }
                importer.SaveAndReimport();
            }
            AssetDatabase.SaveAssets();
            Debug.Log("M11 prototype sprites configured without changing gameplay or scenes.");
        }
    }
}

using UnityEditor;
using UnityEngine;

namespace MedievalDefense.Editor
{
    public static class BattleUiArtImporter
    {
        private const string Root = "Assets/_Project/Art/BattleUI/Resources/BattleUI/";

        [MenuItem("MedievalDefense/M11/Configure Battle UI Art")]
        public static void Configure()
        {
            foreach (var name in new[] { "StonePanel", "StoneButton" })
            {
                string path = Root + name + ".png";
                AssetDatabase.ImportAsset(path);
                var importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (importer == null) throw new System.InvalidOperationException("Missing battle UI art: " + path);
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spritePixelsPerUnit = 400;
                importer.spriteBorder = new Vector4(120, 120, 120, 120);
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = false;
                importer.filterMode = FilterMode.Bilinear;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.maxTextureSize = 2048;
                importer.textureCompression = TextureImporterCompression.Compressed;
                importer.SaveAndReimport();
            }
            AssetDatabase.SaveAssets();
        }
    }
}

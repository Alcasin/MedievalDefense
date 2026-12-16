using System;
using UnityEditor;
using UnityEngine;

namespace MedievalDefense.Editor
{
    public static class RegionalEnvironmentImporter
    {
        private const string Root =
            "Assets/_Project/Art/Environment/Resources/RegionalEnvironments/";
        private static readonly string[] Cutouts =
            { "Castle", "Entrance", "Tree", "Rock", "Crystal", "Brush" };
        private static readonly string[] GreenlandDecorations =
            { "Tree", "TreeAlt", "Rock", "RockBush", "Bush", "Flowers" };
        private static readonly string[] FrostlandExtras = { "TreeAlt", "RockIce" };
        private static readonly string[] AshlandExtras =
            { "RockAlt", "RockRidge", "RockScrub", "ObstacleCompact", "ObstacleWide", "ObstacleTall" };

        [MenuItem("MedievalDefense/M11/Configure Regional Environment Sprites")]
        public static void Configure()
        {
            foreach (var region in new[] { "greenlands", "frostlands", "ashlands" })
            {
                ConfigureOne(region, "Ground", true);
                if (region == "greenlands")
                {
                    foreach (var name in GreenlandDecorations) ConfigureOne(region, name, false, true);
                    continue;
                }
                ConfigureOne(region, "Road", true);
                foreach (var name in Cutouts)
                    ConfigureOne(region, name, false, name != "Castle" && name != "Entrance");
                foreach (var name in region == "frostlands" ? FrostlandExtras : AshlandExtras)
                    ConfigureOne(region, name, false, !name.StartsWith("Obstacle", StringComparison.Ordinal));
            }
            AssetDatabase.SaveAssets();
        }

        private static void ConfigureOne(string region, string name, bool tiled, bool grounded = false)
        {
            string path = Root + region + "/" + name + ".png";
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null) throw new InvalidOperationException("Missing regional sprite: " + path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = 256;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.filterMode = FilterMode.Bilinear;
            importer.wrapMode = tiled ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
            importer.maxTextureSize = 512;
            importer.textureCompression = TextureImporterCompression.Compressed;
            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteMeshType = SpriteMeshType.FullRect;
            if (grounded)
            {
                settings.spriteAlignment = (int)SpriteAlignment.Custom;
                settings.spritePivot = new Vector2(.5f, 0f);
            }
            importer.SetTextureSettings(settings);
            importer.SaveAndReimport();
        }
    }
}

using MedievalDefense.Application;
using MedievalDefense.Presentation;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace MedievalDefense.Tests.EditMode
{
    public class RegionalEnvironmentCatalogTests
    {
        [Test]
        public void AllTwelveAuthoredMapsResolveCompleteRegionalThemes()
        {
            foreach (var region in new[] { "greenlands", "frostlands", "ashlands" })
                for (int number = 1; number <= 4; number++)
                {
                    string path = "Assets/_Project/Data/M7_Campaign/Maps/" +
                        region + "_" + number.ToString("00") + "_map.asset";
                    var map = AssetDatabase.LoadAssetAtPath<MapDefinition>(path);
                    Assert.IsNotNull(map, path);
                    map.Validate();
                    var theme = RegionalEnvironmentCatalog.Resolve(map);
                    Assert.IsNotNull(theme, path);
                    Assert.AreEqual(region, theme.RegionId);
                    Assert.IsNotNull(theme.Ground, path);
                    Assert.IsNotNull(theme.Road, path);
                    Assert.IsNotNull(theme.Castle, path);
                    Assert.IsNotNull(theme.Entrance, path);
                    Assert.IsNotNull(theme.Tree, path);
                    Assert.IsNotNull(theme.Rock, path);
                    Assert.IsNotNull(theme.Brush, path);
                    Assert.IsNotNull(theme.Crystal, path);
                    Assert.IsNotNull(theme.RockAlt, path);
                    if (region != "ashlands") Assert.IsNotNull(theme.TreeAlt, path);
                    if (region == "ashlands")
                    {
                        Assert.IsNotNull(theme.ObstacleCompact, path);
                        Assert.IsNotNull(theme.ObstacleWide, path);
                        Assert.IsNotNull(theme.ObstacleTall, path);
                    }
                }
            Assert.IsNull(RegionalEnvironmentCatalog.Resolve("unrecognized"));
            Assert.IsNull(RegionalEnvironmentCatalog.Resolve((MapDefinition)null));
        }

        [Test]
        public void RegionalTexturesUseFullRectRepeatAndMobileSizedImports()
        {
            foreach (var region in new[] { "greenlands", "frostlands", "ashlands" })
            {
                var theme = RegionalEnvironmentCatalog.Resolve(region);
                AssertImport(theme.Ground, TextureWrapMode.Repeat, true);
                AssertImport(theme.Road, TextureWrapMode.Repeat, region != "greenlands");
                AssertImport(theme.Castle, TextureWrapMode.Clamp, false);
                AssertImport(theme.Entrance, TextureWrapMode.Clamp, false);
                AssertImport(theme.Tree, TextureWrapMode.Clamp, false);
                AssertImport(theme.Rock, TextureWrapMode.Clamp, false);
                AssertImport(theme.Brush, TextureWrapMode.Clamp, false);
                if (theme.Crystal != null) AssertImport(theme.Crystal, TextureWrapMode.Clamp, false);
                if (theme.TreeAlt != null) AssertImport(theme.TreeAlt, TextureWrapMode.Clamp, false);
                AssertImport(theme.RockAlt, TextureWrapMode.Clamp, false);
                if (region == "ashlands")
                {
                    AssertImport(theme.ObstacleCompact, TextureWrapMode.Clamp, false);
                    AssertImport(theme.ObstacleWide, TextureWrapMode.Clamp, false);
                    AssertImport(theme.ObstacleTall, TextureWrapMode.Clamp, false);
                }
            }
        }

        private static void AssertImport(Sprite sprite, TextureWrapMode wrap, bool fullRect)
        {
            Assert.IsNotNull(sprite);
            var importer = AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(sprite)) as TextureImporter;
            Assert.IsNotNull(importer, sprite.name);
            Assert.AreEqual(TextureImporterType.Sprite, importer.textureType, sprite.name);
            Assert.AreEqual(wrap, importer.wrapMode, sprite.name);
            Assert.IsFalse(importer.mipmapEnabled, sprite.name);
            Assert.AreEqual(FilterMode.Bilinear, importer.filterMode, sprite.name);
            Assert.LessOrEqual(sprite.texture.width, 512, sprite.name);
            Assert.LessOrEqual(sprite.texture.height, 512, sprite.name);
            if (fullRect)
            {
                var settings = new TextureImporterSettings();
                importer.ReadTextureSettings(settings);
                Assert.AreEqual(SpriteMeshType.FullRect, settings.spriteMeshType, sprite.name);
            }
        }
    }
}

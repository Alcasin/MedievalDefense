using MedievalDefense.Application;
using MedievalDefense.Presentation;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace MedievalDefense.Tests.EditMode
{
    public class M11PrototypeArtTests
    {
        [Test]
        public void PrototypeSpritesAreImportedAsReadableScaleVisualAssets()
        {
            foreach (var name in new[] { "Grass", "Road", "Castle", "Entrance", "Tree",
                "Flowers", "Rock", "ArcherTower", "Goblin", "Arrow" })
            {
                var sprite = M11PrototypeArt.Sprite(name);
                Assert.IsNotNull(sprite, name);
                Assert.AreEqual(256, sprite.pixelsPerUnit, name);
                Assert.Greater(sprite.texture.width, 0, name);
                Assert.LessOrEqual(sprite.texture.width, 512, name);
                var path = AssetDatabase.GetAssetPath(sprite);
                var importer = AssetImporter.GetAtPath(path) as TextureImporter;
                Assert.IsNotNull(importer, name);
                Assert.AreEqual(TextureImporterType.Sprite, importer.textureType, name);
                Assert.IsFalse(importer.mipmapEnabled, name);
                Assert.AreEqual(FilterMode.Bilinear, importer.filterMode, name);
            }
        }

        [Test]
        public void PrototypeIsLimitedToAuthoredGreenlandsOneMap()
        {
            var first = AssetDatabase.LoadAssetAtPath<MapDefinition>(
                "Assets/_Project/Data/M7_Campaign/Maps/greenlands_01_map.asset");
            var second = AssetDatabase.LoadAssetAtPath<MapDefinition>(
                "Assets/_Project/Data/M7_Campaign/Maps/greenlands_02_map.asset");
            Assert.IsTrue(M11PrototypeArt.Applies(first));
            Assert.IsFalse(M11PrototypeArt.Applies(second));
            Assert.IsFalse(M11PrototypeArt.Applies(null));
            Assert.AreEqual(new Rect(-2.55f, -3.35f, 5.1f, 7f), first.Battlefield);
            Assert.AreEqual(.25f, first.RoadHalfWidth);
            Assert.AreEqual(new Vector2(0, 2.6f), first.CastlePosition);
        }
    }
}

using MedievalDefense.Presentation;
using System.IO;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace MedievalDefense.Tests.EditMode
{
    public class TowerVisualCatalogTests
    {
        [Test]
        public void AllFortyNineValidConfigurationsResolveAndPathsHaveDifferentArt()
        {
            int count = 0;
            foreach (var family in TowerVisualCatalog.Families)
            {
                var basic = TowerVisualCatalog.Resolve(family, 1, "");
                Assert.IsNotNull(basic, family);
                for (int level = 1; level <= 3; level++)
                {
                    Assert.AreSame(basic, TowerVisualCatalog.Resolve(family, level, ""), family + level);
                    count++;
                }
                var a = TowerVisualCatalog.Resolve(family, 4, "A");
                var b = TowerVisualCatalog.Resolve(family, 4, "B");
                Assert.IsNotNull(a, family + " A");
                Assert.IsNotNull(b, family + " B");
                Assert.AreNotSame(basic, a, family);
                Assert.AreNotSame(basic, b, family);
                Assert.AreNotSame(a, b, family);
                Assert.AreSame(a, TowerVisualCatalog.Resolve(family, 5, "A"));
                Assert.AreSame(b, TowerVisualCatalog.Resolve(family, 5, "B"));
                count += 4;
            }
            Assert.AreEqual(49, count);
            Assert.IsNull(TowerVisualCatalog.Resolve("unknown", 1, ""));
            Assert.IsNull(TowerVisualCatalog.Resolve("archer", 4, ""));
            Assert.IsNull(TowerVisualCatalog.Resolve("archer", 2, "A"));
        }

        [Test]
        public void ImportedArtAndTiledGrassUseExpectedSpriteSettings()
        {
            foreach (var family in TowerVisualCatalog.Families)
                foreach (var path in new[] { "", "A", "B" })
                {
                    var sprite = TowerVisualCatalog.Resolve(family, path == "" ? 1 : 4, path);
                    Assert.AreEqual(256, sprite.pixelsPerUnit, family + path);
                    Assert.LessOrEqual(sprite.texture.width, 512);
                    var importer = AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(sprite)) as TextureImporter;
                    Assert.IsNotNull(importer);
                    Assert.AreEqual(TextureImporterType.Sprite, importer.textureType);
                    Assert.IsFalse(importer.mipmapEnabled);
                }
            Assert.IsNotNull(TowerVisualCatalog.Reinforcement);
            Assert.IsNotNull(TowerVisualCatalog.Pennants);
            Assert.IsNotNull(TowerVisualCatalog.Crown);
            var grass = AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(M11PrototypeArt.Sprite("Grass"))) as TextureImporter;
            var settings = new TextureImporterSettings();
            grass.ReadTextureSettings(settings);
            Assert.AreEqual(SpriteMeshType.FullRect, settings.spriteMeshType);
        }

        [Test]
        public void ApplyingArtLeavesFallbackWhenMissingAndCreatesOnlyNeededDetails()
        {
            var view = new GameObject("Art test", typeof(SpriteRenderer));
            var original = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 1, 1), Vector2.one * .5f);
            try
            {
                var renderer = view.GetComponent<SpriteRenderer>();
                renderer.sprite = original;
                TowerVisualCatalog.Apply(view, "missing", 1, "");
                Assert.AreSame(original, renderer.sprite);
                TowerVisualCatalog.Apply(view, "frost", 1, "");
                Assert.AreSame(TowerVisualCatalog.Resolve("frost", 1, ""), renderer.sprite);
                Assert.IsNull(view.transform.Find("Visual Reinforcement"));
                TowerVisualCatalog.Apply(view, "frost", 5, "B");
                Assert.AreSame(TowerVisualCatalog.Resolve("frost", 5, "B"), renderer.sprite);
                Assert.IsTrue(view.transform.Find("Visual Reinforcement").gameObject.activeSelf);
                Assert.IsTrue(view.transform.Find("Visual Pennants").gameObject.activeSelf);
                Assert.IsTrue(view.transform.Find("Visual Crown").gameObject.activeSelf);
            }
            finally { Object.DestroyImmediate(view); Object.DestroyImmediate(original); }
        }

        [Test]
        public void BombArtSuppressesItsLegacyDarkEmblemInPreviewAndBothPaths()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/_Project/Prefabs/Bomb_Placeholder.prefab");
            Assert.IsNotNull(prefab);
            var legacy = prefab.transform.Find("Attack Emblem");
            Assert.IsNotNull(legacy);
            Assert.IsTrue(legacy.gameObject.activeSelf);
            Assert.Less(legacy.GetComponent<SpriteRenderer>().color.maxColorComponent, .3f);
            var view = Object.Instantiate(prefab);
            try
            {
                TowerVisualCatalog.Apply(view, "bomb", 1, "", true);
                Assert.AreSame(TowerVisualCatalog.Resolve("bomb", 1, ""), view.GetComponent<SpriteRenderer>().sprite);
                Assert.IsFalse(view.transform.Find("Attack Emblem").gameObject.activeSelf);
                foreach (var path in new[] { "A", "B" })
                {
                    TowerVisualCatalog.Apply(view, "bomb", 5, path);
                    Assert.AreSame(TowerVisualCatalog.Resolve("bomb", 5, path), view.GetComponent<SpriteRenderer>().sprite);
                    Assert.IsFalse(view.transform.Find("Attack Emblem").gameObject.activeSelf);
                }
            }
            finally { Object.DestroyImmediate(view); }
        }

        [Test]
        public void EveryTowerSuppressesOnlyItsLegacyOverlayAcrossPreviewAndAllConfigurations()
        {
            foreach (var family in TowerVisualCatalog.Families)
            {
                string prefabName = char.ToUpperInvariant(family[0]) + family.Substring(1) + "_Placeholder";
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                    "Assets/_Project/Prefabs/" + prefabName + ".prefab");
                Assert.IsNotNull(prefab, family);
                string overlayName = family == "archer" || family == "cannon" ?
                    "Attack Indicator" : "Attack Emblem";
                var originalOverlay = prefab.transform.Find(overlayName);
                Assert.IsNotNull(originalOverlay, family);
                Assert.IsTrue(originalOverlay.gameObject.activeSelf, family);
                var view = Object.Instantiate(prefab);
                var activeBeam = new GameObject("Functional Attack Beam", typeof(LineRenderer));
                activeBeam.transform.SetParent(view.transform);
                try
                {
                    TowerVisualCatalog.Apply(view, family, 1, "", true);
                    Assert.IsFalse(view.transform.Find(overlayName).gameObject.activeSelf, family + " preview");
                    Assert.IsTrue(activeBeam.activeSelf, family);
                    for (int level = 1; level <= 5; level++)
                    {
                        foreach (var path in level < 4 ? new[] { "" } : new[] { "A", "B" })
                        {
                            TowerVisualCatalog.Apply(view, family, level, path);
                            Assert.AreSame(TowerVisualCatalog.Resolve(family, level, path),
                                view.GetComponent<SpriteRenderer>().sprite, family + level + path);
                            Assert.IsFalse(view.transform.Find(overlayName).gameObject.activeSelf,
                                family + level + path);
                            Assert.IsTrue(activeBeam.activeSelf, family + level + path);
                        }
                    }
                }
                finally { Object.DestroyImmediate(view); }
            }
        }

        [Test]
        public void CroppedSpecializationSpritesHaveNoDetachedArtworkBelowGroundContact()
        {
            foreach (var item in new[]
            {
                (name: "ballista_A", cutoff: 478), (name: "ballista_B", cutoff: 473),
                (name: "cannon_A", cutoff: 484), (name: "frost_B", cutoff: 482)
            })
            {
                string path = "Assets/_Project/Art/Towers/Resources/TowerVisuals/" + item.name + ".png";
                var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                try
                {
                    Assert.IsTrue(texture.LoadImage(File.ReadAllBytes(path)), item.name);
                    var pixels = texture.GetPixels32();
                    for (int y = item.cutoff; y < texture.height; y++)
                        for (int x = 0; x < texture.width; x++)
                            Assert.LessOrEqual(pixels[(texture.height - 1 - y) * texture.width + x].a,
                                20, item.name + " detached pixel at " + x + "," + y);
                }
                finally { Object.DestroyImmediate(texture); }
            }
        }
    }
}

using MedievalDefense.Presentation;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace MedievalDefense.Tests.EditMode
{
    public class EnemyCombatVisualCatalogTests
    {
        [Test]
        public void AllSevenEnemyFamiliesResolvePortraitAssets()
        {
            foreach (var id in EnemyCombatVisualCatalog.EnemyFamilies)
            {
                var sprite = EnemyCombatVisualCatalog.Enemy(id);
                Assert.IsNotNull(sprite, id);
                Assert.AreEqual(256, sprite.pixelsPerUnit, id);
                Assert.Greater(sprite.texture.width, 0, id);
                Assert.LessOrEqual(sprite.texture.width, 512, id);
                Assert.Greater(sprite.texture.height, 0, id);
                Assert.LessOrEqual(sprite.texture.height, 512, id);
                var importer = AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(sprite)) as TextureImporter;
                Assert.IsNotNull(importer, id);
                Assert.IsFalse(importer.mipmapEnabled, id);
                Assert.AreEqual(TextureImporterType.Sprite, importer.textureType, id);
            }
            Assert.AreSame(M11PrototypeArt.Sprite("Goblin"), EnemyCombatVisualCatalog.Enemy("goblin"));
            Assert.IsNull(EnemyCombatVisualCatalog.Enemy("unknown"));
        }

        [Test]
        public void RegionalBossDefinitionsUseSharedVisualIdentity()
        {
            foreach (var region in new[] { "", "_Frostlands", "_Ashlands" })
            {
                var definition = AssetDatabase.LoadAssetAtPath<MedievalDefense.Application.EnemyDefinition>(
                    "Assets/_Project/Data/M5_Enemies/Ogre_Warlord" + region + ".asset");
                Assert.IsNotNull(definition);
                Assert.AreEqual("ogre_warlord", definition.EnemyId);
                Assert.IsNotNull(EnemyCombatVisualCatalog.Enemy(definition.EnemyId));
            }
        }

        [Test]
        public void ArtworkIsIndependentOfCampaignMap()
        {
            var maps = AssetDatabase.FindAssets("t:MapDefinition",
                new[] { "Assets/_Project/Data/M7_Campaign/Maps" });
            Assert.AreEqual(12, maps.Length);
            foreach (var map in maps)
            {
                Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<MedievalDefense.Application.MapDefinition>(
                    AssetDatabase.GUIDToAssetPath(map)));
                foreach (var id in EnemyCombatVisualCatalog.EnemyFamilies)
                    Assert.IsNotNull(EnemyCombatVisualCatalog.Enemy(id), id);
            }
        }

        [Test]
        public void ProjectileAndImpactAssetsResolveWithoutChangingTowerAssets()
        {
            foreach (var id in new[] { "archer", "cannon", "bomb", "tesla", "ballista" })
                Assert.IsNotNull(EnemyCombatVisualCatalog.Projectile(id), id);
            foreach (var name in new[] { "FrostBurst", "FireImpact", "TeslaSpark" })
                Assert.IsNotNull(EnemyCombatVisualCatalog.Effect(name), name);
            Assert.IsNull(EnemyCombatVisualCatalog.Projectile("inferno"));
            Assert.IsNull(EnemyCombatVisualCatalog.Projectile("frost"));
        }

        [Test]
        public void LegacyEnemyMarkersAreHiddenWithoutDisablingFunctionalChildren()
        {
            foreach (var name in new[] { "Goblin", "Skeleton", "Armored_Orc", "Stone_Golem",
                "Troll", "Dark_Shaman", "Ogre_Warlord", "Ogre_Warlord_Frostlands", "Ogre_Warlord_Ashlands" })
            {
                string path = name == "Goblin" ? "Assets/_Project/Data/Goblin.asset" :
                    "Assets/_Project/Data/M5_Enemies/" + name + ".asset";
                var definition = AssetDatabase.LoadAssetAtPath<MedievalDefense.Application.EnemyDefinition>(path);
                Assert.IsNotNull(definition, name);
                var view = Object.Instantiate(definition.PlaceholderPrefab);
                try
                {
                    var cue = new GameObject("Functional Status Cue", typeof(SpriteRenderer));
                    cue.transform.SetParent(view.transform);
                    EnemyCombatVisualCatalog.HideLegacyPlaceholderDetails(view.transform);
                    foreach (var marker in new[] { "Identity Marker", "Armor Plate" })
                    {
                        var child = view.transform.Find(marker);
                        if (child != null) Assert.IsFalse(child.gameObject.activeSelf, name + " " + marker);
                    }
                    Assert.IsTrue(view.GetComponent<SpriteRenderer>().enabled, name);
                    Assert.IsTrue(cue.activeSelf, name);
                }
                finally { Object.DestroyImmediate(view); }
            }
        }
    }
}

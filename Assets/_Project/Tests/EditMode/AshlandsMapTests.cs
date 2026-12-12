using System;
using System.Collections.Generic;
using MedievalDefense.Application;
using MedievalDefense.Domain;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace MedievalDefense.Tests.EditMode
{
    public class AshlandsMapTests
    {
        private static CampaignLevelDefinition[] Levels =>
            AssetDatabase.LoadAssetAtPath<CampaignDefinition>("Assets/_Project/Data/M7_Campaign/M7_Campaign.asset").Validate();

        [Test]
        public void CompleteCampaignHasTwelveDistinctAuthoredMapsAnd164Waves()
        {
            var levels = Levels;
            int[] counts = { 5, 8, 10, 12, 12, 14, 15, 16, 16, 18, 18, 20 };
            var ids = new HashSet<string>();
            int total = 0, ashlands = 0;
            for (int i = 0; i < levels.Length; i++)
            {
                var level = levels[i];
                var map = level.Map;
                Assert.IsNotNull(map);
                Assert.IsTrue(ids.Add(map.MapId));
                Assert.AreEqual(level.LevelId + "_map", map.MapId);
                Assert.AreEqual(counts[i], level.Battle.Waves.Length);
                map.Validate(level.Battle);
                total += counts[i];
                if (i < 8) continue;
                ashlands += counts[i];
                Assert.AreEqual("ashlands", map.RegionId);
                Assert.AreEqual(7, level.AllowedTowers.Length);
                Assert.AreEqual(.25f, map.RoadHalfWidth);
                Assert.AreEqual(new Vector2(0, 2.6f), map.CastlePosition);
                map.BuildRoutes(out var a, out var b);
                Assert.AreEqual(20, level.Battle.ToPlan(a, b).StartingCastleHealth);
                Assert.AreEqual(i == 9 ? 1 : 2, map.Routes.Length);
                Assert.AreEqual(new[] { 0, 2, 0, 1 }[i - 8], map.Obstacles.Length);
                int bossCount = 0;
                var seenEnemies = new HashSet<string>();
                for (int w = 0; w < level.Battle.Waves.Length; w++)
                    foreach (var group in level.Battle.Waves[w].Groups)
                    {
                        var id = group.Enemy.EnemyId;
                        Assert.IsTrue(id == "goblin" || id == "skeleton" || id == "armored_orc" ||
                            id == "stone_golem" || id == "troll" || id == "dark_shaman" ||
                            i == 11 && w == 19 && id == "ogre_warlord", id);
                        seenEnemies.Add(id);
                        if (id == "ogre_warlord") bossCount += group.Count;
                    }
                Assert.AreEqual(i == 11 ? 1 : 0, bossCount);
                if (i == 11)
                    foreach (var normal in new[] { "goblin", "skeleton", "armored_orc", "stone_golem", "troll", "dark_shaman" })
                        Assert.IsTrue(seenEnemies.Contains(normal), normal);
            }
            Assert.AreEqual(72, ashlands);
            Assert.AreEqual(164, total);
        }

        [Test]
        public void AshlandsRoadsAndObstaclesAgreeWithTowerPlacement()
        {
            for (int i = 8; i < 12; i++)
            {
                var map = Levels[i].Map;
                var placement = map.CreatePlacement();
                int legal = 0;
                for (float x = -2.1f; x <= 2.1f; x += .35f)
                    for (float y = -2.9f; y <= 3.2f; y += .35f)
                        if (placement.Check(new Vector2(x, y), .35f, Array.Empty<TowerRuntime>()) == PlacementFailure.None) legal++;
                Assert.GreaterOrEqual(legal, 16, map.MapId);
                foreach (var route in map.Routes)
                {
                    var built = route.Build();
                    Assert.Greater(built.TotalLength, 3);
                    Assert.AreEqual(map.CastlePosition, built.End);
                    Assert.AreNotEqual(PlacementFailure.None,
                        placement.Check(built.Start, .35f, Array.Empty<TowerRuntime>()));
                    for (float d = 0; d <= built.TotalLength; d += .25f)
                        Assert.AreNotEqual(PlacementFailure.None,
                            placement.Check(built.EvaluatePosition(d), .18f, Array.Empty<TowerRuntime>()));
                }
                foreach (var obstacle in map.Obstacles)
                {
                    Assert.AreNotEqual(PlacementFailure.None,
                        placement.Check(obstacle.center, .18f, Array.Empty<TowerRuntime>()));
                    Assert.AreNotEqual(PlacementFailure.None,
                        placement.Check(new Vector2(obstacle.xMin - .15f, obstacle.center.y), .18f, Array.Empty<TowerRuntime>()));
                }
                Assert.AreNotEqual(PlacementFailure.None,
                    placement.Check(map.CastlePosition, .35f, Array.Empty<TowerRuntime>()));
            }
        }
    }
}

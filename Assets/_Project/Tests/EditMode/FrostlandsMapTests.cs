using System;
using System.Collections.Generic;
using MedievalDefense.Application;
using MedievalDefense.Domain;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace MedievalDefense.Tests.EditMode
{
    public class FrostlandsMapTests
    {
        private static CampaignLevelDefinition[] Levels =>
            AssetDatabase.LoadAssetAtPath<CampaignDefinition>("Assets/_Project/Data/M7_Campaign/M7_Campaign.asset").Validate();

        [Test]
        public void AuthoredWaveCountsMapsRostersAndEnemyIntroductionAreStable()
        {
            var levels = Levels;
            var mapIds = new HashSet<string>();
            int authored = 0;
            for (int i = 0; i < 8; i++)
            {
                var map = levels[i].Map;
                Assert.IsNotNull(map);
                Assert.IsTrue(mapIds.Add(map.MapId));
                Assert.AreEqual(levels[i].LevelId + "_map", map.MapId);
                int expected = i < 4 ? new[] { 5, 8, 10, 12 }[i] : new[] { 12, 14, 15, 16 }[i - 4];
                Assert.AreEqual(expected, levels[i].Battle.Waves.Length);
                authored += expected;
                map.Validate(levels[i].Battle);
            }
            Assert.AreEqual(92, authored);
            for (int i = 4; i < 8; i++)
            {
                var level = levels[i];
                Assert.AreEqual("frostlands", level.Map.RegionId);
                Assert.AreEqual(i < 6 ? i + 1 : 7, level.AllowedTowers.Length);
                level.Map.BuildRoutes(out var routeA, out var routeB);
                Assert.AreEqual(20, level.Battle.ToPlan(routeA, routeB).StartingCastleHealth);
                Assert.AreEqual(.25f, level.Map.RoadHalfWidth);
                Assert.AreEqual(new Vector2(0, 2.6f), level.Map.CastlePosition);
                Assert.AreEqual(i < 6 ? 1 : 2, level.Map.Routes.Length);
                int bosses = 0;
                for (int w = 0; w < level.Battle.Waves.Length; w++)
                    foreach (var group in level.Battle.Waves[w].Groups)
                    {
                        string id = group.Enemy.EnemyId;
                        Assert.IsTrue(id == "goblin" || id == "skeleton" || id == "armored_orc" ||
                            id == "stone_golem" || i >= 5 && id == "troll" ||
                            i >= 6 && id == "dark_shaman" || i == 7 && w == 15 && id == "ogre_warlord", id);
                        if (id == "ogre_warlord") bosses += group.Count;
                    }
                Assert.AreEqual(i == 7 ? 1 : 0, bosses);
            }
            for (int i = 8; i < 12; i++)
            { Assert.IsNotNull(levels[i].Map); Assert.AreEqual(new[] { 16, 18, 18, 20 }[i - 8], levels[i].Battle.Waves.Length); }
        }

        [Test]
        public void FrostlandsRoadsAgreeWithPlacementAndLeaveBuildableAreas()
        {
            for (int i = 4; i < 8; i++)
            {
                var map = Levels[i].Map;
                var placement = map.CreatePlacement();
                int legal = 0;
                for (float x = -2.1f; x <= 2.1f; x += .35f)
                    for (float y = -2.9f; y <= 3.2f; y += .35f)
                        if (placement.Check(new Vector2(x, y), .35f, Array.Empty<TowerRuntime>()) == PlacementFailure.None) legal++;
                Assert.GreaterOrEqual(legal, 20, map.MapId);
                foreach (var route in map.Routes)
                {
                    Assert.AreEqual(map.CastlePosition, route.Waypoints[route.Waypoints.Length - 1]);
                    Assert.AreNotEqual(PlacementFailure.None, placement.Check(route.Waypoints[0], .35f, Array.Empty<TowerRuntime>()));
                    var built = route.Build();
                    for (float d = 0; d <= built.TotalLength; d += .2f)
                        Assert.AreNotEqual(PlacementFailure.None,
                            placement.Check(built.EvaluatePosition(d), .18f, Array.Empty<TowerRuntime>()));
                }
                Assert.AreNotEqual(PlacementFailure.None,
                    placement.Check(map.CastlePosition, .35f, Array.Empty<TowerRuntime>()));
            }
        }
    }
}

using System;
using System.Collections.Generic;
using MedievalDefense.Application;
using MedievalDefense.Domain;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace MedievalDefense.Tests.EditMode
{
    public class GreenlandsMapTests
    {
        private CampaignLevelDefinition[] Levels =>
            AssetDatabase.LoadAssetAtPath<CampaignDefinition>("Assets/_Project/Data/M7_Campaign/M7_Campaign.asset").Validate();

        [Test]
        public void FourDistinctMapsHaveExactlyThirtyFiveWavesAndValidGeometry()
        {
            var levels = Levels;
            var ids = new HashSet<string>();
            int total = 0;
            int[] counts = { 5, 8, 10, 12 };
            for (int i = 0; i < 4; i++)
            {
                var map = levels[i].Map;
                Assert.IsNotNull(map); Assert.IsTrue(ids.Add(map.MapId));
                Assert.AreEqual("greenlands", map.RegionId);
                Assert.AreEqual(counts[i], levels[i].Battle.Waves.Length);
                Assert.AreEqual(i + 1, levels[i].AllowedTowers.Length);
                map.Validate(levels[i].Battle);
                map.BuildRoutes(out var a, out var b);
                Assert.AreEqual(map.CastlePosition, a.End);
                Assert.AreEqual(map.CastlePosition, b.End);
                Assert.Greater(a.TotalLength, 3);
                Assert.AreEqual(map.RoadHalfWidth * 2, .5f);
                total += levels[i].Battle.Waves.Length;
            }
            Assert.AreEqual(35, total);
            for (int i = 8; i < 12; i++)
            { Assert.IsNotNull(levels[i].Map); Assert.AreEqual(new[] { 16, 18, 18, 20 }[i - 8], levels[i].Battle.Waves.Length); }
        }

        [Test]
        public void PlacementRejectsRoadSpawnCastleAndBoundsButAllowsMultipleTowers()
        {
            var levels = Levels;
            for (int levelIndex = 0; levelIndex < 4; levelIndex++)
            {
                var level = levels[levelIndex];
                var map = level.Map;
                var placement = map.CreatePlacement();
                var route = map.Routes[0].Build();
                Assert.AreNotEqual(PlacementFailure.None,
                    placement.Check(route.EvaluatePosition(route.TotalLength * .5f), .35f, Array.Empty<TowerRuntime>()));
                Assert.AreNotEqual(PlacementFailure.None,
                    placement.Check(route.Start, .35f, Array.Empty<TowerRuntime>()));
                Assert.AreNotEqual(PlacementFailure.None,
                    placement.Check(map.CastlePosition, .35f, Array.Empty<TowerRuntime>()));
                Assert.AreEqual(PlacementFailure.OutsideBattlefield,
                    placement.Check(new Vector2(4, 0), .35f, Array.Empty<TowerRuntime>()));
                int legal = 0;
                for (float x = -2.1f; x <= 2.1f; x += .35f)
                    for (float y = -2.9f; y <= 3.2f; y += .35f)
                        if (placement.Check(new Vector2(x, y), .35f, Array.Empty<TowerRuntime>()) == PlacementFailure.None)
                            legal++;
                Assert.GreaterOrEqual(legal, 20, map.MapId);
            }
        }

        [Test]
        public void EnemyIntroductionAndFinalBossAreAuthoredCorrectly()
        {
            var levels = Levels;
            for (int i = 0; i < 4; i++)
            {
                int boss = 0;
                foreach (var wave in levels[i].Battle.Waves)
                    foreach (var group in wave.Groups)
                    {
                        Assert.IsTrue(group.RouteId == "route_a" || group.RouteId == "route_b");
                        var id = group.Enemy.EnemyId;
                        Assert.IsTrue(id == "goblin" || i >= 1 && id == "skeleton" ||
                            i >= 2 && id == "armored_orc" || i == 3 && id == "ogre_warlord", id);
                        if (id == "ogre_warlord") boss += group.Count;
                    }
                Assert.AreEqual(i == 3 ? 1 : 0, boss);
            }
            var final = levels[3].Battle.Waves[levels[3].Battle.Waves.Length - 1];
            Assert.AreEqual(1, final.Groups[final.Groups.Length - 1].Count);
            Assert.AreEqual("ogre_warlord", final.Groups[final.Groups.Length - 1].Enemy.EnemyId);
        }

        [Test]
        public void InvalidMapGeometryIsRejected()
        {
            var original = Levels[0].Map;
            var clone = UnityEngine.Object.Instantiate(original);
            try
            {
                var data = new SerializedObject(clone);
                data.FindProperty("roadHalfWidth").floatValue = -1;
                data.ApplyModifiedPropertiesWithoutUndo();
                Assert.Throws<ArgumentException>(() => clone.Validate());
                data.FindProperty("routes").GetArrayElementAtIndex(0)
                    .FindPropertyRelative("routeId").stringValue = "route_a";
                var obstacles = data.FindProperty("obstacles"); obstacles.arraySize = 1;
                obstacles.GetArrayElementAtIndex(0).rectValue = new Rect(-2.05f, -1.5f, .3f, .3f);
                data.ApplyModifiedPropertiesWithoutUndo();
                Assert.Throws<ArgumentException>(() => clone.Validate());
                data.FindProperty("roadHalfWidth").floatValue = .25f;
                data.FindProperty("routes").GetArrayElementAtIndex(0)
                    .FindPropertyRelative("routeId").stringValue = "missing";
                data.ApplyModifiedPropertiesWithoutUndo();
                Assert.Throws<ArgumentException>(() => clone.Validate());
            }
            finally { UnityEngine.Object.DestroyImmediate(clone); }
        }
    }
}

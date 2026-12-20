using System;
using System.Collections;
using System.IO;
using MedievalDefense.Application;
using MedievalDefense.Domain;
using MedievalDefense.Presentation;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace MedievalDefense.Tests.PlayMode
{
    public class M11PrototypePlayModeTests
    {
        private string directory;
        private static CampaignSelectionController Selection => UnityEngine.Object.FindFirstObjectByType<CampaignSelectionController>();
        private static M3GameController Gameplay => UnityEngine.Object.FindFirstObjectByType<M3GameController>();

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            directory = Path.Combine(Path.GetTempPath(), "MedievalDefense-M11-" + Guid.NewGuid().ToString("N"));
            CampaignRuntime.ResetForTests(directory);
            TutorialPreferences.ConfigureForTests(new MemoryTutorialPreferenceStore());
            TutorialPreferences.SkipAll();
            SceneManager.LoadScene("M7_CampaignSelection");
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            DevelopmentScenes.Load("M6_TowerUpgrades"); yield return null;
            CampaignRuntime.ResetForTests(null);
            TutorialPreferences.ConfigureForTests(null);
            if (Directory.Exists(directory) && Path.GetFileName(directory).StartsWith("MedievalDefense-M11-", StringComparison.Ordinal))
                Directory.Delete(directory, true);
        }

        private static Vector2 LegalArcherPosition()
        {
            for (float y = -2.9f; y <= 3.1f; y += .3f)
                for (float x = -2.1f; x <= 2.1f; x += .3f)
                {
                    var point = new Vector2(x, y);
                    if (Gameplay.Session.Combat.CheckPlacement(Gameplay.Archer.ToStats(), point) == PlacementFailure.None)
                        return point;
                }
            Assert.Fail("No legal Archer position.");
            return default;
        }

        [UnityTest]
        public IEnumerator EveryCampaignMapUsesItsRegionalEnvironmentAndCleansUpOnReturn()
        {
            foreach (var region in new[] { "greenlands", "frostlands", "ashlands" })
                for (int index = 1; index <= 4; index++)
                    Assert.IsTrue(CampaignRuntime.Progression.TryRecordVictory(
                        region + "_" + index.ToString("00"), Guid.NewGuid().ToString("N"),
                        20, 20, out _));
            Selection.Refresh();
            foreach (var region in new[] { "greenlands", "frostlands", "ashlands" })
                for (int index = 1; index <= 4; index++)
                {
                    string id = region + "_" + index.ToString("00");
                    Assert.IsTrue(Selection.Launch(id), id);
                    yield return null;
                    var map = Gameplay.ActiveMap;
                    var theme = RegionalEnvironmentCatalog.Resolve(map);
                    Assert.IsNotNull(theme, id);
                    Assert.AreEqual(region, theme.RegionId, id);
                    var view = GameObject.Find("Loaded Campaign Map " + map.MapId);
                    Assert.IsNotNull(view, id);
                    var ground = view.transform.Find(region == "greenlands" ? "Greenlands Grass" :
                        region == "frostlands" ? "Frostlands Ground" : "Ashlands Ground")
                        .GetComponent<SpriteRenderer>();
                    Assert.AreSame(theme.Ground, ground.sprite, id);
                    Assert.AreEqual(map.Battlefield.center, (Vector2)ground.transform.position, id);
                    Assert.AreEqual(map.Battlefield.size, ground.size, id);
                    Assert.AreSame(theme.Castle, GameObject.Find("Shared Castle Destination")
                        .GetComponent<SpriteRenderer>().sprite, id);
                    Assert.AreEqual(map.CastlePosition,
                        (Vector2)GameObject.Find("Shared Castle Destination").transform.position, id);
                    foreach (var route in map.Routes)
                    {
                        var entrance = GameObject.Find("Spawn " + route.RouteId);
                        Assert.AreSame(theme.Entrance, entrance.GetComponent<SpriteRenderer>().sprite, id);
                        Assert.AreEqual(route.Waypoints[0], (Vector2)entrance.transform.position, id);
                        var road = GameObject.Find("Road " + route.RouteId).GetComponent<LineRenderer>();
                        Assert.AreEqual(map.RoadHalfWidth * 2 - .025f, road.startWidth, .0001f, id);
                        Assert.AreEqual(route.Waypoints.Length, road.positionCount, id);
                        for (int point = 0; point < road.positionCount; point++)
                            Assert.AreEqual((Vector3)route.Waypoints[point], road.GetPosition(point), id);
                    }
                    int decorations = 0;
                    var castleBounds = GameObject.Find("Shared Castle Destination")
                        .GetComponent<SpriteRenderer>().bounds;
                    foreach (Transform child in view.transform)
                        if (child.name.StartsWith("Castle Decoration "))
                        {
                            decorations++;
                            var renderer = child.GetComponent<SpriteRenderer>();
                            Assert.IsNotNull(renderer.sprite, id);
                            var bounds = renderer.bounds;
                            Assert.GreaterOrEqual(BoundsGap(bounds, castleBounds), .099f, id);
                            Assert.Greater(bounds.min.x, map.Battlefield.xMin, id);
                            Assert.Less(bounds.max.x, map.Battlefield.xMax, id);
                            Assert.Greater(bounds.min.y, map.Battlefield.yMin, id);
                            Assert.Less(bounds.max.y, map.Battlefield.yMax, id);
                            foreach (var point in new[] {
                                new Vector2(bounds.min.x, bounds.min.y),
                                new Vector2(bounds.min.x, bounds.max.y),
                                new Vector2(bounds.max.x, bounds.min.y),
                                new Vector2(bounds.max.x, bounds.max.y),
                                new Vector2(bounds.center.x, bounds.center.y) })
                                Assert.AreNotEqual(PlacementFailure.None,
                                    map.CreatePlacement().Check(point, .35f,
                                        Array.Empty<TowerRuntime>()), id);
                        }
                    Assert.LessOrEqual(decorations, 2, id);
                    TestContext.WriteLine(id + ": " + decorations + " castle decorations");
                    string composition = DecorationSignature(view);
                    Gameplay.Retry();
                    Assert.AreEqual(decorations, CountCastleDecorations(view), id);
                    Assert.AreEqual(composition, DecorationSignature(view), id);
                    UnityEngine.Object.FindFirstObjectByType<CampaignBattleController>().ReturnToCampaign();
                    yield return null;
                    Assert.IsNull(GameObject.Find("Loaded Campaign Map " + map.MapId), id);
                }
        }

        [UnityTest]
        public IEnumerator UnknownRegionalArtUsesExistingMapFallbacks()
        {
            Assert.IsTrue(Selection.Launch("greenlands_01"));
            yield return null;
            var fallbackMap = UnityEngine.Object.Instantiate(Gameplay.ActiveMap);
            var field = typeof(MapDefinition).GetField("regionId",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            Assert.IsNotNull(field);
            field.SetValue(fallbackMap, "unknown_region");
            Assert.IsNull(RegionalEnvironmentCatalog.Resolve(fallbackMap));
            var host = new GameObject("Missing Regional Art Test");
            var view = host.AddComponent<CampaignMapView>();
            view.Show(fallbackMap, Gameplay.SquareSprite);
            var mapRoot = host.transform.Find("Loaded Campaign Map " + fallbackMap.MapId);
            Assert.IsNotNull(mapRoot);
            Assert.IsNull(mapRoot.Find("Regional Terrain Edge"));
            Assert.IsNull(mapRoot.Find("Road Edge route_a"));
            Assert.AreSame(Gameplay.SquareSprite,
                mapRoot.Find("Spawn route_a").GetComponent<SpriteRenderer>().sprite);
            Assert.AreSame(Gameplay.SquareSprite,
                mapRoot.Find("Shared Castle Destination").GetComponent<SpriteRenderer>().sprite);
            view.Clear();
            Assert.IsFalse(mapRoot.gameObject.activeSelf);
            UnityEngine.Object.Destroy(host);
            UnityEngine.Object.Destroy(fallbackMap);
        }

        private static int CountCastleDecorations(GameObject view)
        {
            int count = 0;
            foreach (Transform child in view.transform)
                if (child.name.StartsWith("Castle Decoration ")) count++;
            return count;
        }

        private static float BoundsGap(Bounds a, Bounds b)
        {
            float dx = Mathf.Max(0, Mathf.Max(a.min.x - b.max.x, b.min.x - a.max.x));
            float dy = Mathf.Max(0, Mathf.Max(a.min.y - b.max.y, b.min.y - a.max.y));
            return Mathf.Sqrt(dx * dx + dy * dy);
        }

        private static string DecorationSignature(GameObject view)
        {
            string signature = "";
            foreach (Transform child in view.transform)
                if (child.name.StartsWith("Castle Decoration "))
                    signature += child.name + ":" + child.position + ":" + child.localScale + ";";
            return signature;
        }

        [UnityTest]
        public IEnumerator RangeVisualsUseBattlefieldClipWithoutChangingRadiusOrFeedback()
        {
            Assert.IsTrue(Selection.Launch("greenlands_01")); yield return null;
            var bounds = Gameplay.ActiveMap.Battlefield;
            var point = LegalArcherPosition();
            Gameplay.ChooseTower(Gameplay.Archer);
            Gameplay.ProposeAtWorld(point);
            var preview = GameObject.Find("Placement Preview");
            var range = preview.transform.Find("Attack Range").GetComponent<LineRenderer>();
            Assert.AreEqual("MedievalDefense/BattlefieldClippedRange", range.sharedMaterial.shader.name);
            Assert.AreEqual(Gameplay.Archer.ToStats().Range, range.GetPosition(0).x, .001f);
            var block = new MaterialPropertyBlock();
            range.GetPropertyBlock(block);
            var clip = block.GetVector(Shader.PropertyToID("_ClipRect"));
            Assert.AreEqual(new Vector4(bounds.xMin, bounds.yMin, bounds.xMax, bounds.yMax), clip);
            Assert.Greater(range.startColor.g, range.startColor.r);
            Gameplay.ProposeAtWorld(new Vector2(bounds.xMax + 1f, bounds.yMax + 1f));
            Assert.Greater(range.startColor.r, range.startColor.g);
            Gameplay.ProposeAtWorld(point);
            Assert.IsTrue(Gameplay.ConfirmPlacement());
            Gameplay.SelectTowerAt(point);
            var selected = GameObject.Find("Selected Range").GetComponent<LineRenderer>();
            Assert.AreEqual("MedievalDefense/BattlefieldClippedRange", selected.sharedMaterial.shader.name);
            Assert.AreEqual(Gameplay.SelectedTower.Stats.Range, selected.GetPosition(0).x, .001f);
            selected.GetPropertyBlock(block);
            Assert.AreEqual(clip, block.GetVector(Shader.PropertyToID("_ClipRect")));
            Gameplay.CloseTowerManagement();
            Assert.IsNull(GameObject.Find("Selected Range"));
        }

        [UnityTest]
        public IEnumerator EnemyRosterViewsUseArtworkAndResetCuesOnPoolReturn()
        {
            Assert.IsTrue(Selection.Launch("greenlands_01")); yield return null;
            foreach (var id in new[] { "skeleton", "armored_orc", "stone_golem", "troll", "dark_shaman", "ogre_warlord" })
            {
                var lease = Gameplay.Session.Enemies.Spawn(0,
                    new EnemyStats(id, 100, 1, 1, 1, isBoss: id == "ogre_warlord"));
                Gameplay.SimulateFrame(0);
                var renderer = UnityEngine.Object.FindObjectsByType<SpriteRenderer>(FindObjectsSortMode.None);
                GameObject view = null;
                foreach (var item in renderer)
                    if (item.sprite == EnemyCombatVisualCatalog.Enemy(id) && item.gameObject.activeInHierarchy)
                    { view = item.gameObject; break; }
                Assert.IsNotNull(view, id);
                Assert.IsTrue(view.GetComponent<GoblinVisualMotion>().IsInitialized);
                var cues = view.GetComponent<EnemyVisualCues>();
                Assert.IsNotNull(cues);
                Assert.IsTrue(lease.ApplyFreeze(.5f));
                Gameplay.SimulateFrame(0);
                Assert.IsTrue(view.transform.Find("Freeze Cue").gameObject.activeSelf);
                Assert.Greater(view.GetComponent<SpriteRenderer>().color.r, .8f,
                    "Freeze feedback should leave the enemy texture readable.");
                if (id == "ogre_warlord")
                {
                    Assert.IsTrue(Gameplay.Session.Enemies.Damage(lease, 55));
                    Gameplay.SimulateFrame(0);
                    Assert.AreEqual(BossPhase.Enraged, lease.Enemy.Phase);
                    Assert.IsTrue(view.transform.Find("Boss Phase Ring").gameObject.activeSelf);
                    Assert.Greater(view.GetComponent<SpriteRenderer>().color.g, .7f);
                    Assert.IsTrue(Gameplay.Session.Enemies.Damage(lease, 25));
                    Gameplay.SimulateFrame(0);
                    Assert.AreEqual(BossPhase.Berserk, lease.Enemy.Phase);
                }
                lease.Tick(.6f);
                Gameplay.SimulateFrame(0);
                Assert.IsFalse(view.transform.Find("Freeze Cue").gameObject.activeSelf);
                Gameplay.Session.Enemies.KillAll();
                Assert.IsFalse(view.activeSelf);
                Assert.IsFalse(view.GetComponent<GoblinVisualMotion>().IsInitialized);
                Assert.IsFalse(view.transform.Find("Freeze Cue").gameObject.activeSelf);
            }
            Gameplay.Retry();
        }

        [UnityTest]
        public IEnumerator GreenlandsOneUsesAuthoredGeometryAndPrototypeArt()
        {
            Assert.IsTrue(Selection.Launch("greenlands_01")); yield return null;
            var map = Gameplay.ActiveMap;
            Assert.IsTrue(M11PrototypeArt.Applies(map));
            var grass = GameObject.Find("Greenlands Grass").GetComponent<SpriteRenderer>();
            Assert.AreSame(RegionalEnvironmentCatalog.Resolve(map).Ground, grass.sprite);
            Assert.AreEqual(map.Battlefield.size, grass.size);
            Assert.AreEqual((Vector3)map.Battlefield.center, grass.transform.position);
            var originalGrass = GameObject.Find("Battlefield").transform.Find("Grass Placeholder");
            Assert.IsFalse(originalGrass.gameObject.activeSelf);
            var road = GameObject.Find("Road route_a").GetComponent<LineRenderer>();
            var edge = GameObject.Find("Road Edge route_a").GetComponent<LineRenderer>();
            Assert.AreEqual(map.Routes[0].Waypoints.Length, road.positionCount);
            Assert.AreEqual(map.RoadHalfWidth * 2, edge.startWidth);
            Assert.Less(road.startWidth, edge.startWidth);
            for (int i = 0; i < road.positionCount; i++)
                Assert.AreEqual((Vector3)map.Routes[0].Waypoints[i], road.GetPosition(i));
            var castle = GameObject.Find("Shared Castle Destination").GetComponent<SpriteRenderer>();
            Assert.AreSame(M11PrototypeArt.Sprite("Castle"), castle.sprite);
            Assert.AreEqual((Vector3)map.CastlePosition, castle.transform.position);
            Assert.AreSame(M11PrototypeArt.Sprite("Entrance"),
                GameObject.Find("Spawn route_a").GetComponent<SpriteRenderer>().sprite);
            Assert.LessOrEqual(CountCastleDecorations(GameObject.Find("Loaded Campaign Map " + map.MapId)), 2);
        }

        [UnityTest]
        public IEnumerator ArcherGoblinAndArrowVisualsKeepGameplayAndPoolBehavior()
        {
            Assert.IsTrue(Selection.Launch("greenlands_01")); yield return null;
            var position = LegalArcherPosition();
            Gameplay.ChooseTower(Gameplay.Archer);
            Gameplay.ProposeAtWorld(position);
            Assert.AreSame(M11PrototypeArt.Sprite("ArcherTower"),
                GameObject.Find("Placement Preview").GetComponent<SpriteRenderer>().sprite);
            int gold = Gameplay.Session.Wallet.Current;
            Assert.IsTrue(Gameplay.ConfirmPlacement());
            Assert.AreEqual(gold - Gameplay.Archer.ToStats().PurchasePrice, Gameplay.Session.Wallet.Current);
            var tower = GameObject.Find("Archer_Placeholder(Clone)");
            Assert.IsNotNull(tower);
            Assert.AreSame(M11PrototypeArt.Sprite("ArcherTower"), tower.GetComponent<SpriteRenderer>().sprite);
            Assert.IsFalse(tower.transform.Find("Attack Indicator").gameObject.activeSelf);
            Assert.IsNull(tower.transform.Find("Upgrade Marker"));
            Assert.AreEqual(0, tower.GetComponentsInChildren<LineRenderer>().Length,
                "A placed tower must not retain preview or selection lines as children.");
            Assert.IsTrue(Gameplay.Session.StartWave());
            GameObject firstGoblin = null;
            for (int i = 0; i < 120 && firstGoblin == null; i++)
            {
                Gameplay.SimulateFrame(1f / 30f);
                firstGoblin = GameObject.Find("GoblinPlaceholder(Clone)");
            }
            Assert.IsNotNull(firstGoblin);
            Assert.AreSame(M11PrototypeArt.Sprite("Goblin"), firstGoblin.GetComponent<SpriteRenderer>().sprite);
            Assert.LessOrEqual(firstGoblin.GetComponent<SpriteRenderer>().bounds.size.x, .401f);
            var motion = firstGoblin.GetComponent<GoblinVisualMotion>();
            Assert.IsNotNull(motion);
            Assert.IsTrue(motion.IsInitialized);
            GameObject arrow = null;
            for (int i = 0; i < 300 && arrow == null; i++)
            {
                Gameplay.SimulateFrame(1f / 30f);
                arrow = GameObject.Find("Projectile");
            }
            Assert.IsNotNull(arrow, "Archer should fire during ordinary combat.");
            Assert.AreSame(M11PrototypeArt.Sprite("Arrow"), arrow.GetComponent<SpriteRenderer>().sprite);
            Gameplay.Session.Enemies.KillAll();
            Assert.IsFalse(firstGoblin.activeSelf);
            Assert.IsFalse(motion.IsInitialized);
            GameObject reused = null;
            for (int i = 0; i < 120 && reused == null; i++)
            {
                Gameplay.SimulateFrame(1f / 30f);
                if (firstGoblin.activeSelf) reused = firstGoblin;
            }
            Assert.AreSame(firstGoblin, reused, "Goblin view should return from its pool.");
            Assert.AreSame(M11PrototypeArt.Sprite("Goblin"), reused.GetComponent<SpriteRenderer>().sprite);
            Assert.IsTrue(motion.IsInitialized);
            Assert.Less(motion.RenderedDistance, .1f);
        }

        [UnityTest]
        public IEnumerator GoblinVisualFollowsSpeedAndFreezesDuringTacticalPause()
        {
            Assert.IsTrue(Selection.Launch("greenlands_01")); yield return null;
            Assert.IsTrue(Gameplay.Session.StartWave());
            GameObject view = null;
            for (int i = 0; i < 120 && view == null; i++)
            {
                Gameplay.SimulateFrame(1f / 30f);
                view = GameObject.Find("GoblinPlaceholder(Clone)");
            }
            Assert.IsNotNull(view);
            var motion = view.GetComponent<GoblinVisualMotion>();
            var lease = Gameplay.Session.Enemies.Active[0];
            Assert.IsTrue(motion.IsInitialized);
            foreach (int speed in new[] { 1, 2, 3 })
            {
                Assert.IsTrue(Gameplay.Session.SetSpeed(speed));
                for (int i = 0; i < 4; i++) Gameplay.SimulateFrame(.01f);
                Assert.LessOrEqual(lease.Enemy.DistanceTravelled - motion.RenderedDistance, .1f);
                Assert.LessOrEqual(Vector2.Distance(view.transform.position,
                    lease.Enemy.Route.EvaluatePosition(motion.RenderedDistance)), .0121f);
                Vector2 authoritative = lease.Enemy.Position;
                motion.Render(lease, 0, Gameplay.Session.Clock.Accumulator, LevelState.Combat);
                Assert.AreEqual(authoritative, lease.Enemy.Position);
            }
            Assert.IsTrue(Gameplay.Session.Pause());
            var pausedView = view.transform.position;
            var pausedScale = view.transform.localScale;
            var pausedSimulation = lease.Enemy.Position;
            float pausedDistance = lease.Enemy.DistanceTravelled;
            for (int i = 0; i < 8; i++) Gameplay.SimulateFrame(.1f);
            Assert.AreEqual(pausedView, view.transform.position);
            Assert.AreEqual(pausedScale, view.transform.localScale);
            Assert.AreEqual(pausedSimulation, lease.Enemy.Position);
            Assert.IsTrue(Gameplay.Session.Resume());
            Gameplay.SimulateFrame(.1f);
            Assert.Greater(lease.Enemy.DistanceTravelled, pausedDistance);
            Gameplay.Retry();
            Assert.IsFalse(motion.IsInitialized);
            Assert.IsFalse(view.activeSelf);
        }

        [UnityTest]
        public IEnumerator LaterCampaignMapUsesRegionalEnvironmentAndTowerArt()
        {
            Assert.IsTrue(CampaignRuntime.TryRecordVictory("greenlands_01", "m11-unlock", 20, 20, out _));
            Selection.Refresh();
            Assert.IsTrue(Selection.Launch("greenlands_02")); yield return null;
            Assert.IsFalse(M11PrototypeArt.Applies(Gameplay.ActiveMap));
            Assert.AreSame(RegionalEnvironmentCatalog.Resolve(Gameplay.ActiveMap).Ground,
                GameObject.Find("Greenlands Grass").GetComponent<SpriteRenderer>().sprite);
            Assert.IsNotNull(GameObject.Find("Road Edge route_a"));
            Gameplay.ChooseTower(Gameplay.Archer);
            Gameplay.ProposeAtWorld(LegalArcherPosition());
            Assert.AreSame(TowerVisualCatalog.Resolve("archer", 1, ""),
                GameObject.Find("Placement Preview").GetComponent<SpriteRenderer>().sprite);
        }

        [UnityTest]
        public IEnumerator ArcherArtFollowsActualUpgradesAndCleansUpOnSaleAndRetry()
        {
            Assert.IsTrue(Selection.Launch("greenlands_01")); yield return null;
            var session = Gameplay.Session;
            Assert.IsTrue(session.Wallet.TryCredit(10000, "tower-art-test"));
            for (int branch = 0; branch < 2; branch++)
            {
                var point = LegalArcherPosition();
                Gameplay.ChooseTower(Gameplay.Archer);
                Gameplay.ProposeAtWorld(point);
                var preview = GameObject.Find("Placement Preview");
                Assert.AreSame(TowerVisualCatalog.Resolve("archer", 1, ""), preview.GetComponent<SpriteRenderer>().sprite);
                Assert.IsTrue(Gameplay.ConfirmPlacement());
                var tower = session.Combat.Towers[0];
                var view = GameObject.Find("Archer_Placeholder(Clone)");
                Gameplay.SelectTowerAt(point);
                var details = GameObject.Find("Management Details").GetComponent<Text>();
                StringAssert.Contains("LV 1", details.text);
                Assert.IsNotNull(GameObject.Find("Selected Range"));
                Assert.IsNull(view.transform.Find("Upgrade Marker"));
                var baseStats = tower.Stats;
                Assert.IsFalse(Gameplay.UpgradeSelected("bad-id", 1, ""));
                Assert.AreSame(TowerVisualCatalog.Resolve("archer", 1, ""), view.GetComponent<SpriteRenderer>().sprite);
                for (int level = 1; level < 5; level++)
                {
                    string path = level < 3 ? "" : branch == 0 ? "A" : "B";
                    Assert.IsTrue(session.Upgrades.TryNext("archer", level, path, out var upgrade));
                    Assert.IsTrue(Gameplay.UpgradeSelected(upgrade.Id, level, tower.Path));
                    Assert.AreSame(TowerVisualCatalog.Resolve("archer", level + 1, tower.Path),
                        view.GetComponent<SpriteRenderer>().sprite);
                    Assert.IsNull(view.transform.Find("Upgrade Marker"));
                    StringAssert.Contains("LV " + tower.Level + tower.Path, details.text);
                    if (tower.Level >= 4)
                    {
                        Assert.IsTrue(session.Upgrades.TryGet(tower.UpgradeId, out var current));
                        StringAssert.Contains(current.Name.EndsWith(" V", StringComparison.Ordinal) ?
                            current.Name.Substring(0, current.Name.Length - 2) : current.Name, details.text);
                    }
                    Assert.IsNotNull(GameObject.Find("Selected Range"));
                    Assert.AreEqual(baseStats.FootprintRadius, tower.Stats.FootprintRadius);
                    Assert.AreEqual(baseStats.PurchasePrice, tower.Stats.PurchasePrice);
                    if (level >= 1) Assert.IsTrue(view.transform.Find("Visual Reinforcement").gameObject.activeSelf);
                }
                Assert.AreEqual(5, tower.Level);
                Assert.IsTrue(view.transform.Find("Visual Crown").gameObject.activeSelf);
                Gameplay.CloseTowerManagement();
                Assert.IsNull(Gameplay.SelectedTower);
                Assert.IsNull(GameObject.Find("Selected Range"));
                Gameplay.SelectTowerAt(point);
                Assert.IsTrue(Gameplay.SellSelectedTower());
                Assert.IsFalse(view.activeSelf);
                Assert.IsNull(GameObject.Find("Selected Range"));
                yield return null;
                Assert.IsTrue(view == null);
            }
            Gameplay.Retry();
            Assert.IsNull(GameObject.Find("Visual Crown"));
            Assert.IsNull(GameObject.Find("Archer_Placeholder(Clone)"));
            Assert.IsNull(GameObject.Find("Upgrade Marker"));
        }

        [UnityTest]
        public IEnumerator AllSevenTowerPreviewsUseArtOnLaterCampaignMap()
        {
            var progression = CampaignRuntime.Progression;
            for (int i = 0; i < 11; i++)
            {
                string prior = i < 4 ? "greenlands_" + (i + 1).ToString("00") :
                    i < 8 ? "frostlands_" + (i - 3).ToString("00") :
                    "ashlands_" + (i - 7).ToString("00");
                Assert.IsTrue(progression.TryRecordVictory(prior, Guid.NewGuid().ToString("N"), 20, 20, out _));
            }
            Assert.IsTrue(Selection.Launch("ashlands_04")); yield return null;
            Assert.IsFalse(M11PrototypeArt.Applies(Gameplay.ActiveMap));
            Assert.AreEqual(7, Gameplay.ActiveLevel.AvailableTowers.Length);
            foreach (var definition in Gameplay.ActiveLevel.AvailableTowers)
            {
                Gameplay.ChooseTower(definition);
                Gameplay.ProposeAtWorld(Vector2.zero);
                var preview = GameObject.Find("Placement Preview");
                Assert.IsNotNull(preview, definition.TowerId);
                Assert.AreSame(TowerVisualCatalog.Resolve(definition.TowerId, 1, ""),
                    preview.GetComponent<SpriteRenderer>().sprite, definition.TowerId);
                Assert.IsNotNull(preview.transform.Find("Attack Range"));
                Assert.IsNotNull(preview.transform.Find("Footprint"));
                var legacyIndicator = preview.transform.Find("Attack Indicator");
                if (legacyIndicator != null) Assert.IsFalse(legacyIndicator.gameObject.activeSelf);
                Gameplay.CancelPlacement();
                Assert.IsNull(GameObject.Find("Placement Preview"));
            }
        }

        [UnityTest]
        public IEnumerator BombPreviewAndBothUpgradePathsHaveNoDarkLegacyEmblem()
        {
            var progression = CampaignRuntime.Progression;
            for (int i = 0; i < 11; i++)
            {
                string prior = i < 4 ? "greenlands_" + (i + 1).ToString("00") :
                    i < 8 ? "frostlands_" + (i - 3).ToString("00") :
                    "ashlands_" + (i - 7).ToString("00");
                Assert.IsTrue(progression.TryRecordVictory(prior, Guid.NewGuid().ToString("N"), 20, 20, out _));
            }
            Assert.IsTrue(Selection.Launch("ashlands_04")); yield return null;
            TowerDefinition bomb = null;
            foreach (var definition in Gameplay.ActiveLevel.AvailableTowers)
                if (definition.TowerId == "bomb") bomb = definition;
            Assert.IsNotNull(bomb);
            var session = Gameplay.Session;
            Assert.IsTrue(session.Wallet.TryCredit(10000, "bomb-art-test"));
            Vector2 point = default;
            bool found = false;
            for (float y = -2.9f; y <= 3.1f && !found; y += .25f)
                for (float x = -2.1f; x <= 2.1f && !found; x += .25f)
                    if (session.Combat.CheckPlacement(bomb.ToStats(), new Vector2(x, y)) == PlacementFailure.None)
                    { point = new Vector2(x, y); found = true; }
            Assert.IsTrue(found, "No legal Bomb placement point.");
            for (int branch = 0; branch < 2; branch++)
            {
                Gameplay.ChooseTower(bomb);
                Gameplay.ProposeAtWorld(point);
                var preview = GameObject.Find("Placement Preview");
                Assert.AreSame(TowerVisualCatalog.Resolve("bomb", 1, ""), preview.GetComponent<SpriteRenderer>().sprite);
                Assert.IsFalse(preview.transform.Find("Attack Emblem").gameObject.activeSelf);
                Assert.IsNotNull(preview.transform.Find("Attack Range"));
                Assert.IsNotNull(preview.transform.Find("Footprint"));
                Assert.IsTrue(Gameplay.ConfirmPlacement());
                var tower = session.Combat.Towers[0];
                var view = GameObject.Find("Bomb_Placeholder(Clone)");
                Assert.IsNotNull(view);
                Assert.IsFalse(view.transform.Find("Attack Emblem").gameObject.activeSelf);
                Assert.IsNull(view.transform.Find("Upgrade Marker"));
                Gameplay.SelectTowerAt(point);
                Assert.IsNotNull(GameObject.Find("Selected Range"));
                for (int level = 1; level < 5; level++)
                {
                    string nextPath = level < 3 ? "" : branch == 0 ? "A" : "B";
                    Assert.IsTrue(session.Upgrades.TryNext("bomb", level, nextPath, out var upgrade));
                    Assert.IsTrue(Gameplay.UpgradeSelected(upgrade.Id, level, tower.Path));
                    Assert.AreSame(TowerVisualCatalog.Resolve("bomb", tower.Level, tower.Path),
                        view.GetComponent<SpriteRenderer>().sprite);
                    Assert.IsFalse(view.transform.Find("Attack Emblem").gameObject.activeSelf);
                }
                Gameplay.CloseTowerManagement();
                Assert.IsNull(GameObject.Find("Selected Range"));
                Gameplay.SelectTowerAt(point);
                Assert.IsTrue(Gameplay.SellSelectedTower());
                Assert.IsFalse(view.activeSelf);
                yield return null;
                Assert.IsTrue(view == null);
            }
            Gameplay.Retry();
            Assert.IsNull(GameObject.Find("Bomb_Placeholder(Clone)"));
        }
    }
}

using System.Collections;
using MedievalDefense.Application;
using MedievalDefense.Domain;
using MedievalDefense.Presentation;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace MedievalDefense.Tests.PlayMode
{
    public class AdvancedCombatPlayModeTests
    {
        private static IEnumerator Load()
        {
            SceneManager.LoadScene("M4_AdvancedCombat");
            yield return null;
        }

        private static Vector2 FreePosition(LevelSession session, TowerStats stats)
        {
            for (float y = -3f; y <= 3f; y += 0.5f)
                for (float x = -2f; x <= 2f; x += 0.5f)
                    if (session.Combat.CheckPlacement(stats, new Vector2(x, y)) == PlacementFailure.None)
                        return new Vector2(x, y);
            Assert.Fail("No buildable position for " + stats.Id);
            return default;
        }

        private static Vector2 FreeNearRouteStart(LevelSession session, TowerStats stats)
        {
            Vector2 start = default;
            foreach (var authoring in Object.FindObjectsByType<RouteAuthoring>(FindObjectsSortMode.None))
                if (authoring.RouteId == "route_a") start = authoring.BuildRoute().Start;
            Vector2 best = default;
            float closest = float.PositiveInfinity;
            for (float y = -3f; y <= 3f; y += 0.25f)
                for (float x = -2f; x <= 2f; x += 0.25f)
                {
                    var point = new Vector2(x, y);
                    float distance = (point - start).sqrMagnitude;
                    if (distance < closest && session.Combat.CheckPlacement(stats, point) == PlacementFailure.None)
                    { best = point; closest = distance; }
                }
            Assert.Less(closest, stats.Range * stats.Range);
            return best;
        }

        private static TowerStats ShopStats(M3GameController controller, string id)
        {
            foreach (var shop in Object.FindObjectsByType<TowerShopDragSource>(FindObjectsSortMode.None))
            {
                shop.OnPointerClick(new PointerEventData(EventSystem.current) { pointerId = 812 });
                if (controller.PendingTower.TowerId == id) return controller.PendingTower.ToStats();
            }
            Assert.Fail("Missing shop tower: " + id);
            return default;
        }

        private static int VisualCount(string name)
        {
            int count = 0;
            foreach (var line in Object.FindObjectsByType<LineRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (line.name == name) count++;
            return count;
        }

        private static void WaitForPendingSpawns(M3GameController controller)
        {
            var session = controller.Session;
            for (int frame = 0; frame < 500 && session.State == LevelState.Combat && session.Wave.PendingCount > 0; frame++)
                controller.SimulateFrame(0.1f);
            Assert.AreEqual(LevelState.Combat, session.State);
            Assert.AreEqual(0, session.Wave.PendingCount);
        }

        private static void SpawnDurablePair(LevelSession session)
        {
            for (int i = 0; i < 2; i++)
            {
                var enemy = session.Enemies.Spawn(0, new EnemyStats("vfx_fixture", 1000, 1, 0, 0));
                enemy.SetSpeedMultiplier(0);
            }
        }

        [UnityTest]
        public IEnumerator M4SceneHasSevenPurchasableTowersAndReleaseToPlace()
        {
            yield return Load();
            var controller = Object.FindFirstObjectByType<M3GameController>();
            Assert.IsNotNull(controller);
            var session = controller.Session;
            Assert.AreEqual(1700, session.Wallet.Current);
            Assert.AreEqual(30, session.Enemies.Castle.Current);
            Assert.AreEqual(6, session.TotalWaves);
            var shops = Object.FindObjectsByType<TowerShopDragSource>(FindObjectsSortMode.None);
            Assert.AreEqual(7, shops.Length);
            Assert.IsNull(GameObject.Find("CONFIRM"));
            var surface = Object.FindFirstObjectByType<BattlefieldInputSurface>();
            int pointer = 500;
            foreach (var shop in shops)
            {
                shop.OnPointerClick(new PointerEventData(EventSystem.current) { pointerId = pointer++ });
                var definition = controller.PendingTower;
                Assert.IsNotNull(definition);
                var stats = definition.ToStats();
                Vector2 position = FreePosition(session, stats);
                var data = new PointerEventData(EventSystem.current)
                {
                    pointerId = pointer++, position = Camera.main.WorldToScreenPoint(position),
                    pointerCurrentRaycast = new RaycastResult { gameObject = surface.gameObject }
                };
                int before = session.Wallet.Current;
                surface.OnPointerDown(data);
                Assert.AreEqual(before, session.Wallet.Current);
                surface.OnPointerUp(data);
                Assert.AreEqual(before - stats.PurchasePrice, session.Wallet.Current);
                Assert.IsNull(controller.PendingTower);
            }
            Assert.AreEqual(7, session.Combat.ActiveTowerCount);
            Assert.AreEqual(120, session.Wallet.Current);
            var sold = session.Combat.Towers[0];
            int refund = session.GetSaleRefund(sold);
            Assert.IsTrue(session.TrySell(sold, out var credited));
            Assert.AreEqual(refund, credited);
            Assert.AreEqual(120 + refund, session.Wallet.Current);
        }

        [UnityTest]
        public IEnumerator EachNewTowerFiresInTheProductionSimulation()
        {
            var ids = new[] { "bomb", "frost", "tesla", "ballista", "inferno" };
            foreach (string id in ids)
            {
                yield return Load();
                var session = Object.FindFirstObjectByType<M3GameController>().Session;
                TowerStats stats = default;
                bool found = false;
                foreach (var shop in Object.FindObjectsByType<TowerShopDragSource>(FindObjectsSortMode.None))
                {
                    shop.OnPointerClick(new PointerEventData(EventSystem.current) { pointerId = 600 });
                    var selected = Object.FindFirstObjectByType<M3GameController>().PendingTower;
                    if (selected.TowerId != id) continue;
                    stats = selected.ToStats(); found = true; break;
                }
                Assert.IsTrue(found, id);
                var position = FreePosition(session, stats);
                Assert.IsTrue(session.TryPurchase(id, position, out var tower, out var reason), reason.ToString());
                Assert.IsTrue(session.StartWave());
                for (int frame = 0; frame < 1000 && tower.ShotsFired == 0 && session.State != LevelState.Defeat; frame++)
                    session.AdvanceFrame(0.1f);
                Assert.Greater(tower.ShotsFired, 0, id + " never attacked in the M4 level");
            }
        }

        [UnityTest]
        public IEnumerator SixWaveNormalPurchaseStrategyWinsAndNoTowerRunLoses()
        {
            yield return Load();
            var controller = Object.FindFirstObjectByType<M3GameController>();
            var session = controller.Session;
            var positions = new[]
            {
                new Vector2(0, -2.5f), new Vector2(-0.9f, -2.5f), new Vector2(0.9f, -2.5f),
                new Vector2(0, -1.5f), new Vector2(-1.2f, 1.5f), new Vector2(1.9f, 2.4f),
                new Vector2(-1.5f, 2.7f), new Vector2(0.9f, 3.1f), new Vector2(1.6f, -0.3f),
                new Vector2(-1.35f, 0.5f)
            };
            foreach (var position in positions)
                Assert.IsTrue(session.TryPurchase("archer", position, out _, out var reason), reason.ToString());
            Assert.IsTrue(session.StartWave());
            for (int frame = 0; frame < 6000 && session.State != LevelState.Victory && session.State != LevelState.Defeat; frame++)
            {
                if (session.State == LevelState.Preparation) Assert.IsTrue(session.StartWave());
                session.AdvanceFrame(0.1f);
            }
            Debug.Log($"M4 winning run: {session.State}, waves {session.CompletedWaves}, castle {session.Enemies.Castle.Current}, kills {session.Enemies.KilledCount}, escaped {session.Enemies.ReachedCount}.");
            Assert.AreEqual(LevelState.Victory, session.State);
            Assert.AreEqual(6, session.CompletedWaves);
            controller.Retry();
            Assert.AreEqual(1700, session.Wallet.Current);
            Assert.AreEqual(0, session.Combat.ActiveTowerCount);
            Assert.IsTrue(session.StartWave());
            session.SetAutoStart(true);
            for (int frame = 0; frame < 6000 && session.State != LevelState.Defeat; frame++) session.AdvanceFrame(0.1f);
            Assert.AreEqual(LevelState.Defeat, session.State);
            controller.Retry();
            Assert.AreEqual(0, session.Enemies.Pool.InUse);
            Assert.AreEqual(0, session.Combat.ProjectilePool.InUse);
        }

        [UnityTest]
        public IEnumerator InfernoBeamRendersActualStageAndSurvivesTacticalPause()
        {
            yield return Load();
            var controller = Object.FindFirstObjectByType<M3GameController>();
            var session = controller.Session;
            TowerStats inferno = default;
            foreach (var shop in Object.FindObjectsByType<TowerShopDragSource>(FindObjectsSortMode.None))
            {
                shop.OnPointerClick(new PointerEventData(EventSystem.current) { pointerId = 701 });
                if (controller.PendingTower.TowerId == "inferno") inferno = controller.PendingTower.ToStats();
            }
            Assert.AreEqual("inferno", inferno.Id);
            Assert.IsTrue(session.TryPurchase("inferno", FreeNearRouteStart(session, inferno), out var tower, out _));
            var durable = session.Enemies.Spawn(0, new EnemyStats("durable_fixture", 1000, 1, 0, 0));
            durable.SetSpeedMultiplier(0);
            session.Combat.Tick(1f / 30f);
            Assert.IsTrue(session.Combat.TryGetBeam(tower, out var initial, out _));
            Assert.AreSame(durable.Enemy, initial.Enemy);
            Assert.IsTrue(session.StartWave());
            for (int i = 0; i < 50; i++) controller.SimulateFrame(0.1f);
            Assert.IsTrue(session.Combat.TryGetBeam(tower, out var target, out int stage));
            Assert.AreSame(durable.Enemy, target.Enemy);
            Assert.AreEqual(3, stage);
            var outer = GameObject.Find("Inferno Outer").GetComponent<LineRenderer>();
            var inner = GameObject.Find("Inferno Inner").GetComponent<LineRenderer>();
            Assert.IsTrue(outer.gameObject.activeSelf);
            Assert.AreEqual(0.22f, outer.widthMultiplier, 0.001f);
            Assert.AreEqual(0.1f, inner.widthMultiplier, 0.001f);
            Assert.LessOrEqual(outer.startColor.a, .4f);
            Assert.GreaterOrEqual(inner.startColor.a, .88f);
            Assert.AreEqual((Vector3)tower.Position, outer.GetPosition(0));
            Assert.AreEqual((Vector3)target.Enemy.Position, outer.GetPosition(1));
            float health = durable.Enemy.Health;
            Assert.IsTrue(session.Pause());
            controller.SimulateFrame(10);
            Assert.AreEqual(health, durable.Enemy.Health, 0.0001f);
            Assert.IsTrue(outer.gameObject.activeSelf);
            Assert.IsTrue(session.TrySell(tower, out _));
            Assert.IsFalse(session.Combat.TryGetBeam(tower, out _, out _));
            controller.Retry();
            Assert.AreEqual(0, session.Combat.ActiveTowerCount);
        }

        [UnityTest]
        public IEnumerator TeslaArcsExpireInCombatButRemainDuringTacticalPause()
        {
            yield return Load();
            var controller = Object.FindFirstObjectByType<M3GameController>();
            var session = controller.Session;
            var stats = ShopStats(controller, "tesla");
            Assert.IsTrue(session.TryPurchase("tesla", FreeNearRouteStart(session, stats), out _, out _));
            SpawnDurablePair(session);
            Assert.IsTrue(session.StartWave());
            controller.SimulateFrame(1f / 30f);
            Assert.Greater(VisualCount("Tesla Arc"), 0);
            Assert.IsNotNull(GameObject.Find("Tesla Arc"));
            Assert.AreEqual(5, GameObject.Find("Tesla Arc").GetComponent<LineRenderer>().positionCount);
            Assert.AreSame(EnemyCombatVisualCatalog.Effect("TeslaSpark"),
                GameObject.Find("Tesla Spark").GetComponent<SpriteRenderer>().sprite);
            Assert.IsTrue(session.Pause());
            double pausedTime = session.Clock.SimulationTime;
            controller.SimulateFrame(10);
            Assert.AreEqual(pausedTime, session.Clock.SimulationTime);
            Assert.IsNotNull(GameObject.Find("Tesla Arc"));
            Assert.IsTrue(session.Resume());
            controller.SimulateFrame(0.2f);
            Assert.IsNull(GameObject.Find("Tesla Arc"));
            Assert.IsNull(GameObject.Find("Tesla Spark"));
            yield return null;
            Assert.AreEqual(0, VisualCount("Tesla Arc"));
        }

        [UnityTest]
        public IEnumerator TeslaArcsClearAcrossTwoPreparationsAndTowerSales()
        {
            yield return Load();
            var controller = Object.FindFirstObjectByType<M3GameController>();
            var session = controller.Session;
            for (int cycle = 0; cycle < 2; cycle++)
            {
                Assert.IsTrue(session.StartWave());
                WaitForPendingSpawns(controller);
                var stats = ShopStats(controller, "tesla");
                Assert.IsTrue(session.TryPurchase("tesla", FreeNearRouteStart(session, stats), out var tower, out _));
                SpawnDurablePair(session);
                controller.SimulateFrame(1f / 30f);
                Assert.Greater(VisualCount("Tesla Arc"), 0);
                session.Enemies.KillAll();
                controller.SimulateFrame(1f / 30f);
                Assert.AreEqual(LevelState.Preparation, session.State);
                Assert.IsNull(GameObject.Find("Tesla Arc"));
                Assert.IsTrue(session.TrySell(tower, out _));
                yield return null;
                Assert.AreEqual(0, VisualCount("Tesla Arc"));
            }
        }

        [UnityTest]
        public IEnumerator FrostBurstClearsAtPreparationAndBombFlightSurvivesSale()
        {
            yield return Load();
            var controller = Object.FindFirstObjectByType<M3GameController>();
            var session = controller.Session;
            Assert.IsTrue(session.StartWave());
            WaitForPendingSpawns(controller);
            var frost = ShopStats(controller, "frost");
            Assert.IsTrue(session.TryPurchase("frost", FreeNearRouteStart(session, frost), out _, out _));
            SpawnDurablePair(session);
            controller.SimulateFrame(1f / 30f);
            Assert.Greater(VisualCount("Frost Burst"), 0);
            var frostRing = GameObject.Find("Frost Burst").GetComponent<LineRenderer>();
            var frostCrystals = GameObject.Find("Frost Crystals").GetComponent<SpriteRenderer>();
            Assert.LessOrEqual(frostRing.startColor.a, .435f);
            Assert.AreSame(EnemyCombatVisualCatalog.Effect("FrostBurst"), frostCrystals.sprite);
            Assert.LessOrEqual(frostCrystals.color.a, .53f);
            Assert.LessOrEqual(frostCrystals.bounds.size.x, 1.151f);
            float initialOpacity = frostCrystals.color.a;
            Assert.IsTrue(session.Pause());
            controller.SimulateFrame(10f);
            Assert.AreEqual(initialOpacity, frostCrystals.color.a, .0001f);
            Assert.IsTrue(session.Resume());
            controller.SimulateFrame(.08f);
            Assert.Less(frostCrystals.color.a, initialOpacity);
            session.Enemies.KillAll();
            controller.SimulateFrame(1f / 30f);
            Assert.AreEqual(LevelState.Preparation, session.State);
            Assert.IsNull(GameObject.Find("Frost Burst"));
            Assert.IsNull(GameObject.Find("Frost Crystals"));
            yield return null;
            Assert.AreEqual(0, VisualCount("Frost Burst"));

            controller.Retry();
            Assert.IsTrue(session.StartWave());
            WaitForPendingSpawns(controller);
            var bomb = ShopStats(controller, "bomb");
            Assert.IsTrue(session.TryPurchase("bomb", FreeNearRouteStart(session, bomb), out var tower, out _));
            SpawnDurablePair(session);
            controller.SimulateFrame(1f / 30f);
            Assert.AreEqual(1, session.Combat.ActiveProjectileCount);
            Assert.AreSame(EnemyCombatVisualCatalog.Projectile("bomb"),
                GameObject.Find("Projectile").GetComponent<SpriteRenderer>().sprite);
            session.Enemies.KillAll();
            controller.SimulateFrame(1f / 30f);
            Assert.AreEqual(LevelState.Preparation, session.State);
            Assert.AreEqual(1, session.Combat.ActiveProjectileCount);
            Assert.IsTrue(session.TrySell(tower, out _));
            Assert.AreEqual(1, session.Combat.ActiveProjectileCount);
            Assert.IsTrue(session.StartWave());
            controller.SimulateFrame(0.2f);
            Assert.AreEqual(0, session.Combat.ActiveProjectileCount);
            Assert.Greater(VisualCount("Bomb Explosion"), 0);
            Assert.LessOrEqual(GameObject.Find("Bomb Explosion").GetComponent<LineRenderer>().startColor.a, .345f);
            Assert.AreSame(EnemyCombatVisualCatalog.Effect("FireImpact"),
                GameObject.Find("Bomb Fire").GetComponent<SpriteRenderer>().sprite);
            controller.SimulateFrame(0.3f);
            Assert.IsNull(GameObject.Find("Bomb Explosion"));
            Assert.IsNull(GameObject.Find("Bomb Fire"));
            yield return null;
            Assert.AreEqual(0, VisualCount("Bomb Explosion"));
        }

        [UnityTest]
        public IEnumerator DefeatAndRetryImmediatelyRetireTransientEffects()
        {
            yield return Load();
            var controller = Object.FindFirstObjectByType<M3GameController>();
            var session = controller.Session;
            var tesla = ShopStats(controller, "tesla");
            Assert.IsTrue(session.TryPurchase("tesla", FreeNearRouteStart(session, tesla), out _, out _));
            SpawnDurablePair(session);
            Assert.IsTrue(session.StartWave());
            controller.SimulateFrame(1f / 30f);
            Assert.Greater(VisualCount("Tesla Arc"), 0);
            session.Enemies.Castle.ApplyDamage(30);
            Assert.AreEqual(LevelState.Defeat, session.State);
            Assert.IsNull(GameObject.Find("Tesla Arc"));
            controller.Retry();
            Assert.AreEqual(LevelState.Preparation, session.State);
            yield return null;
            Assert.AreEqual(0, VisualCount("Tesla Arc"));
            Assert.AreEqual(0, session.Combat.ProjectilePool.InUse);
        }

        [UnityTest]
        public IEnumerator RetryDuringCombatRetiresAnActiveTeslaArc()
        {
            yield return Load();
            var controller = Object.FindFirstObjectByType<M3GameController>();
            var session = controller.Session;
            var tesla = ShopStats(controller, "tesla");
            Assert.IsTrue(session.TryPurchase("tesla", FreeNearRouteStart(session, tesla), out _, out _));
            SpawnDurablePair(session);
            Assert.IsTrue(session.StartWave());
            controller.SimulateFrame(1f / 30f);
            Assert.Greater(VisualCount("Tesla Arc"), 0);
            controller.Retry();
            Assert.AreEqual(LevelState.Preparation, session.State);
            Assert.IsNull(GameObject.Find("Tesla Arc"));
            yield return null;
            Assert.AreEqual(0, VisualCount("Tesla Arc"));
            Assert.AreEqual(0, session.Enemies.Pool.InUse);
        }

        [UnityTest]
        public IEnumerator FinalWaveVictoryRetiresLastTeslaArc()
        {
            yield return Load();
            var controller = Object.FindFirstObjectByType<M3GameController>();
            var session = controller.Session;
            Assert.IsTrue(session.StartWave());
            for (int frame = 0; frame < 2500; frame++)
            {
                if (session.State == LevelState.Preparation) Assert.IsTrue(session.StartWave());
                controller.SimulateFrame(0.1f);
                if (session.State == LevelState.Combat && session.CurrentWaveNumber < 6)
                    session.Enemies.KillAll();
                if (session.State == LevelState.Combat && session.CurrentWaveNumber == 6 &&
                    session.Wave.PendingCount == 0) break;
            }
            Assert.AreEqual(LevelState.Combat, session.State);
            Assert.AreEqual(6, session.CurrentWaveNumber);
            Assert.AreEqual(0, session.Wave.PendingCount);
            var tesla = ShopStats(controller, "tesla");
            Assert.IsTrue(session.TryPurchase("tesla", FreeNearRouteStart(session, tesla), out _, out _));
            SpawnDurablePair(session);
            controller.SimulateFrame(1f / 30f);
            Assert.Greater(VisualCount("Tesla Arc"), 0);
            session.Enemies.KillAll();
            controller.SimulateFrame(1f / 30f);
            Assert.AreEqual(LevelState.Victory, session.State);
            Assert.IsNull(GameObject.Find("Tesla Arc"));
            yield return null;
            Assert.AreEqual(0, VisualCount("Tesla Arc"));
        }
    }
}

using System;
using System.Collections;
using System.Collections.Generic;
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
    public class TowerUpgradesPlayModeTests
    {
        private static IEnumerator Load()
        {
            DevelopmentScenes.Load("M6_TowerUpgrades");
            yield return null;
        }
        private static Vector2 Place(LevelSession session, string id, Vector2 near, out TowerRuntime tower)
        {
            // Search a stable world-space grid; all purchases go through production placement and wallet checks.
            float best = float.PositiveInfinity; Vector2 chosen = default;
            TowerStats stats = default;
            foreach (var upgrade in session.Upgrades.All)
                if (upgrade.TowerId == id) { stats = upgrade.Stats; break; }
            for (float y = -3.1f; y <= 3.3f; y += .2f)
                for (float x = -2.3f; x <= 2.3f; x += .2f)
                {
                    var point = new Vector2(x, y);
                    float distance = (point - near).sqrMagnitude;
                    if (distance >= best || session.Combat.CheckPlacement(stats, point) != PlacementFailure.None) continue;
                    best = distance; chosen = point;
                }
            Assert.Less(best, float.PositiveInfinity, "No legal placement for " + id);
            Assert.IsTrue(session.TryPurchase(id, chosen, out tower, out var failure), failure.ToString());
            return chosen;
        }
        private static void Upgrade(LevelSession session, TowerRuntime tower, string path, int destination)
        {
            while (tower.Level < destination)
            {
                int level = tower.Level + 1;
                string id = tower.Stats.Id + "_l" + level + (level >= 4 ? path.ToLowerInvariant() : "");
                Assert.IsTrue(session.TryUpgrade(tower, tower.Level, tower.Path, id, out var failure), failure.ToString());
            }
        }
        private static CombatSession Fixture(LevelSession source, string towerId, string path, int level,
            out TowerRuntime tower, out EnemySession enemies)
        {
            var a = new Route("fixture_a", new[] { new Vector2(-5, 0), new Vector2(8, 0) });
            var b = new Route("fixture_b", new[] { new Vector2(-5, 2), new Vector2(8, 2) });
            enemies = new EnemySession(new EnemyStats("dummy", 10000, .01f, 1, 0), a, b, 100);
            var placement = new PlacementValidator(new Rect(-6, -5, 15, 10), new[] { a, b }, .2f,
                Array.Empty<PlacementCircle>(), new PlacementCircle(a.End, .2f), Array.Empty<Rect>());
            var combat = new CombatSession(enemies, placement);
            TowerStats baseline = default;
            foreach (var definition in source.Upgrades.All)
                if (definition.TowerId == towerId && definition.Level == 2)
                { baseline = definition.Stats; break; }
            // Use approved L1 values from a fresh M6 shop definition where possible.
            foreach (var shop in UnityEngine.Object.FindObjectsByType<TowerShopDragSource>(FindObjectsSortMode.None))
            {
                var field = typeof(TowerShopDragSource).GetField("definition", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                var definition = field.GetValue(shop) as TowerDefinition;
                if (definition != null && definition.TowerId == towerId) { baseline = definition.ToStats(); break; }
            }
            Assert.IsTrue(combat.TryPlace(baseline, new Vector2(-3, -1), out tower, out _));
            for (int next = 2; next <= level; next++)
            {
                string id = towerId + "_l" + next + (next >= 4 ? path.ToLowerInvariant() : "");
                Assert.IsTrue(source.Upgrades.TryGet(id, out var upgrade));
                tower.ApplyUpgrade(upgrade.Stats, next, upgrade.Path, upgrade.Id);
            }
            return combat;
        }

        [UnityTest]
        public IEnumerator SceneLoadsCompleteGraphAndUpgradeUiIsWired()
        {
            yield return Load();
            var controller = UnityEngine.Object.FindFirstObjectByType<M3GameController>();
            var session = controller.Session;
            Assert.AreEqual(10, session.TotalWaves);
            Assert.AreEqual(3500, session.Wallet.Current);
            Assert.AreEqual(42, session.Upgrades.All.Count);
            Assert.AreEqual(7, UnityEngine.Object.FindObjectsByType<TowerShopDragSource>(FindObjectsSortMode.None).Length);
            var safe = UnityEngine.Object.FindFirstObjectByType<Canvas>().transform.Find("Safe Area");
            var controls = safe.Find("M4 Gameplay Controls") as RectTransform;
            var shop = controls.Find("M6 Tower Shop") as RectTransform;
            var choices = controls.Find("M6 Tower Management") as RectTransform;
            Assert.IsNotNull(shop);
            Assert.IsNotNull(choices);
            Assert.IsTrue(shop.gameObject.activeSelf);
            Assert.IsFalse(choices.gameObject.activeSelf);
            Assert.IsNotNull(choices.Find("Upgrade A").GetComponent<Button>());
            Assert.IsNotNull(choices.Find("Upgrade B").GetComponent<Button>());
            var boss = safe.Find("Boss Health Area") as RectTransform;
            Assert.IsNotNull(boss);
            Canvas.ForceUpdateCanvases();
            var bossBounds = RectTransformUtility.CalculateRelativeRectTransformBounds(safe, boss);
            var upgradeBounds = RectTransformUtility.CalculateRelativeRectTransformBounds(safe, choices);
            var headerBounds = RectTransformUtility.CalculateRelativeRectTransformBounds(safe, safe.Find("M3 Gameplay HUD") as RectTransform);
            Assert.Greater(bossBounds.min.y, upgradeBounds.max.y);
            Assert.Greater(headerBounds.min.y, bossBounds.max.y);
        }

        [UnityTest]
        public IEnumerator M6ReleaseToPlaceStillBuysExactlyOneTower()
        {
            yield return Load();
            var controller = UnityEngine.Object.FindFirstObjectByType<M3GameController>();
            var shop = UnityEngine.Object.FindFirstObjectByType<TowerShopDragSource>();
            shop.OnPointerClick(new UnityEngine.EventSystems.PointerEventData(UnityEngine.EventSystems.EventSystem.current));
            Assert.IsNotNull(controller.PendingTower);
            Vector2 position = new Vector2(-.1f, -2.1f);
            int before = controller.Session.Wallet.Current;
            int price = controller.PendingTower.ToStats().PurchasePrice;
            Assert.IsTrue(controller.TryBeginPointer(17));
            controller.ProposeAtWorld(position);
            var camera = Camera.main;
            var screen = camera.WorldToScreenPoint(position);
            controller.ReleasePointer(17, screen, true);
            Assert.AreEqual(1, controller.Session.Combat.ActiveTowerCount);
            Assert.AreEqual(before - price, controller.Session.Wallet.Current);
            controller.ReleasePointer(17, screen, true);
            Assert.AreEqual(1, controller.Session.Combat.ActiveTowerCount);
        }

        [UnityTest]
        public IEnumerator UpgradeButtonsBuySelectedPathAndDisplayMaximumLevel()
        {
            yield return Load();
            var controller = UnityEngine.Object.FindFirstObjectByType<M3GameController>();
            var session = controller.Session;
            var position = Place(session, "archer", Vector2.zero, out var archer);
            controller.SelectTowerAt(position);
            var safe = UnityEngine.Object.FindFirstObjectByType<Canvas>().transform.Find("Safe Area");
            var a = safe.Find("M4 Gameplay Controls/M6 Tower Management/Upgrade A").GetComponent<Button>();
            var b = safe.Find("M4 Gameplay Controls/M6 Tower Management/Upgrade B").GetComponent<Button>();
            Assert.AreEqual(2.5f, GameObject.Find("Selected Range").GetComponent<LineRenderer>().GetPosition(0).x, .001f);
            Assert.IsTrue(a.interactable); a.onClick.Invoke(); Assert.AreEqual(2, archer.Level);
            Assert.AreEqual(archer.Stats.Range, GameObject.Find("Selected Range").GetComponent<LineRenderer>().GetPosition(0).x, .001f);
            a.onClick.Invoke(); Assert.AreEqual(2, archer.Level, "Same-frame duplicate must not buy another level.");
            yield return new WaitForSecondsRealtime(.22f);
            a.onClick.Invoke(); Assert.AreEqual(3, archer.Level);
            Assert.IsTrue(b.gameObject.activeSelf);
            yield return new WaitForSecondsRealtime(.22f);
            b.onClick.Invoke(); Assert.AreEqual("B", archer.Path);
            yield return new WaitForSecondsRealtime(.22f);
            a.onClick.Invoke(); Assert.AreEqual(5, archer.Level);
            Assert.IsFalse(a.interactable);
            Assert.IsFalse(a.gameObject.activeSelf);
            StringAssert.Contains("MAX LEVEL", safe.Find("M4 Gameplay Controls/M6 Tower Management/Management Details")
                .GetComponent<Text>().text);
            Assert.AreEqual(595, session.GetSaleRefund(archer));
        }

        [UnityTest]
        public IEnumerator MarksmanClusterBoltsAndMultiBeamRunThroughProductionCombat()
        {
            yield return Load();
            var source = UnityEngine.Object.FindFirstObjectByType<M3GameController>().Session;
            var marksman = Fixture(source, "archer", "B", 4, out var archer, out var archerEnemies);
            archerEnemies.Spawn(0);
            var shots = new List<float>();
            marksman.ProjectileLaunched += lease => shots.Add(lease.Projectile.Damage);
            for (int i = 0; i < 180; i++) marksman.Tick(1f / 30f);
            Assert.GreaterOrEqual(shots.Count, 5);
            for (int i = 0; i < 5; i++) Assert.AreEqual(i == 4 ? 84 : 48, shots[i], .001f);

            var cluster = Fixture(source, "bomb", "B", 4, out var bomb, out var bombEnemies);
            bombEnemies.Spawn(0);
            int bursts = 0; cluster.AreaTriggered += (_, __, ___) => bursts++;
            for (int i = 0; i < 45 && bursts == 0; i++) cluster.Tick(1f / 30f);
            Assert.AreEqual(1, bursts);
            Assert.AreEqual(3, cluster.PendingClusterCount);
            Assert.IsTrue(cluster.RemoveTower(bomb));
            cluster.Tick(0); Assert.AreEqual(3, cluster.PendingClusterCount);
            for (int i = 0; i < 12; i++) cluster.Tick(1f / 30f);
            Assert.AreEqual(4, bursts);
            Assert.AreEqual(0, cluster.PendingClusterCount);

            var cancelled = Fixture(source, "bomb", "B", 4, out _, out var cancelledEnemies);
            cancelledEnemies.Spawn(0);
            int cancelledBursts = 0; cancelled.AreaTriggered += (_, __, ___) => cancelledBursts++;
            for (int i = 0; i < 45 && cancelledBursts == 0; i++) cancelled.Tick(1f / 30f);
            Assert.AreEqual(3, cancelled.PendingClusterCount);
            cancelled.CancelProjectiles();
            Assert.AreEqual(0, cancelled.PendingClusterCount);
            cancelled.Tick(.5f); Assert.AreEqual(1, cancelledBursts);

            var bolts = Fixture(source, "ballista", "B", 4, out var ballista, out var boltEnemies);
            var boltTarget = boltEnemies.Spawn(0);
            bolts.Tick(1f / 30f);
            Assert.AreEqual(3, bolts.ActiveProjectileCount);
            var first = bolts.Projectiles[0].Projectile.Direction;
            Assert.AreNotEqual(first, bolts.Projectiles[1].Projectile.Direction);
            Assert.IsTrue(bolts.RemoveTower(ballista));
            Assert.AreEqual(3, bolts.ActiveProjectileCount);
            for (int i = 0; i < 20; i++) bolts.Tick(1f / 30f);
            Assert.Less(boltTarget.Enemy.Health, 10000);
            Assert.Greater(ballista.TotalDamageDealt, 0);
            bolts.CancelProjectiles(); Assert.AreEqual(0, bolts.ProjectilePool.InUse);

            var multi = Fixture(source, "inferno", "B", 4, out var inferno, out var beamEnemies);
            beamEnemies.Spawn(0); beamEnemies.Spawn(0); beamEnemies.Spawn(0);
            multi.Tick(.2f);
            var targets = new List<EnemyLease>(); var stages = new List<int>();
            Assert.AreEqual(3, multi.GetBeamTargets(inferno, targets, stages));
            Assert.AreNotEqual(targets[0], targets[1]); Assert.AreNotEqual(targets[1], targets[2]);
            Assert.IsTrue(multi.RemoveTower(inferno));
            Assert.AreEqual(0, multi.GetBeamTargets(inferno, targets, stages));
        }

        [UnityTest]
        public IEnumerator TacticalPauseAllowsUpgradeWithoutAdvancingSimulationAndRetryClearsState()
        {
            yield return Load();
            var session = UnityEngine.Object.FindFirstObjectByType<M3GameController>().Session;
            Place(session, "frost", Vector2.zero, out var tower);
            Assert.IsTrue(session.StartWave());
            session.AdvanceFrame(.5f);
            Assert.IsTrue(session.Pause());
            double time = session.Clock.SimulationTime;
            Assert.IsTrue(session.TryUpgrade(tower, 1, "", "frost_l2", out _));
            Assert.AreEqual(0, session.AdvanceFrame(5));
            Assert.AreEqual(time, session.Clock.SimulationTime);
            Assert.AreEqual(2, tower.Level);
            session.Retry(); Assert.AreEqual(0, session.Combat.ActiveTowerCount);
            Assert.AreEqual(0, session.UpgradesPurchased);
            Assert.AreEqual(3500, session.Wallet.Current);
        }

        [UnityTest]
        public IEnumerator NoDefenseLosesNormally()
        {
            yield return Load();
            var session = UnityEngine.Object.FindFirstObjectByType<M3GameController>().Session;
            session.SetSpeed(3);
            for (int frame = 0; frame < 30000 && session.State != LevelState.Defeat; frame++)
            {
                if (session.State == LevelState.Preparation) Assert.IsTrue(session.StartWave());
                session.AdvanceFrame(1f / 30f);
            }
            Assert.AreEqual(LevelState.Defeat, session.State);
            Assert.Greater(session.Enemies.ReachedCount, 0);
            Debug.Log($"M6 normal loss: waves={session.CompletedWaves}, kills={session.Enemies.KilledCount}, arrivals={session.Enemies.ReachedCount}, castle={session.Enemies.Castle.Current}, earned={session.Wallet.TotalEarned}, spent={session.Wallet.TotalSpent}, gold={session.Wallet.Current}");
        }

        [UnityTest]
        public IEnumerator NormalPurchasesAndUpgradesCanWinAllTenWaves()
        {
            yield return Load();
            var session = UnityEngine.Object.FindFirstObjectByType<M3GameController>().Session;
            session.SetSpeed(3);
            var teslaPosition = Place(session, "tesla", new Vector2(-.9f, -.4f), out var tesla);
            Upgrade(session, tesla, "A", 4);
            var controller = UnityEngine.Object.FindFirstObjectByType<M3GameController>();
            controller.SelectTowerAt(teslaPosition);
            Assert.AreEqual(TowerPanelMode.Management, controller.PanelMode);
            var multiPosition = Place(session, "inferno", new Vector2(.9f, -.4f), out var multi);
            Upgrade(session, multi, "B", 4);
            var frostPosition = Place(session, "frost", new Vector2(0, -2f), out var frost);
            TowerRuntime cannon = null, focused = null;
            Vector2 cannonPosition = default, focusedPosition = default;
            for (int frame = 0; frame < 30000 && session.State != LevelState.Victory &&
                session.State != LevelState.Defeat; frame++)
            {
                if (session.State == LevelState.Preparation)
                {
                    if (multi.Level == 4 && session.Wallet.Current >= 1225) Upgrade(session, multi, "B", 5);
                    if (tesla.Level == 4 && session.Wallet.Current >= 1050) Upgrade(session, tesla, "A", 5);
                    if (cannon == null && session.Wallet.Current >= 1530)
                    {
                        cannonPosition = Place(session, "cannon", new Vector2(-1.2f, 1f), out cannon);
                        Upgrade(session, cannon, "A", 5);
                    }
                    if (focused == null && session.Wallet.Current >= 1750)
                    {
                        focusedPosition = Place(session, "inferno", new Vector2(.7f, 1f), out focused);
                        Upgrade(session, focused, "A", 4);
                    }
                    Assert.IsTrue(session.StartWave());
                }
                session.AdvanceFrame(1f / 30f);
            }
            Debug.Log($"M6 normal win attempt: state={session.State}, waves={session.CompletedWaves}, kills={session.Enemies.KilledCount}, arrivals={session.Enemies.ReachedCount}, castle={session.Enemies.Castle.Current}, earned={session.Wallet.TotalEarned}, spent={session.Wallet.TotalSpent}, gold={session.Wallet.Current}, upgrades={session.UpgradesPurchased}, bossKilled={session.Enemies.KilledCount > 0 && session.CompletedWaves == 10}; towers: Tesla A at {teslaPosition}, Multi Inferno B at {multiPosition}, Frost at {frostPosition}, Siege Cannon A at {cannonPosition}, Focused Inferno A at {focusedPosition}");
            Assert.AreEqual(LevelState.Victory, session.State);
            Assert.IsNull(controller.SelectedTower);
            var controls = UnityEngine.Object.FindFirstObjectByType<Canvas>().transform.Find("Safe Area/M4 Gameplay Controls");
            Assert.IsFalse(controls.Find("M6 Tower Shop").gameObject.activeSelf);
            Assert.IsFalse(controls.Find("M6 Tower Management").gameObject.activeSelf);
            Assert.AreEqual(10, session.CompletedWaves);
            Assert.Greater(session.Enemies.Castle.Current, 0);
            Assert.GreaterOrEqual(session.UpgradesPurchased, 6);
            int terminalGold = session.Wallet.Current;
            Assert.IsFalse(session.TryUpgrade(frost, 1, "", "frost_l2", out var failure));
            Assert.AreEqual(UpgradeFailure.InvalidState, failure);
            Assert.AreEqual(terminalGold, session.Wallet.Current);
        }

        [UnityTest]
        public IEnumerator TwoHundredEnemyFiftyTowerThreeSpeedStressResetsCleanly()
        {
            yield return Load();
            var a = new Route("route_a", new[] { new Vector2(-5, 0), new Vector2(8, 0) });
            var b = new Route("route_b", new[] { new Vector2(-5, 2), new Vector2(8, 2) });
            var levelAsset = new LevelDefinition[1];
            foreach (var candidate in Resources.FindObjectsOfTypeAll<LevelDefinition>())
                if (candidate.DisplayName == "Tower Upgrades Development Level") levelAsset[0] = candidate;
            Assert.IsNotNull(levelAsset[0]);
            var source = levelAsset[0].ToPlan(a, b);
            var types = new Dictionary<string, EnemyStats>();
            foreach (var wave in source.Waves)
                foreach (var group in wave.Groups) types[group.Enemy.Id] = group.Enemy;
            Assert.AreEqual(7, types.Count);
            var groups = new List<SpawnPlan>(); int route = 0;
            foreach (var enemy in types.Values)
            { groups.Add(new SpawnPlan(enemy, 28, 0, 0, route)); route = 1 - route; }
            groups.Add(new SpawnPlan(types["goblin"], 4, 0, 0, 0));
            var wavePlan = new WavePlan("stress", 0, groups.ToArray());
            var plan = new LevelPlan("stress", "Stress", 200000, 10000,
                new[] { wavePlan }, source.Towers, new List<UpgradeSpec>(source.Upgrades.All).ToArray());
            var placement = new PlacementValidator(new Rect(-6, -5, 12, 11), new[] { a, b }, .2f,
                Array.Empty<PlacementCircle>(), new PlacementCircle(a.End, .2f), Array.Empty<Rect>());
            var session = new LevelSession(plan, a, b, placement, 200, 100);
            var ids = new[] { "archer", "cannon", "bomb", "frost", "tesla", "ballista", "inferno" };
            int placed = 0;
            var rows = new[] { -1.1f, 1f, -2.3f, 3.3f, -3.5f, 4.5f, 5.5f };
            foreach (float y in rows)
            {
                if (placed >= 50) break;
                for (float x = -5.2f; x <= 5.2f && placed < 50; x += 1.2f)
                {
                    string id = ids[placed % ids.Length];
                    if (!session.TryPurchase(id, new Vector2(x, y), out var tower, out _)) continue;
                    Upgrade(session, tower, (placed / 7) % 2 == 0 ? "A" : "B", placed < 14 ? 5 : 4);
                    placed++;
                }
            }
            Assert.AreEqual(50, placed);
            Assert.AreEqual(200, wavePlan.TotalEnemies);
            Assert.IsTrue(session.SetSpeed(3));
            int peakConcurrent = 0;
            session.Enemies.Spawned += _ => peakConcurrent = Math.Max(peakConcurrent, session.Enemies.ActiveCount);
            Assert.IsTrue(session.StartWave());
            int peakEnemies = 0, peakProjectiles = 0, peakClusters = 0, frozen = 0, broken = 0;
            for (int frame = 0; frame < 180 && session.State == LevelState.Combat; frame++)
            {
                session.AdvanceFrame(1f / 30f);
                peakEnemies = Math.Max(peakEnemies, session.Enemies.ActiveCount);
                peakProjectiles = Math.Max(peakProjectiles, session.Combat.ActiveProjectileCount);
                peakClusters = Math.Max(peakClusters, session.Combat.PendingClusterCount);
                foreach (var enemy in session.Enemies.Active)
                {
                    if (enemy.Enemy.IsFrozen) frozen++;
                    if (enemy.Enemy.EffectivePhysicalArmor < enemy.Enemy.PhysicalArmor) broken++;
                    Assert.IsFalse(float.IsNaN(enemy.Enemy.Health) || float.IsInfinity(enemy.Enemy.Health));
                    Assert.GreaterOrEqual(enemy.Enemy.Health, 0);
                }
            }
            if (session.State == LevelState.Combat)
            {
                Assert.IsTrue(session.Pause());
                double time = session.Clock.SimulationTime;
                Assert.AreEqual(0, session.AdvanceFrame(2));
                Assert.AreEqual(time, session.Clock.SimulationTime);
                Assert.IsTrue(session.Resume());
            }
            Assert.AreEqual(200, peakConcurrent);
            Assert.Greater(peakProjectiles, 0);
            Assert.Greater(peakClusters, 0);
            Assert.Greater(frozen, 0);
            Assert.Greater(broken, 0);
            Debug.Log($"M6 stress: enemies=200, towers={placed}, peakConcurrent={peakConcurrent}, peakAfterFrames={peakEnemies}, peakProjectiles={peakProjectiles}, peakClusters={peakClusters}, freezeObservations={frozen}, armorBreakObservations={broken}, kills={session.Enemies.KilledCount}, arrivals={session.Enemies.ReachedCount}, state={session.State}");
            session.Retry();
            Assert.AreEqual(0, session.Combat.ActiveTowerCount);
            Assert.AreEqual(0, session.Combat.ActiveProjectileCount);
            Assert.AreEqual(0, session.Combat.PendingClusterCount);
            Assert.AreEqual(0, session.Enemies.Pool.InUse);
            Assert.AreEqual(0, session.Combat.ProjectilePool.InUse);
            Assert.AreEqual(200000, session.Wallet.Current);
        }
    }
}

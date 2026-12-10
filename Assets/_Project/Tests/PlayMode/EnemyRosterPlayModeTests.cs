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
    public class EnemyRosterPlayModeTests
    {
        private static IEnumerator Load()
        {
            SceneManager.LoadScene("M5_EnemyRoster");
            yield return null;
        }

        private static TowerStats Shop(M3GameController controller, string id)
        {
            foreach (var shop in Object.FindObjectsByType<TowerShopDragSource>(FindObjectsSortMode.None))
            {
                shop.OnPointerClick(new UnityEngine.EventSystems.PointerEventData(UnityEngine.EventSystems.EventSystem.current));
                if (controller.PendingTower.TowerId == id) return controller.PendingTower.ToStats();
            }
            Assert.Fail("Tower missing: " + id);
            return default;
        }

        private static Vector2 BuyNearRoute(M3GameController controller, string id, float progress, string routeId = "route_a")
        {
            var session = controller.Session;
            var stats = Shop(controller, id);
            var routes = Object.FindObjectsByType<RouteAuthoring>(FindObjectsSortMode.None);
            Vector2 point = Vector2.zero;
            foreach (var route in routes)
                if (route.RouteId == routeId)
                { var path = route.BuildRoute(); point = path.EvaluatePosition(path.TotalLength * progress); }
            float best = float.PositiveInfinity;
            Vector2 chosen = default;
            for (float y = -3.1f; y <= 3.3f; y += 0.25f)
                for (float x = -2.3f; x <= 2.3f; x += 0.25f)
                {
                    var position = new Vector2(x, y);
                    float distance = (position - point).sqrMagnitude;
                    if (distance >= best || session.Combat.CheckPlacement(stats, position) != PlacementFailure.None) continue;
                    best = distance; chosen = position;
                }
            Assert.Less(best, float.PositiveInfinity, "No placement for " + id);
            Assert.IsTrue(session.TryPurchase(id, chosen, out _, out var reason), reason.ToString());
            return chosen;
        }

        [UnityTest]
        public IEnumerator SceneContainsAllSevenEnemiesAndEightMixedWaves()
        {
            yield return Load();
            var controller = Object.FindFirstObjectByType<M3GameController>();
            var session = controller.Session;
            Assert.AreEqual("M5_EnemyRoster", SceneManager.GetActiveScene().name);
            Assert.AreEqual(8, session.TotalWaves);
            Assert.AreEqual(1700, session.Wallet.Current);
            Assert.AreEqual(30, session.Enemies.Castle.Current);
            Assert.AreEqual(7, Object.FindObjectsByType<TowerShopDragSource>(FindObjectsSortMode.None).Length);
            var level = Resources.FindObjectsOfTypeAll<LevelDefinition>();
            LevelDefinition m5 = null;
            foreach (var candidate in level) if (candidate.DisplayName == "Enemy Roster Development Level") m5 = candidate;
            Assert.IsNotNull(m5);
            var ids = new HashSet<string>();
            var expected = new Dictionary<string, EnemyStats>
            {
                ["goblin"] = new EnemyStats("goblin", 30, 1.4f, 1, 5, collisionRadius: 0.2f),
                ["skeleton"] = new EnemyStats("skeleton", 12, 1.6f, 1, 2, collisionRadius: 0.16f),
                ["armored_orc"] = new EnemyStats("armored_orc", 100, 1, 2, 12, 12, 0.27f),
                ["stone_golem"] = new EnemyStats("stone_golem", 300, 0.65f, 4, 25, 4, 0.38f),
                ["troll"] = new EnemyStats("troll", 160, 0.9f, 3, 16, collisionRadius: 0.3f,
                    regenerationRate: 8, regenerationDelay: 2),
                ["dark_shaman"] = new EnemyStats("dark_shaman", 80, 1.2f, 2, 18, collisionRadius: 0.23f,
                    auraRadius: 1.8f, auraHealingRate: 5, auraHaste: 0.2f),
                ["ogre_warlord"] = new EnemyStats("ogre_warlord", 1500, 0.55f, 20, 100, 10, 0.5f,
                    slowResistance: 0.5f, isBoss: true)
            };
            foreach (var wave in m5.Waves)
                foreach (var group in wave.Groups)
                {
                    string id = group.Enemy.EnemyId;
                    ids.Add(id);
                    Assert.IsNotNull(group.Enemy.PlaceholderPrefab);
                    var actual = group.Enemy.ToStats(); var want = expected[id];
                    Assert.AreEqual(want.MaximumHealth, actual.MaximumHealth);
                    Assert.AreEqual(want.BaseSpeed, actual.BaseSpeed);
                    Assert.AreEqual(want.PhysicalArmor, actual.PhysicalArmor);
                    Assert.AreEqual(want.CastleDamage, actual.CastleDamage);
                    Assert.AreEqual(want.KillReward, actual.KillReward);
                    Assert.AreEqual(want.CollisionRadius, actual.CollisionRadius);
                    Assert.AreEqual(want.RegenerationRate, actual.RegenerationRate);
                    Assert.AreEqual(want.RegenerationDelay, actual.RegenerationDelay);
                    Assert.AreEqual(want.AuraRadius, actual.AuraRadius);
                    Assert.AreEqual(want.AuraHealingRate, actual.AuraHealingRate);
                    Assert.AreEqual(want.AuraHaste, actual.AuraHaste);
                    Assert.AreEqual(want.SlowResistance, actual.SlowResistance);
                    Assert.AreEqual(want.IsBoss, actual.IsBoss);
                    if (actual.IsBoss)
                    {
                        Assert.AreEqual(0.5f, actual.EnrageThreshold);
                        Assert.AreEqual(0.25f, actual.BerserkThreshold);
                        Assert.AreEqual(1.4f, actual.EnrageSpeedMultiplier);
                        Assert.AreEqual(1.8f, actual.BerserkSpeedMultiplier);
                    }
                }
            Assert.AreEqual(7, ids.Count);
            Assert.IsTrue(ids.Contains("goblin")); Assert.IsTrue(ids.Contains("skeleton"));
            Assert.IsTrue(ids.Contains("armored_orc")); Assert.IsTrue(ids.Contains("stone_golem"));
            Assert.IsTrue(ids.Contains("troll")); Assert.IsTrue(ids.Contains("dark_shaman"));
            Assert.IsTrue(ids.Contains("ogre_warlord"));
            Assert.IsTrue(controller.Session.UpcomingWave.TotalEnemies > 0);
        }

        [UnityTest]
        public IEnumerator ProductionSimulationSupportsTrollShamanBossPauseAndRetry()
        {
            yield return Load();
            var controller = Object.FindFirstObjectByType<M3GameController>(); var session = controller.Session;
            var stats = new EnemyStats("troll", 160, 0.9f, 3, 16, regenerationRate: 8, regenerationDelay: 2);
            var shaman = new EnemyStats("shaman", 80, 1.2f, 2, 18, auraRadius: 1.8f, auraHealingRate: 5, auraHaste: 0.2f);
            var boss = new EnemyStats("boss", 1500, 0.55f, 20, 100, slowResistance: 0.5f, isBoss: true);
            var troll = session.Enemies.Spawn(0, stats); troll.SetSpeedMultiplier(0);
            var source = session.Enemies.Spawn(0, shaman); source.SetSpeedMultiplier(0);
            var leader = session.Enemies.Spawn(1, boss); leader.SetSpeedMultiplier(0);
            troll.TakeDamage(40); leader.TakeDamage(800);
            Assert.IsTrue(session.StartWave());
            controller.SimulateFrame(0.1f);
            Assert.Greater(troll.Enemy.Haste, 0);
            Assert.Greater(troll.Enemy.Health, 120);
            Assert.AreEqual(BossPhase.Enraged, leader.Enemy.Phase);
            var bar = GameObject.Find("Boss Health Bar");
            Assert.IsNotNull(bar);
            var fill = bar.transform.Find("Fill").GetComponent<Image>();
            Assert.AreEqual(leader.Enemy.Health / leader.Enemy.MaximumHealth, fill.fillAmount, 0.0001f);
            Assert.AreEqual(100, leader.Heal(100));
            controller.SimulateFrame(0);
            Assert.AreEqual(leader.Enemy.Health / leader.Enemy.MaximumHealth, fill.fillAmount, 0.0001f);
            float health = troll.Enemy.Health;
            Assert.IsTrue(session.Pause()); controller.SimulateFrame(10);
            Assert.AreEqual(health, troll.Enemy.Health, 0.0001f);
            Assert.IsNotNull(GameObject.Find("Boss Health Bar"));
            Assert.IsTrue(session.Resume());
            controller.Retry();
            Assert.AreEqual(0, session.Enemies.Pool.InUse);
            Assert.AreEqual(0, session.Combat.ProjectilePool.InUse);
            Assert.IsNull(GameObject.Find("Boss Health Bar"));
            Assert.AreEqual(0, session.Enemies.ActiveCount);
        }

        [UnityTest]
        public IEnumerator PreviewAggregatesArmoredOrcsAndGoblinsAcrossRoutes()
        {
            yield return Load();
            var controller = Object.FindFirstObjectByType<M3GameController>(); var session = controller.Session;
            for (int wave = 1; wave <= 2; wave++)
            {
                Assert.IsTrue(session.StartWave());
                for (int frame = 0; frame < 500 && session.State == LevelState.Combat; frame++)
                { controller.SimulateFrame(0.1f); session.Enemies.KillAll(); }
                Assert.AreEqual(LevelState.Preparation, session.State);
            }
            Text preview = null;
            foreach (var label in Object.FindObjectsByType<Text>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (label.gameObject.scene == SceneManager.GetActiveScene() && label.text.Contains("UPCOMING WAVE 3"))
                { preview = label; break; }
            Assert.IsNotNull(preview);
            StringAssert.Contains("4 Armored Orc", preview.text);
            StringAssert.Contains("6 Goblin", preview.text);
            Assert.AreEqual(10, session.UpcomingWave.TotalEnemies);
        }

        [UnityTest]
        public IEnumerator ControllerDestructionRemovesBossHudAndSupportAura()
        {
            yield return Load();
            var controller = Object.FindFirstObjectByType<M3GameController>();
            var session = controller.Session;
            session.Enemies.Spawn(0, new EnemyStats("ogre_warlord", 1500, 0.55f, 20, 100, isBoss: true));
            session.Enemies.Spawn(1, new EnemyStats("dark_shaman", 80, 1.2f, 2, 18,
                auraRadius: 1.8f, auraHealingRate: 5, auraHaste: 0.2f));
            controller.SimulateFrame(0);
            Assert.IsNotNull(GameObject.Find("Boss Health Bar"));
            Assert.IsNotNull(GameObject.Find("Support Aura"));
            Object.Destroy(controller);
            yield return null;
            Assert.IsNull(GameObject.Find("Boss Health Bar"));
            Assert.IsNull(GameObject.Find("Support Aura"));
        }

        [UnityTest]
        public IEnumerator EightWaveNormalPurchasesWinAndNoTowerRunLoses()
        {
            yield return Load();
            var controller = Object.FindFirstObjectByType<M3GameController>(); var session = controller.Session;
            var bossPhases = new List<BossPhase>();
            EnemyOutcome bossOutcome = EnemyOutcome.None;
            session.Enemies.BossPhaseChanged += (lease, phase) => bossPhases.Add(phase);
            session.Enemies.Removed += (lease, outcome) =>
            {
                if (!lease.IsCurrent || !lease.Enemy.IsBoss) return;
                bossOutcome = outcome;
                Debug.Log($"M5 boss outcome: {outcome}, health {lease.Enemy.Health:0.0}, phase {lease.Enemy.Phase}");
            };
            var purchases = new List<string>(); var positions = new List<Vector2>();
            var archerTowers = new List<TowerRuntime>();
            void Buy(string id, float progress, string route = "route_a")
            { positions.Add(BuyNearRoute(controller, id, progress, route)); purchases.Add(id); }
            var archerPositions = new[]
            {
                new Vector2(0, -2.5f), new Vector2(-0.9f, -2.5f), new Vector2(0.9f, -2.5f),
                new Vector2(0, -1.5f), new Vector2(-1.2f, 1.5f), new Vector2(1.9f, 2.4f),
                new Vector2(-1.5f, 2.7f), new Vector2(0.9f, 3.1f)
            };
            for (int archerIndex = 0; archerIndex < 6; archerIndex++)
            {
                var position = archerPositions[archerIndex];
                Assert.IsTrue(session.TryPurchase("archer", position, out var archerTower, out var reason), reason.ToString());
                archerTowers.Add(archerTower);
                positions.Add(position); purchases.Add("archer");
            }
            Buy("bomb", 0.35f, "route_b");
            Buy("inferno", 0.45f, "route_a"); Buy("inferno", 0.45f, "route_b");
            Assert.IsTrue(session.StartWave());
            for (int frame = 0; frame < 12000 && session.State != LevelState.Victory && session.State != LevelState.Defeat; frame++)
            {
                if (session.State == LevelState.Preparation)
                {
                    int next = session.CurrentWaveNumber;
                    Debug.Log($"M5 after wave {next - 1}: castle {session.Enemies.Castle.Current}, kills {session.Enemies.KilledCount}, escaped {session.Enemies.ReachedCount}, gold {session.Wallet.Current}");
                    if (next == 8)
                    {
                        for (int i = 0; i < archerTowers.Count; i++) Assert.IsTrue(session.TrySell(archerTowers[i], out _));
                        TowerRuntime bomb = null, tesla = null, oldFrost = null;
                        foreach (var tower in session.Combat.Towers)
                        {
                            if (tower.Stats.Id == "bomb") bomb = tower;
                            else if (tower.Stats.Id == "tesla") tesla = tower;
                            else if (tower.Stats.Id == "frost") oldFrost = tower;
                        }
                        Assert.IsNotNull(bomb);
                        Assert.IsNotNull(tesla);
                        Assert.IsNotNull(oldFrost);
                        Assert.IsTrue(session.TrySell(bomb, out _));
                        Assert.IsTrue(session.TrySell(tesla, out _));
                        Assert.IsTrue(session.TrySell(oldFrost, out _));
                        Buy("frost", 0.35f, "route_a");
                        Buy("frost", 0.75f, "route_a");
                    }
                    if (next == 2 && session.Wallet.Current >= 300) Buy("tesla", 0.55f, "route_b");
                    if (next == 3 && session.Wallet.Current >= 150) Buy("frost", 0.45f, "route_b");
                    if ((next == 4 || next == 6 || next == 8) && session.Wallet.Current >= 350)
                        Buy("inferno", next == 4 ? 0.3f : next == 6 ? 0.65f : 0.8f,
                            next == 6 ? "route_b" : "route_a");
                    if (next == 8)
                    {
                        if (session.Wallet.Current >= 350) Buy("inferno", 0.2f);
                        if (session.Wallet.Current >= 350) Buy("inferno", 0.55f);
                        if (session.Wallet.Current >= 350) Buy("inferno", 0.35f);
                        if (session.Wallet.Current >= 350) Buy("inferno", 0.65f);
                        if (session.Wallet.Current >= 350) Buy("inferno", 0.9f);
                    }
                    Assert.IsTrue(session.StartWave());
                }
                controller.SimulateFrame(0.1f);
            }
            Debug.Log($"M5 winning fixture: {session.State}; waves {session.CompletedWaves}; killed {session.Enemies.KilledCount}; escaped {session.Enemies.ReachedCount}; castle {session.Enemies.Castle.Current}; earned {session.Wallet.TotalEarned}; spent {session.Wallet.TotalSpent}; gold {session.Wallet.Current}; boss {bossOutcome}; phases {string.Join(",", bossPhases)}; towers {string.Join(",", purchases)}; positions {string.Join(",", positions)}");
            Assert.AreEqual(LevelState.Victory, session.State);
            Assert.IsTrue(bossPhases.Contains(BossPhase.Enraged));
            Assert.IsTrue(bossPhases.Contains(BossPhase.Berserk));
            Assert.AreEqual(EnemyOutcome.Died, bossOutcome);
            Assert.IsNull(GameObject.Find("Boss Health Bar"));
            controller.Retry();
            Assert.AreEqual(0, session.Combat.ActiveTowerCount);
            Assert.IsTrue(session.StartWave()); session.SetAutoStart(true);
            for (int frame = 0; frame < 12000 && session.State != LevelState.Defeat; frame++) controller.SimulateFrame(0.1f);
            Assert.AreEqual(LevelState.Defeat, session.State);
            controller.Retry();
            Assert.AreEqual(0, session.Enemies.Pool.InUse);
            Assert.AreEqual(0, session.Combat.ProjectilePool.InUse);
        }
    }
}

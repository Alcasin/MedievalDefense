using System;
using MedievalDefense.Application;
using MedievalDefense.Domain;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace MedievalDefense.Tests.EditMode
{
    public class TowerUpgradeTests
    {
        private static LevelPlan Plan()
        {
            var asset = AssetDatabase.LoadAssetAtPath<LevelDefinition>("Assets/_Project/Data/M6_TowerUpgrades.asset");
            Assert.IsNotNull(asset);
            return asset.ToPlan(A(), B());
        }
        private static Route A() => new Route("route_a", new[] { new Vector2(-5, 0), new Vector2(5, 0) });
        private static Route B() => new Route("route_b", new[] { new Vector2(-5, 2), new Vector2(5, 2) });
        private static LevelSession Session(int gold = 5000)
        {
            var plan = Plan();
            var affordable = new LevelPlan("m6-test", "M6 Test", gold, 30, plan.Waves, plan.Towers,
                new System.Collections.Generic.List<UpgradeSpec>(plan.Upgrades.All).ToArray());
            var placement = new PlacementValidator(new Rect(-6, -5, 12, 10), new[] { A(), B() }, .2f,
                Array.Empty<PlacementCircle>(), new PlacementCircle(A().End, .2f), Array.Empty<Rect>());
            return new LevelSession(affordable, A(), B(), placement);
        }
        private static void Advance(LevelSession session, TowerRuntime tower, string path, int destination)
        {
            for (int level = tower.Level + 1; level <= destination; level++)
            {
                string id = tower.Stats.Id + "_l" + level + (level >= 4 ? path.ToLowerInvariant() : "");
                Assert.IsTrue(session.TryUpgrade(tower, tower.Level, tower.Path, id, out var failure), failure.ToString());
            }
        }
        private static CombatSession CombatFixture(string id, string path, int level,
            out TowerRuntime tower, out EnemySession enemies)
        {
            var plan = Plan(); var a = A(); var b = B();
            enemies = new EnemySession(new EnemyStats("dummy", 1000, .01f, 1, 0), a, b, 100);
            var placement = new PlacementValidator(new Rect(-6, -5, 12, 10), new[] { a, b }, .2f,
                Array.Empty<PlacementCircle>(), new PlacementCircle(a.End, .2f), Array.Empty<Rect>());
            var combat = new CombatSession(enemies, placement);
            TowerStats baseline = default;
            foreach (var candidate in plan.Towers)
                if (candidate.Id == id) baseline = candidate;
            Assert.IsTrue(combat.TryPlace(baseline, new Vector2(-3, -1), out tower, out _));
            for (int next = 2; next <= level; next++)
            {
                string upgradeId = id + "_l" + next + (next >= 4 ? path.ToLowerInvariant() : "");
                Assert.IsTrue(plan.Upgrades.TryGet(upgradeId, out var upgrade));
                tower.ApplyUpgrade(upgrade.Stats, next, upgrade.Path, upgrade.Id);
            }
            return combat;
        }

        [Test]
        public void CompleteGraphContainsFortyNineValidConfigurationsAndExpectedCosts()
        {
            var plan = Plan();
            Assert.AreEqual(7, plan.Towers.Length);
            Assert.AreEqual(42, plan.Upgrades.All.Count);
            foreach (var baseline in plan.Towers)
            {
                for (int level = 2; level <= 5; level++)
                    foreach (var path in level < 4 ? new[] { "" } : new[] { "A", "B" })
                {
                    string id = baseline.Id + "_l" + level + path.ToLowerInvariant();
                    Assert.IsTrue(plan.Upgrades.TryGet(id, out var upgrade), id);
                    Assert.AreEqual(baseline.Id, upgrade.Stats.Id);
                    Assert.AreEqual(baseline.FootprintRadius, upgrade.Stats.FootprintRadius);
                    Assert.AreEqual(Mathf.RoundToInt(baseline.PurchasePrice *
                        (level == 2 ? .8f : level == 3 ? 1.2f : level == 4 ? 2f : 3.5f)), upgrade.Cost);
                }
            }
        }

        [Test]
        public void UpgradeGraphRejectsMissingDuplicateAndInvalidNodes()
        {
            var plan = Plan();
            var all = new System.Collections.Generic.List<UpgradeSpec>(plan.Upgrades.All);
            all.RemoveAt(0);
            Assert.Throws<ArgumentException>(() => new UpgradeCatalog(plan.Towers, all.ToArray()));
            all = new System.Collections.Generic.List<UpgradeSpec>(plan.Upgrades.All);
            all.Add(all[0]);
            Assert.Throws<ArgumentException>(() => new UpgradeCatalog(plan.Towers, all.ToArray()));
            Assert.Throws<ArgumentException>(() => new UpgradeSpec("bad", "archer", "Bad", "", 6, "A", 10, plan.Towers[0]));
            Assert.Throws<ArgumentException>(() => new UpgradeSpec("bad", "archer", "Bad", "", 4, "C", 10, plan.Towers[0]));
            Assert.Throws<ArgumentException>(() => new UpgradeSpec("bad", "archer", "Bad", "", 4, "A", 0, plan.Towers[0]));
            Assert.Throws<ArgumentException>(() => new UpgradeSpec("bad", "cannon", "Bad", "", 4, "A", 10, plan.Towers[0]));
            Assert.Throws<ArgumentOutOfRangeException>(() => new TowerStats("archer", "Bad", float.NaN, .5f, 2.5f, .35f, 12, 100));
            Assert.Throws<ArgumentException>(() => new TowerStats("bomb", "Bad", 18, 1.8f, 2.8f, .45f, 7, 220,
                behavior: AttackBehavior.FixedAreaProjectile, effectRadius: .9f, clusterCount: 3));
        }

        [Test]
        public void AllFourteenPathsCanReachFiveAndRejectCrossPathOrStaleRequests()
        {
            foreach (var baseline in Plan().Towers)
                foreach (var path in new[] { "A", "B" })
            {
                var session = Session();
                Assert.IsTrue(session.TryPurchase(baseline.Id, new Vector2(-2, -2), out var tower, out _));
                int identity = tower.RuntimeId;
                Advance(session, tower, path, 5);
                Assert.AreEqual(5, tower.Level); Assert.AreEqual(path, tower.Path);
                Assert.AreEqual(identity, tower.RuntimeId);
                Assert.AreEqual(new Vector2(-2, -2), tower.Position);
                Assert.IsFalse(session.TryUpgrade(tower, 5, path, baseline.Id + "_l5" + path.ToLowerInvariant(), out _));
                Assert.IsFalse(session.TryUpgrade(tower, 4, path, baseline.Id + "_l5" + (path == "A" ? "b" : "a"), out _));
                Assert.AreEqual(4, session.UpgradesPurchased);
            }
        }

        [Test]
        public void UpgradePaymentInvestmentRefundAndRetryAreConsistent()
        {
            var session = Session(1000);
            Assert.IsTrue(session.TryPurchase("archer", new Vector2(-2, -2), out var tower, out _));
            Assert.IsFalse(session.TryUpgrade(tower, 1, "", "archer_l3", out _));
            Advance(session, tower, "A", 5);
            Assert.AreEqual(150, session.Wallet.Current);
            Assert.AreEqual(850, session.Wallet.TotalSpent);
            Assert.AreEqual(850, session.GetInvestment(tower));
            Assert.AreEqual(595, session.GetSaleRefund(tower));
            Assert.IsFalse(session.TryUpgrade(tower, 4, "A", "archer_l5a", out _));
            Assert.IsTrue(session.TrySell(tower, out var refund)); Assert.AreEqual(595, refund);
            Assert.AreEqual(745, session.Wallet.Current);
            Assert.IsFalse(session.TryUpgrade(tower, 5, "A", "archer_l5a", out _));
            session.Retry(); Assert.AreEqual(1000, session.Wallet.Current);
            Assert.AreEqual(0, session.UpgradesPurchased);
            Assert.IsTrue(session.TryPurchase("archer", new Vector2(-2, -2), out var fresh, out _));
            Assert.AreEqual(1, fresh.Level);
        }

        [Test]
        public void UpgradePreservesCooldownAndProjectilePayload()
        {
            var session = Session();
            Assert.IsTrue(session.TryPurchase("archer", new Vector2(-2, -2), out var tower, out _));
            var enemy = session.Enemies.Spawn(0, new EnemyStats("dummy", 1000, .1f, 1, 0));
            Assert.IsTrue(tower.TryFire());
            tower.AdvanceCooldown(.25f);
            var shot = session.Combat.ProjectilePool.Acquire(tower, enemy);
            Assert.AreEqual(8, shot.Projectile.Damage);
            Assert.IsTrue(session.TryUpgrade(tower, 1, "", "archer_l2", out _));
            Assert.AreEqual(.225f, tower.Cooldown, .0001f);
            Assert.AreEqual(8, shot.Projectile.Damage);
            Assert.AreEqual(8, shot.Projectile.Payload.Damage);
            Assert.AreEqual(11.6f, tower.Stats.Damage, .001f);
            Assert.IsFalse(tower.TryFire());
            session.Combat.ProjectilePool.Release(shot);
        }

        [Test]
        public void ArmorBreakAndFreezeUseIndependentSimulationTimersAndPoolGeneration()
        {
            var route = A(); var pool = new EnemyPool(1);
            var stats = new EnemyStats("orc", 100, 1, 1, 0, physicalArmor: 20);
            var enemy = pool.Acquire(stats, route);
            Assert.IsTrue(enemy.ApplyArmorBreak(1, .3f, 3));
            Assert.IsTrue(enemy.ApplyArmorBreak(2, .45f, 1));
            Assert.AreEqual(11, enemy.Enemy.EffectivePhysicalArmor, .001f);
            enemy.Tick(1.1f); Assert.AreEqual(14, enemy.Enemy.EffectivePhysicalArmor, .001f);
            Assert.IsTrue(enemy.ApplyFreeze(.6f));
            Assert.AreEqual(0, enemy.Enemy.EffectiveSpeed);
            Assert.IsFalse(enemy.ApplyFreeze(.9f));
            enemy.Tick(.6f); Assert.IsFalse(enemy.Enemy.IsFrozen);
            Assert.IsFalse(enemy.ApplyFreeze(.9f));
            enemy.Tick(2.1f); Assert.IsTrue(enemy.ApplyFreeze(.9f));
            pool.Release(enemy);
            var reused = pool.Acquire(stats, route);
            Assert.IsFalse(enemy.IsCurrent); Assert.IsFalse(reused.Enemy.IsFrozen);
            Assert.IsFalse(enemy.ApplyArmorBreak(3, .45f, 4));
            Assert.IsFalse(enemy.ApplyFreeze(.9f));
            Assert.AreEqual(20, reused.Enemy.EffectivePhysicalArmor);
        }

        [Test]
        public void BossFreezeIsQuarterDurationWithLongerImmunity()
        {
            var boss = new EnemyRuntime().Activate(new EnemyStats("boss", 100, 1, 1, 0,
                physicalArmor: 10, isBoss: true), A());
            Assert.IsTrue(boss.ApplyFreeze(.8f));
            Assert.AreEqual(.2f, boss.Enemy.FreezeRemaining, .0001f);
            boss.Tick(.2f); Assert.IsFalse(boss.ApplyFreeze(.8f));
            boss.Tick(3.9f); Assert.IsFalse(boss.ApplyFreeze(.8f));
            boss.Tick(.2f); Assert.IsTrue(boss.ApplyFreeze(.8f));
            Assert.IsTrue(boss.ApplyArmorBreak(1, .45f, 4));
            Assert.AreEqual(5.5f, boss.Enemy.EffectivePhysicalArmor, .001f);
        }

        [Test]
        public void SpecializationDataHasObservableDistinctMechanics()
        {
            var catalog = Plan().Upgrades;
            foreach (var id in new[] { "archer", "cannon", "bomb", "frost", "tesla", "ballista", "inferno" })
            {
                Assert.IsTrue(catalog.TryGet(id + "_l5a", out var a));
                Assert.IsTrue(catalog.TryGet(id + "_l5b", out var b));
                Assert.AreNotEqual(a.Name, b.Name);
                Assert.AreEqual(a.Stats.Behavior, b.Stats.Behavior);
            }
            catalog.TryGet("archer_l5b", out var marksman); Assert.AreEqual(5, marksman.Stats.CriticalEvery);
            catalog.TryGet("cannon_l5b", out var breaker); Assert.AreEqual(.45f, breaker.Stats.ArmorBreakStrength);
            catalog.TryGet("bomb_l5b", out var cluster); Assert.AreEqual(5, cluster.Stats.ClusterCount);
            catalog.TryGet("frost_l5b", out var freeze); Assert.AreEqual(.9f, freeze.Stats.FreezeDuration);
            catalog.TryGet("tesla_l5a", out var chain); Assert.AreEqual(8, chain.Stats.MaxTargets);
            catalog.TryGet("ballista_l5b", out var multi); Assert.AreEqual(3, multi.Stats.BoltCount);
            catalog.TryGet("inferno_l5b", out var beams); Assert.AreEqual(3, beams.Stats.BeamSlots);
        }

        [Test]
        public void UpgradeWorksDuringCombatAndPauseButRejectsUnaffordableAndTerminal()
        {
            var poor = Session(150);
            Assert.IsTrue(poor.TryPurchase("archer", new Vector2(-2, -2), out var first, out _));
            Assert.IsFalse(poor.TryUpgrade(first, 1, "", "archer_l2", out var failure));
            Assert.AreEqual(UpgradeFailure.Unaffordable, failure);
            Assert.AreEqual(1, first.Level); Assert.AreEqual(50, poor.Wallet.Current);
            var session = Session();
            Assert.IsTrue(session.TryPurchase("archer", new Vector2(-2, -2), out var tower, out _));
            Assert.IsTrue(session.StartWave());
            Assert.IsTrue(session.TryUpgrade(tower, 1, "", "archer_l2", out _));
            Assert.IsTrue(session.Pause());
            double time = session.Clock.SimulationTime;
            Assert.IsTrue(session.TryUpgrade(tower, 2, "", "archer_l3", out _));
            Assert.AreEqual(time, session.Clock.SimulationTime);
            session.Enemies.Castle.ApplyDamage(1000);
            Assert.AreEqual(LevelState.Defeat, session.State);
            int gold = session.Wallet.Current;
            Assert.IsFalse(session.TryUpgrade(tower, 3, "", "archer_l4a", out failure));
            Assert.AreEqual(UpgradeFailure.InvalidState, failure);
            Assert.AreEqual(gold, session.Wallet.Current);
            Assert.AreEqual(3, tower.Level);
        }

        [Test]
        public void ArmorBreakerAppliesAfterTriggeringHitAndMagicalDamageStillBypassesArmor()
        {
            var combat = CombatFixture("cannon", "B", 4, out _, out var enemies);
            var target = enemies.Spawn(0, new EnemyStats("orc", 200, .01f, 1, 0, physicalArmor: 20));
            for (int i = 0; i < 10; i++) combat.Tick(1f / 30f);
            Assert.AreEqual(170, target.Enemy.Health, .001f);
            Assert.AreEqual(14, target.Enemy.EffectivePhysicalArmor, .001f);
            Assert.AreEqual(50, DamageResolver.Resolve(50, target.Enemy.EffectivePhysicalArmor, DamageType.Magical));
            for (int i = 0; i < 30; i++) combat.Tick(1f / 30f);
            Assert.AreEqual(134, target.Enemy.Health, .001f);
        }

        [Test]
        public void DeepFreezeStopsMovementAndChainPathsHitDifferentTargetCounts()
        {
            var frost = CombatFixture("frost", "B", 4, out _, out var frostEnemies);
            var target = frostEnemies.Spawn(0);
            frost.Tick(1f / 30f);
            Assert.IsTrue(target.Enemy.IsFrozen);
            float position = target.Enemy.DistanceTravelled;
            for (int i = 0; i < 10; i++) frost.Tick(1f / 30f);
            Assert.AreEqual(position, target.Enemy.DistanceTravelled, .0001f);
            Assert.Greater(target.Enemy.StrongestSlow, 0);

            foreach (var path in new[] { "A", "B" })
            {
                var chain = CombatFixture("tesla", path, 5, out _, out var enemies);
                var leases = new EnemyLease[9];
                for (int i = 0; i < leases.Length; i++) leases[i] = enemies.Spawn(0);
                chain.Tick(1f / 30f);
                int hit = 0;
                foreach (var lease in leases) if (lease.Enemy.Health < 1000) hit++;
                Assert.AreEqual(path == "A" ? 8 : 3, hit);
            }
        }

        [Test]
        public void InfernoUpgradePreservesLockAndConvertsToThreeDistinctBeams()
        {
            var combat = CombatFixture("inferno", "A", 3, out var tower, out var enemies);
            enemies.Spawn(0);
            enemies.Spawn(0); enemies.Spawn(0);
            combat.Tick(2.2f);
            Assert.IsTrue(combat.TryGetBeam(tower, out var locked, out int stage));
            var original = locked; Assert.AreEqual(2, stage);
            var plan = Plan();
            Assert.IsTrue(plan.Upgrades.TryGet("inferno_l4a", out var focused));
            tower.ApplyUpgrade(focused.Stats, 4, "A", focused.Id);
            combat.Tick(.2f);
            Assert.IsTrue(combat.TryGetBeam(tower, out locked, out stage));
            Assert.AreEqual(original, locked); Assert.AreEqual(2, stage);

            var multi = CombatFixture("inferno", "A", 3, out var multiTower, out var multiEnemies);
            multiEnemies.Spawn(0); multiEnemies.Spawn(0); multiEnemies.Spawn(0);
            multi.Tick(2.2f);
            Assert.IsTrue(plan.Upgrades.TryGet("inferno_l4b", out var branch));
            multiTower.ApplyUpgrade(branch.Stats, 4, "B", branch.Id);
            multi.Tick(.2f);
            var targets = new System.Collections.Generic.List<EnemyLease>();
            var stages = new System.Collections.Generic.List<int>();
            Assert.AreEqual(3, multi.GetBeamTargets(multiTower, targets, stages));
            Assert.AreEqual(1, stages[0]);
            Assert.AreNotEqual(targets[0], targets[1]);
            Assert.AreNotEqual(targets[1], targets[2]);
        }

        [Test]
        public void MarksmanFifthLaunchCritsAfterSamePathUpgradeAndSnapshotsDamage()
        {
            var combat = CombatFixture("archer", "B", 4, out var tower, out var enemies);
            var target = enemies.Spawn(0);
            for (int i = 0; i < 4; i++)
            {
                Assert.IsTrue(tower.TryFire());
                tower.AdvanceCooldown(tower.Stats.AttackInterval);
            }
            Assert.AreEqual(4, tower.CriticalSequence);
            var plan = Plan(); Assert.IsTrue(plan.Upgrades.TryGet("archer_l5b", out var upgrade));
            tower.ApplyUpgrade(upgrade.Stats, 5, "B", upgrade.Id);
            Assert.AreEqual(4, tower.CriticalSequence);
            combat.Tick(1f / 30f);
            Assert.AreEqual(5, tower.CriticalSequence);
            Assert.AreEqual(1, combat.ActiveProjectileCount);
            var shot = combat.Projectiles[0];
            Assert.AreEqual(136, shot.Projectile.Damage, .001f);
            Assert.AreEqual(68, shot.Projectile.Payload.Damage, .001f);
            Assert.AreEqual(target, shot.Projectile.Target);
            combat.CancelProjectiles();
        }

        [Test]
        public void RapidArcherShootsMoreOftenAndSiegeCannonRemainsHeavySingleTarget()
        {
            var rapid = CombatFixture("archer", "A", 4, out var rapidTower, out var rapidEnemies);
            rapidEnemies.Spawn(0);
            for (int i = 0; i < 30; i++) rapid.Tick(1f / 30f);
            var marksman = CombatFixture("archer", "B", 4, out var marksmanTower, out var marksmanEnemies);
            marksmanEnemies.Spawn(0);
            for (int i = 0; i < 30; i++) marksman.Tick(1f / 30f);
            Assert.Greater(rapidTower.ShotsFired, marksmanTower.ShotsFired);
            Assert.Less(rapidTower.Stats.Damage, marksmanTower.Stats.Damage);

            var siege = CombatFixture("cannon", "A", 4, out _, out var siegeEnemies);
            siegeEnemies.Spawn(0);
            siege.Tick(1f / 30f);
            Assert.AreEqual(1, siege.ActiveProjectileCount);
            Assert.AreEqual(ProjectileKind.Tracking, siege.Projectiles[0].Projectile.Kind);
            Assert.AreEqual(90, siege.Projectiles[0].Projectile.Damage);
        }

        [Test]
        public void MegaBombReachesBeyondBaseBlastAndBlizzardControlsWiderArea()
        {
            var mega = CombatFixture("bomb", "A", 4, out _, out var bombEnemies);
            var primary = bombEnemies.Spawn(0);
            var nearby = bombEnemies.Spawn(0);
            nearby.Tick(120); // Move 1.2 units along the same route, outside the base 0.9 blast.
            for (int i = 0; i < 16; i++) mega.Tick(1f / 30f);
            Assert.Less(primary.Enemy.Health, 1000);
            Assert.Less(nearby.Enemy.Health, 1000);

            var blizzard = CombatFixture("frost", "A", 4, out _, out var frostEnemies);
            var outer = frostEnemies.Spawn(0);
            var near = frostEnemies.Spawn(0); near.Tick(120);
            blizzard.Tick(1f / 30f);
            Assert.Less(outer.Enemy.Health, 1000);
            Assert.Greater(outer.Enemy.StrongestSlow, 0);
            Assert.IsFalse(outer.Enemy.IsFrozen);

            var deep = CombatFixture("frost", "B", 4, out _, out var deepEnemies);
            var outside = deepEnemies.Spawn(0);
            var inside = deepEnemies.Spawn(0); inside.Tick(120);
            deep.Tick(1f / 30f);
            Assert.AreEqual(1000, outside.Enemy.Health);
            Assert.IsTrue(inside.Enemy.IsFrozen);
        }

        [Test]
        public void HeavyBallistaPiercesEightAndFocusedInfernoReachesThirdRampStage()
        {
            var heavy = CombatFixture("ballista", "A", 5, out _, out var boltEnemies);
            var victims = new EnemyLease[9];
            for (int i = 0; i < victims.Length; i++) victims[i] = boltEnemies.Spawn(0);
            for (int i = 0; i < 10; i++) heavy.Tick(1f / 30f);
            int hit = 0;
            foreach (var victim in victims) if (victim.Enemy.Health < 1000) hit++;
            Assert.AreEqual(8, hit);

            var focused = CombatFixture("inferno", "A", 5, out var tower, out var beamEnemies);
            beamEnemies.Spawn(0);
            for (int i = 0; i < 126; i++) focused.Tick(1f / 30f);
            Assert.IsTrue(focused.TryGetBeam(tower, out _, out int stage));
            Assert.AreEqual(3, stage);
            Assert.Greater(tower.TotalDamageDealt, 200);
        }
    }
}

using System;
using System.Collections.Generic;
using MedievalDefense.Application;
using MedievalDefense.Domain;
using NUnit.Framework;
using UnityEngine;

namespace MedievalDefense.Tests.EditMode
{
    public class AdvancedCombatTests
    {
        private static Route A() => new Route("a", new[] { new Vector2(-5, 0), new Vector2(20, 0) });
        private static Route B() => new Route("b", new[] { new Vector2(-5, -0.8f), new Vector2(20, -0.8f) });
        private static EnemyStats Enemy(float health = 100, float armor = 0) => new EnemyStats("fixture", health, 1, 1, 5, armor);
        private static CombatSession Session(float health = 100, float armor = 0)
        {
            var a = A(); var b = B();
            var enemies = new EnemySession(Enemy(health, armor), a, b, 100);
            var placement = new PlacementValidator(new Rect(-10, -5, 40, 10), new[] { a, b }, 0.01f,
                Array.Empty<PlacementCircle>(), new PlacementCircle(a.End, 0.1f), Array.Empty<Rect>());
            return new CombatSession(enemies, placement);
        }
        private static TowerStats Bomb() => new TowerStats("bomb", "Bomb", 18, 1.8f, 2.8f, 0.45f, 7, 220,
            AttackBehavior.FixedAreaProjectile, DamageType.Physical, effectRadius: 0.9f);
        private static TowerStats Frost() => new TowerStats("frost", "Frost", 4, 1.2f, 2.4f, 0.35f, 1, 150,
            AttackBehavior.FrostBurst, DamageType.Magical, effectRadius: 0.8f, slowStrength: 0.3f, slowDuration: 2);
        private static TowerStats Tesla() => new TowerStats("tesla", "Tesla", 16, 1.3f, 2.7f, 0.45f, 1, 300,
            AttackBehavior.ChainLightning, DamageType.Magical, maxTargets: 4, jumpDistance: 1.2f, damageFalloff: 0.75f);
        private static TowerStats Ballista() => new TowerStats("ballista", "Ballista", 22, 2, 4, 0.55f, 12, 280,
            AttackBehavior.PiercingProjectile, DamageType.Physical, maxTargets: 4, maxTravelDistance: 5, collisionRadius: 0.08f);
        private static TowerStats Inferno() => new TowerStats("inferno", "Inferno", 8, 0.2f, 2.8f, 0.45f, 1, 350,
            AttackBehavior.InfernoBeam, DamageType.Magical, stage2Dps: 20, stage3Dps: 40);

        [Test]
        public void ArmorMagicFractionalAndValidationUseOneDamagePolicy()
        {
            Assert.AreEqual(8, DamageResolver.Resolve(8, 0, DamageType.Physical));
            Assert.AreEqual(3, DamageResolver.Resolve(8, 5, DamageType.Physical));
            Assert.AreEqual(1.6f, DamageResolver.Resolve(8, 100, DamageType.Physical), 0.0001f);
            Assert.AreEqual(8, DamageResolver.Resolve(8, 100, DamageType.Magical));
            var fractional = new EnemyRuntime().Activate(Enemy(10), A());
            Assert.AreEqual(EnemyOutcome.None, fractional.TakeDamage(1.6f));
            Assert.AreEqual(8.4f, fractional.Enemy.Health, 0.0001f);
            Assert.Throws<ArgumentOutOfRangeException>(() => DamageResolver.Resolve(float.NaN, 0, DamageType.Physical));
            Assert.Throws<ArgumentOutOfRangeException>(() => DamageResolver.Resolve(5, -1, DamageType.Physical));
            Assert.Throws<ArgumentOutOfRangeException>(() => new EnemyStats("bad", 10, 1, 1, 1, float.PositiveInfinity));
        }

        [Test]
        public void CombatAttributesFractionalArmorDamageWithoutRoundingOrOverkill()
        {
            var combat = Session(10, 100);
            var archer = new TowerStats("archer", "Archer", 8, 0.5f, 2.5f, 0.35f, 12, 100);
            Assert.IsTrue(combat.TryPlace(archer, new Vector2(-6, 1), out var tower, out _));
            var target = combat.Enemies.Spawn(0); target.SetSpeedMultiplier(0);
            combat.Tick(0.2f);
            Assert.AreEqual(8.4f, target.Enemy.Health, 0.0001f);
            Assert.AreEqual(1.6f, tower.TotalDamageDealt, 0.0001f);
        }

        [Test]
        public void SlowStrongestWinsExpiresAndPoolReuseClearsEffects()
        {
            var pool = new EnemyPool(1);
            var lease = pool.Acquire(Enemy(), A());
            Assert.IsTrue(lease.ApplySlow(1, 0.2f, 3));
            Assert.IsTrue(lease.ApplySlow(2, 0.3f, 1));
            Assert.AreEqual(0.7f, lease.Enemy.EffectiveSpeed, 0.0001f);
            lease.Tick(1.1f);
            Assert.AreEqual(0.8f, lease.Enemy.EffectiveSpeed, 0.0001f);
            Assert.IsTrue(lease.ApplySlow(1, 0.2f, 2));
            Assert.AreEqual(1, lease.Enemy.ActiveSlowCount);
            lease.Tick(2.1f);
            Assert.AreEqual(1, lease.Enemy.EffectiveSpeed, 0.0001f);
            Assert.IsFalse(lease.ApplySlow(3, 1, 1));
            Assert.IsFalse(lease.ApplySlow(3, 0.2f, float.NaN));
            pool.Release(lease);
            var next = pool.Acquire(Enemy(), A());
            Assert.IsFalse(lease.ApplySlow(4, 0.3f, 1));
            Assert.AreEqual(0, next.Enemy.ActiveSlowCount);
            Assert.AreEqual(1, next.Enemy.EffectiveSpeed, 0.0001f);
        }

        [Test]
        public void RadiusNearestAndSweptQueriesIgnoreStaleLeasesAndSortHits()
        {
            var pool = new EnemyPool(3);
            var a = pool.Acquire(Enemy(), A());
            var b = pool.Acquire(Enemy(), A()); b.Tick(1);
            var c = pool.Acquire(Enemy(), A()); c.Tick(2);
            var list = new[] { c, b, a };
            var area = new List<EnemyLease>();
            EnemyQueries.InRadius(new Vector2(-5, 0), 1, list, area);
            Assert.AreEqual(2, area.Count);
            Assert.AreSame(a.Enemy, EnemyQueries.Nearest(new Vector2(-5, 0), 1.2f, list).Enemy);
            var excluded = new HashSet<EnemyLease> { a };
            Assert.AreSame(b.Enemy, EnemyQueries.Nearest(new Vector2(-5, 0), 1.2f, list, excluded).Enemy);
            var tie = pool.Acquire(Enemy(), A());
            var samePoint = new[] { tie, a };
            Assert.AreSame(a.Enemy, EnemyQueries.Nearest(new Vector2(-5, 0), 0, samePoint).Enemy);
            var hits = new List<SegmentHit>();
            EnemyQueries.AlongSegment(new Vector2(-6, 0), new Vector2(-2, 0), 0.08f, list, null, hits);
            Assert.AreEqual(3, hits.Count);
            Assert.AreSame(a.Enemy, hits[0].Lease.Enemy);
            Assert.AreSame(c.Enemy, hits[2].Lease.Enemy);
            pool.Release(a);
            Assert.IsFalse(EnemyQueries.Eligible(a));
            EnemyQueries.InRadius(new Vector2(-5, 0), 1, list, area);
            Assert.AreEqual(1, area.Count);
        }

        [Test]
        public void SegmentQueryIncludesEnemyFootprintAtBoundaryAndStableTieOrder()
        {
            var route = new Route("offset", new[] { new Vector2(0, 0.28f), new Vector2(10, 0.28f) });
            var first = new EnemyRuntime().Activate(Enemy(), route);
            var second = new EnemyRuntime().Activate(Enemy(), route);
            var hits = new List<SegmentHit>();
            EnemyQueries.AlongSegment(new Vector2(-1, 0), new Vector2(1, 0), 0.08f,
                new[] { second, first }, null, hits);
            Assert.AreEqual(2, hits.Count);
            Assert.AreSame(first.Enemy, hits[0].Lease.Enemy);
            Assert.AreSame(second.Enemy, hits[1].Lease.Enemy);
        }

        [Test]
        public void BombKeepsFixedDestinationAfterTargetDeathAndTowerSale()
        {
            var combat = Session();
            Assert.IsTrue(combat.TryPlace(Bomb(), new Vector2(-6, 1), out var tower, out _));
            var first = combat.Enemies.Spawn(0); first.SetSpeedMultiplier(0);
            combat.Tick(1f / 30f);
            Assert.AreEqual(1, combat.ActiveProjectileCount);
            var bomb = combat.Projectiles[0];
            Assert.AreEqual(ProjectileKind.FixedArea, bomb.Projectile.Kind);
            Assert.AreEqual(new Vector2(-5, 0), bomb.Projectile.Destination);
            combat.Enemies.Damage(first, 100);
            var second = combat.Enemies.Spawn(0); second.SetSpeedMultiplier(0);
            Assert.IsTrue(combat.RemoveTower(tower));
            combat.Tick(0.5f);
            Assert.AreEqual(82, second.Enemy.Health, 0.001f);
            Assert.AreEqual(18, tower.TotalDamageDealt, 0.001f);
            Assert.AreEqual(0, combat.ActiveProjectileCount);
            Assert.AreEqual(0, combat.ProjectilePool.InUse);
        }

        [Test]
        public void BombExplodesAtCapturedPointWhenOriginalTargetMovesAway()
        {
            var combat = Session();
            Assert.IsTrue(combat.TryPlace(Bomb(), new Vector2(-6, 1), out _, out _));
            var original = combat.Enemies.Spawn(0); original.SetSpeedMultiplier(0);
            combat.Tick(1f / 30f);
            original.SetSpeedMultiplier(1);
            original.Tick(2);
            original.SetSpeedMultiplier(0);
            var nearby = combat.Enemies.Spawn(0); nearby.SetSpeedMultiplier(0);
            combat.Tick(0.5f);
            Assert.AreEqual(100, original.Enemy.Health, 0.001f);
            Assert.AreEqual(82, nearby.Enemy.Health, 0.001f);
        }

        [Test]
        public void SoldBombStillContributesToLevelDamageStatistics()
        {
            var a = A(); var b = B();
            var plan = new LevelPlan("sold", "Sold", 1000, 100,
                new[] { new WavePlan("one", 0, new SpawnPlan(Enemy(100), 1, 0, 0, 0)) },
                new[] { Bomb() });
            var placement = new PlacementValidator(new Rect(-10, -5, 40, 10), new[] { a, b }, 0.01f,
                Array.Empty<PlacementCircle>(), new PlacementCircle(a.End, 0.1f), Array.Empty<Rect>());
            var level = new LevelSession(plan, a, b, placement);
            Assert.IsTrue(level.TryPurchase("bomb", new Vector2(-6, 1), out var tower, out _));
            Assert.IsTrue(level.StartWave());
            level.AdvanceFrame(0.1f);
            Assert.AreEqual(1, level.Combat.ActiveProjectileCount);
            Assert.IsTrue(level.TrySell(tower, out _));
            for (int i = 0; i < 6; i++) level.AdvanceFrame(0.1f);
            Assert.AreEqual(18, level.ActualDamageDealt, 0.001f);
            Assert.AreEqual(0, level.Combat.ActiveTowerCount);
            level.Retry();
            Assert.AreEqual(0, level.ActualDamageDealt);
        }

        [Test]
        public void FrostDamagesOutsideAcquisitionRangeAndAppliesNonadditiveSlow()
        {
            var combat = Session(100, 50);
            Assert.IsTrue(combat.TryPlace(Frost(), new Vector2(-6, 1.7f), out var tower, out _));
            var primary = combat.Enemies.Spawn(0); primary.SetSpeedMultiplier(0);
            var secondary = combat.Enemies.Spawn(1); secondary.SetSpeedMultiplier(0);
            Assert.Greater(Vector2.Distance(tower.Position, secondary.Enemy.Position), tower.Stats.Range);
            combat.Tick(1f / 30f);
            Assert.AreEqual(96, primary.Enemy.Health, 0.001f);
            Assert.AreEqual(96, secondary.Enemy.Health, 0.001f);
            Assert.AreEqual(0.3f, primary.Enemy.StrongestSlow, 0.001f);
            Assert.AreEqual(0.3f, secondary.Enemy.StrongestSlow, 0.001f);
            Assert.AreEqual(8, tower.TotalDamageDealt, 0.001f);
            combat.Reset();
            Assert.AreEqual(0, combat.Enemies.Pool.InUse);
        }

        [Test]
        public void TeslaChainsFourDistinctTargetsWithFalloffBeyondInitialRange()
        {
            var combat = Session();
            Assert.IsTrue(combat.TryPlace(Tesla(), new Vector2(-6, 1), out var tower, out _));
            var targets = new EnemyLease[4];
            for (int i = 0; i < targets.Length; i++)
            {
                targets[i] = combat.Enemies.Spawn(0);
                targets[i].Tick(i + 1);
                targets[i].SetSpeedMultiplier(0);
            }
            Assert.Greater(Vector2.Distance(tower.Position, targets[3].Enemy.Position), tower.Stats.Range);
            combat.Tick(1f / 30f);
            Assert.AreEqual(84, targets[0].Enemy.Health, 0.001f);
            Assert.AreEqual(88, targets[1].Enemy.Health, 0.001f);
            Assert.AreEqual(91, targets[2].Enemy.Health, 0.001f);
            Assert.AreEqual(93.25f, targets[3].Enemy.Health, 0.001f);
            Assert.AreEqual(43.75f, tower.TotalDamageDealt, 0.001f);
        }

        [Test]
        public void TeslaContinuesAfterLethalHitAndCountsOnlyActualHealthRemoved()
        {
            var combat = Session(8);
            Assert.IsTrue(combat.TryPlace(Tesla(), new Vector2(-6, 1), out var tower, out _));
            for (int i = 0; i < 3; i++)
            {
                var lease = combat.Enemies.Spawn(0);
                lease.Tick(i + 1);
                lease.SetSpeedMultiplier(0);
            }
            combat.Tick(1f / 30f);
            Assert.AreEqual(0, combat.Enemies.ActiveCount);
            Assert.AreEqual(3, combat.Enemies.KilledCount);
            Assert.AreEqual(24, tower.TotalDamageDealt, 0.001f);
        }

        [Test]
        public void BallistaSweepsFourTargetsInTravelOrderAndClearsPoolHistory()
        {
            var combat = Session();
            Assert.IsTrue(combat.TryPlace(Ballista(), new Vector2(-6, 0), out var tower, out _));
            var targets = new EnemyLease[5];
            for (int i = 0; i < targets.Length; i++)
            {
                targets[i] = combat.Enemies.Spawn(0);
                targets[i].Tick(i);
                targets[i].SetSpeedMultiplier(0);
            }
            combat.Tick(0.5f);
            for (int i = 0; i < 4; i++) Assert.AreEqual(78, targets[i].Enemy.Health, 0.001f);
            Assert.AreEqual(100, targets[4].Enemy.Health, 0.001f);
            Assert.AreEqual(88, tower.TotalDamageDealt, 0.001f);
            Assert.AreEqual(0, combat.ActiveProjectileCount);
            Assert.AreEqual(0, combat.ProjectilePool.InUse);
            combat.Reset();
        }

        [Test]
        public void BallistaKeepsDirectionAfterTargetDeathAndSourceSale()
        {
            var combat = Session();
            Assert.IsTrue(combat.TryPlace(Ballista(), new Vector2(-6, 0), out var tower, out _));
            var original = combat.Enemies.Spawn(0); original.SetSpeedMultiplier(0);
            combat.Tick(1f / 30f);
            Assert.AreEqual(1, combat.ActiveProjectileCount);
            var bolt = combat.Projectiles[0];
            Assert.AreEqual(Vector2.right, bolt.Projectile.Direction);
            combat.Enemies.Damage(original, 100);
            var replacement = combat.Enemies.Spawn(0); replacement.SetSpeedMultiplier(0);
            combat.RemoveTower(tower);
            combat.Tick(0.5f);
            Assert.AreEqual(78, replacement.Enemy.Health, 0.001f);
            Assert.AreEqual(22, tower.TotalDamageDealt, 0.001f);
            Assert.AreEqual(0, combat.ActiveProjectileCount);
            Assert.AreEqual(0, combat.ProjectilePool.InUse);
        }

        [Test]
        public void BallistaStopsAtConfiguredTravelDistance()
        {
            var combat = Session();
            Assert.IsTrue(combat.TryPlace(Ballista(), new Vector2(-6, 0), out _, out _));
            var near = combat.Enemies.Spawn(0); near.SetSpeedMultiplier(0);
            var beyond = combat.Enemies.Spawn(0); beyond.Tick(4.5f); beyond.SetSpeedMultiplier(0);
            combat.Tick(0.5f);
            Assert.AreEqual(78, near.Enemy.Health, 0.001f);
            Assert.AreEqual(100, beyond.Enemy.Health, 0.001f);
            Assert.AreEqual(0, combat.ActiveProjectileCount);
        }

        [Test]
        public void TacticalPauseFreezesSlowAndSellingStopsReapplication()
        {
            var a = A(); var b = B();
            var plan = new LevelPlan("pause", "Pause", 1000, 100,
                new[] { new WavePlan("one", 0, new SpawnPlan(Enemy(1000), 1, 0, 0, 0)) },
                new[] { Frost() });
            var placement = new PlacementValidator(new Rect(-10, -5, 40, 10), new[] { a, b }, 0.01f,
                Array.Empty<PlacementCircle>(), new PlacementCircle(a.End, 0.1f), Array.Empty<Rect>());
            var level = new LevelSession(plan, a, b, placement);
            Assert.IsTrue(level.TryPurchase("frost", new Vector2(-6, 1.7f), out var tower, out _));
            Assert.IsTrue(level.StartWave());
            level.AdvanceFrame(0.1f);
            var enemy = level.Enemies.Active[0];
            Assert.AreEqual(0.3f, enemy.Enemy.StrongestSlow, 0.001f);
            Assert.IsTrue(level.Pause());
            double time = level.Clock.SimulationTime;
            level.AdvanceFrame(10);
            Assert.AreEqual(time, level.Clock.SimulationTime);
            Assert.AreEqual(0.3f, enemy.Enemy.StrongestSlow, 0.001f);
            Assert.IsTrue(level.TrySell(tower, out _));
            Assert.IsTrue(level.Resume());
            for (int i = 0; i < 25; i++) level.AdvanceFrame(0.1f);
            Assert.AreEqual(0, enemy.Enemy.StrongestSlow, 0.001f);
        }

        [Test]
        public void OneAndThreeTimesSpeedProduceEquivalentAdvancedCombatTicks()
        {
            LevelSession Make()
            {
                var a = A(); var b = B();
                var plan = new LevelPlan("speed", "Speed", 1000, 100,
                    new[] { new WavePlan("one", 0, new SpawnPlan(Enemy(1000), 1, 0, 0, 0)) },
                    new[] { Frost(), Inferno() });
                var placement = new PlacementValidator(new Rect(-10, -5, 40, 10), new[] { a, b }, 0.01f,
                    Array.Empty<PlacementCircle>(), new PlacementCircle(a.End, 0.1f), Array.Empty<Rect>());
                var level = new LevelSession(plan, a, b, placement);
                Assert.IsTrue(level.TryPurchase("frost", new Vector2(-6, 1.7f), out _, out _));
                Assert.IsTrue(level.TryPurchase("inferno", new Vector2(-6, -1.7f), out _, out _));
                Assert.IsTrue(level.StartWave());
                return level;
            }
            var normal = Make(); var fast = Make();
            Assert.IsTrue(fast.SetSpeed(3));
            for (int i = 0; i < 30; i++) normal.AdvanceFrame(0.1f);
            for (int i = 0; i < 10; i++) fast.AdvanceFrame(0.1f);
            Assert.AreEqual(normal.Clock.TotalTicks, fast.Clock.TotalTicks);
            Assert.AreEqual(normal.Enemies.Active[0].Enemy.Health, fast.Enemies.Active[0].Enemy.Health, 0.001f);
            Assert.AreEqual(normal.Enemies.Active[0].Enemy.DistanceTravelled,
                fast.Enemies.Active[0].Enemy.DistanceTravelled, 0.001f);
            Assert.AreEqual(normal.Enemies.Active[0].Enemy.StrongestSlow,
                fast.Enemies.Active[0].Enemy.StrongestSlow, 0.001f);
            for (int i = 0; i < 2; i++)
                Assert.AreEqual(normal.Combat.Towers[i].TotalDamageDealt,
                    fast.Combat.Towers[i].TotalDamageDealt, 0.001f);
        }

        [Test]
        public void MixedCombatStressReleasesTwoHundredEnemiesAndFiftyTowers()
        {
            var a = new Route("a", new[] { Vector2.zero, new Vector2(100, 0) });
            var b = new Route("b", new[] { new Vector2(0, -1), new Vector2(100, -1) });
            var roster = new[] { Bomb(), Frost(), Tesla(), Ballista(), Inferno(),
                new TowerStats("archer", "Archer", 8, 0.5f, 2.5f, 0.35f, 12, 100),
                new TowerStats("cannon", "Cannon", 24, 1.5f, 3, 0.45f, 8, 180) };
            var levelPlan = new LevelPlan("stress", "Stress", 100000, 1000,
                new[] { new WavePlan("dense", 100, new SpawnPlan(Enemy(100), 100, 0, 0, 0),
                    new SpawnPlan(Enemy(100), 100, 0, 0, 1)) }, roster);
            var placement = new PlacementValidator(new Rect(-5, -5, 110, 10), new[] { a, b }, 0.01f,
                Array.Empty<PlacementCircle>(), new PlacementCircle(a.End, 0.1f), Array.Empty<Rect>());
            var level = new LevelSession(levelPlan, a, b, placement);
            int placed = 0;
            for (float x = -3; x < 55 && placed < 50; x += 1.2f)
                for (int row = 0; row < 2 && placed < 50; row++)
                {
                    var stats = roster[placed % roster.Length];
                    var position = new Vector2(x, row == 0 ? 1.5f : -2.5f);
                    if (level.Combat.CheckPlacement(stats, position) != PlacementFailure.None) continue;
                    Assert.IsTrue(level.TryPurchase(stats.Id, position, out _, out _));
                    placed++;
                }
            Assert.AreEqual(50, placed);
            Assert.IsTrue(level.StartWave());
            Assert.IsTrue(level.SetSpeed(3));
            level.AdvanceFrame(0.1f);
            Assert.AreEqual(200, level.Wave.SpawnedCount);
            Assert.AreEqual(50, level.Combat.ActiveTowerCount);
            for (int i = 0; i < 20; i++) level.AdvanceFrame(0.1f);
            Assert.Greater(level.Enemies.KilledCount, 0);
            var fired = new HashSet<AttackBehavior>();
            foreach (var tower in level.Combat.Towers)
                if (tower.ShotsFired > 0) fired.Add(tower.Stats.Behavior);
            Assert.AreEqual(6, fired.Count);
            int activeProjectiles = level.Combat.ActiveProjectileCount;
            int slowed = 0, frostTowers = 0;
            foreach (var tower in level.Combat.Towers)
                if (tower.Stats.Behavior == AttackBehavior.FrostBurst) frostTowers++;
            foreach (var enemy in level.Enemies.Active)
            {
                if (enemy.Enemy.ActiveSlowCount > 0) slowed++;
                Assert.LessOrEqual(enemy.Enemy.ActiveSlowCount, frostTowers);
                Assert.IsFalse(float.IsNaN(enemy.Enemy.Health) || float.IsInfinity(enemy.Enemy.Health));
                Assert.IsFalse(float.IsNaN(enemy.Enemy.EffectiveSpeed) || float.IsInfinity(enemy.Enemy.EffectiveSpeed));
            }
            Assert.AreEqual(level.Enemies.KilledCount * 5, level.Wallet.TotalEarned);
            Assert.GreaterOrEqual(level.Wallet.Current, 0);
            Assert.IsTrue(level.Pause());
            double paused = level.Clock.SimulationTime;
            level.AdvanceFrame(10);
            Assert.AreEqual(paused, level.Clock.SimulationTime);
            level.Retry();
            Assert.AreEqual(0, level.Enemies.Pool.InUse);
            Assert.AreEqual(0, level.Combat.ProjectilePool.InUse);
            Assert.AreEqual(0, level.Combat.ActiveTowerCount);
            Assert.AreEqual(0, level.Enemies.ActiveCount);
            Assert.AreEqual(100000, level.Wallet.Current);
            Debug.Log($"M4 stress: 200 scheduled enemies, 50 mixed towers, {fired.Count} behaviors fired, " +
                $"{activeProjectiles} active projectiles, {slowed} slowed enemies, 3x, pause and Retry cleanup passed.");
        }

        [Test]
        public void InfernoLocksRampsAndStopsImmediatelyWhenSold()
        {
            var combat = Session(1000);
            Assert.IsTrue(combat.TryPlace(Inferno(), new Vector2(-6, 1), out var tower, out _));
            var target = combat.Enemies.Spawn(0); target.SetSpeedMultiplier(0);
            for (int i = 0; i < 20; i++) combat.Tick(0.2f);
            Assert.IsTrue(combat.TryGetBeam(tower, out var locked, out int stage));
            Assert.AreSame(target.Enemy, locked.Enemy);
            Assert.AreEqual(3, stage);
            Assert.AreEqual(56f, tower.TotalDamageDealt, 0.01f);
            float health = target.Enemy.Health;
            combat.RemoveTower(tower);
            combat.Tick(1);
            Assert.AreEqual(health, target.Enemy.Health, 0.0001f);
            Assert.IsFalse(combat.TryGetBeam(tower, out _, out _));
        }

        [Test]
        public void InfernoResetsRampAfterTargetLeavesAndPooledLeaseChanges()
        {
            var combat = Session(1000);
            Assert.IsTrue(combat.TryPlace(Inferno(), new Vector2(-6, 1), out var tower, out _));
            var first = combat.Enemies.Spawn(0); first.SetSpeedMultiplier(0);
            for (int i = 0; i < 12; i++) combat.Tick(0.2f);
            Assert.IsTrue(combat.TryGetBeam(tower, out _, out int stage));
            Assert.AreEqual(2, stage);
            first.SetSpeedMultiplier(1); first.Tick(10); first.SetSpeedMultiplier(0);
            var second = combat.Enemies.Spawn(0); second.SetSpeedMultiplier(0);
            combat.Tick(0.2f);
            Assert.IsTrue(combat.TryGetBeam(tower, out var locked, out stage));
            Assert.AreSame(second.Enemy, locked.Enemy);
            Assert.AreEqual(1, stage);
            Assert.AreEqual(998.4f, second.Enemy.Health, 0.01f);
            combat.Enemies.Damage(second, 1000);
            var recycled = combat.Enemies.Spawn(0); recycled.SetSpeedMultiplier(0);
            Assert.AreSame(second.Enemy, recycled.Enemy);
            combat.Tick(0.2f);
            Assert.IsTrue(combat.TryGetBeam(tower, out locked, out stage));
            Assert.AreEqual(recycled.Generation, locked.Generation);
            Assert.AreEqual(1, stage);
            Assert.AreEqual(998.4f, recycled.Enemy.Health, 0.01f);
        }
    }
}

using System;
using System.Collections.Generic;
using MedievalDefense.Application;
using MedievalDefense.Domain;
using NUnit.Framework;
using UnityEngine;

namespace MedievalDefense.Tests.EditMode
{
    public class TerminalProjectileTests
    {
        private static TowerStats Tower(string id)
        {
            switch (id)
            {
                case "archer": return new TowerStats(id, "Archer", 8, 0.5f, 2.5f, 0.35f, 12, 100);
                case "cannon": return new TowerStats(id, "Cannon", 24, 1.5f, 3, 0.45f, 8, 180);
                case "bomb": return new TowerStats(id, "Bomb", 18, 1.8f, 2.8f, 0.45f, 7, 220,
                    AttackBehavior.FixedAreaProjectile, effectRadius: 0.9f);
                case "ballista": return new TowerStats(id, "Ballista", 22, 2, 4, 0.55f, 12, 280,
                    AttackBehavior.PiercingProjectile, maxTargets: 4, maxTravelDistance: 5, collisionRadius: 0.08f);
                default: throw new ArgumentException("Unknown fixture tower.", nameof(id));
            }
        }

        private static LevelSession Level(int waveCount = 1, int castleHealth = 30)
        {
            var a = new Route("a", new[] { Vector2.zero, new Vector2(20, 0) });
            var b = new Route("b", new[] { new Vector2(0, -1), new Vector2(20, -1) });
            var waveEnemy = new EnemyStats("scheduled", 1000, 0.1f, 0, 0);
            var waves = new WavePlan[waveCount];
            for (int i = 0; i < waveCount; i++)
                waves[i] = new WavePlan("wave" + i, 0, new SpawnPlan(waveEnemy, 1, 0, 0, 0));
            var plan = new LevelPlan("terminal", "Terminal", 10000, castleHealth, waves,
                new[] { Tower("archer"), Tower("cannon"), Tower("bomb"), Tower("ballista") });
            var placement = new PlacementValidator(new Rect(-5, -5, 30, 10), new[] { a, b }, 0.01f,
                Array.Empty<PlacementCircle>(), new PlacementCircle(a.End, 0.1f), Array.Empty<Rect>());
            return new LevelSession(plan, a, b, placement);
        }

        private static EnemyLease FireAtDurable(LevelSession level, string id, Vector2? position = null)
        {
            if (level.State == LevelState.Preparation) Assert.IsTrue(level.StartWave());
            level.AdvanceFrame(1f / 30f); // Spawn the scheduled wave enemy before placing a tower.
            var durable = level.Enemies.Spawn(0, new EnemyStats("durable", 1000, 1, 0, 0));
            durable.Tick(1); durable.SetSpeedMultiplier(0); // First targeting chooses this farther-progressed enemy.
            Assert.IsTrue(level.TryPurchase(id, position ?? new Vector2(1, 1.5f), out _, out var failure), failure.ToString());
            level.AdvanceFrame(1f / 30f);
            Assert.AreEqual(1, level.Combat.ActiveProjectileCount);
            return durable;
        }

        private static EnemyLease Scheduled(LevelSession level)
        {
            foreach (var lease in level.Enemies.Active)
                if (lease.Enemy.EnemyId == "scheduled") return lease;
            Assert.Fail("Scheduled enemy missing.");
            return default;
        }

        [TestCase("archer")]
        [TestCase("cannon")]
        [TestCase("bomb")]
        [TestCase("ballista")]
        public void VictoryCancelsEveryProjectileKindWithoutEffectsOrRewards(string id)
        {
            var level = Level();
            int cancelled = 0, explosions = 0;
            level.Combat.ProjectileRemoved += (_, outcome) => { if (outcome == ProjectileOutcome.Cancelled) cancelled++; };
            level.Combat.AreaTriggered += (center, radius, behavior) => explosions++;
            var durable = FireAtDurable(level, id);
            var projectile = level.Combat.Projectiles[0];
            Assert.IsTrue(level.Enemies.Damage(Scheduled(level), 1000));
            int gold = level.Wallet.Current, castle = level.Enemies.Castle.Current, killed = level.Enemies.KilledCount;
            float health = durable.Enemy.Health, damage = level.ActualDamageDealt;
            level.AdvanceFrame(1f / 30f);
            Assert.AreEqual(LevelState.Victory, level.State);
            Assert.AreEqual(1, level.CompletedWaves);
            Assert.AreEqual(0, level.Combat.ActiveProjectileCount);
            Assert.AreEqual(0, level.Combat.Projectiles.Count);
            Assert.AreEqual(0, level.Combat.ProjectilePool.InUse);
            Assert.IsFalse(projectile.IsCurrent);
            Assert.AreEqual(1, cancelled);
            Assert.AreEqual(0, explosions);
            Assert.AreEqual(health, durable.Enemy.Health);
            Assert.AreEqual(damage, level.ActualDamageDealt);
            Assert.AreEqual(gold, level.Wallet.Current);
            Assert.AreEqual(castle, level.Enemies.Castle.Current);
            Assert.AreEqual(killed, level.Enemies.KilledCount);
            level.Combat.CancelProjectiles(); level.Combat.CancelProjectiles();
            Assert.AreEqual(1, cancelled);
            level.Retry();
            Assert.AreEqual(0, level.Combat.ProjectilePool.InUse);
            Assert.AreEqual(0, level.Combat.ActiveProjectileCount);
        }

        [Test]
        public void DefeatCancelsInFlightProjectileAndRetryCanReusePool()
        {
            var level = Level(castleHealth: 1);
            int cancelled = 0, explosions = 0;
            level.Combat.ProjectileRemoved += (_, outcome) => { if (outcome == ProjectileOutcome.Cancelled) cancelled++; };
            level.Combat.AreaTriggered += (center, radius, behavior) => explosions++;
            var durable = FireAtDurable(level, "bomb");
            var shot = level.Combat.Projectiles[0];
            int gold = level.Wallet.Current;
            level.Enemies.Castle.ApplyDamage(1);
            Assert.AreEqual(LevelState.Defeat, level.State);
            Assert.AreEqual(0, level.CompletedWaves);
            Assert.AreEqual(0, level.Combat.ActiveProjectileCount);
            Assert.AreEqual(0, level.Combat.ProjectilePool.InUse);
            Assert.AreEqual(1000, durable.Enemy.Health);
            Assert.AreEqual(0, level.ActualDamageDealt);
            Assert.AreEqual(gold, level.Wallet.Current);
            Assert.AreEqual(1, cancelled);
            Assert.AreEqual(0, explosions);
            Assert.IsFalse(shot.IsCurrent);
            level.Combat.CancelProjectiles(); level.Retry();
            Assert.AreEqual(1, cancelled);
            Assert.AreEqual(0, level.Combat.ProjectilePool.InUse);
            Assert.IsTrue(level.StartWave());
            level.AdvanceFrame(1f / 30f);
            Assert.AreEqual(LevelState.Combat, level.State);
            Assert.AreEqual(0, level.Combat.ActiveProjectileCount);
        }

        [Test]
        public void PauseAndOrdinaryPreparationKeepValidProjectiles()
        {
            var level = Level(waveCount: 2);
            var durable = FireAtDurable(level, "archer");
            var shot = level.Combat.Projectiles[0];
            Vector2 position = shot.Projectile.Position;
            Assert.IsTrue(level.Pause());
            level.AdvanceFrame(10);
            Assert.AreEqual(1, level.Combat.ActiveProjectileCount);
            Assert.AreEqual(position, shot.Projectile.Position);
            Assert.IsTrue(shot.IsCurrent);
            Assert.IsTrue(level.Resume());
            Assert.IsTrue(level.Enemies.Damage(Scheduled(level), 1000));
            level.AdvanceFrame(1f / 30f);
            Assert.AreEqual(LevelState.Preparation, level.State);
            Assert.AreEqual(1, level.Combat.ActiveProjectileCount);
            Assert.IsTrue(shot.IsCurrent);
            Assert.IsTrue(level.StartWave());
            level.AdvanceFrame(0.2f);
            Assert.Less(durable.Enemy.Health, 1000);
            Assert.AreEqual(0, level.Combat.ActiveProjectileCount);
            Assert.AreEqual(0, level.Combat.ProjectilePool.InUse);
        }

        [Test]
        public void TerminalCleanupRequestedDuringProjectileIterationDefersAndDrainsSafely()
        {
            var level = Level(castleHealth: 1);
            var durable = FireAtDurable(level, "archer");
            Assert.IsTrue(level.TryPurchase("bomb", new Vector2(2.2f, 1.5f), out _, out _));
            level.AdvanceFrame(1f / 30f);
            Assert.AreEqual(2, level.Combat.ActiveProjectileCount);
            int cancelled = 0, impacts = 0, explosions = 0;
            float damageAtTerminal = -1;
            level.Combat.AreaTriggered += (center, radius, behavior) => explosions++;
            level.Combat.ProjectileRemoved += (lease, outcome) =>
            {
                if (outcome == ProjectileOutcome.Cancelled) cancelled++;
                if (outcome != ProjectileOutcome.Impact || lease.Projectile.Kind != ProjectileKind.Tracking) return;
                impacts++;
                damageAtTerminal = level.ActualDamageDealt;
                level.Enemies.Castle.ApplyDamage(1); // Terminal event while CombatSession iterates projectiles.
            };
            level.AdvanceFrame(0.2f);
            Assert.AreEqual(LevelState.Defeat, level.State);
            Assert.AreEqual(1, impacts);
            Assert.AreEqual(1, cancelled);
            Assert.AreEqual(0, explosions);
            Assert.AreEqual(0, level.Combat.ActiveProjectileCount);
            Assert.AreEqual(0, level.Combat.ProjectilePool.InUse);
            Assert.AreEqual(damageAtTerminal, level.ActualDamageDealt);
            Assert.AreEqual(992, durable.Enemy.Health, 0.001f);
            level.Combat.CancelProjectiles(); level.Retry();
            Assert.AreEqual(0, level.Combat.ProjectilePool.InUse);
        }

        [Test]
        public void BossArrivalCanStillWinWhileOutstandingShotIsCancelled()
        {
            var a = new Route("a", new[] { Vector2.zero, new Vector2(20, 0) });
            var b = new Route("b", new[] { new Vector2(0, -1), new Vector2(20, -1) });
            var boss = new EnemyStats("ogre_warlord", 1500, 0.55f, 20, 100, isBoss: true);
            var plan = new LevelPlan("arrival", "Arrival", 1000, 30,
                new[] { new WavePlan("last", 0, new SpawnPlan(boss, 1, 0, 0, 0)) },
                new[] { Tower("archer") });
            var placement = new PlacementValidator(new Rect(-5, -5, 30, 10), new[] { a, b }, 0.01f,
                Array.Empty<PlacementCircle>(), new PlacementCircle(a.End, 0.1f), Array.Empty<Rect>());
            var level = new LevelSession(plan, a, b, placement);
            var durable = level.Enemies.Spawn(0, new EnemyStats("durable", 1000, 1, 0, 0));
            durable.Tick(1); durable.SetSpeedMultiplier(0);
            Assert.IsTrue(level.TryPurchase("archer", new Vector2(1, 1.5f), out _, out _));
            int cancelled = 0;
            level.Combat.ProjectileRemoved += (lease, outcome) =>
            { if (outcome == ProjectileOutcome.Cancelled) cancelled++; };
            Assert.IsTrue(level.StartWave());
            level.AdvanceFrame(1f / 30f);
            Assert.AreEqual(1, level.Combat.ActiveProjectileCount);
            EnemyLease warlord = default;
            foreach (var lease in level.Enemies.Active)
                if (lease.Enemy.EnemyId == "ogre_warlord") warlord = lease;
            Assert.IsTrue(warlord.IsCurrent);
            warlord.SetSpeedMultiplier(2000);
            float damage = level.ActualDamageDealt;
            level.AdvanceFrame(1f / 30f);
            Assert.AreEqual(LevelState.Victory, level.State);
            Assert.AreEqual(1, level.CompletedWaves);
            Assert.AreEqual(1, level.Enemies.ReachedCount);
            Assert.AreEqual(0, level.Enemies.KilledCount);
            Assert.AreEqual(10, level.Enemies.Castle.Current);
            Assert.AreEqual(0, level.Combat.ActiveProjectileCount);
            Assert.AreEqual(0, level.Combat.ProjectilePool.InUse);
            Assert.AreEqual(1, cancelled);
            Assert.AreEqual(1000, durable.Enemy.Health);
            Assert.AreEqual(damage, level.ActualDamageDealt);
            Assert.AreEqual(0, level.Wallet.TotalEarned);
        }
    }
}

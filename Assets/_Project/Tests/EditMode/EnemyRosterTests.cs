using System;
using System.Collections.Generic;
using MedievalDefense.Application;
using MedievalDefense.Domain;
using NUnit.Framework;
using UnityEngine;

namespace MedievalDefense.Tests.EditMode
{
    public class EnemyRosterTests
    {
        private static Route Route(string id = "a") => new Route(id, new[] { Vector2.zero, new Vector2(30, 0) });
        private static EnemyStats Troll() => new EnemyStats("troll", 160, 0.9f, 3, 16,
            collisionRadius: 0.3f, regenerationRate: 8, regenerationDelay: 2);
        private static EnemyStats Shaman() => new EnemyStats("shaman", 80, 1.2f, 2, 18,
            collisionRadius: 0.23f, auraRadius: 1.8f, auraHealingRate: 5, auraHaste: 0.2f);
        private static EnemyStats Boss() => new EnemyStats("boss", 1500, 0.55f, 20, 100,
            physicalArmor: 10, collisionRadius: 0.5f, slowResistance: 0.5f, isBoss: true);

        [Test]
        public void HealingIsClampedValidatedAndGenerationSafe()
        {
            var pool = new EnemyPool(1);
            var lease = pool.Acquire(Troll(), Route());
            Assert.AreEqual(0, lease.Heal(10));
            lease.TakeDamage(30);
            Assert.AreEqual(30, lease.Heal(100));
            Assert.AreEqual(160, lease.Enemy.Health);
            Assert.AreEqual(0, lease.Heal(-1));
            Assert.AreEqual(0, lease.Heal(float.NaN));
            Assert.AreEqual(0, lease.Heal(float.PositiveInfinity));
            pool.Release(lease);
            var reused = pool.Acquire(Boss(), Route());
            reused.TakeDamage(20);
            Assert.AreEqual(0, lease.Heal(20));
            Assert.AreEqual(1480, reused.Enemy.Health);
            reused.TakeDamage(2000);
            Assert.AreEqual(0, reused.Heal(20));
        }

        [Test]
        public void RegenerationDelayRestartsAfterEffectiveDamageAndPoolReuseClearsIt()
        {
            var pool = new EnemyPool(1);
            var lease = pool.Acquire(Troll(), Route()); lease.SetSpeedMultiplier(0);
            lease.TakeDamage(40);
            lease.Tick(1.9f); Assert.AreEqual(0, lease.Regenerate(1.9f));
            lease.TakeDamage(1);
            lease.Tick(1.99f); Assert.AreEqual(0, lease.Regenerate(1.99f));
            lease.Tick(0.01f); Assert.AreEqual(8, lease.Regenerate(1), 0.0001f);
            Assert.AreEqual(127, lease.Enemy.Health, 0.0001f);
            Assert.AreEqual(33, lease.Heal(100));
            Assert.AreEqual(0, lease.Regenerate(1));
            pool.Release(lease);
            var reused = pool.Acquire(new EnemyStats("goblin", 30, 1.4f, 1, 5), Route());
            Assert.AreEqual(0, reused.Enemy.TimeSinceDamage);
            Assert.IsFalse(reused.Enemy.IsRegenerating);
            Assert.AreEqual(0, reused.Enemy.Haste);
            Assert.AreEqual(BossPhase.Normal, reused.Enemy.Phase);
        }

        [Test]
        public void OverlappingShamansUseOneAuraAndRemovalKeepsRemainingSupport()
        {
            var session = new EnemySession(Troll(), Route(), Route("b"), 100);
            var target = session.Spawn(0, Troll()); target.SetSpeedMultiplier(0);
            var first = session.Spawn(0, Shaman()); first.SetSpeedMultiplier(0);
            var second = session.Spawn(1, Shaman()); second.SetSpeedMultiplier(0);
            target.TakeDamage(40);
            session.Tick(1);
            Assert.AreEqual(125, target.Enemy.Health, 0.0001f);
            Assert.AreEqual(0.2f, target.Enemy.Haste, 0.0001f);
            Assert.AreEqual(0, first.Enemy.Haste);
            Assert.AreEqual(0, second.Enemy.Haste);
            session.Damage(first, 100);
            Assert.AreEqual(0.2f, target.Enemy.Haste, 0.0001f);
            session.Tick(1);
            Assert.AreEqual(138, target.Enemy.Health, 0.0001f); // 5 aura + 8 Troll regeneration.
            session.Damage(second, 100);
            Assert.AreEqual(0, target.Enemy.Haste);
            session.Tick(1);
            Assert.AreEqual(146, target.Enemy.Health, 0.0001f);
            Assert.AreEqual(2, session.KilledCount);
            Assert.AreEqual(0, session.ReachedCount);
        }

        [Test]
        public void BossPhaseResistanceAndHealingAreIrreversible()
        {
            var pool = new EnemyPool(1);
            var boss = pool.Acquire(Boss(), Route());
            Assert.AreEqual(BossPhase.Normal, boss.Enemy.Phase);
            boss.ApplySlow(1, 0.3f, 10); boss.SetHaste(0.2f);
            Assert.AreEqual(0.55f * 1.2f * 0.85f, boss.Enemy.EffectiveSpeed, 0.0001f);
            boss.TakeDamage(750);
            Assert.AreEqual(BossPhase.Enraged, boss.Enemy.Phase);
            boss.TakeDamage(375);
            Assert.AreEqual(BossPhase.Berserk, boss.Enemy.Phase);
            Assert.AreEqual(0.55f * 1.8f * 1.2f * 0.85f, boss.Enemy.EffectiveSpeed, 0.0001f);
            boss.Heal(1000);
            Assert.AreEqual(BossPhase.Berserk, boss.Enemy.Phase);
            Assert.AreEqual(1375, boss.Enemy.Health);
            pool.Release(boss);
            var reused = pool.Acquire(Boss(), Route());
            Assert.AreEqual(BossPhase.Normal, reused.Enemy.Phase);
            Assert.AreEqual(0.55f, reused.Enemy.EffectiveSpeed, 0.0001f);
        }

        [Test]
        public void ConfigValidationAndArmorRemainShared()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new EnemyStats("bad", 1, 1, 1, 1, regenerationRate: float.NaN));
            Assert.Throws<ArgumentOutOfRangeException>(() => new EnemyStats("bad", 1, 1, 1, 1, auraHealingRate: 5));
            Assert.Throws<ArgumentOutOfRangeException>(() => new EnemyStats("bad", 1, 1, 1, 1, slowResistance: 1.1f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new EnemyStats("bad", 1, 1, 1, 1,
                isBoss: true, enrageThreshold: 0.2f, berserkThreshold: 0.3f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new EnemyStats("bad", 1, 1, 1, 1,
                isBoss: true, berserkSpeedMultiplier: float.NaN));
            Assert.AreEqual(1.6f, DamageResolver.Resolve(8, 12, DamageType.Physical), 0.0001f);
            Assert.AreEqual(8, DamageResolver.Resolve(8, 12, DamageType.Magical), 0.0001f);
            Assert.AreEqual(18, DamageResolver.Resolve(30, 12, DamageType.Physical), 0.0001f);
        }

        [Test]
        public void ShamanArrivalClearsHasteAndPreventsSameTickHealing()
        {
            var shortRoute = new Route("a", new[] { Vector2.zero, new Vector2(1, 0) });
            var longRoute = Route("b");
            var session = new EnemySession(Troll(), shortRoute, longRoute, 100);
            var target = session.Spawn(1, Troll()); target.SetSpeedMultiplier(0); target.TakeDamage(40);
            var source = session.Spawn(0, Shaman());
            session.Tick(1);
            Assert.AreEqual(EnemyLifecycle.Inactive, source.Enemy.State);
            Assert.AreEqual(0, target.Enemy.Haste);
            Assert.AreEqual(120, target.Enemy.Health, 0.0001f);
            Assert.AreEqual(98, session.Castle.Current); // Shaman arrival applied its configured damage once.
        }

        [Test]
        public void DifferentAuraStrengthsChooseHealingAndHasteIndependently()
        {
            var session = new EnemySession(Troll(), Route(), Route("b"), 100);
            var target = session.Spawn(0, Troll()); target.SetSpeedMultiplier(0); target.TakeDamage(40);
            var healer = session.Spawn(0, Shaman()); healer.SetSpeedMultiplier(0);
            var runner = session.Spawn(1, new EnemyStats("shaman_variant", 80, 1.2f, 2, 18,
                auraRadius: 1.8f, auraHealingRate: 3, auraHaste: 0.4f)); runner.SetSpeedMultiplier(0);
            session.Tick(1);
            Assert.AreEqual(125, target.Enemy.Health, 0.0001f);
            Assert.AreEqual(0.4f, target.Enemy.Haste, 0.0001f);
            session.Damage(healer, 100);
            Assert.AreEqual(0.4f, target.Enemy.Haste, 0.0001f);
            session.Tick(1);
            Assert.AreEqual(136, target.Enemy.Health, 0.0001f); // 8 regeneration + 3 aura healing.
            session.Damage(runner, 100);
            Assert.AreEqual(0, target.Enemy.Haste);
        }

        [Test]
        public void BossPhaseEventsAndEconomyAreExactlyOnce()
        {
            var a = Route(); var b = Route("b");
            var plan = new LevelPlan("boss", "Boss", 0, 30,
                new[] { new WavePlan("one", 0, new SpawnPlan(Boss(), 1, 0, 0, 0)) },
                new[] { new TowerStats("archer", "Archer", 8, 0.5f, 2.5f, 0.35f, 12, 100) });
            var placement = new PlacementValidator(new Rect(-5, -5, 40, 10), new[] { a, b }, 0.01f,
                Array.Empty<PlacementCircle>(), new PlacementCircle(a.End, 0.1f), Array.Empty<Rect>());
            var level = new LevelSession(plan, a, b, placement);
            var phases = new List<BossPhase>();
            level.Enemies.BossPhaseChanged += (_, phase) => phases.Add(phase);
            Assert.IsTrue(level.StartWave()); level.AdvanceFrame(0.1f);
            var lease = level.Enemies.Active[0]; lease.SetSpeedMultiplier(0);
            Assert.IsTrue(level.Enemies.Damage(lease, 800));
            Assert.IsTrue(level.Enemies.Damage(lease, 400));
            lease.Heal(1000);
            Assert.IsTrue(level.Enemies.Damage(lease, 1));
            CollectionAssert.AreEqual(new[] { BossPhase.Enraged, BossPhase.Berserk }, phases);
            Assert.IsTrue(level.Enemies.Damage(lease, 2000));
            Assert.AreEqual(100, level.Wallet.TotalEarned);
            Assert.AreEqual(1, level.Enemies.KilledCount);
            Assert.IsFalse(level.Enemies.Damage(lease, 1));
            Assert.AreEqual(100, level.Wallet.TotalEarned);
            Assert.AreEqual(30, level.Enemies.Castle.Current);
        }

        [Test]
        public void TrollRegenerationUsesSimulationSecondsAtAllSpeedsAndFreezesOnPause()
        {
            float[] health = new float[3];
            for (int speed = 1; speed <= 3; speed++)
            {
                var a = Route(); var b = Route("b");
                var plan = new LevelPlan("regen", "Regen", 0, 100,
                    new[] { new WavePlan("one", 0, new SpawnPlan(Troll(), 1, 0, 0, 0)) },
                    new[] { new TowerStats("archer", "Archer", 8, 0.5f, 2.5f, 0.35f, 12, 100) });
                var placement = new PlacementValidator(new Rect(-5, -5, 40, 10), new[] { a, b }, 0.01f,
                    Array.Empty<PlacementCircle>(), new PlacementCircle(a.End, 0.1f), Array.Empty<Rect>());
                var level = new LevelSession(plan, a, b, placement);
                var troll = level.Enemies.Spawn(0, Troll()); troll.SetSpeedMultiplier(0); troll.TakeDamage(40);
                Assert.IsTrue(level.StartWave()); Assert.IsTrue(level.SetSpeed(speed));
                for (int frame = 0; frame < 24 / speed; frame++) level.AdvanceFrame(0.1f);
                health[speed - 1] = troll.Enemy.Health;
                Assert.IsTrue(level.Pause());
                double paused = level.Clock.SimulationTime;
                level.AdvanceFrame(10);
                Assert.AreEqual(paused, level.Clock.SimulationTime);
                Assert.AreEqual(health[speed - 1], troll.Enemy.Health, 0.0001f);
            }
            Assert.Greater(health[0], 120);
            Assert.AreEqual(health[0], health[1], 0.01f);
            Assert.AreEqual(health[0], health[2], 0.01f);
        }

        [Test]
        public void MixedRosterStressUsesTwoHundredLeasesAndFiftyTowersAtThreeSpeed()
        {
            var a = new Route("a", new[] { Vector2.zero, new Vector2(100, 0) });
            var b = new Route("b", new[] { new Vector2(0, -1), new Vector2(100, -1) });
            var roster = new[]
            {
                new TowerStats("archer", "Archer", 8, 0.5f, 2.5f, 0.35f, 12, 100),
                new TowerStats("cannon", "Cannon", 24, 1.5f, 3, 0.45f, 8, 180),
                new TowerStats("bomb", "Bomb", 18, 1.8f, 2.8f, 0.45f, 7, 220, AttackBehavior.FixedAreaProjectile,
                    DamageType.Physical, effectRadius: 0.9f),
                new TowerStats("frost", "Frost", 4, 1.2f, 2.4f, 0.35f, 1, 150, AttackBehavior.FrostBurst,
                    DamageType.Magical, effectRadius: 0.8f, slowStrength: 0.3f, slowDuration: 2),
                new TowerStats("tesla", "Tesla", 16, 1.3f, 2.7f, 0.45f, 1, 300, AttackBehavior.ChainLightning,
                    DamageType.Magical, maxTargets: 4, jumpDistance: 1.2f, damageFalloff: 0.75f),
                new TowerStats("ballista", "Ballista", 22, 2, 4, 0.55f, 12, 280, AttackBehavior.PiercingProjectile,
                    DamageType.Physical, maxTargets: 4, maxTravelDistance: 5, collisionRadius: 0.08f),
                new TowerStats("inferno", "Inferno", 8, 0.2f, 2.8f, 0.45f, 1, 350, AttackBehavior.InfernoBeam,
                    DamageType.Magical, stage2Dps: 20, stage3Dps: 40)
            };
            var groups = new[]
            {
                new SpawnPlan(new EnemyStats("goblin", 30, 1.4f, 1, 5), 30, 0, 0, 0),
                new SpawnPlan(new EnemyStats("skeleton", 12, 1.6f, 1, 2, collisionRadius: 0.16f), 50, 0, 0, 1),
                new SpawnPlan(new EnemyStats("orc", 100, 1, 2, 12, physicalArmor: 12, collisionRadius: 0.27f), 30, 0, 0, 0),
                new SpawnPlan(new EnemyStats("golem", 300, 0.65f, 4, 25, physicalArmor: 4, collisionRadius: 0.38f), 25, 0, 0, 1),
                new SpawnPlan(Troll(), 25, 0, 0, 0),
                new SpawnPlan(Shaman(), 25, 0, 0, 1),
                new SpawnPlan(Boss(), 15, 0, 0, 0)
            };
            var plan = new LevelPlan("m5_stress", "M5 Stress", 100000, 100000,
                new[] { new WavePlan("mixed", 0, groups) }, roster);
            var placement = new PlacementValidator(new Rect(-5, -5, 110, 10), new[] { a, b }, 0.01f,
                Array.Empty<PlacementCircle>(), new PlacementCircle(a.End, 0.1f), Array.Empty<Rect>());
            var level = new LevelSession(plan, a, b, placement);
            int placed = 0;
            for (float x = -3; x < 55 && placed < 50; x += 1.2f)
                for (int row = 0; row < 2 && placed < 50; row++)
                {
                    var stats = roster[placed % roster.Length];
                    var position = new Vector2(x, row == 0 ? 1.5f : -2.5f);
                    if (level.Combat.CheckPlacement(stats, position) != PlacementFailure.None) continue;
                    Assert.IsTrue(level.TryPurchase(stats.Id, position, out _, out _)); placed++;
                }
            Assert.AreEqual(50, placed);
            Assert.IsTrue(level.StartWave()); Assert.IsTrue(level.SetSpeed(3));
            level.AdvanceFrame(0.1f);
            Assert.AreEqual(200, level.Wave.SpawnedCount);
            Assert.AreEqual(50, level.Combat.ActiveTowerCount);
            for (int i = 0; i < 30; i++) level.AdvanceFrame(0.1f);
            foreach (var lease in level.Enemies.Active)
            {
                Assert.Greater(lease.Enemy.Health, 0);
                Assert.LessOrEqual(lease.Enemy.Health, lease.Enemy.MaximumHealth);
                Assert.IsFalse(float.IsNaN(lease.Enemy.EffectiveSpeed) || float.IsInfinity(lease.Enemy.EffectiveSpeed));
                Assert.GreaterOrEqual(lease.Enemy.EffectiveSpeed, 0);
            }
            Assert.IsTrue(level.Pause());
            double time = level.Clock.SimulationTime;
            level.AdvanceFrame(10); Assert.AreEqual(time, level.Clock.SimulationTime);
            int active = level.Enemies.ActiveCount;
            level.Retry();
            Assert.AreEqual(0, level.Enemies.Pool.InUse);
            Assert.AreEqual(0, level.Combat.ProjectilePool.InUse);
            Assert.AreEqual(0, level.Combat.ActiveTowerCount);
            Debug.Log($"M5 stress: 200 spawned, 50 towers, {active} active before Retry, 3x and Tactical Pause passed.");
        }
    }
}

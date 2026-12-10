using System;
using MedievalDefense.Application;
using MedievalDefense.Domain;
using NUnit.Framework;
using UnityEngine;

namespace MedievalDefense.Tests.EditMode
{
    public class TowerCombatTests
    {
        private static Route A() => new Route("a", new[] { new Vector2(-4, 0), Vector2.zero, new Vector2(0, 4) });
        private static Route B() => new Route("b", new[] { new Vector2(-4, -2), new Vector2(4, -2), new Vector2(4, 4) });
        private static TowerStats Archer() => new TowerStats("archer", "Archer Tower", 8, 0.5f, 2.5f, 0.35f, 12, 100);
        private static TowerStats Cannon() => new TowerStats("cannon", "Cannon Tower", 24, 1.5f, 3, 0.45f, 8, 180);
        private static EnemyStats Goblin() => new EnemyStats("goblin", 30, 1, 1, 5);
        private static PlacementValidator Placement() => new PlacementValidator(new Rect(-5, -5, 10, 10),
            new[] { A(), B() }, 0.25f,
            new[] { new PlacementCircle(new Vector2(-4, 0), 0.5f), new PlacementCircle(new Vector2(-4, -2), 0.5f) },
            new PlacementCircle(new Vector2(0, 4), 0.5f), new[] { new Rect(2, 2, 1, 1) });

        [Test]
        public void PlacementChecksWholeFootprintRoadsCornersAndBounds()
        {
            var validator = Placement();
            var towers = new System.Collections.Generic.List<TowerRuntime>();
            Assert.AreEqual(PlacementFailure.None, validator.Check(new Vector2(-2, 2), 0.35f, towers));
            Assert.AreEqual(PlacementFailure.OutsideBattlefield, validator.Check(new Vector2(-5.1f, 2), 0.35f, towers));
            Assert.AreEqual(PlacementFailure.OutsideBattlefield, validator.Check(new Vector2(-4.65f, 2), 0.35f, towers));
            Assert.AreEqual(PlacementFailure.Road, validator.Check(new Vector2(-2, 0.6f), 0.35f, towers));
            Assert.AreEqual(PlacementFailure.Road, validator.Check(new Vector2(0.6f, 0), 0.35f, towers));
            Assert.AreEqual(PlacementFailure.Road, validator.Check(new Vector2(2, -1.4f), 0.35f, towers));
            Assert.AreEqual(PlacementFailure.Road, validator.Check(new Vector2(0.6f, 4), 0.35f, towers));
            Assert.AreEqual(PlacementFailure.Road, validator.Check(new Vector2(-2, 0.7f), 0.45f, towers));
            Assert.AreEqual(PlacementFailure.None, validator.Check(new Vector2(-2, 0.7f), 0.35f, towers));
        }

        [Test]
        public void PlacementChecksTowersObstaclesSpawnCastleAndRemoval()
        {
            var validator = Placement();
            var towers = new System.Collections.Generic.List<TowerRuntime>();
            Assert.AreEqual(PlacementFailure.Obstacle, validator.Check(new Vector2(2.5f, 2.5f), 0.2f, towers));
            Assert.AreEqual(PlacementFailure.Spawn, validator.Check(new Vector2(-4.7f, 0), 0.2f, towers));
            Assert.AreEqual(PlacementFailure.Castle, validator.Check(new Vector2(0, 4.7f), 0.2f, towers));
            var tower = new TowerRuntime(Archer(), new Vector2(-2, 2));
            towers.Add(tower);
            Assert.AreEqual(PlacementFailure.Tower, validator.Check(new Vector2(-1.2f, 2), Cannon().FootprintRadius, towers));
            tower.Remove();
            Assert.AreEqual(PlacementFailure.None, validator.Check(new Vector2(-1.2f, 2), Cannon().FootprintRadius, towers));
        }

        [Test]
        public void PlacementRejectsInvalidNumbers()
        {
            var validator = Placement();
            var towers = new System.Collections.Generic.List<TowerRuntime>();
            Assert.AreEqual(PlacementFailure.InvalidInput, validator.Check(new Vector2(float.NaN, 0), 0.3f, towers));
            Assert.AreEqual(PlacementFailure.InvalidInput, validator.Check(Vector2.zero, float.PositiveInfinity, towers));
            Assert.AreEqual(PlacementFailure.InvalidInput, validator.Check(Vector2.zero, 0, towers));
            Assert.Throws<ArgumentException>(() => new PlacementValidator(new Rect(0, 0, 0, 1), new[] { A() }, 0.2f,
                Array.Empty<PlacementCircle>(), new PlacementCircle(Vector2.zero, 0), Array.Empty<Rect>()));
        }

        [Test]
        public void FirstTargetUsesAbsoluteRemainingDistanceAcrossRoutesAndStableTie()
        {
            var shortRoute = new Route("short", new[] { Vector2.zero, new Vector2(10, 0) });
            var longRoute = new Route("long", new[] { Vector2.zero, new Vector2(20, 0) });
            var first = new EnemyRuntime().Activate(Goblin(), shortRoute);
            var second = new EnemyRuntime().Activate(Goblin(), longRoute);
            first.Tick(5);
            second.Tick(10);
            var list = new[] { second, first };
            Assert.AreSame(first.Enemy, FirstTargeting.Select(new Vector2(8, 0), 3, list).Enemy);
            Assert.IsFalse(FirstTargeting.Select(new Vector2(100, 0), 1, list).IsCurrent);
            second.Tick(5);
            Assert.AreSame(first.Enemy, FirstTargeting.Select(new Vector2(8, 0), 3, list).Enemy);
            var sameRoute = new Route("tie", new[] { Vector2.zero, new Vector2(10, 0) });
            var a = new EnemyRuntime().Activate(Goblin(), sameRoute);
            var b = new EnemyRuntime().Activate(Goblin(), sameRoute);
            Assert.AreSame(a.Enemy, FirstTargeting.Select(Vector2.zero, 0, new[] { b, a }).Enemy);
        }

        [Test]
        public void TargetingExcludesDeadAndStaleLeases()
        {
            var route = new Route("r", new[] { Vector2.zero, new Vector2(10, 0) });
            var pool = new EnemyPool(1);
            var dead = pool.Acquire(Goblin(), route);
            dead.TakeDamage(30);
            Assert.IsFalse(FirstTargeting.Select(Vector2.zero, 2, new[] { dead }).IsCurrent);
            pool.Release(dead);
            var current = pool.Acquire(Goblin(), route);
            Assert.IsFalse(FirstTargeting.Select(Vector2.zero, 2, new[] { dead }).IsCurrent);
            Assert.AreSame(current.Enemy, FirstTargeting.Select(Vector2.zero, 2, new[] { dead, current }).Enemy);
        }

        [Test]
        public void TowerFirstShotCooldownAndIdlePolicy()
        {
            var tower = new TowerRuntime(Archer(), Vector2.zero);
            Assert.IsTrue(tower.TryFire());
            tower.AdvanceCooldown(0.49f);
            Assert.IsFalse(tower.TryFire());
            tower.AdvanceCooldown(0.01f);
            Assert.IsTrue(tower.TryFire());
            tower.AdvanceCooldown(100);
            Assert.IsTrue(tower.TryFire());
            Assert.IsFalse(tower.TryFire());
            tower.Remove();
            tower.AdvanceCooldown(100);
            Assert.IsFalse(tower.TryFire());
            Assert.AreEqual(3, tower.ShotsFired);
            var cannon = new TowerRuntime(Cannon(), Vector2.zero);
            Assert.IsTrue(cannon.TryFire());
            cannon.AdvanceCooldown(1.49f);
            Assert.IsFalse(cannon.TryFire());
            cannon.AdvanceCooldown(0.01f);
            Assert.IsTrue(cannon.TryFire());
        }

        [Test]
        public void ProjectileTracksMovingTargetImpactsOnceAndPoolResets()
        {
            var route = new Route("r", new[] { new Vector2(5, 0), new Vector2(20, 0) });
            var enemy = new EnemyRuntime().Activate(Goblin(), route);
            var tower = new TowerRuntime(Archer(), Vector2.zero);
            var pool = new ProjectilePool(1);
            var projectile = pool.Acquire(tower, enemy);
            enemy.Tick(1);
            Assert.AreEqual(ProjectileOutcome.None, projectile.Tick(0.25f));
            Assert.Greater(projectile.Projectile.Position.x, 0);
            Assert.AreEqual(ProjectileOutcome.Impact, projectile.Tick(10));
            Assert.AreEqual(enemy.Enemy.Position, projectile.Projectile.Position);
            Assert.AreEqual(ProjectileOutcome.None, projectile.Tick(1));
            Assert.IsTrue(pool.Release(projectile));
            Assert.IsFalse(pool.Release(projectile));
            var reused = pool.Acquire(tower, enemy);
            Assert.AreSame(projectile.Projectile, reused.Projectile);
            Assert.AreEqual(8, reused.Projectile.Damage);
            Assert.AreEqual(12, reused.Projectile.Speed);
            Assert.AreEqual(Vector2.zero, reused.Projectile.Position);
            Assert.IsFalse(projectile.IsCurrent);
        }

        [Test]
        public void ProjectileCancelsDeadArrivedAndRecycledTargets()
        {
            var route = new Route("r", new[] { new Vector2(5, 0), new Vector2(6, 0) });
            var pool = new EnemyPool(1);
            var tower = new TowerRuntime(Archer(), Vector2.zero);
            var projectiles = new ProjectilePool(1);
            var target = pool.Acquire(Goblin(), route);
            var shot = projectiles.Acquire(tower, target);
            target.TakeDamage(30);
            Assert.AreEqual(ProjectileOutcome.Cancelled, shot.Tick(0.1f));
            projectiles.Release(shot);
            pool.Release(target);
            var reused = pool.Acquire(Goblin(), route);
            shot = projectiles.Acquire(tower, reused);
            reused.Tick(2);
            Assert.AreEqual(ProjectileOutcome.Cancelled, shot.Tick(0.1f));
            projectiles.Release(shot);
            pool.Release(reused);
            var next = pool.Acquire(Goblin(), route);
            shot = projectiles.Acquire(tower, next);
            pool.Release(next);
            var newest = pool.Acquire(Goblin(), route);
            Assert.AreEqual(ProjectileOutcome.Cancelled, shot.Tick(0.1f));
            Assert.AreEqual(30, newest.Enemy.Health);
        }

        [Test]
        public void CombatAppliesActualDamageAndRemovedTowerStopsFiring()
        {
            var routeA = new Route("a", new[] { Vector2.zero, new Vector2(100, 0) });
            var routeB = new Route("b", new[] { Vector2.one, new Vector2(100, 1) });
            var enemies = new EnemySession(Goblin(), routeA, routeB, 20);
            var placement = new PlacementValidator(new Rect(-5, -5, 110, 10), new[] { routeA, routeB }, 0.25f,
                Array.Empty<PlacementCircle>(), new PlacementCircle(new Vector2(100, 0), 0.5f), Array.Empty<Rect>());
            var combat = new CombatSession(enemies, placement, 1);
            Assert.IsTrue(combat.TryPlace(Archer(), new Vector2(0, 2), out var tower, out _));
            combat.Tick(5);
            Assert.AreEqual(0, tower.ShotsFired);
            enemies.Spawn(0).SetSpeedMultiplier(0);
            enemies.Damage(enemies.Active[0], 25);
            combat.Tick(0.01f);
            Assert.AreEqual(1, tower.ShotsFired);
            Assert.AreEqual(1, combat.ActiveProjectileCount);
            combat.Tick(0.2f);
            Assert.AreEqual(1, tower.ShotsFired);
            Assert.AreEqual(0, enemies.ActiveCount);
            Assert.AreEqual(1, enemies.KilledCount);
            Assert.AreEqual(5, tower.TotalDamageDealt);
            combat.Tick(0.5f);
            Assert.AreEqual(1, tower.ShotsFired);
            Assert.IsTrue(combat.RemoveTower(tower));
            enemies.Spawn(0).SetSpeedMultiplier(0);
            combat.Tick(5);
            Assert.AreEqual(1, tower.ShotsFired);
        }

        [Test]
        public void FiredProjectileSurvivesSourceRemovalAndRepeatedPoolReuse()
        {
            var a = new Route("a", new[] { new Vector2(5, 0), new Vector2(100, 0) });
            var b = new Route("b", new[] { new Vector2(5, 1), new Vector2(100, 1) });
            var enemies = new EnemySession(Goblin(), a, b, 20);
            var placement = new PlacementValidator(new Rect(-5, -5, 110, 10), new[] { a, b }, 0.25f,
                Array.Empty<PlacementCircle>(), new PlacementCircle(a.End, 0.5f), Array.Empty<Rect>());
            var combat = new CombatSession(enemies, placement, 1);
            var longRange = new TowerStats("archer", "Archer", 8, 0.5f, 10, 0.35f, 12, 100);
            Assert.IsTrue(combat.TryPlace(longRange, Vector2.zero, out var tower, out _));
            var target = enemies.Spawn(0);
            target.SetSpeedMultiplier(0);
            combat.Tick(0.01f);
            Assert.AreEqual(1, combat.ActiveProjectileCount);
            Assert.IsTrue(combat.RemoveTower(tower));
            combat.Tick(0.5f);
            Assert.AreEqual(22, target.Enemy.Health);
            Assert.AreEqual(8, tower.TotalDamageDealt);
            Assert.AreEqual(0, combat.ActiveProjectileCount);
            var pool = combat.ProjectilePool;
            for (int i = 0; i < 20; i++)
            {
                var lease = pool.Acquire(tower, target);
                Assert.IsTrue(pool.Release(lease));
                Assert.IsFalse(pool.Release(lease));
            }
            Assert.AreEqual(0, pool.InUse);
        }

        [Test]
        public void ArrivalBeforeTargetingPreventsProjectileAndDuplicateCastleDamage()
        {
            var a = new Route("a", new[] { Vector2.zero, new Vector2(0.1f, 0) });
            var b = new Route("b", new[] { Vector2.one, new Vector2(1.1f, 1) });
            var enemies = new EnemySession(Goblin(), a, b, 20);
            var placement = new PlacementValidator(new Rect(-5, -5, 10, 10), new[] { a, b }, 0.25f,
                Array.Empty<PlacementCircle>(), new PlacementCircle(a.End, 0.3f), Array.Empty<Rect>());
            var combat = new CombatSession(enemies, placement);
            var longRange = new TowerStats("archer", "Archer", 8, 0.5f, 10, 0.35f, 12, 100);
            Assert.IsTrue(combat.TryPlace(longRange, new Vector2(-1, -1), out var tower, out _));
            enemies.Spawn(0);
            combat.Tick(0);
            Assert.AreEqual(0, tower.ShotsFired);
            combat.Tick(1);
            Assert.AreEqual(0, tower.ShotsFired);
            Assert.AreEqual(0, combat.ActiveProjectileCount);
            Assert.AreEqual(19, enemies.Castle.Current);
            combat.Tick(1);
            Assert.AreEqual(19, enemies.Castle.Current);
        }

        [Test]
        public void FiredProjectileContinuesAfterTargetLeavesTowerRange()
        {
            var a = new Route("a", new[] { Vector2.zero, new Vector2(100, 0) });
            var b = new Route("b", new[] { Vector2.one, new Vector2(100, 1) });
            var enemies = new EnemySession(Goblin(), a, b, 20);
            var placement = new PlacementValidator(new Rect(-5, -5, 110, 10), new[] { a, b }, 0.25f,
                Array.Empty<PlacementCircle>(), new PlacementCircle(a.End, 0.5f), Array.Empty<Rect>());
            var combat = new CombatSession(enemies, placement);
            Assert.IsTrue(combat.TryPlace(Archer(), new Vector2(0, 2), out var tower, out _));
            var target = enemies.Spawn(0);
            combat.Tick(0.01f);
            Assert.AreEqual(1, tower.ShotsFired);
            target.SetSpeedMultiplier(10);
            combat.Tick(0.4f);
            Assert.Greater(target.Enemy.Position.x, tower.Stats.Range);
            Assert.AreEqual(22, target.Enemy.Health);
            Assert.AreEqual(0, combat.ActiveProjectileCount);
        }

        [Test]
        public void ProjectileLifetimeCancelsUnresolvedTarget()
        {
            var route = new Route("r", new[] { new Vector2(100, 0), new Vector2(200, 0) });
            var target = new EnemyRuntime().Activate(Goblin(), route);
            var slow = new TowerRuntime(new TowerStats("slow", "Slow", 2, 1, 200, 0.3f, 1, 0), Vector2.zero);
            var pool = new ProjectilePool(0);
            var lease = pool.Acquire(slow, target, 0.1f);
            Assert.AreEqual(ProjectileOutcome.Cancelled, lease.Tick(0.2f));
            Assert.AreEqual(ProjectileOutcome.None, lease.Tick(0.2f));
            Assert.IsTrue(pool.Release(lease));
        }

        [Test]
        public void StressTwoHundredEnemiesFiftyTowersAndPoolCleanup()
        {
            var a = new Route("a", new[] { new Vector2(-10, 0), new Vector2(10, 0) });
            var b = new Route("b", new[] { new Vector2(-10, 1), new Vector2(10, 1) });
            var enemies = new EnemySession(Goblin(), a, b, 100);
            var validator = new PlacementValidator(new Rect(-20, -20, 40, 40), new[] { a, b }, 0.25f,
                Array.Empty<PlacementCircle>(), new PlacementCircle(new Vector2(10, 0), 0.5f), Array.Empty<Rect>());
            var combat = new CombatSession(enemies, validator, 1);
            var wide = new TowerStats("stress", "Stress Tower", 8, 0.5f, 12, 0.3f, 1, 0);
            for (int row = 0; row < 5; row++)
                for (int column = 0; column < 10; column++)
                    Assert.IsTrue(combat.TryPlace(wide, new Vector2(-10 + column * 2, -2 - row * 2), out _, out _));
            for (int i = 0; i < 200; i++) enemies.Spawn(i % 2).SetSpeedMultiplier(0);
            combat.Tick(0.01f);
            Assert.AreEqual(200, enemies.ActiveCount);
            Assert.AreEqual(50, combat.ActiveTowerCount);
            Assert.Greater(combat.ActiveProjectileCount, 1);
            int peakProjectiles = combat.ActiveProjectileCount;
            for (int i = 0; i < 20; i++)
            {
                combat.Tick(0.5f);
                peakProjectiles = Math.Max(peakProjectiles, combat.ActiveProjectileCount);
                Assert.AreEqual(200, enemies.KilledCount + enemies.ReachedCount + enemies.ActiveCount);
                Assert.AreEqual(enemies.ActiveCount, enemies.Pool.InUse);
                Assert.AreEqual(combat.ActiveProjectileCount, combat.ProjectilePool.InUse);
            }
            Assert.AreEqual(100, enemies.Castle.Current);
            Debug.Log($"M2 stress: 200 spawned enemies, 50 towers, {peakProjectiles} peak simultaneous projectiles, {enemies.KilledCount} killed before reset.");
            combat.Reset();
            Assert.AreEqual(0, enemies.ActiveCount);
            Assert.AreEqual(0, combat.ActiveTowerCount);
            Assert.AreEqual(0, combat.ActiveProjectileCount);
            Assert.AreEqual(0, enemies.Pool.InUse);
            Assert.AreEqual(0, combat.ProjectilePool.InUse);
        }
    }
}


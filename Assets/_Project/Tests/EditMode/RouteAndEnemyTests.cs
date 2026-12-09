using System;
using MedievalDefense.Application;
using MedievalDefense.Domain;
using NUnit.Framework;
using UnityEngine;

namespace MedievalDefense.Tests.EditMode
{
    public class RouteAndEnemyTests
    {
        private static Route RouteA() => new Route("a", new[] { new Vector2(0, 0), new Vector2(0, 2), new Vector2(3, 2), new Vector2(3, 4) });
        private static Route RouteB() => new Route("b", new[] { new Vector2(1, 0), new Vector2(1, 3), new Vector2(3, 4) });
        private static EnemyStats Goblin() => new EnemyStats("goblin", 30, 2, 3, 5);

        [Test]
        public void RoutePrecomputesLengthsAndEvaluatesTurns()
        {
            var route = RouteA();
            Assert.AreEqual(7, route.TotalLength, 0.0001f);
            Assert.AreEqual(3, route.SegmentCount);
            Assert.AreEqual(2, route.GetSegmentLength(0));
            Assert.AreEqual(5, route.GetCumulativeDistance(2));
            Assert.AreEqual(new Vector2(2, 2), route.EvaluatePosition(4));
            Assert.AreEqual(Vector2.right, route.EvaluateDirection(2));
            Assert.AreEqual(3, route.Remaining(4));
            Assert.IsTrue(route.IsComplete(100));
            Assert.AreEqual(route.End, route.EvaluatePosition(100));
            Assert.AreEqual(route.Start, route.EvaluatePosition(-10));
        }

        [Test]
        public void RouteRejectsMalformedDataAndSkipsConsecutiveDuplicates()
        {
            Assert.Throws<ArgumentException>(() => new Route("", new[] { Vector2.zero, Vector2.one }));
            Assert.Throws<ArgumentException>(() => new Route("bad", new[] { Vector2.zero, Vector2.zero }));
            Assert.Throws<ArgumentException>(() => new Route("bad", new[] { Vector2.zero, new Vector2(float.NaN, 1) }));
            var route = new Route("valid", new[] { Vector2.zero, Vector2.zero, Vector2.right, Vector2.right });
            Assert.AreEqual(2, route.PointCount);
            Assert.AreEqual(1, route.TotalLength);
            Assert.AreEqual(Vector2.zero, route.EvaluatePosition(float.NaN));
        }

        [Test]
        public void EnemyCrossesSeveralSegmentsAndStopsAtDestination()
        {
            var enemy = new EnemyRuntime();
            var lease = enemy.Activate(Goblin(), RouteA());
            Assert.AreEqual(EnemyOutcome.None, lease.Tick(2));
            Assert.AreEqual(4, enemy.DistanceTravelled, 0.0001f);
            Assert.AreEqual(new Vector2(2, 2), enemy.Position);
            Assert.AreEqual(EnemyOutcome.ReachedDestination, lease.Tick(10));
            Assert.AreEqual(7, enemy.DistanceTravelled);
            Assert.AreEqual(0, enemy.RemainingDistance);
            Assert.AreEqual(EnemyOutcome.None, lease.Tick(1));
            Assert.AreEqual(EnemyOutcome.None, lease.TakeDamage(100));
        }

        [Test]
        public void DamageClampsHealthAndDeathHappensOnce()
        {
            var enemy = new EnemyRuntime();
            var lease = enemy.Activate(Goblin(), RouteA());
            Assert.AreEqual(30, enemy.Health);
            Assert.AreEqual(EnemyOutcome.None, lease.TakeDamage(10));
            Assert.AreEqual(20, enemy.Health);
            Assert.AreEqual(EnemyOutcome.None, lease.TakeDamage(float.NaN));
            Assert.AreEqual(EnemyOutcome.None, lease.TakeDamage(-1));
            Assert.AreEqual(EnemyOutcome.Died, lease.TakeDamage(100));
            Assert.AreEqual(0, enemy.Health);
            Assert.AreEqual(EnemyOutcome.None, lease.TakeDamage(100));
            Assert.AreEqual(EnemyOutcome.None, lease.Tick(100));
            Assert.AreEqual(EnemyLifecycle.Dead, enemy.State);
        }

        [Test]
        public void PoolResetsStateAndRejectsStaleLease()
        {
            var pool = new EnemyPool(1);
            var old = pool.Acquire(Goblin(), RouteA());
            old.TakeDamage(15);
            old.SetSpeedMultiplier(0.5f);
            old.Tick(1);
            Assert.IsTrue(pool.Release(old));
            Assert.IsFalse(pool.Release(old));
            var current = pool.Acquire(Goblin(), RouteB());
            Assert.AreSame(old.Enemy, current.Enemy);
            Assert.AreEqual(30, current.Enemy.Health);
            Assert.AreEqual(0, current.Enemy.DistanceTravelled);
            Assert.AreEqual(2, current.Enemy.EffectiveSpeed);
            Assert.AreEqual("b", current.Enemy.Route.Id);
            Assert.AreEqual(EnemyLifecycle.Alive, current.Enemy.State);
            Assert.IsFalse(old.IsCurrent);
            Assert.AreEqual(EnemyOutcome.None, old.TakeDamage(100));
            Assert.AreEqual(30, current.Enemy.Health);
        }

        [Test]
        public void CastleClampsDamageEmitsDepletionOnceAndResets()
        {
            var castle = new CastleHealth(5);
            int changes = 0, depletions = 0;
            castle.Changed += (_, __) => changes++;
            castle.Depleted += () => depletions++;
            Assert.IsTrue(castle.ApplyDamage(3));
            Assert.IsTrue(castle.ApplyDamage(100));
            Assert.IsFalse(castle.ApplyDamage(1));
            Assert.AreEqual(0, castle.Current);
            Assert.AreEqual(1, depletions);
            Assert.AreEqual(2, changes);
            castle.Reset();
            Assert.AreEqual(5, castle.Current);
            Assert.AreEqual(3, changes);
        }

        [Test]
        public void DeathBeforeMovementPreventsCastleDamageAndDuplicateOutcomes()
        {
            var session = new EnemySession(Goblin(), RouteA(), RouteB(), 10, 1);
            var dead = session.Spawn(0);
            Assert.IsTrue(session.Damage(dead, 30));
            session.Tick(100);
            Assert.AreEqual(0, session.ActiveCount);
            Assert.AreEqual(1, session.KilledCount);
            Assert.AreEqual(0, session.ReachedCount);
            Assert.AreEqual(10, session.Castle.Current);
            Assert.IsFalse(session.Damage(dead, 30));
            session.Spawn(1);
            session.Tick(100);
            session.Tick(100);
            Assert.AreEqual(1, session.ReachedCount);
            Assert.AreEqual(7, session.Castle.Current);
        }

        [Test]
        public void SplitSimulationMatchesSingleStep()
        {
            var first = new EnemyRuntime();
            var second = new EnemyRuntime();
            var a = first.Activate(Goblin(), RouteA());
            var b = second.Activate(Goblin(), RouteA());
            a.Tick(1.75f);
            for (int i = 0; i < 7; i++) b.Tick(0.25f);
            Assert.AreEqual(first.DistanceTravelled, second.DistanceTravelled, 0.0001f);
            Assert.AreEqual(first.Position.x, second.Position.x, 0.0001f);
            Assert.AreEqual(first.Position.y, second.Position.y, 0.0001f);
        }
        [Test]
        public void InvalidSimulationInputsAreRejected()
        {
            var session = new EnemySession(Goblin(), RouteA(), RouteB(), 10);
            Assert.Throws<ArgumentOutOfRangeException>(() => session.Tick(float.NaN));
            Assert.Throws<ArgumentOutOfRangeException>(() => session.Tick(-1));
            Assert.Throws<ArgumentOutOfRangeException>(() => session.QueueGroup(2, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => session.Spawn(2));
            var lease = session.Spawn(0);
            Assert.AreEqual(EnemyOutcome.None, lease.TakeDamage(float.PositiveInfinity));
            Assert.AreEqual(30, lease.Enemy.Health);
        }
    }
}



using System;
using MedievalDefense.Application;
using MedievalDefense.Domain;
using NUnit.Framework;
using UnityEngine;

namespace MedievalDefense.Tests.EditMode
{
    public class WaveEconomyTests
    {
        private static Route A() => new Route("route_a", new[] { Vector2.zero, new Vector2(10, 0) });
        private static Route B() => new Route("route_b", new[] { new Vector2(0, 1), new Vector2(10, 1) });
        private static EnemyStats Goblin() => new EnemyStats("goblin", 30, 1, 1, 5);
        private static TowerStats Archer() => new TowerStats("archer", "Archer", 8, 0.5f, 2.5f, 0.35f, 12, 100);
        private static TowerStats Cannon() => new TowerStats("cannon", "Cannon", 24, 1.5f, 3, 0.45f, 8, 180);
        private static WavePlan Wave(string id, int count = 1, float delay = 0, float interval = 0) =>
            new WavePlan(id, 50, new SpawnPlan(Goblin(), count, interval, delay, 0));
        private static LevelSession Session(int gold = 400, int castle = 20, params WavePlan[] waves)
        {
            var a = A(); var b = B();
            if (waves == null || waves.Length == 0) waves = new[] { Wave("one"), Wave("two") };
            var plan = new LevelPlan("test", "Test Level", gold, castle, waves, new[] { Archer(), Cannon() });
            var validator = new PlacementValidator(new Rect(-5, -5, 20, 10), new[] { a, b }, 0.25f,
                Array.Empty<PlacementCircle>(), new PlacementCircle(a.End, 0.5f), Array.Empty<Rect>());
            return new LevelSession(plan, a, b, validator);
        }
        private static void Frames(LevelSession session, int count, float delta = 0.1f)
        {
            for (int i = 0; i < count; i++) session.AdvanceFrame(delta);
        }

        [Test]
        public void WaveSchedulerHandlesConcurrentGroupsLargeStepsAndPendingCompletion()
        {
            var plan = new WavePlan("wave", 50,
                new SpawnPlan(Goblin(), 3, 0.5f, 0, 0),
                new SpawnPlan(Goblin(), 2, 0.5f, 0, 1));
            var scheduler = new WaveScheduler();
            var pool = new EnemyPool(5);
            var leases = new System.Collections.Generic.List<EnemyLease>();
            int firstRoute = -1, secondRoute = -1;
            Assert.AreEqual(0, scheduler.SpawnedCount);
            scheduler.Tick(1, _ => { Assert.Fail("Spawned before start."); return default; });
            Assert.IsTrue(scheduler.Start(plan));
            Assert.IsFalse(scheduler.Start(plan));
            scheduler.Tick(0, group =>
            {
                if (firstRoute == -1) firstRoute = group.RouteIndex;
                else secondRoute = group.RouteIndex;
                var lease = pool.Acquire(group.Enemy, group.RouteIndex == 0 ? A() : B());
                leases.Add(lease);
                return lease;
            });
            Assert.AreEqual(0, firstRoute);
            Assert.AreEqual(1, secondRoute);
            Assert.AreEqual(2, scheduler.SpawnedCount);
            Assert.AreEqual(3, scheduler.PendingCount);
            Assert.IsFalse(scheduler.IsResolved);
            scheduler.Tick(10, group =>
            {
                var lease = pool.Acquire(group.Enemy, group.RouteIndex == 0 ? A() : B());
                leases.Add(lease);
                return lease;
            });
            Assert.AreEqual(5, scheduler.SpawnedCount);
            Assert.AreEqual(0, scheduler.PendingCount);
            Assert.AreEqual(5, scheduler.ActiveCount);
            Assert.IsFalse(scheduler.IsResolved);
            Assert.IsFalse(scheduler.Complete());
            foreach (var lease in leases)
            {
                scheduler.OnEnemyRemoved(lease, EnemyOutcome.Died);
                pool.Release(lease);
            }
            Assert.AreEqual(5, scheduler.KilledCount);
            Assert.IsTrue(scheduler.IsResolved);
            Assert.IsTrue(scheduler.Complete());
            Assert.IsFalse(scheduler.Complete());
        }

        [Test]
        public void DataPlansRejectInvalidGroupsAndLevels()
        {
            Assert.Throws<ArgumentException>(() => new SpawnPlan(Goblin(), 0, 1, 0, 0));
            Assert.Throws<ArgumentException>(() => new SpawnPlan(Goblin(), 1, float.NaN, 0, 0));
            Assert.Throws<ArgumentException>(() => new SpawnPlan(Goblin(), 1, 1, -1, 0));
            Assert.Throws<ArgumentException>(() => new SpawnPlan(Goblin(), 1, 1, 0, 2));
            Assert.Throws<ArgumentException>(() => new WavePlan("", 50, new SpawnPlan(Goblin(), 1, 1, 0, 0)));
            Assert.Throws<ArgumentException>(() => new WavePlan("x", -1, new SpawnPlan(Goblin(), 1, 1, 0, 0)));
            Assert.Throws<ArgumentException>(() => new LevelPlan("x", "X", -1, 20, new[] { Wave("a") }, new[] { Archer() }));
            Assert.Throws<ArgumentException>(() => new LevelPlan("x", "X", 0, 20, Array.Empty<WavePlan>(), new[] { Archer() }));
        }

        [Test]
        public void WalletRejectsDuplicateInvalidInsufficientAndOverflowTransactions()
        {
            var wallet = new GoldWallet(100);
            int notifications = 0;
            wallet.Changed += _ => notifications++;
            Assert.IsFalse(wallet.TrySpend(101, "too-much"));
            Assert.IsFalse(wallet.TrySpend(-1, "negative"));
            Assert.IsFalse(wallet.TryCredit(-1, "bad"));
            Assert.IsFalse(wallet.TryCredit(5, ""));
            Assert.IsTrue(wallet.TrySpend(30, "buy-1"));
            Assert.IsFalse(wallet.TrySpend(30, "buy-1"));
            Assert.IsTrue(wallet.TryCredit(5, "kill-1"));
            Assert.IsFalse(wallet.TryCredit(5, "kill-1"));
            Assert.AreEqual(75, wallet.Current);
            Assert.AreEqual(30, wallet.TotalSpent);
            Assert.AreEqual(5, wallet.TotalEarned);
            Assert.AreEqual(2, notifications);
            var nearMax = new GoldWallet(int.MaxValue - 1);
            Assert.IsFalse(nearMax.TryCredit(2, "overflow"));
            Assert.AreEqual(int.MaxValue - 1, nearMax.Current);
        }

        [Test]
        public void PurchaseIsAtomicAndSaleRefundUsesRecordedInvestment()
        {
            var session = Session();
            Assert.IsFalse(session.TryPurchase("archer", Vector2.zero, out _, out var invalid));
            Assert.AreEqual(PurchaseFailure.InvalidPlacement, invalid);
            Assert.AreEqual(400, session.Wallet.Current);
            Assert.IsTrue(session.TryPurchase("archer", new Vector2(0, 2), out var tower, out _));
            Assert.AreEqual(300, session.Wallet.Current);
            Assert.IsFalse(session.TryPurchase("archer", new Vector2(0, 2), out _, out _));
            Assert.AreEqual(300, session.Wallet.Current);
            Assert.AreEqual(70, session.GetSaleRefund(tower));
            Assert.IsTrue(session.TrySell(tower, out var refund));
            Assert.AreEqual(70, refund);
            Assert.AreEqual(370, session.Wallet.Current);
            Assert.IsFalse(session.TrySell(tower, out _));
            Assert.AreEqual(370, session.Wallet.Current);
            Assert.IsTrue(session.TryPurchase("archer", new Vector2(0, 2), out _, out _));
            Assert.AreEqual(2, session.TowersPurchased);
            Assert.AreEqual(1, session.TowersSold);
        }

        [Test]
        public void FailedCreationAndUnaffordablePurchaseDoNotSpendGold()
        {
            var session = Session();
            session.Combat.TowerPlaced += _ => throw new InvalidOperationException("Presentation failure");
            Assert.IsFalse(session.TryPurchase("archer", new Vector2(0, 2), out _, out var failure));
            Assert.AreEqual(PurchaseFailure.CreationFailed, failure);
            Assert.AreEqual(400, session.Wallet.Current);
            Assert.AreEqual(0, session.Combat.ActiveTowerCount);
            var poor = Session(50);
            Assert.IsFalse(poor.TryPurchase("archer", new Vector2(0, 2), out _, out failure));
            Assert.AreEqual(PurchaseFailure.Unaffordable, failure);
            Assert.AreEqual(50, poor.Wallet.Current);
        }

        [Test]
        public void ManualFirstWaveKillRewardAndWaveRewardResolveOnce()
        {
            var session = Session();
            session.SetAutoStart(true);
            Frames(session, 10);
            Assert.AreEqual(LevelState.Preparation, session.State);
            Assert.AreEqual(0, session.Enemies.SpawnedCount);
            Assert.IsTrue(session.StartWave());
            Assert.IsFalse(session.StartWave());
            Frames(session, 1);
            Assert.AreEqual(1, session.Enemies.ActiveCount);
            session.Enemies.KillAll();
            Assert.AreEqual(405, session.Wallet.Current);
            Frames(session, 1);
            Assert.AreEqual(455, session.Wallet.Current);
            Assert.AreEqual(1, session.CompletedWaves);
            Assert.AreEqual(LevelState.Preparation, session.State);
            Assert.AreEqual(55, session.Wallet.TotalEarned);
            session.AdvanceFrame(0.1f);
            Assert.AreEqual(LevelState.Combat, session.State);
            Assert.AreEqual(2, session.CurrentWaveNumber);
        }

        [Test]
        public void PendingSpawnsBlockCompletionAndArrivalPaysNoKillReward()
        {
            var delayed = Wave("delay", 2, 2, 1);
            var session = Session(400, 20, delayed, Wave("next"));
            Assert.IsTrue(session.StartWave());
            Frames(session, 10);
            Assert.AreEqual(0, session.Enemies.ActiveCount);
            Assert.AreEqual(2, session.Wave.PendingCount);
            Assert.AreEqual(LevelState.Combat, session.State);
            Frames(session, 140);
            Assert.AreEqual(1, session.CompletedWaves);
            Assert.AreEqual(0, session.Enemies.KilledCount);
            Assert.AreEqual(2, session.Enemies.ReachedCount);
            Assert.AreEqual(450, session.Wallet.Current);
            Assert.AreEqual(18, session.Enemies.Castle.Current);
        }

        [Test]
        public void DefeatWinsWhenLastEnemyAlsoCompletesFinalWave()
        {
            var session = Session(400, 1, Wave("only"));
            Assert.IsTrue(session.StartWave());
            Frames(session, 120);
            Assert.AreEqual(LevelState.Defeat, session.State);
            Assert.AreEqual(0, session.Enemies.Castle.Current);
            Assert.AreEqual(0, session.CompletedWaves);
            Assert.AreEqual(400, session.Wallet.Current);
            Assert.IsFalse(session.StartWave());
            Assert.IsFalse(session.TryPurchase("archer", new Vector2(0, 2), out _, out _));
            Assert.IsFalse(session.SetAutoStart(true));
        }

        [Test]
        public void TacticalPauseSpeedAndRetryResetAllSessionState()
        {
            var session = Session();
            Assert.IsTrue(session.TryPurchase("archer", new Vector2(0, 2), out var tower, out _));
            Assert.IsTrue(session.SetSpeed(3));
            Assert.IsTrue(session.StartWave());
            session.AdvanceFrame(0.1f);
            Assert.Greater(session.Enemies.ActiveCount, 0);
            double time = session.Clock.SimulationTime;
            float distance = session.Enemies.Active[0].Enemy.DistanceTravelled;
            float cooldown = tower.Cooldown;
            Assert.IsTrue(session.Pause());
            Assert.IsTrue(session.TryPurchase("cannon", new Vector2(2, 2), out var pausedTower, out _));
            Assert.IsTrue(session.TrySell(pausedTower, out _));
            session.AdvanceFrame(10);
            Assert.AreEqual(time, session.Clock.SimulationTime);
            Assert.AreEqual(distance, session.Enemies.Active[0].Enemy.DistanceTravelled);
            Assert.AreEqual(cooldown, tower.Cooldown);
            Assert.IsTrue(session.Resume());
            Assert.AreEqual(3, session.Clock.Speed);
            session.AdvanceFrame(0.1f);
            Assert.Greater(session.Clock.SimulationTime, time);
            session.Retry();
            Assert.AreEqual(LevelState.Preparation, session.State);
            Assert.AreEqual(400, session.Wallet.Current);
            Assert.AreEqual(1, session.Clock.Speed);
            Assert.AreEqual(0, session.Clock.SimulationTime);
            Assert.AreEqual(0, session.Enemies.ActiveCount);
            Assert.AreEqual(0, session.Combat.ActiveTowerCount);
            Assert.AreEqual(0, session.Combat.ActiveProjectileCount);
            Assert.AreEqual(0, session.Enemies.Pool.InUse);
            Assert.AreEqual(0, session.Combat.ProjectilePool.InUse);
            Assert.IsFalse(session.AutoStart);
            Assert.IsTrue(session.StartWave());
        }

        [Test]
        public void ClockUsesSameFixedStepAtAllSpeedsAndBoundsCatchup()
        {
            var clock = new SimulationClock();
            int first = clock.AdvanceFrame(0.1f, _ => true);
            clock.Reset(); clock.SetSpeed(2);
            int second = clock.AdvanceFrame(0.1f, _ => true);
            clock.Reset(); clock.SetSpeed(3);
            int third = clock.AdvanceFrame(0.1f, _ => true);
            Assert.AreEqual(3, first);
            Assert.AreEqual(6, second);
            Assert.AreEqual(9, third);
            Assert.AreEqual(SimulationClock.FixedStep * 9, clock.SimulationTime, 0.0001);
            clock.Reset(); clock.SetSpeed(3);
            Assert.AreEqual(12, clock.AdvanceFrame(10, _ => true));
            Assert.AreEqual(1, clock.ClampedFrames);
            Assert.Greater(clock.Accumulator, 0);
            Assert.Greater(clock.AdvanceFrame(0, _ => true), 0);
            var one = new SimulationClock();
            var two = new SimulationClock();
            two.SetSpeed(2);
            one.AdvanceFrame(0.2f, _ => true);
            two.AdvanceFrame(0.1f, _ => true);
            Assert.AreEqual(one.TotalTicks, two.TotalTicks);
            Assert.AreEqual(one.SimulationTime, two.SimulationTime);
        }

        [Test]
        public void PooledEnemyReuseCreditsKillEachTimeAndCleanupCreditsNothing()
        {
            var session = Session(400, 20, Wave("one"), Wave("two"));
            Assert.IsTrue(session.StartWave());
            Frames(session, 1);
            var first = session.Enemies.Active[0];
            session.Enemies.KillAll();
            Frames(session, 1);
            Assert.AreEqual(455, session.Wallet.Current);
            Assert.IsTrue(session.StartWave());
            Frames(session, 1);
            Assert.AreSame(first.Enemy, session.Enemies.Active[0].Enemy);
            session.Enemies.KillAll();
            Frames(session, 1);
            Assert.AreEqual(LevelState.Victory, session.State);
            Assert.AreEqual(510, session.Wallet.Current);
            session.Retry();
            Assert.AreEqual(400, session.Wallet.Current);
            Assert.AreEqual(0, session.Wallet.TotalEarned);
            Assert.IsTrue(session.StartWave());
            Frames(session, 1);
            session.Retry();
            Assert.AreEqual(400, session.Wallet.Current);
            Assert.AreEqual(0, session.Enemies.Pool.InUse);
        }

        [Test]
        public void DenseThreeXCombatPausesAndRetriesWithoutPoolLeaks()
        {
            var a = new Route("a", new[] { new Vector2(-10, 0), new Vector2(10, 0) });
            var b = new Route("b", new[] { new Vector2(-10, 1), new Vector2(10, 1) });
            var wave = new WavePlan("dense", 50,
                new SpawnPlan(Goblin(), 100, 0, 0, 0), new SpawnPlan(Goblin(), 100, 0, 0, 1));
            var tower = new TowerStats("stress", "Stress Tower", 8, 0.5f, 12, 0.3f, 1, 100);
            var plan = new LevelPlan("dense", "Dense", 5000, 1000, new[] { wave }, new[] { tower });
            var validator = new PlacementValidator(new Rect(-20, -20, 40, 40), new[] { a, b }, 0.25f,
                Array.Empty<PlacementCircle>(), new PlacementCircle(a.End, 0.5f), Array.Empty<Rect>());
            var session = new LevelSession(plan, a, b, validator);
            for (int row = 0; row < 5; row++)
                for (int column = 0; column < 10; column++)
                    Assert.IsTrue(session.TryPurchase("stress", new Vector2(-10 + column * 2, -2 - row * 2), out _, out _));
            Assert.IsTrue(session.SetSpeed(3));
            Assert.IsTrue(session.StartWave());
            session.AdvanceFrame(0.1f);
            Assert.AreEqual(200, session.Enemies.ActiveCount);
            Assert.AreEqual(50, session.Combat.ActiveTowerCount);
            int shots = session.Combat.ActiveProjectileCount;
            Assert.Greater(shots, 1);
            Assert.IsTrue(session.Pause());
            double time = session.Clock.SimulationTime;
            session.AdvanceFrame(10);
            Assert.AreEqual(time, session.Clock.SimulationTime);
            Assert.AreEqual(shots, session.Combat.ActiveProjectileCount);
            session.Retry();
            Debug.Log($"M3 stress: 200 enemies, 50 towers, {shots} active projectiles at 3x before pause and retry.");
            Assert.AreEqual(0, session.Enemies.ActiveCount);
            Assert.AreEqual(0, session.Combat.ActiveTowerCount);
            Assert.AreEqual(0, session.Combat.ActiveProjectileCount);
            Assert.AreEqual(0, session.Enemies.Pool.InUse);
            Assert.AreEqual(0, session.Combat.ProjectilePool.InUse);
            Assert.AreEqual(5000, session.Wallet.Current);
        }
    }
}


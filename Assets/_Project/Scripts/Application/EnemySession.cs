using System;
using System.Collections.Generic;
using MedievalDefense.Domain;
using UnityEngine;

namespace MedievalDefense.Application
{
    public sealed class EnemyPool
    {
        private readonly Stack<EnemyRuntime> free = new Stack<EnemyRuntime>();
        public int Capacity { get; private set; }
        public int Available => free.Count;
        public int InUse => Capacity - free.Count;

        public EnemyPool(int initialCapacity)
        {
            if (initialCapacity < 0) throw new ArgumentOutOfRangeException(nameof(initialCapacity));
            for (int i = 0; i < initialCapacity; i++) Add();
        }

        public EnemyLease Acquire(EnemyStats stats, Route route)
        {
            if (free.Count == 0) Add();
            return free.Pop().Activate(stats, route);
        }

        public bool Release(EnemyLease lease)
        {
            if (!lease.IsCurrent || !lease.Enemy.Release(lease.Generation)) return false;
            free.Push(lease.Enemy);
            return true;
        }

        private void Add()
        {
            free.Push(new EnemyRuntime());
            Capacity++;
        }
    }

    public sealed class EnemySession
    {
        private readonly Route[] routes;
        private readonly EnemyStats stats;
        private readonly List<EnemyLease> active = new List<EnemyLease>();
        private int pendingSpawns;
        private int pendingNextRoute;
        private float pendingInterval;
        private float pendingTimer;
        private bool moving;
        private readonly List<EnemyLease> auraCandidates = new List<EnemyLease>();
        private readonly Dictionary<EnemyLease, SupportStrength> support = new Dictionary<EnemyLease, SupportStrength>();
        private struct SupportStrength { public float Healing; public float Haste; }

        public CastleHealth Castle { get; }
        public EnemyPool Pool { get; }
        public int ActiveCount => active.Count;
        public int SpawnedCount { get; private set; }
        public int KilledCount { get; private set; }
        public int ReachedCount { get; private set; }
        public int PendingCount => pendingSpawns;
        public IReadOnlyList<EnemyLease> Active => active;
        public event Action<EnemyLease> Spawned;
        public event Action<EnemyLease> Damaged;
        public event Action<EnemyLease, EnemyOutcome> Removed;
        public event Action<EnemyLease, BossPhase> BossPhaseChanged;

        public EnemySession(EnemyStats enemyStats, Route routeA, Route routeB, int castleHealth, int initialPoolCapacity = 24)
        {
            stats = enemyStats;
            routes = new[] { routeA ?? throw new ArgumentNullException(nameof(routeA)), routeB ?? throw new ArgumentNullException(nameof(routeB)) };
            if (routeA.Id == routeB.Id) throw new ArgumentException("Routes need unique identifiers.");
            Castle = new CastleHealth(castleHealth);
            Pool = new EnemyPool(initialPoolCapacity);
        }

        public EnemyLease Spawn(int routeIndex)
            => Spawn(routeIndex, stats);

        public EnemyLease Spawn(int routeIndex, EnemyStats enemyStats)
        {
            if ((uint)routeIndex >= routes.Length) throw new ArgumentOutOfRangeException(nameof(routeIndex));
            var lease = Pool.Acquire(enemyStats, routes[routeIndex]);
            active.Add(lease);
            SpawnedCount++;
            Spawned?.Invoke(lease);
            return lease;
        }

        public void QueueGroup(int count, float interval)
        {
            if (count < 0) throw new ArgumentOutOfRangeException(nameof(count));
            if (float.IsNaN(interval) || float.IsInfinity(interval) || interval <= 0) throw new ArgumentOutOfRangeException(nameof(interval));
            pendingSpawns = count;
            pendingNextRoute = 0;
            pendingInterval = interval;
            pendingTimer = 0;
        }

        // Commands from UI are applied before the next Tick; terminal damage therefore wins over arrival.
        public void Tick(float deltaTime, Func<bool> shouldStop = null)
        {
            if (float.IsNaN(deltaTime) || float.IsInfinity(deltaTime) || deltaTime < 0) throw new ArgumentOutOfRangeException(nameof(deltaTime));
            if (pendingSpawns > 0)
            {
                pendingTimer -= deltaTime;
                while (pendingSpawns > 0 && pendingTimer <= 0)
                {
                    Spawn(pendingNextRoute);
                    pendingNextRoute = 1 - pendingNextRoute;
                    pendingSpawns--;
                    pendingTimer += pendingInterval;
                }
            }
            EvaluateSupport(); // Snapshot before movement; all recipients see the same pre-move positions.
            moving = true;
            for (int i = active.Count - 1; i >= 0; i--)
            {
                if (shouldStop != null && shouldStop()) break;
                var lease = active[i];
                var outcome = lease.Tick(deltaTime);
                if (outcome != EnemyOutcome.None) Resolve(i, outcome);
            }
            moving = false;
            if (shouldStop != null && shouldStop()) return;
            EvaluateSupport(); // Re-evaluate after arrivals, then heal only survivors in current range.
            for (int i = 0; i < active.Count; i++)
            {
                var lease = active[i];
                lease.Regenerate(deltaTime);
                if (support.TryGetValue(lease, out var strength) && strength.Healing > 0)
                    lease.Heal(strength.Healing * deltaTime);
            }
        }

        public bool DamageFirstActive(float amount)
        {
            if (active.Count == 0) return false;
            return Damage(active[0], amount);
        }

        public bool Damage(EnemyLease lease, float amount)
        {
            int index = FindActive(lease);
            if (index < 0) return false;
            var previousPhase = lease.Enemy.Phase;
            float previousHealth = lease.Enemy.Health;
            var outcome = lease.TakeDamage(amount);
            if (outcome != EnemyOutcome.Died && lease.Enemy.Health < previousHealth)
                Damaged?.Invoke(lease);
            if (lease.Enemy.Phase != previousPhase) BossPhaseChanged?.Invoke(lease, lease.Enemy.Phase);
            if (outcome == EnemyOutcome.Died) Resolve(index, outcome);
            return outcome == EnemyOutcome.Died || (amount > 0 && !float.IsNaN(amount) && !float.IsInfinity(amount));
        }

        public void KillAll()
        {
            for (int i = active.Count - 1; i >= 0; i--)
            {
                var lease = active[i];
                var outcome = lease.TakeDamage(float.MaxValue);
                if (outcome == EnemyOutcome.Died) Resolve(i, outcome);
            }
        }

        public void Reset()
        {
            pendingSpawns = 0;
            pendingTimer = 0;
            moving = false;
            support.Clear(); auraCandidates.Clear();
            for (int i = active.Count - 1; i >= 0; i--)
            {
                var lease = active[i];
                Removed?.Invoke(lease, EnemyOutcome.None);
                Pool.Release(lease);
            }
            active.Clear();
            SpawnedCount = 0;
            KilledCount = 0;
            ReachedCount = 0;
            Castle.Reset();
        }

        private int FindActive(EnemyLease lease)
        {
            if (!lease.IsCurrent) return -1;
            for (int i = 0; i < active.Count; i++)
                if (active[i].Enemy == lease.Enemy && active[i].Generation == lease.Generation) return i;
            return -1;
        }

        private void Resolve(int index, EnemyOutcome outcome)
        {
            var lease = active[index];
            bool wasSupport = lease.Enemy.IsSupport;
            if (outcome == EnemyOutcome.Died) KilledCount++;
            else if (outcome == EnemyOutcome.ReachedDestination)
            {
                ReachedCount++;
                Castle.ApplyDamage(lease.Enemy.CastleDamage);
            }
            active.RemoveAt(index);
            support.Remove(lease);
            auraCandidates.Clear();
            Removed?.Invoke(lease, outcome);
            Pool.Release(lease);
            if (wasSupport && !moving) EvaluateSupport();
        }

        private void EvaluateSupport()
        {
            support.Clear();
            for (int i = 0; i < active.Count; i++)
            {
                var source = active[i];
                if (!EnemyQueries.Eligible(source) || !source.Enemy.IsSupport) continue;
                EnemyQueries.InRadius(source.Enemy.Position, source.Enemy.AuraRadius, active, auraCandidates);
                for (int j = 0; j < auraCandidates.Count; j++)
                {
                    var target = auraCandidates[j];
                    if (target.Equals(source) || target.Enemy.IsSupport) continue;
                    support.TryGetValue(target, out var strength);
                    strength.Healing = Mathf.Max(strength.Healing, source.Enemy.AuraHealingRate);
                    strength.Haste = Mathf.Max(strength.Haste, source.Enemy.AuraHaste);
                    support[target] = strength;
                }
            }
            for (int i = 0; i < active.Count; i++)
            {
                var lease = active[i];
                lease.SetHaste(support.TryGetValue(lease, out var strength) ? strength.Haste : 0);
            }
        }
    }
}

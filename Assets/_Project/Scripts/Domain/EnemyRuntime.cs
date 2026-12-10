using System;
using System.Collections.Generic;
using UnityEngine;

namespace MedievalDefense.Domain
{
    public enum EnemyLifecycle { Inactive, Alive, Dead, ReachedDestination }
    public enum EnemyOutcome { None, Died, ReachedDestination }
    public enum StatusEffectType { Slow }

    public readonly struct EnemyStats
    {
        public readonly string Id;
        public readonly float MaximumHealth;
        public readonly float BaseSpeed;
        public readonly int CastleDamage;
        public readonly int KillReward;
        public readonly float PhysicalArmor;
        public readonly float CollisionRadius;

        public EnemyStats(string id, float maximumHealth, float baseSpeed, int castleDamage, int killReward,
            float physicalArmor = 0, float collisionRadius = 0.2f)
        {
            if (string.IsNullOrWhiteSpace(id)) throw new ArgumentException("Enemy identifier is required.", nameof(id));
            if (!Finite(maximumHealth) || maximumHealth <= 0) throw new ArgumentOutOfRangeException(nameof(maximumHealth));
            if (!Finite(baseSpeed) || baseSpeed <= 0) throw new ArgumentOutOfRangeException(nameof(baseSpeed));
            if (castleDamage < 0) throw new ArgumentOutOfRangeException(nameof(castleDamage));
            if (killReward < 0) throw new ArgumentOutOfRangeException(nameof(killReward));
            if (!Finite(physicalArmor) || physicalArmor < 0) throw new ArgumentOutOfRangeException(nameof(physicalArmor));
            if (!Finite(collisionRadius) || collisionRadius <= 0) throw new ArgumentOutOfRangeException(nameof(collisionRadius));
            Id = id;
            MaximumHealth = maximumHealth;
            BaseSpeed = baseSpeed;
            CastleDamage = castleDamage;
            KillReward = killReward;
            PhysicalArmor = physicalArmor;
            CollisionRadius = collisionRadius;
        }

        private static bool Finite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);
    }

    public sealed class EnemyRuntime
    {
        private static int nextRuntimeId;
        private int generation;
        private EnemyStats stats;
        private Route route;
        private float health;
        private float distance;
        private float speedMultiplier;
        private EnemyLifecycle state;
        private readonly List<SlowEffect> slows = new List<SlowEffect>();

        private struct SlowEffect
        {
            public StatusEffectType Type;
            public int Source;
            public float Strength;
            public float Remaining;
        }

        public int RuntimeId { get; } = ++nextRuntimeId;
        public int Generation => generation;
        public EnemyLifecycle State => state;
        public string EnemyId => stats.Id;
        public Route Route => route;
        public float Health => health;
        public float MaximumHealth => stats.MaximumHealth;
        public float BaseSpeed => stats.BaseSpeed;
        public float EffectiveSpeed => stats.BaseSpeed * speedMultiplier * (1f - StrongestSlow);
        public float PhysicalArmor => stats.PhysicalArmor;
        public float CollisionRadius => stats.CollisionRadius;
        public int ActiveSlowCount => slows.Count;
        public float StrongestSlow
        {
            get
            {
                float strongest = 0;
                for (int i = 0; i < slows.Count; i++)
                    if (slows[i].Type == StatusEffectType.Slow) strongest = Mathf.Max(strongest, slows[i].Strength);
                return strongest;
            }
        }
        public int CastleDamage => stats.CastleDamage;
        public int KillReward => stats.KillReward;
        public float DistanceTravelled => distance;
        public float RemainingDistance => route == null ? 0 : route.Remaining(distance);
        public Vector2 Position => route == null ? Vector2.zero : route.EvaluatePosition(distance);
        public Vector2 Direction => route == null ? Vector2.zero : route.EvaluateDirection(distance);

        public EnemyRuntime() { state = EnemyLifecycle.Inactive; }

        public EnemyLease Activate(EnemyStats definition, Route assignedRoute)
        {
            if (state != EnemyLifecycle.Inactive) throw new InvalidOperationException("Enemy is already leased.");
            if (assignedRoute == null) throw new ArgumentNullException(nameof(assignedRoute));
            stats = definition;
            route = assignedRoute;
            health = definition.MaximumHealth;
            distance = 0;
            speedMultiplier = 1;
            slows.Clear();
            state = EnemyLifecycle.Alive;
            generation++;
            return new EnemyLease(this, generation);
        }

        public bool IsLeaseCurrent(int token) => state != EnemyLifecycle.Inactive && generation == token;

        public EnemyOutcome Tick(int token, float deltaTime)
        {
            if (!IsLeaseCurrent(token) || state != EnemyLifecycle.Alive) return EnemyOutcome.None;
            if (float.IsNaN(deltaTime) || float.IsInfinity(deltaTime) || deltaTime < 0) throw new ArgumentOutOfRangeException(nameof(deltaTime));
            if (deltaTime == 0) return EnemyOutcome.None;
            for (int i = slows.Count - 1; i >= 0; i--)
            {
                var effect = slows[i];
                effect.Remaining -= deltaTime;
                if (effect.Remaining <= 0) slows.RemoveAt(i);
                else slows[i] = effect;
            }
            float step = EffectiveSpeed * deltaTime;
            if (float.IsInfinity(step)) step = float.MaxValue;
            distance = Mathf.Min(route.TotalLength, distance + step);
            if (distance < route.TotalLength) return EnemyOutcome.None;
            state = EnemyLifecycle.ReachedDestination;
            return EnemyOutcome.ReachedDestination;
        }

        public EnemyOutcome TakeDamage(int token, float amount)
        {
            if (!IsLeaseCurrent(token) || state != EnemyLifecycle.Alive) return EnemyOutcome.None;
            if (float.IsNaN(amount) || float.IsInfinity(amount) || amount <= 0) return EnemyOutcome.None;
            health = Mathf.Max(0, health - amount);
            if (health > 0) return EnemyOutcome.None;
            state = EnemyLifecycle.Dead;
            return EnemyOutcome.Died;
        }

        public bool SetSpeedMultiplier(int token, float multiplier)
        {
            if (!IsLeaseCurrent(token) || state != EnemyLifecycle.Alive) return false;
            if (float.IsNaN(multiplier) || float.IsInfinity(multiplier) || multiplier < 0) return false;
            speedMultiplier = multiplier;
            return true;
        }

        public bool ApplySlow(int token, int source, float strength, float duration)
        {
            if (!IsLeaseCurrent(token) || state != EnemyLifecycle.Alive) return false;
            if (source < 0 || float.IsNaN(strength) || float.IsInfinity(strength) || strength < 0 || strength >= 1 ||
                float.IsNaN(duration) || float.IsInfinity(duration) || duration <= 0) return false;
            for (int i = 0; i < slows.Count; i++)
            {
                if (slows[i].Source != source) continue;
                var effect = slows[i];
                effect.Strength = strength;
                effect.Remaining = duration;
                slows[i] = effect;
                return true;
            }
            slows.Add(new SlowEffect { Type = StatusEffectType.Slow, Source = source, Strength = strength, Remaining = duration });
            return true;
        }

        public bool Release(int token)
        {
            if (!IsLeaseCurrent(token)) return false;
            route = null;
            stats = default;
            health = 0;
            distance = 0;
            speedMultiplier = 0;
            slows.Clear();
            state = EnemyLifecycle.Inactive;
            return true;
        }
    }

    public readonly struct EnemyLease : IEquatable<EnemyLease>
    {
        public readonly EnemyRuntime Enemy;
        public readonly int Generation;
        public EnemyLease(EnemyRuntime enemy, int generation) { Enemy = enemy; Generation = generation; }
        public bool IsCurrent => Enemy != null && Enemy.IsLeaseCurrent(Generation);
        public EnemyOutcome Tick(float deltaTime) => Enemy == null ? EnemyOutcome.None : Enemy.Tick(Generation, deltaTime);
        public EnemyOutcome TakeDamage(float amount) => Enemy == null ? EnemyOutcome.None : Enemy.TakeDamage(Generation, amount);
        public bool SetSpeedMultiplier(float multiplier) => Enemy != null && Enemy.SetSpeedMultiplier(Generation, multiplier);
        public bool ApplySlow(int source, float strength, float duration) =>
            Enemy != null && Enemy.ApplySlow(Generation, source, strength, duration);
        public bool Equals(EnemyLease other) => Enemy == other.Enemy && Generation == other.Generation;
        public override bool Equals(object obj) => obj is EnemyLease other && Equals(other);
        public override int GetHashCode() => ((Enemy == null ? 0 : Enemy.RuntimeId) * 397) ^ Generation;
    }
}

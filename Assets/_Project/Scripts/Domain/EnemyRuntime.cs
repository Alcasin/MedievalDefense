using System;
using System.Collections.Generic;
using UnityEngine;

namespace MedievalDefense.Domain
{
    public enum EnemyLifecycle { Inactive, Alive, Dead, ReachedDestination }
    public enum EnemyOutcome { None, Died, ReachedDestination }
    public enum StatusEffectType { Slow, ArmorBreak }
    public enum BossPhase { Normal, Enraged, Berserk }

    public readonly struct EnemyStats
    {
        public readonly string Id;
        public readonly float MaximumHealth;
        public readonly float BaseSpeed;
        public readonly int CastleDamage;
        public readonly int KillReward;
        public readonly float PhysicalArmor;
        public readonly float CollisionRadius;
        public readonly float RegenerationRate;
        public readonly float RegenerationDelay;
        public readonly float AuraRadius;
        public readonly float AuraHealingRate;
        public readonly float AuraHaste;
        public readonly float SlowResistance;
        public readonly bool IsBoss;
        public readonly float EnrageThreshold;
        public readonly float BerserkThreshold;
        public readonly float EnrageSpeedMultiplier;
        public readonly float BerserkSpeedMultiplier;

        public EnemyStats(string id, float maximumHealth, float baseSpeed, int castleDamage, int killReward,
            float physicalArmor = 0, float collisionRadius = 0.2f, float regenerationRate = 0,
            float regenerationDelay = 0, float auraRadius = 0, float auraHealingRate = 0,
            float auraHaste = 0, float slowResistance = 0, bool isBoss = false,
            float enrageThreshold = 0.5f, float berserkThreshold = 0.25f,
            float enrageSpeedMultiplier = 1.4f, float berserkSpeedMultiplier = 1.8f)
        {
            if (string.IsNullOrWhiteSpace(id)) throw new ArgumentException("Enemy identifier is required.", nameof(id));
            if (!Finite(maximumHealth) || maximumHealth <= 0) throw new ArgumentOutOfRangeException(nameof(maximumHealth));
            if (!Finite(baseSpeed) || baseSpeed <= 0) throw new ArgumentOutOfRangeException(nameof(baseSpeed));
            if (castleDamage < 0) throw new ArgumentOutOfRangeException(nameof(castleDamage));
            if (killReward < 0) throw new ArgumentOutOfRangeException(nameof(killReward));
            if (!Finite(physicalArmor) || physicalArmor < 0) throw new ArgumentOutOfRangeException(nameof(physicalArmor));
            if (!Finite(collisionRadius) || collisionRadius <= 0) throw new ArgumentOutOfRangeException(nameof(collisionRadius));
            if (!Finite(regenerationRate) || regenerationRate < 0 || !Finite(regenerationDelay) || regenerationDelay < 0 ||
                !Finite(auraRadius) || auraRadius < 0 || !Finite(auraHealingRate) || auraHealingRate < 0 ||
                !Finite(auraHaste) || auraHaste < 0 || !Finite(slowResistance) || slowResistance < 0 || slowResistance > 1 ||
                (auraRadius == 0 && (auraHealingRate > 0 || auraHaste > 0)))
                throw new ArgumentOutOfRangeException(nameof(auraRadius));
            if (isBoss && (!Finite(enrageThreshold) || !Finite(berserkThreshold) ||
                berserkThreshold <= 0 || enrageThreshold <= berserkThreshold || enrageThreshold >= 1 ||
                !Finite(enrageSpeedMultiplier) || !Finite(berserkSpeedMultiplier) ||
                enrageSpeedMultiplier < 1 || berserkSpeedMultiplier < enrageSpeedMultiplier))
                throw new ArgumentOutOfRangeException(nameof(enrageThreshold));
            Id = id;
            MaximumHealth = maximumHealth;
            BaseSpeed = baseSpeed;
            CastleDamage = castleDamage;
            KillReward = killReward;
            PhysicalArmor = physicalArmor;
            CollisionRadius = collisionRadius;
            RegenerationRate = regenerationRate; RegenerationDelay = regenerationDelay;
            AuraRadius = auraRadius; AuraHealingRate = auraHealingRate; AuraHaste = auraHaste;
            SlowResistance = slowResistance; IsBoss = isBoss;
            EnrageThreshold = enrageThreshold; BerserkThreshold = berserkThreshold;
            EnrageSpeedMultiplier = enrageSpeedMultiplier; BerserkSpeedMultiplier = berserkSpeedMultiplier;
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
        private float haste;
        private float timeSinceDamage;
        private BossPhase phase;
        private EnemyLifecycle state;
        private readonly List<TimedEffect> slows = new List<TimedEffect>();
        private readonly List<TimedEffect> armorBreaks = new List<TimedEffect>();
        private float freezeRemaining, freezeImmunity;

        private struct TimedEffect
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
        public float EffectiveSpeed
        {
            get
            {
                float speed = (freezeRemaining > 0 ? 0 : stats.BaseSpeed) * speedMultiplier * PhaseMultiplier * (1f + haste) *
                    (1f - StrongestSlow * (1f - stats.SlowResistance));
                return float.IsNaN(speed) ? 0 : float.IsInfinity(speed) ? float.MaxValue : Mathf.Max(0, speed);
            }
        }
        public float PhaseMultiplier => phase == BossPhase.Berserk ? stats.BerserkSpeedMultiplier :
            phase == BossPhase.Enraged ? stats.EnrageSpeedMultiplier : 1f;
        public BossPhase Phase => phase;
        public bool IsBoss => stats.IsBoss;
        public bool IsSupport => stats.AuraRadius > 0;
        public float AuraRadius => stats.AuraRadius;
        public float AuraHealingRate => stats.AuraHealingRate;
        public float AuraHaste => stats.AuraHaste;
        public float Haste => haste;
        public float TimeSinceDamage => timeSinceDamage;
        public bool IsRegenerating => state == EnemyLifecycle.Alive && stats.RegenerationRate > 0 &&
            health < stats.MaximumHealth && timeSinceDamage >= stats.RegenerationDelay;
        public float PhysicalArmor => stats.PhysicalArmor;
        public float EffectivePhysicalArmor
        {
            get
            {
                float strongest = 0;
                for (int i = 0; i < armorBreaks.Count; i++) strongest = Mathf.Max(strongest, armorBreaks[i].Strength);
                return Mathf.Max(0, stats.PhysicalArmor * (1f - strongest));
            }
        }
        public bool IsFrozen => freezeRemaining > 0;
        public float FreezeRemaining => freezeRemaining;
        public float FreezeImmunityRemaining => freezeImmunity;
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

        private static bool Finite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);

        public EnemyLease Activate(EnemyStats definition, Route assignedRoute)
        {
            if (state != EnemyLifecycle.Inactive) throw new InvalidOperationException("Enemy is already leased.");
            if (assignedRoute == null) throw new ArgumentNullException(nameof(assignedRoute));
            stats = definition;
            route = assignedRoute;
            health = definition.MaximumHealth;
            distance = 0;
            speedMultiplier = 1;
            haste = 0; timeSinceDamage = 0; phase = BossPhase.Normal;
            slows.Clear();
            armorBreaks.Clear(); freezeRemaining = 0; freezeImmunity = 0;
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
            for (int i = armorBreaks.Count - 1; i >= 0; i--)
            {
                var effect = armorBreaks[i]; effect.Remaining -= deltaTime;
                if (effect.Remaining <= 0) armorBreaks.RemoveAt(i); else armorBreaks[i] = effect;
            }
            if (freezeRemaining > 0)
            {
                freezeRemaining = Mathf.Max(0, freezeRemaining - deltaTime);
                if (freezeRemaining <= 0) freezeImmunity = stats.IsBoss ? 4f : 2f;
            }
            else freezeImmunity = Mathf.Max(0, freezeImmunity - deltaTime);
            timeSinceDamage += deltaTime;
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
            float previous = health;
            health = Mathf.Max(0, health - amount);
            if (health < previous) timeSinceDamage = 0;
            UpdatePhase();
            if (health > 0) return EnemyOutcome.None;
            state = EnemyLifecycle.Dead;
            return EnemyOutcome.Died;
        }

        public float Heal(int token, float amount)
        {
            if (!IsLeaseCurrent(token) || state != EnemyLifecycle.Alive || !Finite(amount) || amount <= 0) return 0;
            float restored = Mathf.Min(amount, stats.MaximumHealth - health);
            health += restored;
            return restored;
        }

        public float Regenerate(int token, float deltaTime)
        {
            if (!IsLeaseCurrent(token) || state != EnemyLifecycle.Alive || !Finite(deltaTime) || deltaTime < 0) return 0;
            return IsRegenerating ? Heal(token, stats.RegenerationRate * deltaTime) : 0;
        }

        public bool SetHaste(int token, float amount)
        {
            if (!IsLeaseCurrent(token) || state != EnemyLifecycle.Alive || !Finite(amount) || amount < 0) return false;
            haste = amount; return true;
        }

        private void UpdatePhase()
        {
            if (!stats.IsBoss || health <= 0) return;
            float fraction = health / stats.MaximumHealth;
            var reached = fraction <= stats.BerserkThreshold ? BossPhase.Berserk :
                fraction <= stats.EnrageThreshold ? BossPhase.Enraged : BossPhase.Normal;
            if (reached > phase) phase = reached;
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
            slows.Add(new TimedEffect { Type = StatusEffectType.Slow, Source = source, Strength = strength, Remaining = duration });
            return true;
        }

        public bool ApplyArmorBreak(int token, int source, float strength, float duration)
        {
            if (!IsLeaseCurrent(token) || state != EnemyLifecycle.Alive || source < 0 ||
                !Finite(strength) || strength <= 0 || strength >= 1 || !Finite(duration) || duration <= 0) return false;
            for (int i = 0; i < armorBreaks.Count; i++)
            {
                if (armorBreaks[i].Source != source) continue;
                armorBreaks[i] = new TimedEffect { Type = StatusEffectType.ArmorBreak, Source = source, Strength = strength, Remaining = duration };
                return true;
            }
            armorBreaks.Add(new TimedEffect { Type = StatusEffectType.ArmorBreak, Source = source, Strength = strength, Remaining = duration });
            return true;
        }

        public bool ApplyFreeze(int token, float duration)
        {
            if (!IsLeaseCurrent(token) || state != EnemyLifecycle.Alive || !Finite(duration) || duration <= 0 ||
                freezeRemaining > 0 || freezeImmunity > 0) return false;
            freezeRemaining = stats.IsBoss ? duration * 0.25f : duration;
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
            haste = 0; timeSinceDamage = 0; phase = BossPhase.Normal;
            slows.Clear();
            armorBreaks.Clear(); freezeRemaining = 0; freezeImmunity = 0;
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
        public float Heal(float amount) => Enemy == null ? 0 : Enemy.Heal(Generation, amount);
        public float Regenerate(float deltaTime) => Enemy == null ? 0 : Enemy.Regenerate(Generation, deltaTime);
        public bool SetHaste(float amount) => Enemy != null && Enemy.SetHaste(Generation, amount);
        public bool SetSpeedMultiplier(float multiplier) => Enemy != null && Enemy.SetSpeedMultiplier(Generation, multiplier);
        public bool ApplySlow(int source, float strength, float duration) =>
            Enemy != null && Enemy.ApplySlow(Generation, source, strength, duration);
        public bool ApplyArmorBreak(int source, float strength, float duration) =>
            Enemy != null && Enemy.ApplyArmorBreak(Generation, source, strength, duration);
        public bool ApplyFreeze(float duration) => Enemy != null && Enemy.ApplyFreeze(Generation, duration);
        public bool Equals(EnemyLease other) => Enemy == other.Enemy && Generation == other.Generation;
        public override bool Equals(object obj) => obj is EnemyLease other && Equals(other);
        public override int GetHashCode() => ((Enemy == null ? 0 : Enemy.RuntimeId) * 397) ^ Generation;
    }
}

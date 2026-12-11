using System;
using UnityEngine;

namespace MedievalDefense.Domain
{
    public enum AttackBehavior { SingleTargetTrackingProjectile, FixedAreaProjectile, FrostBurst, ChainLightning, PiercingProjectile, InfernoBeam }

    public readonly struct TowerStats
    {
        public readonly string Id;
        public readonly string DisplayName;
        public readonly float Damage;
        public readonly float AttackInterval;
        public readonly float Range;
        public readonly float FootprintRadius;
        public readonly float ProjectileSpeed;
        public readonly int PurchasePrice;
        public readonly AttackBehavior Behavior;
        public readonly DamageType DamageType;
        public readonly float EffectRadius;
        public readonly float SlowStrength;
        public readonly float SlowDuration;
        public readonly int MaxTargets;
        public readonly float JumpDistance;
        public readonly float DamageFalloff;
        public readonly float MaxTravelDistance;
        public readonly float CollisionRadius;
        public readonly float Stage2Dps;
        public readonly float Stage3Dps;
        public readonly int CriticalEvery, ClusterCount, BoltCount, BeamSlots;
        public readonly float CriticalMultiplier, ArmorBreakStrength, ArmorBreakDuration;
        public readonly float ClusterRadius, ClusterDamageFraction, ClusterDelay, FreezeDuration, SpreadAngle;

        public TowerStats(string id, string displayName, float damage, float attackInterval,
            float range, float footprintRadius, float projectileSpeed, int purchasePrice,
            AttackBehavior behavior = AttackBehavior.SingleTargetTrackingProjectile,
            DamageType damageType = DamageType.Physical, float effectRadius = 0, float slowStrength = 0,
            float slowDuration = 0, int maxTargets = 0, float jumpDistance = 0, float damageFalloff = 0,
            float maxTravelDistance = 0, float collisionRadius = 0, float stage2Dps = 0, float stage3Dps = 0,
            int criticalEvery = 0, float criticalMultiplier = 1, float armorBreakStrength = 0,
            float armorBreakDuration = 0, int clusterCount = 0, float clusterRadius = 0,
            float clusterDamageFraction = 0, float clusterDelay = 0, float freezeDuration = 0,
            int boltCount = 1, float spreadAngle = 0, int beamSlots = 1)
        {
            if (string.IsNullOrWhiteSpace(id)) throw new ArgumentException("Tower ID is required.", nameof(id));
            if (string.IsNullOrWhiteSpace(displayName)) throw new ArgumentException("Display name is required.", nameof(displayName));
            if (!ValidPositive(damage) || !ValidPositive(attackInterval) || !ValidPositive(range) ||
                !ValidPositive(footprintRadius) || !ValidPositive(projectileSpeed))
                throw new ArgumentOutOfRangeException(nameof(damage), "Tower values must be positive and finite.");
            if (purchasePrice < 0) throw new ArgumentOutOfRangeException(nameof(purchasePrice));
            if (!Finite(effectRadius) || effectRadius < 0 || !Finite(slowStrength) || slowStrength < 0 || slowStrength >= 1 ||
                !Finite(slowDuration) || slowDuration < 0 || maxTargets < 0 || !Finite(jumpDistance) || jumpDistance < 0 ||
                !Finite(damageFalloff) || damageFalloff < 0 || !Finite(maxTravelDistance) || maxTravelDistance < 0 ||
                !Finite(collisionRadius) || collisionRadius < 0 || !Finite(stage2Dps) || stage2Dps < 0 ||
                !Finite(stage3Dps) || stage3Dps < 0 || criticalEvery < 0 || !Finite(criticalMultiplier) || criticalMultiplier < 1 ||
                !Finite(armorBreakStrength) || armorBreakStrength < 0 || armorBreakStrength >= 1 ||
                !Finite(armorBreakDuration) || armorBreakDuration < 0 || clusterCount < 0 ||
                !Finite(clusterRadius) || clusterRadius < 0 || !Finite(clusterDamageFraction) ||
                clusterDamageFraction < 0 || clusterDamageFraction > 1 || !Finite(clusterDelay) || clusterDelay < 0 ||
                !Finite(freezeDuration) || freezeDuration < 0 || boltCount < 1 || boltCount > 3 ||
                !Finite(spreadAngle) || spreadAngle < 0 || beamSlots < 1 || beamSlots > 3)
                throw new ArgumentOutOfRangeException(nameof(effectRadius), "Special attack values must be finite and nonnegative.");
            if (!Enum.IsDefined(typeof(AttackBehavior), behavior) || !Enum.IsDefined(typeof(DamageType), damageType))
                throw new ArgumentOutOfRangeException(nameof(behavior));
            if ((behavior == AttackBehavior.FixedAreaProjectile || behavior == AttackBehavior.FrostBurst) && !ValidPositive(effectRadius))
                throw new ArgumentOutOfRangeException(nameof(effectRadius));
            if (behavior == AttackBehavior.FrostBurst && (!ValidPositive(slowDuration) || !Finite(slowStrength) || slowStrength < 0 || slowStrength >= 1))
                throw new ArgumentOutOfRangeException(nameof(slowStrength));
            if (behavior == AttackBehavior.ChainLightning && (maxTargets <= 0 || !ValidPositive(jumpDistance) ||
                !ValidPositive(damageFalloff) || damageFalloff > 1)) throw new ArgumentOutOfRangeException(nameof(maxTargets));
            if (behavior == AttackBehavior.PiercingProjectile && (maxTargets <= 0 || !ValidPositive(maxTravelDistance) ||
                !ValidPositive(collisionRadius))) throw new ArgumentOutOfRangeException(nameof(maxTargets));
            if (behavior == AttackBehavior.InfernoBeam && (!ValidPositive(stage2Dps) || !ValidPositive(stage3Dps) ||
                stage2Dps < damage || stage3Dps < stage2Dps)) throw new ArgumentOutOfRangeException(nameof(stage2Dps));
            if ((criticalEvery > 0 && behavior != AttackBehavior.SingleTargetTrackingProjectile) ||
                (armorBreakStrength > 0 && (behavior != AttackBehavior.SingleTargetTrackingProjectile || armorBreakDuration <= 0)) ||
                (clusterCount > 0 && (behavior != AttackBehavior.FixedAreaProjectile || clusterRadius <= 0 || clusterDamageFraction <= 0)) ||
                (freezeDuration > 0 && behavior != AttackBehavior.FrostBurst) ||
                (boltCount > 1 && behavior != AttackBehavior.PiercingProjectile) ||
                (beamSlots > 1 && behavior != AttackBehavior.InfernoBeam))
                throw new ArgumentException("Special mechanic does not match attack behavior.");
            Id = id; DisplayName = displayName; Damage = damage; AttackInterval = attackInterval;
            Range = range; FootprintRadius = footprintRadius; ProjectileSpeed = projectileSpeed;
            PurchasePrice = purchasePrice; Behavior = behavior;
            DamageType = damageType; EffectRadius = effectRadius; SlowStrength = slowStrength;
            SlowDuration = slowDuration; MaxTargets = maxTargets; JumpDistance = jumpDistance;
            DamageFalloff = damageFalloff; MaxTravelDistance = maxTravelDistance;
            CollisionRadius = collisionRadius; Stage2Dps = stage2Dps; Stage3Dps = stage3Dps;
            CriticalEvery = criticalEvery; CriticalMultiplier = criticalMultiplier;
            ArmorBreakStrength = armorBreakStrength; ArmorBreakDuration = armorBreakDuration;
            ClusterCount = clusterCount; ClusterRadius = clusterRadius; ClusterDamageFraction = clusterDamageFraction;
            ClusterDelay = clusterDelay; FreezeDuration = freezeDuration; BoltCount = boltCount;
            SpreadAngle = spreadAngle; BeamSlots = beamSlots;
        }

        private static bool ValidPositive(float value) => !float.IsNaN(value) && !float.IsInfinity(value) && value > 0;
        private static bool Finite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);
    }

    public sealed class TowerRuntime
    {
        private static int nextId;
        public int RuntimeId { get; } = ++nextId;
        public TowerStats Stats { get; private set; }
        public int Level { get; private set; } = 1;
        public string Path { get; private set; } = "";
        public string UpgradeId { get; private set; } = "";
        public Vector2 Position { get; }
        public float Cooldown { get; private set; }
        public bool IsActive { get; private set; } = true;
        public int ShotsFired { get; private set; }
        public int CriticalSequence { get; private set; }
        public float TotalDamageDealt { get; private set; }

        public TowerRuntime(TowerStats stats, Vector2 position)
        {
            if (string.IsNullOrEmpty(stats.Id)) throw new ArgumentException("Invalid tower stats.", nameof(stats));
            if (!Finite(position.x) || !Finite(position.y)) throw new ArgumentException("Position must be finite.", nameof(position));
            Stats = stats; Position = position;
        }

        // First shot is ready immediately. Idle time never accumulates a burst of shots.
        public void AdvanceCooldown(float deltaTime)
        {
            if (!Finite(deltaTime) || deltaTime < 0) throw new ArgumentOutOfRangeException(nameof(deltaTime));
            if (IsActive) Cooldown = Mathf.Max(0, Cooldown - deltaTime);
        }

        public bool TryFire()
        {
            if (!IsActive || Cooldown > 0) return false;
            Cooldown = Stats.AttackInterval;
            ShotsFired++;
            if (Stats.CriticalEvery > 0) CriticalSequence++;
            return true;
        }

        public void RecordDamage(float actualDamage)
        {
            if (Finite(actualDamage) && actualDamage > 0) TotalDamageDealt += actualDamage;
        }

        public void RecordBeamTick()
        {
            if (IsActive) ShotsFired++;
        }

        public void ApplyUpgrade(TowerStats stats, int level, string path, string upgradeId)
        {
            if (!IsActive || stats.Id != Stats.Id || stats.FootprintRadius != Stats.FootprintRadius ||
                level != Level + 1 || (Level >= 4 && path != Path))
                throw new InvalidOperationException("Invalid runtime upgrade transition.");
            float oldInterval = Stats.AttackInterval;
            Cooldown = oldInterval > 0 ? Cooldown * stats.AttackInterval / oldInterval : Cooldown;
            if (Level < 4 && level == 4) CriticalSequence = 0;
            Stats = stats; Level = level; Path = path; UpgradeId = upgradeId;
        }

        public void Remove() { IsActive = false; Cooldown = 0; }
        private static bool Finite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);
    }
}

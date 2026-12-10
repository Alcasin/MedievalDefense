using System;
using UnityEngine;

namespace MedievalDefense.Domain
{
    public enum AttackBehavior { SingleTargetTrackingProjectile }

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

        public TowerStats(string id, string displayName, float damage, float attackInterval,
            float range, float footprintRadius, float projectileSpeed, int purchasePrice,
            AttackBehavior behavior = AttackBehavior.SingleTargetTrackingProjectile)
        {
            if (string.IsNullOrWhiteSpace(id)) throw new ArgumentException("Tower ID is required.", nameof(id));
            if (string.IsNullOrWhiteSpace(displayName)) throw new ArgumentException("Display name is required.", nameof(displayName));
            if (!ValidPositive(damage) || !ValidPositive(attackInterval) || !ValidPositive(range) ||
                !ValidPositive(footprintRadius) || !ValidPositive(projectileSpeed))
                throw new ArgumentOutOfRangeException(nameof(damage), "Tower values must be positive and finite.");
            if (purchasePrice < 0) throw new ArgumentOutOfRangeException(nameof(purchasePrice));
            if (behavior != AttackBehavior.SingleTargetTrackingProjectile) throw new ArgumentOutOfRangeException(nameof(behavior));
            Id = id; DisplayName = displayName; Damage = damage; AttackInterval = attackInterval;
            Range = range; FootprintRadius = footprintRadius; ProjectileSpeed = projectileSpeed;
            PurchasePrice = purchasePrice; Behavior = behavior;
        }

        private static bool ValidPositive(float value) => !float.IsNaN(value) && !float.IsInfinity(value) && value > 0;
    }

    public sealed class TowerRuntime
    {
        private static int nextId;
        public int RuntimeId { get; } = ++nextId;
        public TowerStats Stats { get; }
        public Vector2 Position { get; }
        public float Cooldown { get; private set; }
        public bool IsActive { get; private set; } = true;
        public int ShotsFired { get; private set; }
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
            return true;
        }

        public void RecordDamage(float actualDamage)
        {
            if (Finite(actualDamage) && actualDamage > 0) TotalDamageDealt += actualDamage;
        }

        public void Remove() { IsActive = false; Cooldown = 0; }
        private static bool Finite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);
    }
}

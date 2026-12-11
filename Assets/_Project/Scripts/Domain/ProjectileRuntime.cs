using System;
using System.Collections.Generic;
using UnityEngine;

namespace MedievalDefense.Domain
{
    public enum ProjectileOutcome { None, Impact, Cancelled }
    public enum ProjectileKind { Tracking, FixedArea, Piercing }

    public sealed class ProjectileRuntime
    {
        private static int nextId;
        private int generation;
        private bool resolved;
        private readonly HashSet<EnemyLease> hitHistory = new HashSet<EnemyLease>();
        public int RuntimeId { get; } = ++nextId;
        public int Generation => generation;
        public bool IsActive { get; private set; }
        public EnemyLease Target { get; private set; }
        public TowerRuntime Source { get; private set; }
        public Vector2 Position { get; private set; }
        public float Damage { get; private set; }
        public TowerStats Payload { get; private set; }
        public float Speed { get; private set; }
        public float RemainingLifetime { get; private set; }
        public ProjectileKind Kind { get; private set; }
        public Vector2 Destination { get; private set; }
        public Vector2 Direction { get; private set; }
        public Vector2 PreviousPosition { get; private set; }
        public float RemainingTravel { get; private set; }
        public int HitCount => hitHistory.Count;
        public HashSet<EnemyLease> HitHistory => hitHistory;

        public ProjectileLease Activate(TowerRuntime source, EnemyLease target, float damage, float speed, float lifetime)
        {
            if (IsActive) throw new InvalidOperationException("Projectile is already leased.");
            if (source == null || !target.IsCurrent || target.Enemy.State != EnemyLifecycle.Alive)
                throw new ArgumentException("Source and living target are required.");
            if (!Valid(damage) || !Valid(speed) || !Valid(lifetime)) throw new ArgumentOutOfRangeException(nameof(damage));
            Source = source; Target = target; Damage = damage; Speed = speed;
            Payload = source.Stats;
            Position = source.Position; RemainingLifetime = lifetime;
            PreviousPosition = Position; Destination = Vector2.zero; Direction = Vector2.zero;
            RemainingTravel = 0; Kind = ProjectileKind.Tracking; hitHistory.Clear();
            IsActive = true; resolved = false; generation++;
            return new ProjectileLease(this, generation);
        }

        public ProjectileLease ActivateFixedArea(TowerRuntime source, EnemyLease target, Vector2 destination, float lifetime)
        {
            var lease = Activate(source, target, source.Stats.Damage, source.Stats.ProjectileSpeed, lifetime);
            Kind = ProjectileKind.FixedArea;
            Destination = destination;
            return lease;
        }

        public ProjectileLease ActivatePiercing(TowerRuntime source, EnemyLease target, Vector2 direction, float lifetime)
        {
            if (direction.sqrMagnitude <= 0 || float.IsNaN(direction.x) || float.IsNaN(direction.y) ||
                float.IsInfinity(direction.x) || float.IsInfinity(direction.y))
                throw new ArgumentOutOfRangeException(nameof(direction));
            var lease = Activate(source, target, source.Stats.Damage, source.Stats.ProjectileSpeed, lifetime);
            Kind = ProjectileKind.Piercing;
            Direction = direction.normalized;
            RemainingTravel = source.Stats.MaxTravelDistance;
            return lease;
        }

        public bool MarkHit(EnemyLease lease) => IsActive && Kind == ProjectileKind.Piercing && hitHistory.Add(lease);

        public bool IsCurrent(int token) => IsActive && token == generation;

        public ProjectileOutcome Tick(int token, float deltaTime)
        {
            if (!IsCurrent(token) || resolved) return ProjectileOutcome.None;
            if (float.IsNaN(deltaTime) || float.IsInfinity(deltaTime) || deltaTime < 0)
                throw new ArgumentOutOfRangeException(nameof(deltaTime));
            if (Kind == ProjectileKind.Piercing)
            {
                PreviousPosition = Position;
                float travelStep = Mathf.Min(Speed * deltaTime, RemainingTravel);
                Position += Direction * travelStep;
                RemainingTravel -= travelStep;
                RemainingLifetime -= deltaTime;
                if (RemainingTravel <= 0 || RemainingLifetime <= 0) { resolved = true; return ProjectileOutcome.Impact; }
                return ProjectileOutcome.None;
            }
            if (Kind == ProjectileKind.Tracking && (!Target.IsCurrent || Target.Enemy.State != EnemyLifecycle.Alive))
            {
                resolved = true;
                return ProjectileOutcome.Cancelled;
            }
            Vector2 target = Kind == ProjectileKind.FixedArea ? Destination : Target.Enemy.Position;
            Vector2 delta = target - Position;
            float step = Speed * deltaTime;
            PreviousPosition = Position;
            if (delta.sqrMagnitude <= step * step)
            {
                Position = target;
                resolved = true;
                return ProjectileOutcome.Impact;
            }
            RemainingLifetime -= deltaTime;
            if (RemainingLifetime <= 0)
            {
                resolved = true;
                return ProjectileOutcome.Cancelled;
            }
            if (step > 0) Position += delta.normalized * step;
            return ProjectileOutcome.None;
        }

        public bool Release(int token)
        {
            if (!IsCurrent(token)) return false;
            IsActive = false; resolved = false;
            Target = default; Source = null; Position = Vector2.zero;
            Damage = 0; Speed = 0; RemainingLifetime = 0;
            Kind = ProjectileKind.Tracking; Destination = Vector2.zero; Direction = Vector2.zero;
            PreviousPosition = Vector2.zero; RemainingTravel = 0; Payload = default; hitHistory.Clear();
            return true;
        }

        private static bool Valid(float value) => !float.IsNaN(value) && !float.IsInfinity(value) && value > 0;
    }

    public readonly struct ProjectileLease
    {
        public readonly ProjectileRuntime Projectile;
        public readonly int Generation;
        public ProjectileLease(ProjectileRuntime projectile, int generation) { Projectile = projectile; Generation = generation; }
        public bool IsCurrent => Projectile != null && Projectile.IsCurrent(Generation);
        public ProjectileOutcome Tick(float deltaTime) => Projectile == null ? ProjectileOutcome.None : Projectile.Tick(Generation, deltaTime);
    }
}

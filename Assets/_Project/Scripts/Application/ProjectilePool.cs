using System;
using System.Collections.Generic;
using MedievalDefense.Domain;

namespace MedievalDefense.Application
{
    public sealed class ProjectilePool
    {
        private readonly Stack<ProjectileRuntime> free = new Stack<ProjectileRuntime>();
        public int Capacity { get; private set; }
        public int InUse => Capacity - free.Count;
        public int Available => free.Count;

        public ProjectilePool(int initialCapacity)
        {
            if (initialCapacity < 0) throw new ArgumentOutOfRangeException(nameof(initialCapacity));
            for (int i = 0; i < initialCapacity; i++) Add();
        }

        public ProjectileLease Acquire(TowerRuntime source, EnemyLease target, float lifetime = 12, float damage = -1)
        {
            if (free.Count == 0) Add();
            var projectile = free.Pop();
            try { return projectile.Activate(source, target, damage > 0 ? damage : source.Stats.Damage, source.Stats.ProjectileSpeed, lifetime); }
            catch { free.Push(projectile); throw; }
        }

        public ProjectileLease AcquireFixedArea(TowerRuntime source, EnemyLease target, UnityEngine.Vector2 destination, float lifetime = 12)
        {
            if (free.Count == 0) Add();
            var projectile = free.Pop();
            try { return projectile.ActivateFixedArea(source, target, destination, lifetime); }
            catch { free.Push(projectile); throw; }
        }

        public ProjectileLease AcquirePiercing(TowerRuntime source, EnemyLease target, UnityEngine.Vector2 direction, float lifetime = 12)
        {
            if (free.Count == 0) Add();
            var projectile = free.Pop();
            try { return projectile.ActivatePiercing(source, target, direction, lifetime); }
            catch { free.Push(projectile); throw; }
        }

        public bool Release(ProjectileLease lease)
        {
            if (!lease.IsCurrent || !lease.Projectile.Release(lease.Generation)) return false;
            free.Push(lease.Projectile);
            return true;
        }

        private void Add() { free.Push(new ProjectileRuntime()); Capacity++; }
    }
}

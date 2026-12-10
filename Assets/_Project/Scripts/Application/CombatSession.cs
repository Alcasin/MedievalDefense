using System;
using System.Collections.Generic;
using MedievalDefense.Domain;
using UnityEngine;

namespace MedievalDefense.Application
{
    public sealed class CombatSession
    {
        private readonly List<TowerRuntime> towers = new List<TowerRuntime>();
        private readonly List<ProjectileLease> projectiles = new List<ProjectileLease>();
        public EnemySession Enemies { get; }
        public PlacementValidator Placement { get; }
        public ProjectilePool ProjectilePool { get; }
        public IReadOnlyList<TowerRuntime> Towers => towers;
        public IReadOnlyList<ProjectileLease> Projectiles => projectiles;
        public int ActiveTowerCount => towers.Count;
        public int ActiveProjectileCount => projectiles.Count;
        public event Action<TowerRuntime> TowerPlaced;
        public event Action<TowerRuntime> TowerRemoved;
        public event Action<ProjectileLease> ProjectileLaunched;
        public event Action<ProjectileLease, ProjectileOutcome> ProjectileRemoved;

        public CombatSession(EnemySession enemies, PlacementValidator placement, int initialProjectileCapacity = 32)
        {
            Enemies = enemies ?? throw new ArgumentNullException(nameof(enemies));
            Placement = placement ?? throw new ArgumentNullException(nameof(placement));
            ProjectilePool = new ProjectilePool(initialProjectileCapacity);
        }

        public PlacementFailure CheckPlacement(TowerStats stats, Vector2 position) =>
            Placement.Check(position, stats.FootprintRadius, towers);

        public bool TryPlace(TowerStats stats, Vector2 position, out TowerRuntime tower, out PlacementFailure reason)
        {
            reason = CheckPlacement(stats, position);
            if (reason != PlacementFailure.None) { tower = null; return false; }
            tower = new TowerRuntime(stats, position);
            towers.Add(tower);
            try { TowerPlaced?.Invoke(tower); }
            catch
            {
                towers.Remove(tower);
                tower.Remove();
                try { TowerRemoved?.Invoke(tower); } catch { /* Preserve the original creation failure. */ }
                tower = null;
                throw;
            }
            return true;
        }

        public bool RemoveTower(TowerRuntime tower)
        {
            if (tower == null || !towers.Remove(tower)) return false;
            tower.Remove();
            TowerRemoved?.Invoke(tower);
            return true;
        }

        // Stable order: enemies move/arrive, towers acquire/fire, projectiles track/impact.
        public void Tick(float deltaTime, Func<bool> shouldStop = null)
        {
            if (float.IsNaN(deltaTime) || float.IsInfinity(deltaTime) || deltaTime < 0)
                throw new ArgumentOutOfRangeException(nameof(deltaTime));
            if (deltaTime == 0) return;
            Enemies.Tick(deltaTime, shouldStop);
            if (shouldStop != null && shouldStop()) return;
            for (int i = 0; i < towers.Count; i++)
            {
                var tower = towers[i];
                tower.AdvanceCooldown(deltaTime);
                if (tower.Cooldown > 0) continue;
                var target = FirstTargeting.Select(tower.Position, tower.Stats.Range, Enemies.Active);
                if (!target.IsCurrent || !tower.TryFire()) continue;
                var projectile = ProjectilePool.Acquire(tower, target);
                projectiles.Add(projectile);
                ProjectileLaunched?.Invoke(projectile);
            }
            for (int i = projectiles.Count - 1; i >= 0; i--)
            {
                var lease = projectiles[i];
                var result = lease.Tick(deltaTime);
                if (result == ProjectileOutcome.None) continue;
                if (result == ProjectileOutcome.Impact)
                {
                    var projectile = lease.Projectile;
                    var target = projectile.Target;
                    if (target.IsCurrent && target.Enemy.State == EnemyLifecycle.Alive)
                    {
                        float actual = Mathf.Min(target.Enemy.Health, projectile.Damage);
                        if (Enemies.Damage(target, projectile.Damage)) projectile.Source.RecordDamage(actual);
                    }
                }
                projectiles.RemoveAt(i);
                ProjectileRemoved?.Invoke(lease, result);
                ProjectilePool.Release(lease);
            }
        }

        public void Reset()
        {
            for (int i = projectiles.Count - 1; i >= 0; i--)
            {
                var lease = projectiles[i];
                ProjectileRemoved?.Invoke(lease, ProjectileOutcome.Cancelled);
                ProjectilePool.Release(lease);
            }
            projectiles.Clear();
            for (int i = towers.Count - 1; i >= 0; i--) RemoveTower(towers[i]);
            Enemies.Reset();
        }
    }
}

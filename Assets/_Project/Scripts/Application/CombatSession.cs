using System;
using System.Collections.Generic;
using MedievalDefense.Domain;
using UnityEngine;

namespace MedievalDefense.Application
{
    public sealed class CombatSession
    {
        private sealed class BeamLock
        {
            public EnemyLease Target;
            public float Duration;
            public float DamageTimer;
            public int Stage = 1;
        }

        private readonly List<TowerRuntime> towers = new List<TowerRuntime>();
        private readonly List<ProjectileLease> projectiles = new List<ProjectileLease>();
        private readonly List<EnemyLease> areaCandidates = new List<EnemyLease>();
        private readonly List<SegmentHit> segmentCandidates = new List<SegmentHit>();
        private readonly HashSet<EnemyLease> chainHits = new HashSet<EnemyLease>();
        private readonly Dictionary<TowerRuntime, BeamLock> beams = new Dictionary<TowerRuntime, BeamLock>();
        private bool iteratingProjectiles;
        private bool cancellationRequested;
        private bool cancellingProjectiles;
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
        public event Action<Vector2, float, AttackBehavior> AreaTriggered;
        public event Action<Vector2, Vector2> ChainJumped;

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
            beams.Remove(tower);
            tower.Remove();
            TowerRemoved?.Invoke(tower);
            return true;
        }

        public bool TryGetBeam(TowerRuntime tower, out EnemyLease target, out int stage)
        {
            if (tower != null && tower.IsActive && beams.TryGetValue(tower, out var beam) && EnemyQueries.Eligible(beam.Target))
            { target = beam.Target; stage = beam.Stage; return true; }
            target = default; stage = 0; return false;
        }

        public void ClearBeams() => beams.Clear();

        public void CancelProjectiles()
        {
            if (iteratingProjectiles) { cancellationRequested = true; return; }
            if (cancellingProjectiles) return;
            cancellingProjectiles = true;
            try
            {
                while (projectiles.Count > 0)
                {
                    int last = projectiles.Count - 1;
                    var lease = projectiles[last];
                    projectiles.RemoveAt(last);
                    ProjectileRemoved?.Invoke(lease, ProjectileOutcome.Cancelled);
                    ProjectilePool.Release(lease);
                }
                areaCandidates.Clear(); segmentCandidates.Clear(); chainHits.Clear();
                cancellationRequested = false;
            }
            finally { cancellingProjectiles = false; }
        }

        // Spawns are scheduled by LevelSession before this call. Movement/arrival precedes attacks and projectile impacts.
        public void Tick(float deltaTime, Func<bool> shouldStop = null)
        {
            if (float.IsNaN(deltaTime) || float.IsInfinity(deltaTime) || deltaTime < 0)
                throw new ArgumentOutOfRangeException(nameof(deltaTime));
            if (deltaTime == 0) return;
            Enemies.Tick(deltaTime, shouldStop);
            if (shouldStop != null && shouldStop()) return;
            for (int i = 0; i < towers.Count; i++)
            {
                if (shouldStop != null && shouldStop()) return;
                var tower = towers[i];
                if (tower.Stats.Behavior == AttackBehavior.InfernoBeam) { TickInferno(tower, deltaTime); continue; }
                tower.AdvanceCooldown(deltaTime);
                if (tower.Cooldown > 0) continue;
                var target = FirstTargeting.Select(tower.Position, tower.Stats.Range, Enemies.Active);
                if (!target.IsCurrent || !tower.TryFire()) continue;
                Fire(tower, target);
            }
            iteratingProjectiles = true;
            try
            {
                for (int i = projectiles.Count - 1; i >= 0; i--)
                {
                    if (cancellationRequested || (shouldStop != null && shouldStop())) break;
                    var lease = projectiles[i];
                    var projectile = lease.Projectile;
                    var outcome = lease.Tick(deltaTime);
                    if (projectile.Kind == ProjectileKind.Piercing)
                    {
                        EnemyQueries.AlongSegment(projectile.PreviousPosition, projectile.Position,
                            projectile.Source.Stats.CollisionRadius, Enemies.Active, projectile.HitHistory, segmentCandidates);
                        for (int hit = 0; hit < segmentCandidates.Count && projectile.HitCount < projectile.Source.Stats.MaxTargets; hit++)
                        {
                            if (cancellationRequested) break;
                            var enemy = segmentCandidates[hit].Lease;
                            if (!EnemyQueries.Eligible(enemy) || !projectile.MarkHit(enemy)) continue;
                            ApplyDamage(projectile.Source, enemy, projectile.Damage, projectile.Source.Stats.DamageType);
                        }
                        if (projectile.HitCount >= projectile.Source.Stats.MaxTargets) outcome = ProjectileOutcome.Impact;
                    }
                    else if (outcome == ProjectileOutcome.Impact && projectile.Kind == ProjectileKind.FixedArea)
                    {
                        DamageArea(projectile.Source, projectile.Destination, projectile.Source.Stats.EffectRadius,
                            projectile.Damage, projectile.Source.Stats.DamageType, false);
                        AreaTriggered?.Invoke(projectile.Destination, projectile.Source.Stats.EffectRadius, AttackBehavior.FixedAreaProjectile);
                    }
                    else if (outcome == ProjectileOutcome.Impact)
                        ApplyDamage(projectile.Source, projectile.Target, projectile.Damage, projectile.Source.Stats.DamageType);
                    if (cancellationRequested || outcome == ProjectileOutcome.None) continue;
                    projectiles.RemoveAt(i);
                    ProjectileRemoved?.Invoke(lease, outcome);
                    ProjectilePool.Release(lease);
                }
            }
            finally
            {
                iteratingProjectiles = false;
                if (cancellationRequested) CancelProjectiles();
            }
        }

        private void Fire(TowerRuntime tower, EnemyLease target)
        {
            switch (tower.Stats.Behavior)
            {
                case AttackBehavior.SingleTargetTrackingProjectile:
                    Launch(ProjectilePool.Acquire(tower, target)); break;
                case AttackBehavior.FixedAreaProjectile:
                    Launch(ProjectilePool.AcquireFixedArea(tower, target, target.Enemy.Position)); break;
                case AttackBehavior.FrostBurst:
                    Vector2 center = target.Enemy.Position;
                    DamageArea(tower, center, tower.Stats.EffectRadius, tower.Stats.Damage,
                        tower.Stats.DamageType, true);
                    AreaTriggered?.Invoke(center, tower.Stats.EffectRadius, AttackBehavior.FrostBurst);
                    break;
                case AttackBehavior.ChainLightning:
                    Chain(tower, target); break;
                case AttackBehavior.PiercingProjectile:
                    Vector2 direction = target.Enemy.Position - tower.Position;
                    if (direction.sqrMagnitude > 0) Launch(ProjectilePool.AcquirePiercing(tower, target, direction));
                    break;
            }
        }

        private void Launch(ProjectileLease lease)
        {
            projectiles.Add(lease);
            ProjectileLaunched?.Invoke(lease);
        }

        private void DamageArea(TowerRuntime source, Vector2 center, float radius, float raw, DamageType type, bool slow)
        {
            EnemyQueries.InRadius(center, radius, Enemies.Active, areaCandidates);
            for (int i = 0; i < areaCandidates.Count; i++)
            {
                var enemy = areaCandidates[i];
                if (!EnemyQueries.Eligible(enemy)) continue;
                ApplyDamage(source, enemy, raw, type);
                if (slow && EnemyQueries.Eligible(enemy))
                    enemy.ApplySlow(source.RuntimeId, source.Stats.SlowStrength, source.Stats.SlowDuration);
            }
        }

        private void Chain(TowerRuntime source, EnemyLease first)
        {
            chainHits.Clear();
            var current = first;
            float raw = source.Stats.Damage;
            for (int count = 0; count < source.Stats.MaxTargets && EnemyQueries.Eligible(current); count++)
            {
                Vector2 point = current.Enemy.Position;
                if (count == 0) ChainJumped?.Invoke(source.Position, point);
                chainHits.Add(current);
                ApplyDamage(source, current, raw, source.Stats.DamageType);
                if (count + 1 >= source.Stats.MaxTargets) break;
                var next = EnemyQueries.Nearest(point, source.Stats.JumpDistance, Enemies.Active, chainHits);
                if (!next.IsCurrent) break;
                ChainJumped?.Invoke(point, next.Enemy.Position);
                current = next;
                raw *= source.Stats.DamageFalloff;
            }
        }

        private void TickInferno(TowerRuntime tower, float deltaTime)
        {
            if (!beams.TryGetValue(tower, out var beam))
            { beam = new BeamLock(); beams.Add(tower, beam); }
            if (!EnemyQueries.Eligible(beam.Target) ||
                (beam.Target.Enemy.Position - tower.Position).sqrMagnitude >
                (tower.Stats.Range + 0.0001f) * (tower.Stats.Range + 0.0001f))
            { beam.Target = default; beam.Duration = 0; beam.DamageTimer = 0; beam.Stage = 1; }
            if (!beam.Target.IsCurrent)
                beam.Target = FirstTargeting.Select(tower.Position, tower.Stats.Range, Enemies.Active);
            if (!beam.Target.IsCurrent) return;
            beam.Duration += deltaTime;
            beam.DamageTimer += deltaTime;
            beam.Stage = beam.Duration + 0.000001f >= 4f ? 3 : beam.Duration + 0.000001f >= 2f ? 2 : 1;
            while (beam.DamageTimer + 0.000001f >= tower.Stats.AttackInterval && EnemyQueries.Eligible(beam.Target))
            {
                float intervalStart = beam.Duration - beam.DamageTimer;
                beam.DamageTimer -= tower.Stats.AttackInterval;
                float dps = intervalStart + 0.000001f >= 4f ? tower.Stats.Stage3Dps :
                    intervalStart + 0.000001f >= 2f ? tower.Stats.Stage2Dps : tower.Stats.Damage;
                ApplyDamage(tower, beam.Target, dps * tower.Stats.AttackInterval, tower.Stats.DamageType);
                tower.RecordBeamTick();
            }
        }

        private void ApplyDamage(TowerRuntime source, EnemyLease target, float raw, DamageType type)
        {
            if (!EnemyQueries.Eligible(target)) return;
            float resolved = DamageResolver.Resolve(raw, target.Enemy.PhysicalArmor, type);
            float actual = Mathf.Min(target.Enemy.Health, resolved);
            if (actual <= 0) return;
            if (Enemies.Damage(target, resolved)) source.RecordDamage(actual);
        }

        public void Reset()
        {
            CancelProjectiles();
            beams.Clear();
            for (int i = towers.Count - 1; i >= 0; i--) RemoveTower(towers[i]);
            Enemies.Reset();
        }
    }
}

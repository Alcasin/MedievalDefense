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
        private readonly Dictionary<TowerRuntime, List<BeamLock>> beams = new Dictionary<TowerRuntime, List<BeamLock>>();
        private struct ClusterBurst
        {
            public TowerRuntime Source;
            public TowerStats Payload;
            public Vector2 Center;
            public float Remaining;
            public int Index;
        }
        private readonly List<ClusterBurst> clusters = new List<ClusterBurst>();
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
        public int PendingClusterCount => clusters.Count;
        public event Action<TowerRuntime> TowerPlaced;
        public event Action<TowerRuntime, Vector2> TowerFired;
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
            if (tower != null && tower.IsActive && beams.TryGetValue(tower, out var locks) && locks.Count > 0 &&
                EnemyQueries.Eligible(locks[0].Target))
            { target = locks[0].Target; stage = locks[0].Stage; return true; }
            target = default; stage = 0; return false;
        }

        public int GetBeamTargets(TowerRuntime tower, List<EnemyLease> targets, List<int> stages)
        {
            targets.Clear(); stages.Clear();
            if (tower == null || !tower.IsActive || !beams.TryGetValue(tower, out var locks)) return 0;
            foreach (var beam in locks)
                if (EnemyQueries.Eligible(beam.Target)) { targets.Add(beam.Target); stages.Add(beam.Stage); }
            return targets.Count;
        }

        public void ClearBeams() => beams.Clear();
        public void CancelPendingClusters() => clusters.Clear();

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
                clusters.Clear();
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
            for (int i = clusters.Count - 1; i >= 0; i--)
            {
                var burst = clusters[i]; burst.Remaining -= deltaTime;
                if (burst.Remaining > 0) { clusters[i] = burst; continue; }
                clusters.RemoveAt(i);
                float angle = (burst.Index * 137.50776f) * Mathf.Deg2Rad;
                Vector2 center = burst.Center + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) *
                    (burst.Payload.ClusterRadius * 0.85f);
                DamageArea(burst.Source, center, burst.Payload.ClusterRadius,
                    burst.Payload.Damage * burst.Payload.ClusterDamageFraction, burst.Payload.DamageType, false, burst.Payload);
                AreaTriggered?.Invoke(center, burst.Payload.ClusterRadius, AttackBehavior.FixedAreaProjectile);
            }
            for (int i = 0; i < towers.Count; i++)
            {
                if (shouldStop != null && shouldStop()) return;
                var tower = towers[i];
                if (tower.Stats.Behavior == AttackBehavior.InfernoBeam) { TickInferno(tower, deltaTime); continue; }
                tower.AdvanceCooldown(deltaTime);
                if (tower.Cooldown > 0) continue;
                var target = FirstTargeting.Select(tower.Position, tower.Stats.Range, Enemies.Active);
                if (!target.IsCurrent || !tower.TryFire()) continue;
                Vector2 aim = target.Enemy.Position;
                Fire(tower, target);
                TowerFired?.Invoke(tower, aim);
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
                            projectile.Payload.CollisionRadius, Enemies.Active, projectile.HitHistory, segmentCandidates);
                        for (int hit = 0; hit < segmentCandidates.Count && projectile.HitCount < projectile.Payload.MaxTargets; hit++)
                        {
                            if (cancellationRequested) break;
                            var enemy = segmentCandidates[hit].Lease;
                            if (!EnemyQueries.Eligible(enemy) || !projectile.MarkHit(enemy)) continue;
                            ApplyDamage(projectile.Source, enemy, projectile.Damage, projectile.Payload.DamageType, projectile.Payload);
                        }
                        if (projectile.HitCount >= projectile.Payload.MaxTargets) outcome = ProjectileOutcome.Impact;
                    }
                    else if (outcome == ProjectileOutcome.Impact && projectile.Kind == ProjectileKind.FixedArea)
                    {
                        DamageArea(projectile.Source, projectile.Destination, projectile.Payload.EffectRadius,
                            projectile.Damage, projectile.Payload.DamageType, false, projectile.Payload);
                        AreaTriggered?.Invoke(projectile.Destination, projectile.Payload.EffectRadius, AttackBehavior.FixedAreaProjectile);
                        for (int cluster = 0; cluster < projectile.Payload.ClusterCount; cluster++)
                            clusters.Add(new ClusterBurst { Source = projectile.Source, Payload = projectile.Payload,
                                Center = projectile.Destination, Index = cluster,
                                Remaining = projectile.Payload.ClusterDelay * (cluster + 1) });
                    }
                    else if (outcome == ProjectileOutcome.Impact)
                        ApplyDamage(projectile.Source, projectile.Target, projectile.Damage, projectile.Payload.DamageType, projectile.Payload);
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
                    float damage = tower.Stats.CriticalEvery > 0 && tower.CriticalSequence % tower.Stats.CriticalEvery == 0 ?
                        tower.Stats.Damage * tower.Stats.CriticalMultiplier : tower.Stats.Damage;
                    Launch(ProjectilePool.Acquire(tower, target, 12, damage)); break;
                case AttackBehavior.FixedAreaProjectile:
                    Launch(ProjectilePool.AcquireFixedArea(tower, target, target.Enemy.Position)); break;
                case AttackBehavior.FrostBurst:
                    Vector2 center = target.Enemy.Position;
                    DamageArea(tower, center, tower.Stats.EffectRadius, tower.Stats.Damage,
                        tower.Stats.DamageType, true, tower.Stats);
                    AreaTriggered?.Invoke(center, tower.Stats.EffectRadius, AttackBehavior.FrostBurst);
                    break;
                case AttackBehavior.ChainLightning:
                    Chain(tower, target); break;
                case AttackBehavior.PiercingProjectile:
                    Vector2 direction = target.Enemy.Position - tower.Position;
                    if (direction.sqrMagnitude > 0)
                        for (int bolt = 0; bolt < tower.Stats.BoltCount; bolt++)
                        {
                            float angle = (bolt - (tower.Stats.BoltCount - 1) * 0.5f) * tower.Stats.SpreadAngle;
                            var rotated = Quaternion.Euler(0, 0, angle) * direction;
                            Launch(ProjectilePool.AcquirePiercing(tower, target, rotated));
                        }
                    break;
            }
        }

        private void Launch(ProjectileLease lease)
        {
            projectiles.Add(lease);
            ProjectileLaunched?.Invoke(lease);
        }

        private void DamageArea(TowerRuntime source, Vector2 center, float radius, float raw, DamageType type, bool slow, TowerStats payload)
        {
            EnemyQueries.InRadius(center, radius, Enemies.Active, areaCandidates);
            for (int i = 0; i < areaCandidates.Count; i++)
            {
                var enemy = areaCandidates[i];
                if (!EnemyQueries.Eligible(enemy)) continue;
                ApplyDamage(source, enemy, raw, type, payload);
                if (slow && EnemyQueries.Eligible(enemy))
                {
                    enemy.ApplySlow(source.RuntimeId, payload.SlowStrength, payload.SlowDuration);
                    if (payload.FreezeDuration > 0) enemy.ApplyFreeze(payload.FreezeDuration);
                }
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
                ApplyDamage(source, current, raw, source.Stats.DamageType, source.Stats);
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
            if (!beams.TryGetValue(tower, out var locks))
            { locks = new List<BeamLock>(); beams.Add(tower, locks); }
            while (locks.Count < tower.Stats.BeamSlots) locks.Add(new BeamLock());
            while (locks.Count > tower.Stats.BeamSlots) locks.RemoveAt(locks.Count - 1);
            for (int slot = 0; slot < locks.Count; slot++)
            {
                var beam = locks[slot];
                if (!EnemyQueries.Eligible(beam.Target) ||
                    (beam.Target.Enemy.Position - tower.Position).sqrMagnitude >
                    (tower.Stats.Range + 0.0001f) * (tower.Stats.Range + 0.0001f))
                { beam.Target = default; beam.Duration = 0; beam.DamageTimer = 0; beam.Stage = 1; }
                if (!beam.Target.IsCurrent) beam.Target = SelectBeamTarget(tower, locks, slot);
                if (!beam.Target.IsCurrent) continue;
                beam.Duration += deltaTime;
                beam.DamageTimer += deltaTime;
                beam.Stage = tower.Stats.BeamSlots > 1 ? 1 : beam.Duration + 0.000001f >= 4f ? 3 :
                    beam.Duration + 0.000001f >= 2f ? 2 : 1;
                while (beam.DamageTimer + 0.000001f >= tower.Stats.AttackInterval && EnemyQueries.Eligible(beam.Target))
                {
                    float intervalStart = beam.Duration - beam.DamageTimer;
                    beam.DamageTimer -= tower.Stats.AttackInterval;
                    float dps = tower.Stats.BeamSlots > 1 ? tower.Stats.Damage :
                        intervalStart + 0.000001f >= 4f ? tower.Stats.Stage3Dps :
                        intervalStart + 0.000001f >= 2f ? tower.Stats.Stage2Dps : tower.Stats.Damage;
                    ApplyDamage(tower, beam.Target, dps * tower.Stats.AttackInterval, tower.Stats.DamageType, tower.Stats);
                    tower.RecordBeamTick();
                }
            }
        }

        private EnemyLease SelectBeamTarget(TowerRuntime tower, List<BeamLock> locks, int slot)
        {
            EnemyLease best = default;
            float remaining = float.PositiveInfinity;
            float rangeSquared = (tower.Stats.Range + 0.0001f) * (tower.Stats.Range + 0.0001f);
            foreach (var candidate in Enemies.Active)
            {
                if (!EnemyQueries.Eligible(candidate) ||
                    (candidate.Enemy.Position - tower.Position).sqrMagnitude > rangeSquared) continue;
                bool assigned = false;
                for (int i = 0; i < locks.Count; i++)
                    if (i != slot && locks[i].Target.Equals(candidate)) { assigned = true; break; }
                if (assigned) continue;
                float distance = candidate.Enemy.RemainingDistance;
                if (distance < remaining || (distance == remaining && (!best.IsCurrent ||
                    candidate.Enemy.RuntimeId < best.Enemy.RuntimeId)))
                { best = candidate; remaining = distance; }
            }
            return best;
        }

        private void ApplyDamage(TowerRuntime source, EnemyLease target, float raw, DamageType type, TowerStats payload)
        {
            if (!EnemyQueries.Eligible(target)) return;
            float resolved = DamageResolver.Resolve(raw, target.Enemy.EffectivePhysicalArmor, type);
            float actual = Mathf.Min(target.Enemy.Health, resolved);
            if (actual <= 0) return;
            if (Enemies.Damage(target, resolved))
            {
                source.RecordDamage(actual);
                if (payload.ArmorBreakStrength > 0 && EnemyQueries.Eligible(target))
                    target.ApplyArmorBreak(source.RuntimeId, payload.ArmorBreakStrength, payload.ArmorBreakDuration);
            }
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

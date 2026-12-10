using System;
using System.Collections.Generic;
using UnityEngine;

namespace MedievalDefense.Domain
{
    public readonly struct SegmentHit
    {
        public readonly EnemyLease Lease;
        public readonly float Distance;
        public SegmentHit(EnemyLease lease, float distance) { Lease = lease; Distance = distance; }
    }

    public static class EnemyQueries
    {
        private const float Tolerance = 0.0001f;

        public static void InRadius(Vector2 center, float radius, IReadOnlyList<EnemyLease> active, List<EnemyLease> result)
        {
            if (radius < 0 || float.IsNaN(radius) || float.IsInfinity(radius) || active == null || result == null)
                throw new ArgumentOutOfRangeException(nameof(radius));
            result.Clear();
            float limit = radius + Tolerance, squared = limit * limit;
            for (int i = 0; i < active.Count; i++)
            {
                var lease = active[i];
                if (Eligible(lease) && (lease.Enemy.Position - center).sqrMagnitude <= squared) result.Add(lease);
            }
        }

        public static EnemyLease Nearest(Vector2 center, float radius, IReadOnlyList<EnemyLease> active,
            HashSet<EnemyLease> excluded = null)
        {
            if (radius < 0 || float.IsNaN(radius) || float.IsInfinity(radius) || active == null)
                throw new ArgumentOutOfRangeException(nameof(radius));
            EnemyLease best = default;
            float limit = radius + Tolerance, bestSquared = limit * limit;
            int bestId = int.MaxValue;
            for (int i = 0; i < active.Count; i++)
            {
                var lease = active[i];
                if (!Eligible(lease) || (excluded != null && excluded.Contains(lease))) continue;
                float squared = (lease.Enemy.Position - center).sqrMagnitude;
                if (squared < bestSquared || (squared == bestSquared && lease.Enemy.RuntimeId < bestId))
                { best = lease; bestSquared = squared; bestId = lease.Enemy.RuntimeId; }
            }
            return best;
        }

        public static void AlongSegment(Vector2 start, Vector2 end, float projectileRadius,
            IReadOnlyList<EnemyLease> active, HashSet<EnemyLease> excluded, List<SegmentHit> result)
        {
            if (projectileRadius < 0 || float.IsNaN(projectileRadius) || float.IsInfinity(projectileRadius) ||
                active == null || result == null) throw new ArgumentOutOfRangeException(nameof(projectileRadius));
            result.Clear();
            Vector2 delta = end - start;
            float length = delta.magnitude;
            if (length <= 0) return;
            Vector2 direction = delta / length;
            for (int i = 0; i < active.Count; i++)
            {
                var lease = active[i];
                if (!Eligible(lease) || (excluded != null && excluded.Contains(lease))) continue;
                Vector2 offset = lease.Enemy.Position - start;
                float projection = Vector2.Dot(offset, direction);
                float radius = projectileRadius + lease.Enemy.CollisionRadius + Tolerance;
                float perpendicularSquared = offset.sqrMagnitude - projection * projection;
                if (perpendicularSquared > radius * radius) continue;
                float entry = projection - Mathf.Sqrt(Mathf.Max(0, radius * radius - perpendicularSquared));
                if (entry > length || projection + radius < 0) continue;
                result.Add(new SegmentHit(lease, Mathf.Max(0, entry)));
            }
            result.Sort((a, b) =>
            {
                int order = a.Distance.CompareTo(b.Distance);
                return order != 0 ? order : a.Lease.Enemy.RuntimeId.CompareTo(b.Lease.Enemy.RuntimeId);
            });
        }

        public static bool Eligible(EnemyLease lease) => lease.IsCurrent && lease.Enemy.State == EnemyLifecycle.Alive;
    }
}

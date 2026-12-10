using System;
using System.Collections.Generic;
using UnityEngine;

namespace MedievalDefense.Domain
{
    public static class FirstTargeting
    {
        private const float RangeTolerance = 0.0001f;
        public static EnemyLease Select(Vector2 origin, float range, IReadOnlyList<EnemyLease> enemies)
        {
            if (float.IsNaN(origin.x) || float.IsInfinity(origin.x) || float.IsNaN(origin.y) ||
                float.IsInfinity(origin.y) || float.IsNaN(range) || float.IsInfinity(range) || range < 0 || enemies == null)
                throw new ArgumentOutOfRangeException(nameof(range));
            EnemyLease best = default;
            float bestRemaining = float.PositiveInfinity;
            int bestId = int.MaxValue;
            float limit = range + RangeTolerance;
            float rangeSquared = limit * limit;
            for (int i = 0; i < enemies.Count; i++)
            {
                var candidate = enemies[i];
                if (!candidate.IsCurrent || candidate.Enemy.State != EnemyLifecycle.Alive) continue;
                var enemy = candidate.Enemy;
                if ((enemy.Position - origin).sqrMagnitude > rangeSquared) continue;
                float remaining = enemy.RemainingDistance;
                if (remaining < bestRemaining || (remaining == bestRemaining && enemy.RuntimeId < bestId))
                {
                    best = candidate; bestRemaining = remaining; bestId = enemy.RuntimeId;
                }
            }
            return best;
        }
    }
}

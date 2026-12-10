using System;
using System.Collections.Generic;
using MedievalDefense.Domain;

namespace MedievalDefense.Application
{
    public sealed class WaveScheduler
    {
        private readonly struct ScheduledSpawn
        {
            public readonly float Time;
            public readonly int GroupIndex;
            public readonly int SpawnIndex;
            public readonly SpawnPlan Group;
            public ScheduledSpawn(float time, int groupIndex, int spawnIndex, SpawnPlan group)
            { Time = time; GroupIndex = groupIndex; SpawnIndex = spawnIndex; Group = group; }
        }

        private readonly HashSet<EnemyLease> active = new HashSet<EnemyLease>();
        private ScheduledSpawn[] schedule = Array.Empty<ScheduledSpawn>();
        private int next;
        private float elapsed;
        private bool started;
        private bool completed;
        public int ScheduledCount => schedule.Length;
        public int SpawnedCount => next;
        public int PendingCount => schedule.Length - next;
        public int ActiveCount => active.Count;
        public int KilledCount { get; private set; }
        public int ReachedCount { get; private set; }
        public bool IsActive => started && !completed;
        public bool IsResolved => IsActive && PendingCount == 0 && ActiveCount == 0;
        public bool IsCompleted => completed;
        public float Elapsed => elapsed;

        public bool Start(WavePlan wave)
        {
            if (wave == null || started) return false;
            var events = new List<ScheduledSpawn>(wave.TotalEnemies);
            for (int groupIndex = 0; groupIndex < wave.Groups.Length; groupIndex++)
            {
                var group = wave.Groups[groupIndex];
                for (int spawnIndex = 0; spawnIndex < group.Count; spawnIndex++)
                {
                    float time = group.Delay + group.Interval * spawnIndex;
                    if (float.IsNaN(time) || float.IsInfinity(time)) throw new ArgumentException("Spawn schedule overflows.");
                    events.Add(new ScheduledSpawn(time, groupIndex, spawnIndex, group));
                }
            }
            events.Sort((a, b) =>
            {
                int time = a.Time.CompareTo(b.Time);
                if (time != 0) return time;
                int group = a.GroupIndex.CompareTo(b.GroupIndex);
                return group != 0 ? group : a.SpawnIndex.CompareTo(b.SpawnIndex);
            });
            schedule = events.ToArray(); next = 0; elapsed = 0; started = true; completed = false;
            active.Clear(); KilledCount = 0; ReachedCount = 0;
            return true;
        }

        public void Tick(float deltaTime, Func<SpawnPlan, EnemyLease> spawn)
        {
            if (!IsActive) return;
            if (float.IsNaN(deltaTime) || float.IsInfinity(deltaTime) || deltaTime < 0 || spawn == null)
                throw new ArgumentOutOfRangeException(nameof(deltaTime));
            elapsed += deltaTime;
            while (next < schedule.Length && schedule[next].Time <= elapsed + 0.000001f)
            {
                var lease = spawn(schedule[next].Group);
                if (!lease.IsCurrent) throw new InvalidOperationException("Spawner returned an invalid enemy lease.");
                active.Add(lease);
                next++;
            }
        }

        public void OnEnemyRemoved(EnemyLease lease, EnemyOutcome outcome)
        {
            if (!active.Remove(lease)) return;
            if (outcome == EnemyOutcome.Died) KilledCount++;
            else if (outcome == EnemyOutcome.ReachedDestination) ReachedCount++;
        }

        public bool Complete()
        {
            if (!IsResolved) return false;
            completed = true;
            return true;
        }

        public void Stop() { started = false; active.Clear(); next = schedule.Length; }
    }
}

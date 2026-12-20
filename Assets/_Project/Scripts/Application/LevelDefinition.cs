using System;
using System.Collections.Generic;
using MedievalDefense.Domain;
using UnityEngine;

namespace MedievalDefense.Application
{
    public readonly struct SpawnPlan
    {
        public readonly EnemyStats Enemy;
        public readonly int Count;
        public readonly float Interval;
        public readonly float Delay;
        public readonly int RouteIndex;
        public SpawnPlan(EnemyStats enemy, int count, float interval, float delay, int routeIndex)
        {
            if (string.IsNullOrEmpty(enemy.Id) || count <= 0 || !Finite(interval) || interval < 0 ||
                !Finite(delay) || delay < 0 || routeIndex < 0 || routeIndex > 1)
                throw new ArgumentException("Invalid spawn group.");
            Enemy = enemy; Count = count; Interval = interval; Delay = delay; RouteIndex = routeIndex;
        }
        private static bool Finite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);
    }

    public sealed class WavePlan
    {
        public string Id { get; }
        public int CompletionReward { get; }
        public SpawnPlan[] Groups { get; }
        public int TotalEnemies { get; }
        public WavePlan(string id, int completionReward, params SpawnPlan[] groups)
        {
            if (string.IsNullOrWhiteSpace(id) || completionReward < 0 || groups == null || groups.Length == 0)
                throw new ArgumentException("Invalid wave.");
            Id = id; CompletionReward = completionReward; Groups = (SpawnPlan[])groups.Clone();
            long total = 0;
            foreach (var group in Groups) total += group.Count;
            if (total > int.MaxValue) throw new ArgumentException("Wave has too many enemies.");
            TotalEnemies = (int)total;
        }
    }

    public sealed class LevelPlan
    {
        public string Id { get; }
        public string DisplayName { get; }
        public int StartingGold { get; }
        public int StartingCastleHealth { get; }
        public WavePlan[] Waves { get; }
        public TowerStats[] Towers { get; }
        public UpgradeCatalog Upgrades { get; }
        public LevelPlan(string id, string displayName, int startingGold, int startingCastleHealth,
            WavePlan[] waves, TowerStats[] towers, UpgradeSpec[] upgrades = null)
        {
            if (string.IsNullOrWhiteSpace(id) || string.IsNullOrWhiteSpace(displayName) ||
                startingGold < 0 || startingCastleHealth <= 0 || waves == null || waves.Length == 0 ||
                towers == null || towers.Length == 0)
                throw new ArgumentException("Invalid level.");
            foreach (var wave in waves) if (wave == null) throw new ArgumentException("Missing wave.");
            var ids = new HashSet<string>();
            foreach (var tower in towers)
                if (string.IsNullOrWhiteSpace(tower.Id) || !ids.Add(tower.Id)) throw new ArgumentException("Invalid tower list.");
            Id = id; DisplayName = displayName; StartingGold = startingGold;
            StartingCastleHealth = startingCastleHealth;
            Waves = (WavePlan[])waves.Clone(); Towers = (TowerStats[])towers.Clone();
            if (upgrades != null) Upgrades = new UpgradeCatalog(Towers, upgrades);
        }

        public bool TryGetTower(string id, out TowerStats stats)
        {
            foreach (var tower in Towers)
                if (tower.Id == id) { stats = tower; return true; }
            stats = default; return false;
        }
    }

    [Serializable]
    public sealed class EnemySpawnGroup
    {
        [SerializeField] private EnemyDefinition enemy;
        [SerializeField] private int count;
        [SerializeField] private float interval;
        [SerializeField] private float initialDelay;
        [SerializeField] private string routeId;

        public EnemyDefinition Enemy => enemy;
        public int Count => count;
        public float Interval => interval;
        public float InitialDelay => initialDelay;
        public string RouteId => routeId;
        public SpawnPlan ToPlan(Route routeA, Route routeB)
        {
            if (enemy == null) throw new ArgumentException("Spawn group has no enemy definition.");
            int route = routeId == routeA.Id ? 0 : routeId == routeB.Id ? 1 : -1;
            return new SpawnPlan(enemy.ToStats(), count, interval, initialDelay, route);
        }
    }

    [CreateAssetMenu(menuName = "MedievalDefense/Level Definition")]
    public sealed class LevelDefinition : ScriptableObject
    {
        [SerializeField] private string levelId;
        [SerializeField] private string displayName;
        [SerializeField] private int startingGold;
        public int StartingGold => startingGold;
        [SerializeField] private int startingCastleHealth;
        [SerializeField] private string routeAId;
        [SerializeField] private string routeBId;
        [SerializeField] private WaveDefinition[] waves;
        [SerializeField] private TowerDefinition[] availableTowers;
        [SerializeField] private TowerUpgradeDefinition[] availableUpgrades;
        public string DisplayName => displayName;
        public string LevelId => levelId;
        public WaveDefinition[] Waves => waves;
        public TowerDefinition[] AvailableTowers => availableTowers;

        public LevelPlan ToPlan(Route routeA, Route routeB)
        {
            if (routeA == null || routeB == null || routeA.Id == routeB.Id || routeAId != routeA.Id || routeBId != routeB.Id)
                throw new ArgumentException("Level routes do not match authored routes.");
            if (waves == null || waves.Length == 0 || availableTowers == null || availableTowers.Length == 0)
                throw new ArgumentException("Level needs waves and towers.");
            var plans = new WavePlan[waves.Length];
            var waveIds = new HashSet<string>();
            for (int i = 0; i < waves.Length; i++)
            {
                if (waves[i] == null) throw new ArgumentException("Missing wave definition.");
                plans[i] = waves[i].ToPlan(routeA, routeB);
                if (!waveIds.Add(plans[i].Id)) throw new ArgumentException("Duplicate wave identifier.");
            }
            var towers = new TowerStats[availableTowers.Length];
            for (int i = 0; i < towers.Length; i++)
            {
                if (availableTowers[i] == null) throw new ArgumentException("Missing tower definition.");
                towers[i] = availableTowers[i].ToStats();
            }
            UpgradeSpec[] upgrades = null;
            if (availableUpgrades != null && availableUpgrades.Length > 0)
            {
                upgrades = new UpgradeSpec[availableUpgrades.Length];
                for (int i = 0; i < upgrades.Length; i++)
                {
                    if (availableUpgrades[i] == null) throw new ArgumentException("Missing upgrade definition.");
                    bool found = false;
                    foreach (var tower in towers)
                    {
                        if (tower.Id != availableUpgrades[i].TowerId) continue;
                        upgrades[i] = availableUpgrades[i].ToSpec(tower); found = true; break;
                    }
                    if (!found) throw new ArgumentException("Upgrade references an unavailable tower.");
                }
            }
            return new LevelPlan(levelId, displayName, startingGold, startingCastleHealth, plans, towers, upgrades);
        }
    }
}

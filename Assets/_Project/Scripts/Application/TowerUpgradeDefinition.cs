using System;
using System.Collections.Generic;
using MedievalDefense.Domain;
using UnityEngine;

namespace MedievalDefense.Application
{
    public sealed class UpgradeSpec
    {
        public string Id { get; }
        public string TowerId { get; }
        public string Name { get; }
        public string Summary { get; }
        public int Level { get; }
        public int RequiredLevel => Level - 1;
        public string RequiredPath => Level == 4 ? "" : Path;
        public string Path { get; }
        public int Cost { get; }
        public TowerStats Stats { get; }
        public UpgradeSpec(string id, string towerId, string name, string summary, int level, string path, int cost, TowerStats stats)
        {
            if (string.IsNullOrWhiteSpace(id) || string.IsNullOrWhiteSpace(towerId) ||
                string.IsNullOrWhiteSpace(name) || stats.Id != towerId || level < 2 || level > 5 ||
                (level < 4 ? !string.IsNullOrEmpty(path) : path != "A" && path != "B") || cost <= 0)
                throw new ArgumentException("Invalid upgrade specification.");
            Id = id; TowerId = towerId; Name = name; Summary = summary ?? "";
            Level = level; Path = path ?? ""; Cost = cost; Stats = stats;
        }
    }

    [CreateAssetMenu(menuName = "MedievalDefense/Tower Upgrade")]
    public sealed class TowerUpgradeDefinition : ScriptableObject
    {
        [SerializeField] private string upgradeId, towerId, displayName, summary, path;
        [SerializeField] private int level, cost;
        [SerializeField] private float damage, attackInterval, range, effectRadius, slowStrength, slowDuration;
        [SerializeField] private int maxTargets;
        [SerializeField] private float jumpDistance, damageFalloff, maxTravelDistance, stage2Dps, stage3Dps;
        [SerializeField] private int criticalEvery, clusterCount, boltCount = 1, beamSlots = 1;
        [SerializeField] private float criticalMultiplier = 1, armorBreakStrength, armorBreakDuration;
        [SerializeField] private float clusterRadius, clusterDamageFraction, clusterDelay, freezeDuration, spreadAngle;
        public string TowerId => towerId;
        public UpgradeSpec ToSpec(TowerStats baseline)
        {
            if (baseline.Id != towerId) throw new ArgumentException("Upgrade tower does not match baseline.");
            var stats = new TowerStats(baseline.Id, baseline.DisplayName, damage, attackInterval, range,
                baseline.FootprintRadius, baseline.ProjectileSpeed, baseline.PurchasePrice,
                baseline.Behavior, baseline.DamageType, effectRadius, slowStrength, slowDuration,
                maxTargets, jumpDistance, damageFalloff, maxTravelDistance, baseline.CollisionRadius,
                stage2Dps, stage3Dps, criticalEvery, criticalMultiplier, armorBreakStrength,
                armorBreakDuration, clusterCount, clusterRadius, clusterDamageFraction, clusterDelay,
                freezeDuration, boltCount, spreadAngle, beamSlots);
            return new UpgradeSpec(upgradeId, towerId, displayName, summary, level, path, cost, stats);
        }
    }

    public sealed class UpgradeCatalog
    {
        private readonly Dictionary<string, UpgradeSpec> byId = new Dictionary<string, UpgradeSpec>();
        private readonly Dictionary<string, UpgradeSpec> byPosition = new Dictionary<string, UpgradeSpec>();
        public IReadOnlyCollection<UpgradeSpec> All => byId.Values;
        public UpgradeCatalog(TowerStats[] towers, UpgradeSpec[] upgrades)
        {
            if (towers == null || upgrades == null) throw new ArgumentNullException();
            var bases = new Dictionary<string, TowerStats>();
            foreach (var tower in towers) bases.Add(tower.Id, tower);
            foreach (var upgrade in upgrades)
            {
                if (upgrade == null || !bases.TryGetValue(upgrade.TowerId, out var baseline) ||
                    upgrade.Stats.Behavior != baseline.Behavior || upgrade.Stats.DamageType != baseline.DamageType ||
                    upgrade.Stats.ProjectileSpeed != baseline.ProjectileSpeed ||
                    upgrade.Stats.FootprintRadius != baseline.FootprintRadius ||
                    upgrade.Stats.PurchasePrice != baseline.PurchasePrice ||
                    !byId.TryAdd(upgrade.Id, upgrade) ||
                    !byPosition.TryAdd(Key(upgrade.TowerId, upgrade.Level, upgrade.Path), upgrade))
                    throw new ArgumentException("Invalid or duplicate upgrade.");
            }
            foreach (var tower in towers)
            {
                if (!Has(tower.Id, 2, "") || !Has(tower.Id, 3, "") ||
                    !Has(tower.Id, 4, "A") || !Has(tower.Id, 5, "A") ||
                    !Has(tower.Id, 4, "B") || !Has(tower.Id, 5, "B"))
                    throw new ArgumentException("Tower upgrade graph is incomplete: " + tower.Id);
            }
            if (byId.Count != towers.Length * 6) throw new ArgumentException("Upgrade graph has extra nodes.");
        }
        private static string Key(string id, int level, string path) => id + ":" + level + ":" + path;
        private bool Has(string id, int level, string path) => byPosition.ContainsKey(Key(id, level, path));
        public bool TryGet(string id, out UpgradeSpec upgrade) => byId.TryGetValue(id, out upgrade);
        public bool TryNext(string towerId, int level, string path, out UpgradeSpec upgrade) =>
            byPosition.TryGetValue(Key(towerId, level + 1, path ?? ""), out upgrade);
    }
}

using System;
using System.Collections.Generic;
using UnityEngine;

namespace MedievalDefense.Application
{
    [CreateAssetMenu(menuName = "MedievalDefense/Campaign")]
    public sealed class CampaignDefinition : ScriptableObject
    {
        [SerializeField] private string campaignId;
        [SerializeField] private RegionDefinition[] regions;

        public string CampaignId => campaignId;
        public RegionDefinition[] Regions => regions;

        public CampaignLevelDefinition[] Validate()
        {
            if (string.IsNullOrWhiteSpace(campaignId) || regions == null || regions.Length != 3)
                throw new ArgumentException("Campaign requires an identity and three regions.");
            var regionIds = new HashSet<string>(StringComparer.Ordinal);
            var levelIds = new HashSet<string>(StringComparer.Ordinal);
            var ordered = new List<CampaignLevelDefinition>(12);
            for (int regionIndex = 0; regionIndex < regions.Length; regionIndex++)
            {
                var region = regions[regionIndex];
                if (region == null || string.IsNullOrWhiteSpace(region.RegionId) ||
                    string.IsNullOrWhiteSpace(region.DisplayName) || region.Order != regionIndex + 1 ||
                    !regionIds.Add(region.RegionId) || region.Levels == null || region.Levels.Length != 4)
                    throw new ArgumentException("Invalid campaign region or region ordering.");
                for (int local = 0; local < region.Levels.Length; local++)
                {
                    var level = region.Levels[local];
                    int expectedOrder = ordered.Count + 1;
                    string previousId = ordered.Count == 0 ? "" : ordered[ordered.Count - 1].LevelId;
                    if (level == null || string.IsNullOrWhiteSpace(level.LevelId) ||
                        string.IsNullOrWhiteSpace(level.DisplayName) || level.Order != expectedOrder ||
                        !levelIds.Add(level.LevelId) || level.Battle == null ||
                        level.Battle.LevelId != level.LevelId ||
                        level.PrerequisiteLevelId != previousId ||
                        level.AllowedTowers == null || level.AllowedTowers.Length == 0)
                        throw new ArgumentException("Invalid campaign level, battle, or prerequisite ordering.");
                    var towerIds = new HashSet<string>(StringComparer.Ordinal);
                    foreach (var tower in level.AllowedTowers)
                        if (tower == null || string.IsNullOrWhiteSpace(tower.TowerId) || !towerIds.Add(tower.TowerId))
                            throw new ArgumentException("Invalid campaign tower reference.");
                    if (level.Battle.Waves == null || level.Battle.Waves.Length == 0)
                        throw new ArgumentException("Campaign battle has no waves.");
                    foreach (var wave in level.Battle.Waves)
                        if (wave == null || wave.Groups == null || wave.Groups.Length == 0)
                            throw new ArgumentException("Campaign battle has a missing wave.");
                    if (level.Map != null) level.Map.Validate(level.Battle);
                    ordered.Add(level);
                }
            }
            if (ordered.Count != 12) throw new ArgumentException("Campaign requires twelve levels.");
            return ordered.ToArray();
        }

        public CampaignLevelDefinition FindLevel(string levelId)
        {
            if (string.IsNullOrWhiteSpace(levelId) || regions == null) return null;
            foreach (var region in regions)
            {
                if (region == null || region.Levels == null) continue;
                foreach (var level in region.Levels)
                    if (level != null && level.LevelId == levelId) return level;
            }
            return null;
        }
    }
}

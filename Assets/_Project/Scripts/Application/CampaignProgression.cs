using System;
using System.Collections.Generic;

namespace MedievalDefense.Application
{
    [Serializable]
    public sealed class CampaignSaveData
    {
        public int schemaVersion = 1;
        public string campaignId;
        public List<CampaignLevelRecord> levels = new List<CampaignLevelRecord>();
    }

    [Serializable]
    public sealed class CampaignLevelRecord
    {
        public string levelId;
        public bool completed;
        public int bestStars;
        public int bestRemainingHealth;
        public int bestMaximumHealth;
    }

    public static class CampaignStars
    {
        public static bool TryEvaluate(bool victory, int remaining, int maximum, out int stars)
        {
            stars = 0;
            if (maximum <= 0 || remaining < 0 || remaining > maximum || (victory && remaining == 0))
                return false;
            if (!victory) return true;
            stars = remaining == maximum ? 3 : (long)remaining * 2 >= maximum ? 2 : 1;
            return true;
        }
    }

    public sealed class CampaignProgression
    {
        private readonly CampaignDefinition campaign;
        private readonly CampaignLevelDefinition[] ordered;
        private readonly Dictionary<string, CampaignLevelRecord> records =
            new Dictionary<string, CampaignLevelRecord>(StringComparer.Ordinal);
        private readonly HashSet<string> processedAttempts = new HashSet<string>(StringComparer.Ordinal);

        public CampaignProgression(CampaignDefinition campaign)
        {
            this.campaign = campaign ?? throw new ArgumentNullException(nameof(campaign));
            ordered = campaign.Validate();
        }

        public CampaignDefinition Campaign => campaign;
        public CampaignLevelDefinition[] OrderedLevels => (CampaignLevelDefinition[])ordered.Clone();
        public int TotalStars { get { int count = 0; foreach (var record in records.Values) count += record.bestStars; return count; } }
        public bool IsComplete => records.ContainsKey(ordered[ordered.Length - 1].LevelId);

        public bool IsUnlocked(string levelId)
        {
            var level = campaign.FindLevel(levelId);
            return level != null && (string.IsNullOrEmpty(level.PrerequisiteLevelId) ||
                records.ContainsKey(level.PrerequisiteLevelId));
        }

        public bool IsRegionUnlocked(string regionId)
        {
            foreach (var region in campaign.Regions)
                if (region.RegionId == regionId) return IsUnlocked(region.Levels[0].LevelId);
            return false;
        }

        public CampaignLevelRecord GetRecord(string levelId) => records.TryGetValue(levelId, out var record) ? Copy(record) : null;

        public string NextLevelId(string currentLevelId)
        {
            for (int i = 0; i < ordered.Length - 1; i++)
                if (ordered[i].LevelId == currentLevelId && IsUnlocked(ordered[i + 1].LevelId))
                    return ordered[i + 1].LevelId;
            return null;
        }

        public bool TryRecordVictory(string levelId, string attemptId, int remaining, int maximum, out int stars)
        {
            stars = 0;
            if (string.IsNullOrWhiteSpace(attemptId) || !IsUnlocked(levelId) ||
                !CampaignStars.TryEvaluate(true, remaining, maximum, out stars) ||
                !processedAttempts.Add(attemptId)) return false;
            var candidate = new CampaignLevelRecord
            {
                levelId = levelId, completed = true, bestStars = stars,
                bestRemainingHealth = remaining, bestMaximumHealth = maximum
            };
            if (!records.TryGetValue(levelId, out var previous) || Better(candidate, previous))
                records[levelId] = candidate;
            return true;
        }

        public CampaignSaveData Snapshot()
        {
            var data = new CampaignSaveData { campaignId = campaign.CampaignId };
            foreach (var level in ordered)
                if (records.TryGetValue(level.LevelId, out var record)) data.levels.Add(Copy(record));
            return data;
        }

        public bool TryRestore(CampaignSaveData data, out string error)
        {
            if (data == null || data.schemaVersion != 1 || data.campaignId != campaign.CampaignId || data.levels == null)
            { error = "Invalid campaign save schema or identity."; return false; }
            var incoming = new Dictionary<string, CampaignLevelRecord>(StringComparer.Ordinal);
            foreach (var record in data.levels)
            {
                if (record == null || string.IsNullOrWhiteSpace(record.levelId) || !incoming.TryAdd(record.levelId, record))
                { error = "Duplicate or invalid level record."; return false; }
                // Removed content is ignored after validating the record shape; it cannot unlock known levels.
                if (campaign.FindLevel(record.levelId) == null) continue;
                if (!record.completed || record.bestStars < 1 || record.bestStars > 3 ||
                    !CampaignStars.TryEvaluate(true, record.bestRemainingHealth, record.bestMaximumHealth, out var earned) ||
                    earned != record.bestStars)
                { error = "Invalid level result."; return false; }
            }
            var valid = new Dictionary<string, CampaignLevelRecord>(StringComparer.Ordinal);
            foreach (var level in ordered)
            {
                if (!incoming.TryGetValue(level.LevelId, out var record)) continue;
                if (!string.IsNullOrEmpty(level.PrerequisiteLevelId) && !valid.ContainsKey(level.PrerequisiteLevelId))
                { error = "Invalid completion chain."; return false; }
                valid.Add(level.LevelId, Copy(record));
            }
            records.Clear();
            foreach (var pair in valid) records.Add(pair.Key, pair.Value);
            processedAttempts.Clear();
            error = null; return true;
        }

        private static bool Better(CampaignLevelRecord candidate, CampaignLevelRecord previous) =>
            candidate.bestStars > previous.bestStars ||
            candidate.bestStars == previous.bestStars &&
            (long)candidate.bestRemainingHealth * previous.bestMaximumHealth >
            (long)previous.bestRemainingHealth * candidate.bestMaximumHealth;

        private static CampaignLevelRecord Copy(CampaignLevelRecord source) => new CampaignLevelRecord
        {
            levelId = source.levelId, completed = source.completed, bestStars = source.bestStars,
            bestRemainingHealth = source.bestRemainingHealth, bestMaximumHealth = source.bestMaximumHealth
        };
    }
}

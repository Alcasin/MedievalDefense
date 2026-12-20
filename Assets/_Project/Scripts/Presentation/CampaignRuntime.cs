using MedievalDefense.Application;
using MedievalDefense.Infrastructure;
using UnityEngine;

namespace MedievalDefense.Presentation
{
    public static class CampaignRuntime
    {
        private static CampaignDefinition currentDefinition;
        private static string directoryOverride;
        public static CampaignProgression Progression { get; private set; }
        public static CampaignSaveStore Store { get; private set; }
        public static CampaignLoadStatus LoadStatus { get; private set; }
        private static BattleBonusAuthorization pendingBonus;
        public static string SelectedLevelId { get; private set; }
        public static string Warning { get; private set; }
        public static bool LastSaveSucceeded { get; private set; } = true;

        public static void Ensure(CampaignDefinition definition)
        {
            if (Progression != null && currentDefinition == definition) return;
            currentDefinition = definition;
            Store = new CampaignSaveStore(directoryOverride ?? UnityEngine.Application.persistentDataPath);
            LoadStatus = Store.Load(definition, out var progression);
            Progression = progression;
            Warning = Store.LastError;
            LastSaveSucceeded = true;
            ClearSelection();
        }

        public static bool TrySelect(string levelId)
        {
            if (Progression == null || !Progression.IsUnlocked(levelId)) return false;
            pendingBonus = null;
            SelectedLevelId = levelId;
            return true;
        }

        internal static bool TrySelectBonus(BattleBonusAuthorization bonus)
        {
            if (!TrySelect(bonus.LevelId)) return false;
            pendingBonus = bonus;
            return true;
        }

        internal static BattleBonusAuthorization TakeBonus(string levelId)
        {
            var bonus = pendingBonus;
            pendingBonus = null;
            return bonus?.LevelId == levelId ? bonus : null;
        }

        public static void ClearSelection()
        {
            SelectedLevelId = null;
            pendingBonus = null;
        }

        public static bool TryRecordVictory(string levelId, string attemptId, int remaining, int maximum, out int stars)
        {
            stars = 0;
            if (Progression == null || !Progression.TryRecordVictory(levelId, attemptId, remaining, maximum, out stars))
                return false;
            LastSaveSucceeded = Store.TrySave(Progression);
            Warning = LastSaveSucceeded ? null : Store.LastError;
            return true;
        }

        public static bool RetrySave()
        {
            if (Progression == null || Store == null) return false;
            LastSaveSucceeded = Store.TrySave(Progression);
            Warning = LastSaveSucceeded ? null : Store.LastError;
            return LastSaveSucceeded;
        }

        // Test-only isolation hook. PlayMode tests set an empty temporary directory before scene loading.
        public static void ResetForTests(string saveDirectory)
        {
            currentDefinition = null; Progression = null; Store = null; ClearSelection();
            directoryOverride = saveDirectory; Warning = null; LastSaveSucceeded = true;
        }
    }
}

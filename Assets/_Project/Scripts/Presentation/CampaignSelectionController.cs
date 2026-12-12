using MedievalDefense.Application;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace MedievalDefense.Presentation
{
    public sealed class CampaignSelectionController : MonoBehaviour
    {
        [SerializeField] private CampaignDefinition campaign;
        [SerializeField] private Text starsLabel;
        [SerializeField] private Text statusLabel;
        [SerializeField] private Button[] levelButtons;
        [SerializeField] private Text[] levelLabels;

        public CampaignDefinition Campaign => campaign;
        public Button[] LevelButtons => levelButtons;

        private void Awake()
        {
            CampaignRuntime.Ensure(campaign);
            var levels = CampaignRuntime.Progression.OrderedLevels;
            if (levelButtons == null || levelButtons.Length != levels.Length || levelLabels == null || levelLabels.Length != levels.Length)
                throw new System.InvalidOperationException("Campaign selection scene has incomplete level UI.");
            for (int i = 0; i < levels.Length; i++)
            {
                string id = levels[i].LevelId;
                levelButtons[i].onClick.AddListener(() => Launch(id));
            }
            Refresh();
        }

        public void Refresh()
        {
            var progression = CampaignRuntime.Progression;
            var levels = progression.OrderedLevels;
            starsLabel.text = "STARS  " + progression.TotalStars + " / 36";
            statusLabel.text = CampaignRuntime.Warning ?? (progression.IsComplete ? "CAMPAIGN COMPLETE" :
                CampaignRuntime.LoadStatus == MedievalDefense.Infrastructure.CampaignLoadStatus.RecoveredBackup ?
                "Progress recovered from backup" : "Select an unlocked level");
            for (int i = 0; i < levels.Length; i++)
            {
                var level = levels[i];
                bool unlocked = progression.IsUnlocked(level.LevelId);
                var record = progression.GetRecord(level.LevelId);
                levelButtons[i].interactable = unlocked;
                levelLabels[i].text = (i + 1).ToString("00") + "  " + level.DisplayName + "  " +
                    (record != null ? new string('★', record.bestStars) + new string('☆', 3 - record.bestStars) :
                    unlocked ? "NEXT" : "LOCKED");
            }
        }

        public bool Launch(string levelId)
        {
            if (!CampaignRuntime.TrySelect(levelId)) return false;
            SceneManager.LoadScene("M7_CampaignBattle");
            return true;
        }

        public bool RetrySave() { bool saved = CampaignRuntime.RetrySave(); Refresh(); return saved; }
    }
}

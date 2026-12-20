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
            GameAudio.Ensure().SetMusic("menu");
            RewardedAds.Ensure();
            CampaignRuntime.Ensure(campaign);
            var levels = CampaignRuntime.Progression.OrderedLevels;
            if (levelButtons == null || levelButtons.Length != levels.Length || levelLabels == null || levelLabels.Length != levels.Length)
                throw new System.InvalidOperationException("Campaign selection scene has incomplete level UI.");
            for (int i = 0; i < levels.Length; i++)
            {
                string id = levels[i].LevelId;
                levelButtons[i].onClick.AddListener(() => Launch(id));
            }
            CreateTutorialReplayButton();
            gameObject.AddComponent<AudioSettingsUi>();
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
                levelLabels[i].text = (i + 1).ToString("00") + "  " + level.DisplayName +
                    (unlocked ? "" : "  LOCKED");
                var card = levelButtons[i].GetComponent<Image>();
                if (card != null) card.color = !unlocked ? new Color(.21f, .23f, .25f, .96f) :
                    record != null ? new Color(.42f, .32f, .19f, .95f) :
                    new Color(.25f, .35f, .30f, .96f);
                levelLabels[i].color = FunctionalUiStyle.Text;
                var starLabel = levelButtons[i].transform.Find("Stars");
                if (starLabel != null)
                {
                    var text = starLabel.GetComponent<Text>();
                    text.text = !unlocked ? "" : new string('★', record == null ? 0 : record.bestStars) +
                        new string('☆', 3 - (record == null ? 0 : record.bestStars));
                }
                var lockIcon = levelButtons[i].transform.Find("Lock Icon");
                if (lockIcon != null) lockIcon.gameObject.SetActive(!unlocked);
                var border = levelButtons[i].GetComponent<Outline>();
                if (border != null) border.effectColor = !unlocked ? new Color(.36f, .38f, .39f) :
                    record != null ? new Color(.85f, .65f, .29f) : new Color(.56f, .67f, .52f);
            }
            foreach (var region in campaign.Regions)
            {
                var title = starsLabel.transform.parent.Find(region.DisplayName + " Title");
                if (title == null) continue;
                var label = title.GetComponent<Text>();
                int completed = 0;
                foreach (var level in region.Levels)
                    if (progression.GetRecord(level.LevelId) != null) completed++;
                bool unlocked = progression.IsRegionUnlocked(region.RegionId);
                label.text = region.DisplayName.ToUpperInvariant() + "  •  " +
                    (!unlocked ? "LOCKED" : completed == region.Levels.Length ? "COMPLETE" :
                        completed + "/" + region.Levels.Length + " COMPLETE");
                label.color = unlocked ? FunctionalUiStyle.Text : new Color(.65f, .68f, .68f);
            }
        }

        public bool Launch(string levelId)
        {
            if (!CampaignRuntime.TrySelect(levelId)) return false;
            SceneManager.LoadScene("M7_CampaignBattle");
            return true;
        }

        public bool RetrySave() { bool saved = CampaignRuntime.RetrySave(); Refresh(); return saved; }

        public bool ReplayTutorial()
        {
            if (!CampaignRuntime.Progression.IsUnlocked("greenlands_01")) return false;
            TutorialPreferences.RequestReplay();
            return Launch("greenlands_01");
        }

        private void CreateTutorialReplayButton()
        {
            var root = new GameObject("Replay Tutorial", typeof(RectTransform), typeof(Image), typeof(Button));
            root.transform.SetParent(starsLabel.transform.parent, false);
            var rect = root.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(.22f, 0); rect.anchorMax = new Vector2(.78f, 0);
            rect.pivot = new Vector2(.5f, 0); rect.sizeDelta = new Vector2(0, 78);
            rect.anchoredPosition = new Vector2(0, 35);
            root.GetComponent<Image>().color = new Color(.23f, .28f, .29f, .95f);
            var border = root.AddComponent<Outline>();
            border.effectColor = new Color(.63f, .50f, .31f);
            border.effectDistance = new Vector2(2, -2);
            root.GetComponent<Button>().onClick.AddListener(() => ReplayTutorial());
            var label = new GameObject("Label", typeof(RectTransform), typeof(Text));
            label.transform.SetParent(root.transform, false);
            var labelRect = label.GetComponent<RectTransform>();
            labelRect.anchorMin = Vector2.zero; labelRect.anchorMax = Vector2.one;
            labelRect.offsetMin = labelRect.offsetMax = Vector2.zero;
            var text = label.GetComponent<Text>(); text.font = starsLabel.font; text.fontSize = 24;
            text.alignment = TextAnchor.MiddleCenter; text.color = FunctionalUiStyle.Text;
            text.text = "REPLAY TUTORIAL"; text.raycastTarget = false;
        }
    }
}

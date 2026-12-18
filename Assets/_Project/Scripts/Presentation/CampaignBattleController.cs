using System;
using MedievalDefense.Application;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace MedievalDefense.Presentation
{
    [DefaultExecutionOrder(-1000)]
    public sealed class CampaignBattleController : MonoBehaviour
    {
        [SerializeField] private CampaignDefinition campaign;
        [SerializeField] private M3GameController gameplay;
        [SerializeField] private Text campaignTitle;
        [SerializeField] private Text campaignResult;
        [SerializeField] private Button nextButton;
        [SerializeField] private Button returnButton;

        private string levelId;
        private string attemptId;
        private int attemptStars;
        private bool resultHandled;
        private CampaignMapView mapView;
        private TutorialBattleController tutorial;

        public string LevelId => levelId;
        public int AttemptStars => attemptStars;
        public TutorialBattleController Tutorial => tutorial;

        private void Awake()
        {
            CampaignRuntime.Ensure(campaign);
            levelId = CampaignRuntime.SelectedLevelId;
            if (string.IsNullOrEmpty(levelId) || !CampaignRuntime.Progression.IsUnlocked(levelId))
            {
                gameplay.gameObject.SetActive(false);
                SceneManager.LoadScene("M7_CampaignSelection");
                return;
            }
            var definition = campaign.FindLevel(levelId);
            if (definition == null || definition.Battle == null)
            {
                gameplay.gameObject.SetActive(false);
                CampaignRuntime.ClearSelection();
                SceneManager.LoadScene("M7_CampaignSelection");
                return;
            }
            gameplay.ConfigureLevel(definition.Battle);
            if (definition.Map != null)
            {
                gameplay.ConfigureMap(definition.Map);
                mapView = gameObject.AddComponent<CampaignMapView>();
                mapView.Show(definition.Map, gameplay.SquareSprite);
            }
            campaignTitle.text = definition.DisplayName + "  /  " + RegionName(levelId);
            attemptId = Guid.NewGuid().ToString("N");
            nextButton.gameObject.SetActive(false);
            campaignResult.text = "";
            tutorial = gameObject.AddComponent<TutorialBattleController>();
            tutorial.Configure(gameplay, campaign, definition);
            gameObject.AddComponent<BattleUiArtwork>();
            gameObject.AddComponent<BattleAudioBridge>();
            gameObject.AddComponent<AudioSettingsUi>();
        }

        private void Start()
        {
            if (gameplay != null && gameplay.Session != null) gameplay.Session.StateChanged += OnStateChanged;
        }

        private void OnDestroy()
        {
            if (gameplay != null && gameplay.Session != null) gameplay.Session.StateChanged -= OnStateChanged;
            if (mapView != null) mapView.Clear();
        }

        private string RegionName(string id)
        {
            foreach (var region in campaign.Regions)
                foreach (var level in region.Levels)
                    if (level.LevelId == id) return region.DisplayName;
            return "";
        }

        private void OnStateChanged(LevelState state)
        {
            if (resultHandled || (state != LevelState.Victory && state != LevelState.Defeat)) return;
            resultHandled = true;
            if (state == LevelState.Victory)
            {
                int health = gameplay.Session.Enemies.Castle.Current;
                int maximum = gameplay.Session.Enemies.Castle.Maximum;
                CampaignRuntime.TryRecordVictory(levelId, attemptId, health, maximum, out attemptStars);
                var best = CampaignRuntime.Progression.GetRecord(levelId);
                campaignResult.text = "EARNED " + attemptStars + " ★   BEST " + (best == null ? 0 : best.bestStars) + " ★" +
                    (CampaignRuntime.Progression.IsComplete ? "\nCAMPAIGN COMPLETE" : "") +
                    (CampaignRuntime.LastSaveSucceeded ? "" : "\nSAVE FAILED — return to campaign to retry");
                nextButton.gameObject.SetActive(CampaignRuntime.Progression.NextLevelId(levelId) != null);
            }
            else { campaignResult.text = "No stars earned. Previous progress kept."; nextButton.gameObject.SetActive(false); }
        }

        public void Retry()
        {
            attemptId = Guid.NewGuid().ToString("N"); resultHandled = false; attemptStars = 0;
            campaignResult.text = ""; nextButton.gameObject.SetActive(false);
            gameplay.Retry();
            if (tutorial != null) tutorial.OnRetry();
        }

        public void ReturnToCampaign()
        {
            CampaignRuntime.ClearSelection();
            SceneManager.LoadScene("M7_CampaignSelection");
        }

        public void NextLevel()
        {
            if (!resultHandled || gameplay.Session.State != LevelState.Victory) return;
            string nextId = CampaignRuntime.Progression.NextLevelId(levelId);
            if (nextId == null || !CampaignRuntime.TrySelect(nextId)) return;
            SceneManager.LoadScene("M7_CampaignBattle");
        }
    }
}

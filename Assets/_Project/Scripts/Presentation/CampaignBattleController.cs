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
        private RewardedAds ads;
        private Button bonusButton;
        private Text bonusLabel;
        private Image bonusFrame;
        private string bonusOffer;
        private RectTransform resultPanel;
        private Vector2 resultSize;
        private int authoredGold;
        private string bonusDestination;
        private bool requestedAd;
        private bool navigating;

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
            authoredGold = definition.Battle.StartingGold;
            var bonus = CampaignRuntime.TakeBonus(levelId);
            attemptId = bonus?.AttemptId ?? Guid.NewGuid().ToString("N");
            int startingBonus = bonus?.Consume(levelId, attemptId, authoredGold) ?? 0;
            if (bonus != null) RewardedAdDiagnostics.Trace($"Destination initialized. level={levelId}, bonus={startingBonus}");
            gameplay.ConfigureLevel(definition.Battle, startingBonus);
            if (definition.Map != null)
            {
                gameplay.ConfigureMap(definition.Map);
                mapView = gameObject.AddComponent<CampaignMapView>();
                mapView.Show(definition.Map, gameplay.SquareSprite);
            }
            campaignTitle.text = definition.DisplayName + "  /  " + RegionName(levelId);
            ads = RewardedAds.Ensure();
            CreateBonusButton();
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
            CancelBonusRequest();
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
            bonusDestination = state == LevelState.Defeat ? levelId : CampaignRuntime.Progression.NextLevelId(levelId);
            RewardedAdDiagnostics.Trace($"Result {state}, current={levelId}, bonus destination={bonusDestination ?? "(none)"}");
            var bonusLevel = !RewardedAdConfiguration.RewardedOffersEnabled || bonusDestination == null
                ? null : campaign.FindLevel(bonusDestination)?.Battle;
            bonusButton.gameObject.SetActive(bonusLevel != null);
            resultPanel.sizeDelta = bonusLevel == null ? resultSize : resultSize + new Vector2(0, 100);
            if (bonusLevel != null)
            {
                int gold = BattleBonusAuthorization.CalculateGold(bonusLevel.StartingGold);
                bonusOffer = (state == LevelState.Defeat ? "<b>▶ BONUS RETRY</b>" : "<b>▶ BONUS NEXT</b>") +
                    $"\n<size=24>WATCH AD · +{gold} GOLD";
                ads.RequestRecovery();
                displayedStatus = null;
                UpdateBonusButton();
            }
        }

        public void Retry() => Retry(null);

        private void Retry(BattleBonusAuthorization bonus)
        {
            if (navigating) return;
            CancelBonusRequest();
            attemptId = bonus?.AttemptId ?? Guid.NewGuid().ToString("N");
            resultHandled = false;
            attemptStars = 0;
            bonusDestination = null;
            bonusOffer = null;
            bonusButton.gameObject.SetActive(false);
            resultPanel.sizeDelta = resultSize;
            campaignResult.text = ""; nextButton.gameObject.SetActive(false);
            gameplay.Retry(bonus?.Consume(levelId, attemptId, authoredGold) ?? 0);
            if (tutorial != null) tutorial.OnRetry();
        }

        public void ReturnToCampaign()
        {
            if (navigating) return;
            navigating = true;
            CancelBonusRequest();
            CampaignRuntime.ClearSelection();
            SceneManager.LoadScene("M7_CampaignSelection");
        }

        public void NextLevel()
        {
            if (navigating || !resultHandled || gameplay.Session.State != LevelState.Victory) return;
            string nextId = CampaignRuntime.Progression.NextLevelId(levelId);
            if (nextId == null || !CampaignRuntime.TrySelect(nextId)) return;
            navigating = true;
            CancelBonusRequest();
            SceneManager.LoadScene("M7_CampaignBattle");
        }

        private void CreateBonusButton()
        {
            resultPanel = (RectTransform)nextButton.transform.parent;
            resultSize = resultPanel.sizeDelta;
            var root = new GameObject("Rewarded Bonus", typeof(RectTransform), typeof(Image), typeof(Button));
            root.transform.SetParent(resultPanel, false);
            var rect = (RectTransform)root.transform;
            rect.anchorMin = rect.anchorMax = new Vector2(.5f, 0);
            rect.pivot = new Vector2(.5f, 0);
            rect.anchoredPosition = new Vector2(0, 116);
            rect.sizeDelta = new Vector2(660, 110);
            bonusFrame = root.GetComponent<Image>();
            bonusButton = root.GetComponent<Button>();
            bonusButton.targetGraphic = bonusFrame;
            bonusButton.onClick.AddListener(RequestBonus);
#if UNITY_ANDROID && !UNITY_EDITOR && !MEDIEVAL_DEFENSE_LIVE_ADS
            root.AddComponent<RewardedAdDiagnostics>();
#endif
            bonusLabel = new GameObject("Bonus Label", typeof(RectTransform), typeof(Text)).GetComponent<Text>();
            bonusLabel.transform.SetParent(rect, false);
            bonusLabel.rectTransform.anchorMin = Vector2.zero;
            bonusLabel.rectTransform.anchorMax = Vector2.one;
            bonusLabel.rectTransform.offsetMin = new Vector2(8, 4);
            bonusLabel.rectTransform.offsetMax = new Vector2(-8, -4);
            bonusLabel.font = campaignResult.font;
            bonusLabel.fontSize = 32;
            bonusLabel.alignment = TextAnchor.MiddleCenter;
            bonusLabel.color = FunctionalUiStyle.Text;
            bonusLabel.raycastTarget = false;
            root.SetActive(false);
        }

        private void Update()
        {
            if (bonusOffer != null) UpdateBonusButton();
        }

        private string displayedStatus;
        private void UpdateBonusButton()
        {
            bool ready = !navigating && ads.CanShow;
            string status = ready ? "" : ads.Offline ? " · OFFLINE" :
                ads.Loading ? " · LOADING AD..." : " · AD UNAVAILABLE";
            if (displayedStatus == status) return;
            displayedStatus = status;
            bonusButton.interactable = ready;
            bonusFrame.color = ready ? new Color(1f, .86f, .57f) : new Color(.78f, .77f, .74f);
            bonusLabel.color = ready ? new Color(1f, .9f, .65f) : new Color(.82f, .79f, .73f);
            bonusLabel.text = bonusOffer + status + "</size>";
        }

        private void RequestBonus()
        {
            RewardedAdDiagnostics.Trace($"Bonus click. current={levelId}, destination={bonusDestination}, state={ads.State}," +
                $" ready={ads.CanShow}, navigating={navigating}, resultHandled={resultHandled}, pending={requestedAd}");
            if (navigating || bonusDestination == null || !resultHandled || requestedAd) return;
            string source = attemptId;
            string destination = bonusDestination;
            var state = gameplay.Session.State;
            requestedAd = ads.TryShow(earned =>
            {
                requestedAd = false;
                RewardedAdDiagnostics.Trace($"Bonus delivery earned={earned}, destination={destination}");
                if (!earned || this == null || navigating || source != attemptId ||
                    gameplay.Session.State != state || bonusDestination != destination) return;
                var authorization = new BattleBonusAuthorization(destination);
                if (state == LevelState.Defeat) Retry(authorization);
                else if (state == LevelState.Victory &&
                    CampaignRuntime.Progression.NextLevelId(levelId) == destination &&
                    CampaignRuntime.TrySelectBonus(authorization))
                {
                    navigating = true;
                    RewardedAdDiagnostics.Trace($"Bonus Next accepted. Loading {destination}");
                    SceneManager.LoadScene("M7_CampaignBattle");
                }
            });
        }

        private void CancelBonusRequest()
        {
            if (!requestedAd) return;
            requestedAd = false;
            ads.CancelReward();
        }
    }
}

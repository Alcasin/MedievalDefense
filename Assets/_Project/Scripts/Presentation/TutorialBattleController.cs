using MedievalDefense.Application;
using MedievalDefense.Domain;
using UnityEngine;
using UnityEngine.UI;

namespace MedievalDefense.Presentation
{
    // Campaign-only guidance. It observes committed gameplay events and never changes a session.
    public sealed class TutorialBattleController : MonoBehaviour
    {
        private M3GameController gameplay;
        private CampaignDefinition campaign;
        private CampaignLevelDefinition level;
        private LevelSession session;
        private GoldWallet observedWallet;
        private readonly TutorialSequence sequence = new TutorialSequence();
        private bool mainEnabled;
        private bool suppressedForBattle;
        private bool optionalShownThisPreparation;
        private bool optionalShownThisWave;
        private string optionalId;
        private GameObject panel;
        private Text messageLabel;
        private Button dismissButton;
        private GameObject highlight;
        private Transform highlightTarget;

        public string ActiveStepId { get; private set; }
        public string ActiveMessage => messageLabel != null && panel.activeSelf ? messageLabel.text : "";
        public bool IsVisible => panel != null && panel.activeSelf;
        public bool IsMainActive => mainEnabled && !suppressedForBattle;
        public bool HasHighlight => highlight != null && highlight.activeInHierarchy;

        public void Configure(M3GameController controller, CampaignDefinition definition, CampaignLevelDefinition campaignLevel)
        { gameplay = controller; campaign = definition; level = campaignLevel; }

        private void Start()
        {
            if (gameplay == null || gameplay.Session == null || level == null) return;
            session = gameplay.Session;
            bool replay = TutorialPreferences.ConsumeReplayRequest();
            mainEnabled = level.LevelId == "greenlands_01" &&
                (replay || (!TutorialPreferences.MainCompleted && !TutorialPreferences.Skipped &&
                            CampaignRuntime.Progression.TotalStars == 0));
            if (mainEnabled) TutorialPreferences.MarkTipSeen("tower:archer");
            suppressedForBattle = TutorialPreferences.Skipped && !replay;
            session.TowerPurchased += OnTowerPurchased;
            session.TowerUpgraded += OnTowerUpgraded;
            session.StateChanged += OnStateChanged;
            session.Enemies.Removed += OnEnemyRemoved;
            gameplay.TowerChosen += OnTowerChosen;
            gameplay.TowerManaged += OnTowerManaged;
            BindWallet();
            CreatePanel();
            RefreshGuidance();
        }

        private void OnDestroy()
        {
            if (session != null)
            {
                session.TowerPurchased -= OnTowerPurchased;
                session.TowerUpgraded -= OnTowerUpgraded;
                session.StateChanged -= OnStateChanged;
                session.Enemies.Removed -= OnEnemyRemoved;
            }
            if (gameplay != null)
            {
                gameplay.TowerChosen -= OnTowerChosen;
                gameplay.TowerManaged -= OnTowerManaged;
            }
            if (observedWallet != null) observedWallet.Changed -= OnWalletChanged;
            ClearHighlight();
            if (panel != null) Destroy(panel);
        }

        private void BindWallet()
        {
            if (observedWallet == session.Wallet) return;
            if (observedWallet != null) observedWallet.Changed -= OnWalletChanged;
            observedWallet = session.Wallet;
            observedWallet.Changed += OnWalletChanged;
        }

        private void OnTowerChosen(TowerDefinition definition)
        {
            if (definition != null && definition.TowerId == "archer")
            {
                TutorialPreferences.MarkTipSeen("tower:archer");
                Observe(TutorialSignal.ArcherChosen);
            }
        }
        private void OnTowerPurchased(TowerRuntime tower) => Observe(TutorialSignal.TowerPurchased);
        private void OnTowerUpgraded(TowerRuntime tower) => Observe(TutorialSignal.TowerUpgraded);
        private void OnTowerManaged(TowerRuntime tower)
        {
            if (tower != null) Observe(TutorialSignal.TowerManaged);
            else RefreshGuidance();
        }
        private void OnEnemyRemoved(EnemyLease lease, EnemyOutcome outcome)
        {
            if (outcome == EnemyOutcome.Died && session.State == LevelState.Combat)
                Observe(TutorialSignal.EnemyDefeated);
        }
        private void OnWalletChanged(int gold) => RefreshGuidance();

        private void Observe(TutorialSignal signal)
        {
            if (mainEnabled && !suppressedForBattle)
            {
                sequence.Observe(signal);
                RefreshGuidance();
            }
            else if (signal == TutorialSignal.TowerManaged) RefreshGuidance();
        }

        private void OnStateChanged(LevelState state)
        {
            BindWallet();
            if (state == LevelState.Victory || state == LevelState.Defeat)
            {
                if (state == LevelState.Victory && mainEnabled && !suppressedForBattle)
                { TutorialPreferences.CompleteMain(); mainEnabled = false; }
                Hide();
                return;
            }
            if (state == LevelState.Combat)
            {
                if (session.CompletedWaves == 0 && session.CurrentWaveIndex == 0)
                    Observe(TutorialSignal.FirstWaveStarted);
                optionalShownThisWave = optionalShownThisPreparation;
                optionalId = null;
            }
            else if (state == LevelState.Preparation)
            {
                optionalShownThisPreparation = false;
                optionalId = null;
            }
            RefreshGuidance();
        }

        public void OnRetry()
        {
            BindWallet();
            optionalId = null;
            optionalShownThisPreparation = optionalShownThisWave = false;
            if (mainEnabled && !suppressedForBattle) sequence.Reset();
            RefreshGuidance();
        }

        public void Skip()
        {
            TutorialPreferences.SkipAll();
            suppressedForBattle = true;
            mainEnabled = false;
            optionalId = null;
            Hide();
        }

        public void Dismiss()
        {
            if (mainEnabled && sequence.Current != null && sequence.Current.Dismissal == TutorialDismissal.Dismiss)
            {
                sequence.DismissFinal();
                TutorialPreferences.CompleteMain();
                mainEnabled = false;
                optionalShownThisWave = true;
                optionalShownThisPreparation = true;
            }
            optionalId = null;
            Hide();
        }

        private void RefreshGuidance()
        {
            if (panel == null || session == null) return;
            if (suppressedForBattle || session.State == LevelState.Victory || session.State == LevelState.Defeat)
            { Hide(); return; }
            if (mainEnabled)
            {
                var step = sequence.Current;
                if (step == null) { Hide(); return; }
                string message = step.Message;
                string target = step.Highlight;
                if (step.Activation == TutorialActivation.WhenUpgradeAffordable)
                {
                    var tower = gameplay.SelectedTower;
                    if (tower == null) { message = "Tap a placed tower to upgrade it."; target = null; }
                    else if (!CanAffordNextUpgrade(tower)) { Hide(); return; }
                }
                Show(step.Id, message, target, step.Dismissal == TutorialDismissal.Dismiss);
                return;
            }
            if (optionalId == "specialization" && (gameplay.SelectedTower == null || gameplay.SelectedTower.Level != 3))
            { optionalId = null; Hide(); return; }
            if (optionalId != null) return;
            if (gameplay.SelectedTower != null && gameplay.SelectedTower.Level == 3 &&
                !TutorialPreferences.HasSeenTip("specialization"))
            {
                optionalId = "specialization";
                if (session.State == LevelState.Preparation) optionalShownThisPreparation = true;
                else optionalShownThisWave = true;
                TutorialPreferences.MarkTipSeen(optionalId);
                Show(optionalId, "Choose a specialization. Each path gives a different ability.", "upgrade", true);
                return;
            }
            if (session.State == LevelState.Preparation && !optionalShownThisPreparation)
                ShowPreparationTip();
            else if (session.State == LevelState.Combat && !optionalShownThisWave)
                ShowCombatTip();
        }

        private bool CanAffordNextUpgrade(TowerRuntime tower)
        {
            if (tower.Level >= 5 || session.Upgrades == null) return false;
            if (tower.Level == 3)
                return session.Upgrades.TryNext(tower.Stats.Id, 3, "A", out var a) && session.Wallet.CanSpend(a.Cost) ||
                    session.Upgrades.TryNext(tower.Stats.Id, 3, "B", out var b) && session.Wallet.CanSpend(b.Cost);
            return session.Upgrades.TryNext(tower.Stats.Id, tower.Level, tower.Path, out var next) &&
                session.Wallet.CanSpend(next.Cost);
        }

        private void ShowPreparationTip()
        {
            string id = null, message = null, target = null;
            var ordered = CampaignRuntime.Progression.OrderedLevels;
            int index = level.Order - 1;
            if (index >= 0 && index < ordered.Length)
            {
                foreach (var tower in level.AllowedTowers)
                {
                    bool previouslyAvailable = false;
                    if (index > 0)
                        foreach (var prior in ordered[index - 1].AllowedTowers)
                            if (prior.TowerId == tower.TowerId) previouslyAvailable = true;
                    if (previouslyAvailable || TutorialContent.Tower(tower.TowerId) == null ||
                        TutorialPreferences.HasSeenTip("tower:" + tower.TowerId)) continue;
                    id = "tower:" + tower.TowerId; message = TutorialContent.Tower(tower.TowerId);
                    target = "shop:" + tower.TowerId; break;
                }
            }
            if (id == null && session.CurrentWaveIndex < level.Battle.Waves.Length)
                foreach (var group in level.Battle.Waves[session.CurrentWaveIndex].Groups)
                {
                    string enemyId = group.Enemy.EnemyId;
                    if (TutorialContent.Enemy(enemyId) == null || TutorialPreferences.HasSeenTip("enemy:" + enemyId)) continue;
                    id = "enemy:" + enemyId; message = TutorialContent.Enemy(enemyId); break;
                }
            if (id == null && level.Map != null && level.Map.Obstacles.Length > 0 &&
                !TutorialPreferences.HasSeenTip("obstacle"))
            { id = "obstacle"; message = "Obstacles block tower placement. Find a clear area."; }
            if (id == null) { Hide(); return; }
            optionalShownThisPreparation = true;
            optionalId = id;
            TutorialPreferences.MarkTipSeen(id);
            Show(id, message, target, true);
        }

        private void ShowCombatTip()
        {
            foreach (var control in new[] { "pause", "speed", "auto" })
            {
                string id = "control:" + control;
                if (TutorialPreferences.HasSeenTip(id)) continue;
                optionalShownThisWave = true;
                optionalId = id;
                TutorialPreferences.MarkTipSeen(id);
                Show(id, TutorialContent.Control(control), "control:" + control, true);
                return;
            }
            Hide();
        }

        private void Show(string id, string message, string targetId, bool dismissible)
        {
            panel.SetActive(true);
            ActiveStepId = id;
            messageLabel.text = message;
            dismissButton.gameObject.SetActive(dismissible);
            SetHighlight(FindTarget(targetId));
        }

        private Transform FindTarget(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            var safe = panel.transform.parent;
            var controls = safe.Find("M4 Gameplay Controls");
            if (controls == null) return null;
            if (id.StartsWith("shop:"))
            {
                var shop = controls.Find("M6 Tower Shop");
                if (shop == null) return null;
                foreach (var source in shop.GetComponentsInChildren<TowerShopDragSource>(true))
                    if (source.Definition != null && source.Definition.TowerId == id.Substring(5) && source.isActiveAndEnabled)
                        return source.transform;
                return null;
            }
            if (id == "upgrade") return controls.Find("M6 Tower Management/Upgrade A");
            if (id == "start") return controls.Find("START WAVE");
            if (id == "control:pause") return controls.Find("PAUSE");
            if (id == "control:speed") return controls.Find("SPEED 1x");
            if (id == "control:auto") return controls.Find("AUTO OFF");
            return null;
        }

        private void SetHighlight(Transform target)
        {
            if (target == highlightTarget && highlight != null)
            { highlight.SetActive(target != null && target.gameObject.activeInHierarchy); return; }
            ClearHighlight();
            if (target == null || !target.gameObject.activeInHierarchy) return;
            highlightTarget = target;
            highlight = new GameObject("Tutorial Highlight", typeof(RectTransform));
            highlight.transform.SetParent(target, false);
            var rect = highlight.GetComponent<RectTransform>();
            rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            const float width = 4f;
            var color = new Color(1f, .91f, .25f, 1f);
            MakeHighlightEdge("Top", new Vector2(0, 1), Vector2.one, new Vector2(0, -width), Vector2.zero, color);
            MakeHighlightEdge("Bottom", Vector2.zero, new Vector2(1, 0), Vector2.zero, new Vector2(0, width), color);
            MakeHighlightEdge("Left", Vector2.zero, new Vector2(0, 1), Vector2.zero, new Vector2(width, 0), color);
            MakeHighlightEdge("Right", new Vector2(1, 0), Vector2.one, new Vector2(-width, 0), Vector2.zero, color);
        }

        private void MakeHighlightEdge(string name, Vector2 anchorMin, Vector2 anchorMax,
            Vector2 offsetMin, Vector2 offsetMax, Color color)
        {
            var edge = new GameObject(name, typeof(RectTransform), typeof(Image));
            edge.transform.SetParent(highlight.transform, false);
            var rect = edge.GetComponent<RectTransform>();
            rect.anchorMin = anchorMin; rect.anchorMax = anchorMax;
            rect.offsetMin = offsetMin; rect.offsetMax = offsetMax;
            var image = edge.GetComponent<Image>(); image.color = color; image.raycastTarget = false;
        }

        private void ClearHighlight()
        {
            highlightTarget = null;
            if (highlight == null) return;
            highlight.SetActive(false);
            Destroy(highlight);
            highlight = null;
        }

        private void Hide()
        {
            ActiveStepId = null;
            if (panel != null) panel.SetActive(false);
            ClearHighlight();
        }

        private void CreatePanel()
        {
            var canvas = FindFirstObjectByType<Canvas>();
            var safe = canvas.transform.Find("Safe Area");
            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            panel = new GameObject("Tutorial Guidance", typeof(RectTransform), typeof(Image));
            panel.transform.SetParent(safe, false);
            var rect = panel.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(.07f, 1); rect.anchorMax = new Vector2(.93f, 1);
            rect.pivot = new Vector2(.5f, 1); rect.sizeDelta = new Vector2(0, 120);
            rect.anchoredPosition = new Vector2(0, -345);
            var background = panel.GetComponent<Image>();
            background.color = new Color(.09f, .12f, .14f, .95f); background.raycastTarget = false;
            var message = new GameObject("Instruction", typeof(RectTransform), typeof(Text));
            message.transform.SetParent(panel.transform, false);
            var messageRect = message.GetComponent<RectTransform>();
            messageRect.anchorMin = new Vector2(.025f, .08f); messageRect.anchorMax = new Vector2(.82f, .92f);
            messageRect.offsetMin = messageRect.offsetMax = Vector2.zero;
            messageLabel = message.GetComponent<Text>(); messageLabel.font = font; messageLabel.fontSize = 23;
            messageLabel.alignment = TextAnchor.MiddleLeft; messageLabel.color = FunctionalUiStyle.Text;
            messageLabel.horizontalOverflow = HorizontalWrapMode.Wrap; messageLabel.verticalOverflow = VerticalWrapMode.Truncate;
            messageLabel.raycastTarget = false;
            MakeButton("SKIP", .83f, .98f, .54f, .96f, Skip);
            dismissButton = MakeButton("GOT IT", .83f, .98f, .04f, .46f, Dismiss);
            panel.SetActive(false);
        }

        private Button MakeButton(string caption, float left, float right, float bottom, float top,
            UnityEngine.Events.UnityAction action)
        {
            var root = new GameObject(caption, typeof(RectTransform), typeof(Image), typeof(Button));
            root.transform.SetParent(panel.transform, false);
            var rect = root.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(left, bottom); rect.anchorMax = new Vector2(right, top);
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            root.GetComponent<Image>().color = FunctionalUiStyle.Ready;
            var button = root.GetComponent<Button>(); button.onClick.AddListener(action);
            var label = new GameObject("Label", typeof(RectTransform), typeof(Text));
            label.transform.SetParent(root.transform, false);
            var labelRect = label.GetComponent<RectTransform>(); labelRect.anchorMin = Vector2.zero;
            labelRect.anchorMax = Vector2.one; labelRect.offsetMin = labelRect.offsetMax = Vector2.zero;
            var text = label.GetComponent<Text>(); text.font = messageLabel.font; text.fontSize = 19;
            text.alignment = TextAnchor.MiddleCenter; text.color = FunctionalUiStyle.Text;
            text.text = caption; text.raycastTarget = false;
            return button;
        }
    }
}

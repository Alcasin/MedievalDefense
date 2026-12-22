using System;
using System.Collections.Generic;
using MedievalDefense.Application;
using MedievalDefense.Domain;
using UnityEngine;
using UnityEngine.UI;

namespace MedievalDefense.Presentation
{
    public enum TowerPanelMode { Shop, Management }

    public sealed partial class M3GameController : MonoBehaviour, IPlacementInputController
    {
        [SerializeField] private LevelDefinition level;
        [SerializeField] private EnemyDefinition goblin;
        [SerializeField] private TowerDefinition archer;
        [SerializeField] private TowerDefinition cannon;
        [SerializeField] private TowerDefinition[] extraTowers;
        [SerializeField] private Image[] extraShopImages;
        [SerializeField] private RouteAuthoring routeA;
        [SerializeField] private RouteAuthoring routeB;
        [SerializeField] private Camera worldCamera;
        [SerializeField] private Sprite squareSprite;
        [SerializeField] private Transform enemyContainer;
        [SerializeField] private Transform towerContainer;
        [SerializeField] private Transform projectileContainer;
        [SerializeField] private Text statusText;
        [SerializeField] private RectTransform bossHudArea;
        [SerializeField] private Text detailsText;
        [SerializeField] private Text wavePreviewText;
        [SerializeField] private Text resultText;
        [SerializeField] private GameObject resultPanel;
        [SerializeField] private Image archerShopImage;
        [SerializeField] private Image cannonShopImage;
        [SerializeField] private Button sellButton;
        [SerializeField] private Button startButton;
        [SerializeField] private Button pauseButton;
        [SerializeField] private Button speedButton;
        [SerializeField] private Button autoButton;
        [SerializeField] private Button previewButton;
        [SerializeField] private Button upgradeButtonA;
        [SerializeField] private Button upgradeButtonB;
        [SerializeField] private Text upgradeLabelA;
        [SerializeField] private Text upgradeLabelB;
        [SerializeField] private RectTransform shopPanel;
        [SerializeField] private RectTransform managementPanel;
        [SerializeField] private Text managementDetailsText;
        [SerializeField] private Button closeManagementButton;
        [SerializeField] private Rect buildableBounds = new Rect(-2.55f, -3.35f, 5.1f, 7f);
        [SerializeField] private Rect staticObstacle = new Rect(1.25f, 1.05f, 0.5f, 0.55f);
        [SerializeField] private float roadHalfWidth = 0.25f;

        private Material circleMaterial;
        private Material clippedRangeMaterial;
        private static readonly int clipRectProperty = Shader.PropertyToID("_ClipRect");
        private readonly Dictionary<int, GameObject> enemyViews = new Dictionary<int, GameObject>();
        private readonly Dictionary<int, float> enemyHealth = new Dictionary<int, float>();
        private readonly Dictionary<string, Stack<GameObject>> enemyViewPools = new Dictionary<string, Stack<GameObject>>();
        private readonly Dictionary<int, string> enemyViewTypes = new Dictionary<int, string>();
        private readonly Dictionary<string, EnemyDefinition> enemyDefinitions = new Dictionary<string, EnemyDefinition>();
        private Image bossHealthFill;
        private GameObject bossHealthRoot;
        private Text bossHealthLabel;
        private readonly Dictionary<int, GameObject> towerViews = new Dictionary<int, GameObject>();
        private readonly Dictionary<int, GameObject> projectileViews = new Dictionary<int, GameObject>();
        private readonly Stack<GameObject> freeProjectileViews = new Stack<GameObject>();
        private readonly Stack<GameObject> freeImpactViews = new Stack<GameObject>();
        private readonly Dictionary<int, BeamVisual[]> beamViews = new Dictionary<int, BeamVisual[]>();
        private readonly List<EnemyLease> beamTargets = new List<EnemyLease>();
        private readonly List<int> beamStages = new List<int>();
        private readonly List<TimedVisual> timedVisuals = new List<TimedVisual>();
        private struct BeamVisual { public LineRenderer Outer; public LineRenderer Inner; }
        private struct TimedVisual
        {
            public GameObject View;
            public SpriteRenderer Sprite;
            public LineRenderer Line;
            public double Start;
            public double Expiration;
            public float Opacity;
        }
        private LevelSession session;
        private MapDefinition campaignMap;
        private TowerDefinition pendingTower;
        private GameObject preview;
        private SpriteRenderer previewRenderer;
        private LineRenderer previewFootprint;
        private LineRenderer previewRange;
        private bool previewHasPosition;
        private Vector2 proposedPosition;
        private TowerRuntime selectedTower;
        private LineRenderer selectedRange;
        private int activePointer = int.MinValue;
        private bool previewExpanded = true;
        private string message;
        private string[] waveSummaries;
        private Text autoLabel;
        private Text speedLabel;
        private Text pauseLabel;
        private Text previewLabel;
        private UpgradeSpec shownUpgradeA, shownUpgradeB;
        private float lastUpgradeTime = -100;
        private TowerPanelMode panelMode = TowerPanelMode.Shop;

        public LevelSession Session => session;
        public TowerDefinition Archer => archer;
        public TowerDefinition Cannon => cannon;
        public TowerDefinition PendingTower => pendingTower;
        public bool HasPreview => previewHasPosition;
        public Vector2 ProposedPosition => proposedPosition;
        public TowerRuntime SelectedTower => selectedTower;
        public TowerPanelMode PanelMode => panelMode;
        public event Action<TowerDefinition> TowerChosen;
        public event Action<TowerRuntime> TowerManaged;
        public event Action Retrying;
        public LevelDefinition ActiveLevel => level;
        public MapDefinition ActiveMap => campaignMap;
        public Sprite SquareSprite => squareSprite;

        private int initialBonusGold;

        public void ConfigureLevel(LevelDefinition definition) => ConfigureLevel(definition, 0);

        internal void ConfigureLevel(LevelDefinition definition, int startingBonusGold)
        {
            if (session != null) throw new InvalidOperationException("Battle has already started.");
            level = definition ?? throw new ArgumentNullException(nameof(definition));
            initialBonusGold = startingBonusGold;
        }

        public void ConfigureMap(MapDefinition definition)
        {
            if (session != null) throw new InvalidOperationException("Battle has already started.");
            campaignMap = definition ?? throw new ArgumentNullException(nameof(definition));
        }

        private void Awake()
        {
            if (level == null || goblin == null || archer == null || cannon == null || routeA == null || routeB == null ||
                worldCamera == null || squareSprite == null || enemyContainer == null || towerContainer == null ||
                projectileContainer == null || statusText == null || detailsText == null || wavePreviewText == null ||
                resultText == null || resultPanel == null || archerShopImage == null || cannonShopImage == null ||
                sellButton == null || startButton == null || pauseButton == null ||
                speedButton == null || autoButton == null || previewButton == null)
                throw new InvalidOperationException("M3 scene references are incomplete.");
            Route a, b;
            if (campaignMap == null) { a = routeA.BuildRoute(); b = routeB.BuildRoute(); }
            else { campaignMap.Validate(level); campaignMap.BuildRoutes(out a, out b); }
            var plan = level.ToPlan(a, b);
            waveSummaries = BuildWaveSummaries();
            foreach (var waveDefinition in level.Waves)
                foreach (var group in waveDefinition.Groups)
                    enemyDefinitions[group.Enemy.EnemyId] = group.Enemy;
            CreateBossHealthBar();
            var placement = campaignMap == null
                ? new PlacementValidator(buildableBounds, new[] { a, b }, roadHalfWidth,
                    new[] { new PlacementCircle(a.Start, 0.4f), new PlacementCircle(b.Start, 0.4f) },
                    new PlacementCircle(a.End, 0.55f), new[] { staticObstacle })
                : campaignMap.CreatePlacement();
            session = new LevelSession(plan, a, b, placement, startingBonusGold: initialBonusGold);
            initialBonusGold = 0;
            if (shopPanel != null)
                foreach (var tile in shopPanel.GetComponentsInChildren<TowerShopDragSource>(true))
                {
                    tile.gameObject.SetActive(tile.Definition != null);
                    tile.enabled = tile.Definition != null && session.IsTowerAvailable(tile.Definition.TowerId);
                }
            ApplyFunctionalLayout();
            session.Enemies.Spawned += OnEnemySpawned;
            session.Enemies.Removed += OnEnemyRemoved;
            session.Combat.TowerPlaced += OnTowerPlaced;
            session.Combat.TowerRemoved += OnTowerRemoved;
            session.Combat.ProjectileLaunched += OnProjectileLaunched;
            session.Combat.ProjectileRemoved += OnProjectileRemoved;
            session.Combat.AreaTriggered += OnAreaTriggered;
            session.Combat.ChainJumped += OnChainJumped;
            session.StateChanged += OnStateChanged;
            if (campaignMap != null)
            {
                InitializeFeedback();
                safeArea = (RectTransform)statusText.GetComponentInParent<SafeAreaFitter>().transform;
                controlsArea = (RectTransform)shopPanel.parent;
                referenceSize = worldCamera.orthographicSize;
                FitBattlefield();
            }
            autoLabel = autoButton.GetComponentInChildren<Text>();
            speedLabel = speedButton.GetComponentInChildren<Text>();
            pauseLabel = pauseButton.GetComponentInChildren<Text>();
            previewLabel = previewButton.GetComponentInChildren<Text>();
            resultPanel.SetActive(false);
            Refresh();
        }

        private RectTransform safeArea, controlsArea;
        private float referenceSize;
        private float tutorialTopInset;

        internal void SetTutorialTopInset(float pixels) => tutorialTopInset = pixels;

        internal bool TryGetTowerTopOnScreen(TowerRuntime tower, out Vector2 point)
        {
            point = default;
            if (!towerViews.TryGetValue(tower.RuntimeId, out var view)) return false;
            var bounds = view.GetComponent<SpriteRenderer>().bounds;
            point = worldCamera.WorldToScreenPoint(new Vector3(bounds.center.x, bounds.max.y, bounds.center.z));
            return true;
        }

        private (float aspect, float scale, Vector2 min, Vector2 max) lastFrame;

        // Reserve the existing HUD and control bands even while a result hides the controls.
        // Use the same fitted camera for world rendering, rewards and pointer unprojection.
        private void FitBattlefield()
        {
            if (campaignMap == null || worldCamera.pixelHeight <= 0) return;
            float aspect = worldCamera.aspect;
            float scale = statusText.canvas.scaleFactor / worldCamera.pixelHeight;
            var min = safeArea.anchorMin;
            var max = safeArea.anchorMax;
            min.y += controlsArea.sizeDelta.y * scale;
            float bossInset = bossHudArea.sizeDelta.y - bossHudArea.anchoredPosition.y;
            max.y -= Mathf.Max(bossInset, tutorialTopInset) * scale;
            if (lastFrame == (aspect, scale, min, max)) return;
            lastFrame = (aspect, scale, min, max);
            // Landscape editor windows have no portrait control layout.
            if (aspect >= 1f)
            {
                worldCamera.orthographicSize = referenceSize;
                worldCamera.transform.position = new Vector3(0, 0, worldCamera.transform.position.z);
                return;
            }
            if (max.x <= min.x || max.y <= min.y) return;
            var field = campaignMap.Battlefield;
            float halfHeight = Mathf.Max(referenceSize, Mathf.Max(
                (field.width * .5f + .12f) / ((max.x - min.x) * aspect),
                (field.height * .5f + .04f) / (max.y - min.y)));
            worldCamera.orthographicSize = halfHeight;
            // Move only as far as required to fit the field inside the safe viewport.
            float x = Mathf.Clamp(0, field.xMax + .12f - (2 * max.x - 1) * halfHeight * aspect,
                field.xMin - .12f - (2 * min.x - 1) * halfHeight * aspect);
            float y = Mathf.Clamp(0, field.yMax + .04f - (2 * max.y - 1) * halfHeight,
                field.yMin - .04f - (2 * min.y - 1) * halfHeight);
            worldCamera.transform.position = new Vector3(x, y, worldCamera.transform.position.z);
        }

        private void Update()
        {
            SimulateFrame(Time.unscaledDeltaTime);
        }

        public int SimulateFrame(float unscaledDeltaTime)
        {
            FitBattlefield();
            int ticks = session.AdvanceFrame(unscaledDeltaTime);
            if (campaignMap != null) AnimateFeedback(unscaledDeltaTime);
            SyncViews(ticks); Refresh(); return ticks;
        }

        private void SyncViews(int ticks)
        {
            foreach (var lease in session.Enemies.Active)
            {
                if (!enemyViews.TryGetValue(lease.Enemy.RuntimeId, out var view)) continue;
                var motion = view.GetComponent<GoblinVisualMotion>();
                if (motion != null && motion.IsInitialized)
                    motion.Render(lease, ticks, session.Clock.Accumulator, session.State);
                else view.transform.position = lease.Enemy.Position;
                var renderer = view.GetComponent<SpriteRenderer>();
                float previous = enemyHealth[lease.Enemy.RuntimeId];
                var baseColor = EnemyCombatVisualCatalog.Enemy(lease.Enemy.EnemyId) != null ?
                    Color.white : EnemyVisualDefinition(lease.Enemy.EnemyId).PlaceholderPrefab.GetComponent<SpriteRenderer>().color;
                if (lease.Enemy.IsBoss)
                    baseColor = lease.Enemy.Phase == BossPhase.Berserk ?
                        Color.Lerp(baseColor, new Color(1f, .35f, .24f), .2f) :
                        lease.Enemy.Phase == BossPhase.Enraged ?
                        Color.Lerp(baseColor, new Color(1f, .7f, .3f), .13f) : baseColor;
                Color statusColor = baseColor;
                float statusWeight = 0f;
                if (lease.Enemy.IsFrozen) { statusColor = new Color(.55f, .9f, 1f); statusWeight = .22f; }
                else if (campaignMap == null && lease.Enemy.Health < previous) { statusColor = new Color(1f, .45f, .38f); statusWeight = .23f; }
                else if (lease.Enemy.EffectivePhysicalArmor < lease.Enemy.PhysicalArmor)
                { statusColor = new Color(1f, .7f, .4f); statusWeight = .14f; }
                else if (lease.Enemy.StrongestSlow > 0) { statusColor = new Color(.6f, .85f, 1f); statusWeight = .13f; }
                else if (lease.Enemy.Health > previous || lease.Enemy.IsRegenerating)
                { statusColor = new Color(.55f, 1f, .6f); statusWeight = .13f; }
                else if (lease.Enemy.Haste > 0) { statusColor = new Color(1f, .96f, .55f); statusWeight = .1f; }
                renderer.color = Color.Lerp(baseColor, statusColor, statusWeight);
                if (campaignMap != null) TintEnemy(lease, renderer);
                UpdateEnemyCues(view, lease, lease.Enemy.Health > previous);
                enemyHealth[lease.Enemy.RuntimeId] = lease.Enemy.Health;
            }
            UpdateBossHealthBar();
            foreach (var lease in session.Combat.Projectiles)
                if (projectileViews.TryGetValue(lease.Projectile.RuntimeId, out var view))
                {
                    view.transform.position = lease.Projectile.Position;
                    string projectileTower = lease.Projectile.Source.Stats.Id;
                    if (projectileTower == "archer" || projectileTower == "ballista")
                    {
                        var direction = lease.Projectile.Position - lease.Projectile.PreviousPosition;
                        if (direction.sqrMagnitude <= .000001f && lease.Projectile.Target.IsCurrent)
                            direction = lease.Projectile.Target.Enemy.Position - lease.Projectile.Position;
                        if (direction.sqrMagnitude > .000001f) view.transform.right = direction;
                    }
                }
            foreach (var tower in session.Combat.Towers)
            {
                if (!beamViews.TryGetValue(tower.RuntimeId, out var visuals)) continue;
                int count = (session.State == LevelState.Combat || session.State == LevelState.TacticalPause) ?
                    session.Combat.GetBeamTargets(tower, beamTargets, beamStages) : 0;
                if (towerMotion.TryGetValue(tower.RuntimeId, out var motion))
                {
                    motion.BeamStage = count > 0 ? beamStages[0] : 0;
                    Pose(motion);
                }
                for (int slot = 0; slot < visuals.Length; slot++)
                {
                    var beam = visuals[slot]; bool active = slot < count;
                    beam.Outer.gameObject.SetActive(active); beam.Inner.gameObject.SetActive(active);
                    if (!active) continue;
                    int stage = beamStages[slot]; var target = beamTargets[slot];
                    beam.Outer.SetPosition(0, tower.Position); beam.Outer.SetPosition(1, target.Enemy.Position);
                    beam.Inner.SetPosition(0, tower.Position); beam.Inner.SetPosition(1, target.Enemy.Position);
                    beam.Outer.widthMultiplier = stage == 3 ? 0.22f : stage == 2 ? 0.15f : 0.1f;
                    beam.Inner.widthMultiplier = stage == 3 ? 0.1f : stage == 2 ? 0.07f : 0.045f;
                    beam.Outer.startColor = beam.Outer.endColor = stage == 3 ? new Color(1f, .68f, .2f, .4f) :
                        stage == 2 ? new Color(1f, .42f, .09f, .36f) : new Color(1f, .27f, .09f, .32f);
                    beam.Inner.startColor = beam.Inner.endColor = stage == 3 ? new Color(1f, .96f, .65f, .95f) :
                        stage == 2 ? new Color(1f, .83f, .4f, .92f) : new Color(1f, .69f, .27f, .88f);
                }
            }
            for (int i = timedVisuals.Count - 1; i >= 0; i--)
            {
                var visual = timedVisuals[i];
                if (session.Clock.SimulationTime >= visual.Expiration)
                {
                    RetireTimedVisual(visual);
                    timedVisuals.RemoveAt(i);
                    continue;
                }
                float remaining = Mathf.Clamp01((float)((visual.Expiration - session.Clock.SimulationTime) /
                    (visual.Expiration - visual.Start)));
                if (visual.Sprite != null)
                {
                    var color = visual.Sprite.color; color.a = visual.Opacity * remaining;
                    visual.Sprite.color = color;
                }
                else if (visual.Line != null)
                {
                    var color = visual.Line.startColor; color.a = visual.Opacity * remaining;
                    visual.Line.startColor = visual.Line.endColor = color;
                }
            }
        }

        public bool TryBeginPointer(int pointerId)
        {
            if (activePointer != int.MinValue && activePointer != pointerId) return false;
            activePointer = pointerId; return true;
        }
        public bool IsPointerActive(int pointerId) => activePointer == pointerId;
        public void EndPointer(int pointerId)
        {
            if (activePointer != pointerId) return;
            activePointer = int.MinValue;
            ClearGesturePreview();
        }

        public void ReleasePointer(int pointerId, Vector2 screenPosition, bool overBattlefield)
        {
            if (activePointer != pointerId) return;
            activePointer = int.MinValue;
            if (overBattlefield && pendingTower != null && session.CanManageTowers)
            {
                ProposeAtScreen(screenPosition);
                ConfirmPlacement();
            }
            if (pendingTower != null) ClearGesturePreview();
        }

        public void BattlefieldPointer(Vector2 screenPosition)
        {
            if (pendingTower != null) ProposeAtScreen(screenPosition);
            else SelectAtScreen(screenPosition);
        }

        public void ChooseTower(TowerDefinition definition)
        {
            if (definition == null || !session.CanManageTowers || !session.IsTowerAvailable(definition.TowerId)) return;
            CancelPlacement();
            ClearSelection();
            pendingTower = definition;
            message = null;
            Refresh();
            TowerChosen?.Invoke(definition);
        }

        public void ProposeAtScreen(Vector2 screenPosition)
        {
            FitBattlefield();
            var world = worldCamera.ScreenToWorldPoint(new Vector3(screenPosition.x, screenPosition.y,
                -worldCamera.transform.position.z));
            ProposeAtWorld(world);
        }

        public void ProposeAtWorld(Vector2 position)
        {
            if (pendingTower == null || !session.CanManageTowers) return;
            if (preview == null) CreatePreview();
            proposedPosition = position;
            previewHasPosition = true;
            preview.transform.position = position;
            bool valid = session.Combat.CheckPlacement(pendingTower.ToStats(), position) == PlacementFailure.None &&
                session.Wallet.CanSpend(pendingTower.ToStats().PurchasePrice);
            var color = valid ? new Color(0.3f, 1f, 0.45f, 0.58f) : new Color(1f, 0.25f, 0.25f, 0.58f);
            previewRenderer.color = color;
            previewFootprint.startColor = previewFootprint.endColor = color;
            previewRange.startColor = previewRange.endColor = color;
            Refresh();
        }

        public bool ConfirmPlacement()
        {
            if (pendingTower == null || !previewHasPosition) return false;
            if (!session.TryPurchase(pendingTower.TowerId, proposedPosition, out _, out var failure))
            {
                GameAudio.Instance?.Play(AudioCue.Invalid);
                message = failure == PurchaseFailure.Unaffordable ? "Insufficient gold" :
                    failure == PurchaseFailure.InvalidPlacement ? FunctionalUiStyle.Placement(
                        session.Combat.CheckPlacement(pendingTower.ToStats(), proposedPosition)) : failure.ToString();
                Refresh();
                return false;
            }
            CancelPlacement();
            message = null;
            Refresh();
            return true;
        }
        public void CancelPlacement()
        {
            activePointer = int.MinValue;
            pendingTower = null; previewHasPosition = false;
            if (preview != null) { preview.SetActive(false); Destroy(preview); }
            preview = null; previewRenderer = null; previewFootprint = null; previewRange = null;
            Refresh();
        }

        public void ClearGesturePreview()
        {
            previewHasPosition = false;
            if (preview != null) { preview.SetActive(false); Destroy(preview); }
            preview = null; previewRenderer = null; previewFootprint = null; previewRange = null;
            Refresh();
        }

        public void SelectAtScreen(Vector2 screenPosition)
        {
            FitBattlefield();
            var world = worldCamera.ScreenToWorldPoint(new Vector3(screenPosition.x, screenPosition.y,
                -worldCamera.transform.position.z));
            SelectTowerAt(world);
        }

        public void SelectTowerAt(Vector2 position)
        {
            if (!session.CanManageTowers || pendingTower != null) return;
            TowerRuntime found = null;
            float best = float.PositiveInfinity;
            foreach (var tower in session.Combat.Towers)
            {
                float distance = (tower.Position - position).sqrMagnitude;
                float radius = tower.Stats.FootprintRadius + 0.12f;
                if (distance <= radius * radius && distance < best) { found = tower; best = distance; }
            }
            bool changed = selectedTower != found;
            if (changed)
            {
                if (selectedRange != null) { selectedRange.gameObject.SetActive(false); Destroy(selectedRange.gameObject); }
                selectedRange = null;
            }
            selectedTower = found;
            if (found != null && selectedRange == null)
            {
                selectedRange = Circle("Selected Range", towerContainer, found.Position, found.Stats.Range,
                    new Color(1f, 0.95f, 0.35f, 0.85f));
                ClipRange(selectedRange);
            }
            SetPanelMode(found != null ? TowerPanelMode.Management : TowerPanelMode.Shop);
            Refresh();
            if (found != null || changed) TowerManaged?.Invoke(found);
        }

        public void CloseTowerManagement()
        {
            activePointer = int.MinValue;
            ClearSelection();
            Refresh();
        }

        public bool SellSelectedTower()
        {
            if (selectedTower == null || !session.TrySell(selectedTower, out _)) return false;
            GameAudio.Instance?.Play(AudioCue.Sell);
            ClearSelection(); Refresh(); return true;
        }
        public void SellSelectedTowerButton() => SellSelectedTower();

        public bool UpgradeSelected(string upgradeId, int expectedLevel, string expectedPath)
        {
            if (selectedTower == null) return false;
            if (!session.TryUpgrade(selectedTower, expectedLevel, expectedPath,
                upgradeId, out var failure))
            { message = failure.ToString(); Refresh(); return false; }
            if (selectedRange != null) { selectedRange.gameObject.SetActive(false); Destroy(selectedRange.gameObject); }
            selectedRange = Circle("Selected Range", towerContainer, selectedTower.Position, selectedTower.Stats.Range,
                new Color(1f, 0.95f, 0.35f, 0.85f));
            ClipRange(selectedRange);
            message = null; Refresh(); return true;
        }
        public void UpgradeButtonA()
        {
            if (shownUpgradeA == null || Time.unscaledTime - lastUpgradeTime < 0.2f) return;
            int level = selectedTower.Level; string path = selectedTower.Path; string id = shownUpgradeA.Id;
            lastUpgradeTime = Time.unscaledTime;
            UpgradeSelected(id, level, path);
        }
        public void UpgradeButtonB()
        {
            if (shownUpgradeB == null || Time.unscaledTime - lastUpgradeTime < 0.2f) return;
            int level = selectedTower.Level; string path = selectedTower.Path; string id = shownUpgradeB.Id;
            lastUpgradeTime = Time.unscaledTime;
            UpgradeSelected(id, level, path);
        }

        public void StartWaveButton() { session.StartWave(); Refresh(); }
        public void ToggleAutoStart() { session.SetAutoStart(!session.AutoStart); Refresh(); }
        public void CycleSpeed() { session.SetSpeed(session.Clock.Speed % 3 + 1); Refresh(); }
        public void TogglePause()
        {
            if (session.State == LevelState.Combat) session.Pause();
            else if (session.State == LevelState.TacticalPause) session.Resume();
            Refresh();
        }
        public void ToggleWavePreview() { previewExpanded = !previewExpanded; Refresh(); }

        public void Retry() => Retry(0);

        internal void Retry(int startingBonusGold)
        {
            Retrying?.Invoke();
            activePointer = int.MinValue;
            CancelPlacement(); ClearSelection();
            session.Retry(startingBonusGold);
            if (campaignMap != null) ResetFeedback();
            lastUpgradeTime = -100f;
            ClearTimedVisuals();
            UpdateBossHealthBar();
            previewExpanded = true; message = null;
            resultPanel.SetActive(false);
            Refresh();
        }

        private void OnStateChanged(LevelState state)
        {
            if (campaignMap != null) FeedbackState(state);
            if (state == LevelState.WaveComplete || state == LevelState.Preparation ||
                state == LevelState.Victory || state == LevelState.Defeat)
                ClearTimedVisuals();
            if (state == LevelState.Victory || state == LevelState.Defeat)
            {
                CancelPlacement(); ClearSelection();
                foreach (var visuals in beamViews.Values)
                    foreach (var beam in visuals)
                    { beam.Outer.gameObject.SetActive(false); beam.Inner.gameObject.SetActive(false); }
                resultPanel.SetActive(true);
            }
            UpdateBossHealthBar();
            Refresh();
        }

        private void ClearSelection()
        {
            bool hadSelection = selectedTower != null;
            selectedTower = null;
            if (selectedRange != null) { selectedRange.gameObject.SetActive(false); Destroy(selectedRange.gameObject); }
            selectedRange = null;
            SetPanelMode(TowerPanelMode.Shop);
            if (hadSelection) TowerManaged?.Invoke(null);
        }

        private void SetPanelMode(TowerPanelMode mode)
        {
            if (mode != panelMode && campaignMap != null) BeginPanelFade(mode);
            panelMode = mode;
            if (shopPanel == null || managementPanel == null) return;
            bool enabled = session != null && session.CanManageTowers;
            bool showShop = enabled && mode == TowerPanelMode.Shop;
            bool showManagement = enabled && mode == TowerPanelMode.Management;
            if (shopPanel.gameObject.activeSelf != showShop) shopPanel.gameObject.SetActive(showShop);
            if (managementPanel.gameObject.activeSelf != showManagement) managementPanel.gameObject.SetActive(showManagement);
        }

        private void CreatePreview()
        {
            preview = Instantiate(pendingTower.PlaceholderPrefab, towerContainer);
            preview.name = "Placement Preview";
            previewRenderer = preview.GetComponent<SpriteRenderer>();
            if (campaignMap != null && TowerVisualCatalog.Resolve(pendingTower.TowerId, 1, "") != null)
            {
                TowerVisualCatalog.Apply(preview, pendingTower.TowerId, 1, "", true);
            }
            previewFootprint = Circle("Footprint", preview.transform, Vector2.zero,
                pendingTower.ToStats().FootprintRadius, Color.green, true);
            previewRange = Circle("Attack Range", preview.transform, Vector2.zero,
                pendingTower.ToStats().Range, Color.green, true);
            ClipRange(previewRange);
        }

        private void ClipRange(LineRenderer line)
        {
            if (line == null) return;
            if (clippedRangeMaterial == null)
            {
                var shader = Resources.Load<Shader>("BattlefieldClippedRange");
                if (shader == null) return;
                clippedRangeMaterial = new Material(shader);
            }
            line.sharedMaterial = clippedRangeMaterial;
            var bounds = campaignMap != null ? campaignMap.Battlefield : buildableBounds;
            var properties = new MaterialPropertyBlock();
            properties.SetVector(clipRectProperty,
                new Vector4(bounds.xMin, bounds.yMin, bounds.xMax, bounds.yMax));
            line.SetPropertyBlock(properties);
        }

        private LineRenderer Circle(string name, Transform parent, Vector2 position, float radius, Color color, bool local = false)
        {
            var obj = new GameObject(name, typeof(LineRenderer));
            obj.transform.SetParent(parent, false);
            obj.transform.position = local ? parent.position : new Vector3(position.x, position.y, 0);
            if (local) obj.transform.localScale = new Vector3(1f / parent.lossyScale.x, 1f / parent.lossyScale.y, 1);
            var line = obj.GetComponent<LineRenderer>();
            DrawCircle(line, radius, color);
            return line;
        }

        private void DrawCircle(LineRenderer line, float radius, Color color)
        {
            line.useWorldSpace = false; line.loop = true; line.positionCount = 48;
            line.widthMultiplier = 0.035f; line.startColor = line.endColor = color;
            if (circleMaterial == null) circleMaterial = new Material(Shader.Find("Sprites/Default"));
            line.sharedMaterial = circleMaterial; line.sortingOrder = 12;
            for (int i = 0; i < line.positionCount; i++)
            {
                float angle = i * Mathf.PI * 2 / line.positionCount;
                line.SetPosition(i, new Vector3(Mathf.Cos(angle) * radius, Mathf.Sin(angle) * radius, 0));
            }
        }

        private void OnEnemySpawned(EnemyLease lease)
        {
            string id = lease.Enemy.EnemyId;
            if (!enemyViewPools.TryGetValue(id, out var pool))
            { pool = new Stack<GameObject>(); enemyViewPools.Add(id, pool); }
            var definition = EnemyVisualDefinition(id);
            var view = pool.Count > 0 ? pool.Pop() : Instantiate(definition.PlaceholderPrefab, enemyContainer);
            view.transform.position = lease.Enemy.Position;
            var spriteRenderer = view.GetComponent<SpriteRenderer>();
            var art = EnemyCombatVisualCatalog.Enemy(id);
            if (art != null)
            {
                spriteRenderer.sprite = art;
                spriteRenderer.sortingOrder = 11;
                M11PrototypeArt.FitWidth(view.transform, art, Mathf.Max(.4f, lease.Enemy.CollisionRadius * 1.9f));
                EnemyCombatVisualCatalog.HideLegacyPlaceholderDetails(view.transform);
                var motion = view.GetComponent<GoblinVisualMotion>();
                if (motion == null) motion = view.AddComponent<GoblinVisualMotion>();
                motion.Initialize(lease, spriteRenderer);
            }
            spriteRenderer.color = art != null ?
                Color.white : definition.PlaceholderPrefab.GetComponent<SpriteRenderer>().color;
            if (lease.Enemy.IsSupport && view.transform.Find("Support Aura") == null)
                Circle("Support Aura", view.transform, Vector2.zero, lease.Enemy.AuraRadius,
                    new Color(0.45f, 0.9f, 0.55f, 0.48f), true);
            view.SetActive(true);
            enemyViews.Add(lease.Enemy.RuntimeId, view);
            enemyViewTypes.Add(lease.Enemy.RuntimeId, id);
            enemyHealth.Add(lease.Enemy.RuntimeId, lease.Enemy.Health);
            if (campaignMap != null && lease.Enemy.IsBoss) BossEntrance();
            EnsureEnemyCues(view, lease);
            UpdateEnemyCues(view, lease);
        }
        private void OnEnemyRemoved(EnemyLease lease, EnemyOutcome outcome)
        {
            if (!enemyViews.Remove(lease.Enemy.RuntimeId, out var view)) return;
            enemyHealth.Remove(lease.Enemy.RuntimeId);
            if (campaignMap != null) RetireEnemy(lease, outcome, view);
            string id = enemyViewTypes[lease.Enemy.RuntimeId]; enemyViewTypes.Remove(lease.Enemy.RuntimeId);
            var motion = view.GetComponent<GoblinVisualMotion>();
            if (motion != null) motion.Release();
            var cues = view.GetComponent<EnemyVisualCues>();
            if (cues != null) cues.Clear();
            view.SetActive(false); enemyViewPools[id].Push(view);
            UpdateBossHealthBar();
        }

        private EnemyDefinition EnemyVisualDefinition(string id)
            => enemyDefinitions.TryGetValue(id, out var definition) ? definition : goblin;

        private void EnsureEnemyCues(GameObject view, EnemyLease lease)
        {
            var cues = view.GetComponent<EnemyVisualCues>();
            if (cues == null) cues = view.AddComponent<EnemyVisualCues>();
            cues.Initialize(lease.Enemy, squareSprite);
        }

        private static void UpdateEnemyCues(GameObject view, EnemyLease lease, bool healed = false)
        {
            var cues = view.GetComponent<EnemyVisualCues>();
            if (cues != null) cues.Render(lease.Enemy, healed);
        }

        private void CreateBossHealthBar()
        {
            bossHealthRoot = new GameObject("Boss Health Bar", typeof(RectTransform), typeof(Image));
            bossHealthRoot.transform.SetParent(bossHudArea != null ? bossHudArea : statusText.transform.parent.parent, false);
            var rect = bossHealthRoot.GetComponent<RectTransform>();
            if (bossHudArea != null)
            {
                rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one;
                rect.offsetMin = rect.offsetMax = Vector2.zero;
            }
            else
            {
                rect.anchorMin = new Vector2(0.08f, 1); rect.anchorMax = new Vector2(0.92f, 1);
                rect.pivot = new Vector2(0.5f, 1);
                rect.anchoredPosition = new Vector2(0, -296); rect.sizeDelta = new Vector2(0, 30);
            }
            var background = bossHealthRoot.GetComponent<Image>();
            background.color = new Color(0.16f, 0.1f, 0.1f, 0.9f);
            background.raycastTarget = false;
            var fill = new GameObject("Fill", typeof(RectTransform), typeof(Image));
            fill.transform.SetParent(bossHealthRoot.transform, false);
            bossHealthFill = fill.GetComponent<Image>(); bossHealthFill.color = new Color(0.85f, 0.26f, 0.13f);
            bossHealthFill.raycastTarget = false;
            var fillRect = fill.GetComponent<RectTransform>();
            fillRect.anchorMin = Vector2.zero; fillRect.anchorMax = Vector2.one;
            fillRect.offsetMin = fillRect.offsetMax = Vector2.zero;
            var label = new GameObject("Label", typeof(RectTransform), typeof(Text));
            label.transform.SetParent(bossHealthRoot.transform, false);
            bossHealthLabel = label.GetComponent<Text>();
            bossHealthLabel.font = statusText.font; bossHealthLabel.fontSize = 18;
            bossHealthLabel.alignment = TextAnchor.MiddleCenter; bossHealthLabel.color = Color.white;
            var labelRect = label.GetComponent<RectTransform>();
            labelRect.anchorMin = Vector2.zero; labelRect.anchorMax = Vector2.one;
            labelRect.offsetMin = labelRect.offsetMax = Vector2.zero;
            bossHealthRoot.SetActive(false);
        }

        private void UpdateBossHealthBar()
        {
            if (bossHealthRoot == null) return;
            EnemyLease boss = default;
            foreach (var lease in session.Enemies.Active)
                if (lease.IsCurrent && lease.Enemy.IsBoss && lease.Enemy.State == EnemyLifecycle.Alive &&
                    (!boss.IsCurrent || lease.Enemy.RuntimeId < boss.Enemy.RuntimeId)) boss = lease;
            bool show = boss.IsCurrent && session.State != LevelState.Victory && session.State != LevelState.Defeat;
            if (bossHealthRoot.activeSelf != show) bossHealthRoot.SetActive(show);
            if (!show) { bossKey = default; return; }
            var key = (boss.Enemy.RuntimeId, boss.Enemy.Health, boss.Enemy.MaximumHealth, boss.Enemy.Phase);
            if (bossKey == key) return;
            bossKey = key;
            bossHealthFill.fillAmount = boss.Enemy.Health / boss.Enemy.MaximumHealth;
            bossHealthFill.type = Image.Type.Filled; bossHealthFill.fillMethod = Image.FillMethod.Horizontal;
            bossHealthLabel.text = $"OGRE WARLORD  {boss.Enemy.Health:0}/{boss.Enemy.MaximumHealth:0}  {boss.Enemy.Phase.ToString().ToUpperInvariant()}";
        }
        private void OnTowerPlaced(TowerRuntime tower)
        {
            var definition = FindTowerDefinition(tower.Stats.Id);
            var view = Instantiate(definition.PlaceholderPrefab, towerContainer);
            view.transform.position = tower.Position;
            if (campaignMap != null)
                TowerVisualCatalog.Apply(view, tower.Stats.Id, tower.Level, tower.Path);
            towerViews.Add(tower.RuntimeId, view);
            if (tower.Stats.Behavior == AttackBehavior.InfernoBeam)
            {
                var visuals = new BeamVisual[3];
                for (int i = 0; i < visuals.Length; i++)
                    visuals[i] = new BeamVisual { Outer = MakeBeamLine("Inferno Outer", 16),
                        Inner = MakeBeamLine("Inferno Inner", 17) };
                beamViews.Add(tower.RuntimeId, visuals);
            }
        }
        private void OnTowerRemoved(TowerRuntime tower)
        {
            towerMotion.Remove(tower.RuntimeId);
            for (int i = 0; i < contacts.Length; i++)
                if (contactLife[i] > 0 && contactOwner[i] == tower.RuntimeId)
                { contactLife[i] = 0; DrawContact(i); }
            if (towerViews.Remove(tower.RuntimeId, out var view)) { view.SetActive(false); Destroy(view); }
            if (beamViews.Remove(tower.RuntimeId, out var visuals))
                foreach (var beam in visuals)
                { Destroy(beam.Outer.gameObject); Destroy(beam.Inner.gameObject); }
            if (selectedTower == tower) ClearSelection();
        }
        private void OnProjectileLaunched(ProjectileLease lease)
        {
            var view = freeProjectileViews.Count > 0 ? freeProjectileViews.Pop() : new GameObject("Projectile", typeof(SpriteRenderer));
            view.transform.SetParent(projectileContainer, false);
            var definition = FindTowerDefinition(lease.Projectile.Source.Stats.Id);
            var renderer = view.GetComponent<SpriteRenderer>();
            var art = EnemyCombatVisualCatalog.Projectile(definition.TowerId);
            bool directional = definition.TowerId == "archer" || definition.TowerId == "ballista";
            renderer.sprite = art != null ? art : squareSprite;
            renderer.color = art != null ? Color.white : definition.ProjectileColor;
            renderer.sortingOrder = 15;
            if (lease.Projectile.Damage > lease.Projectile.Payload.Damage)
                renderer.color = new Color(1f, 0.25f, 0.9f);
            view.transform.localScale = art != null ? Vector3.one *
                ((directional ? definition.TowerId == "ballista" ? .38f : .28f : .18f) / art.bounds.size.x) :
                lease.Projectile.Kind == ProjectileKind.Piercing ?
                new Vector3(definition.ProjectileVisualSize * 2.5f, definition.ProjectileVisualSize * 0.6f, 1) :
                Vector3.one * definition.ProjectileVisualSize;
            if (lease.Projectile.Damage > lease.Projectile.Payload.Damage) view.transform.localScale *= 1.5f;
            view.transform.rotation = Quaternion.identity;
            if (lease.Projectile.Kind == ProjectileKind.Piercing)
                view.transform.right = lease.Projectile.Direction;
            else if (directional && lease.Projectile.Target.IsCurrent)
                view.transform.right = lease.Projectile.Target.Enemy.Position - lease.Projectile.Position;
            view.transform.position = lease.Projectile.Position;
            view.SetActive(true);
            projectileViews.Add(lease.Projectile.RuntimeId, view);
        }
        private void OnProjectileRemoved(ProjectileLease lease, ProjectileOutcome outcome)
        {
            if (!projectileViews.Remove(lease.Projectile.RuntimeId, out var view)) return;
            view.SetActive(false); freeProjectileViews.Push(view);
            if (outcome != ProjectileOutcome.Impact || session.State != LevelState.Combat) return;
            var towerId = lease.Projectile.Source.Stats.Id;
            if (towerId == "cannon") SpawnImpact("Cannon Impact", "FireImpact", lease.Projectile.Position, .24f, .13f);
            else if (towerId == "ballista" && lease.Projectile.HitCount >= lease.Projectile.Payload.MaxTargets)
                SpawnPhysicalHit("Ballista Impact", lease.Projectile.Position, .12f);
            else if (towerId == "archer") SpawnPhysicalHit("Arrow Impact", lease.Projectile.Position, .07f);
        }

        private TowerDefinition FindTowerDefinition(string id)
        {
            if (id == archer.TowerId) return archer;
            if (id == cannon.TowerId) return cannon;
            if (extraTowers != null)
                foreach (var definition in extraTowers)
                    if (definition != null && definition.TowerId == id) return definition;
            throw new InvalidOperationException("Tower definition missing for " + id);
        }

        private LineRenderer MakeBeamLine(string name, int order)
        {
            var obj = new GameObject(name, typeof(LineRenderer));
            obj.transform.SetParent(towerContainer, false);
            var line = obj.GetComponent<LineRenderer>();
            line.useWorldSpace = true; line.positionCount = 2; line.sortingOrder = order;
            if (circleMaterial == null) circleMaterial = new Material(Shader.Find("Sprites/Default"));
            line.sharedMaterial = circleMaterial; obj.SetActive(false);
            return line;
        }

        // M13-A measured 17 simultaneous timed effects (including sprite impacts).
        // A shared scene-local budget leaves headroom for clustered bursts at 3x.
        private const int CombatLineLimit = 48;
        private readonly Stack<LineRenderer> freeCombatLines = new Stack<LineRenderer>();
        private int createdCombatLines;

        private LineRenderer RentCombatLine(string name)
        {
            LineRenderer line;
            if (freeCombatLines.Count != 0) line = freeCombatLines.Pop();
            else
            {
                if (createdCombatLines >= CombatLineLimit) return null;
                line = MakeBeamLine(name, 18);
                line.transform.SetParent(projectileContainer, false);
                createdCombatLines++;
            }
            line.name = name;
            return line;
        }

        private void ShowRing(string name, Vector2 center, float radius, Color color, float width, float duration)
        {
            var line = RentCombatLine(name);
            if (line == null) return;
            line.transform.position = center;
            DrawCircle(line, radius, color);
            line.widthMultiplier = width;
            line.gameObject.SetActive(true);
            AddTimedVisual(line.gameObject, duration);
        }

        private void OnAreaTriggered(Vector2 center, float radius, AttackBehavior behavior)
        {
            bool frost = behavior == AttackBehavior.FrostBurst;
            var color = frost ? new Color(.45f, .85f, 1f, .43f) :
                new Color(1f, .58f, .28f, .34f);
            ShowRing(frost ? "Frost Burst" : "Bomb Explosion", center, radius, color, frost ? .025f : .022f, .2f);
            SpawnImpact(behavior == AttackBehavior.FrostBurst ? "Frost Crystals" : "Bomb Fire",
                behavior == AttackBehavior.FrostBurst ? "FrostBurst" : "FireImpact", center,
                frost ? Mathf.Min(radius * .9f, 1.15f) : radius * 1.45f, .2f, frost ? .53f : .78f);
        }

        private void OnChainJumped(Vector2 start, Vector2 end)
        {
            var line = RentCombatLine("Tesla Arc");
            if (line != null)
            {
                line.useWorldSpace = true;
                line.sortingOrder = 18;
                line.widthMultiplier = 0.06f; line.startColor = line.endColor = new Color(0.4f, 0.9f, 1f);
                var direction = end - start;
                var normal = direction.sqrMagnitude > .000001f ?
                    new Vector2(-direction.y, direction.x).normalized : Vector2.zero;
                line.positionCount = 5;
                line.SetPosition(0, start);
                line.SetPosition(1, Vector2.Lerp(start, end, .25f) + normal * .045f);
                line.SetPosition(2, Vector2.Lerp(start, end, .5f) - normal * .035f);
                line.SetPosition(3, Vector2.Lerp(start, end, .75f) + normal * .04f);
                line.SetPosition(4, end);
                line.gameObject.SetActive(true);
                AddTimedVisual(line.gameObject, .15f);
            }
            SpawnImpact("Tesla Spark", "TeslaSpark", end, .18f, .15f);
        }

        private void SpawnImpact(string name, string spriteName, Vector2 position, float width, float duration,
            float opacity = 1f)
        {
            var sprite = EnemyCombatVisualCatalog.Effect(spriteName);
            if (sprite == null) return;
            var view = freeImpactViews.Count > 0 ? freeImpactViews.Pop() : new GameObject(name, typeof(SpriteRenderer));
            view.name = name;
            view.transform.SetParent(projectileContainer, false);
            view.transform.position = position;
            view.transform.localScale = Vector3.one * (width / sprite.bounds.size.x);
            var renderer = view.GetComponent<SpriteRenderer>();
            renderer.sprite = sprite; renderer.sortingOrder = 18;
            renderer.color = new Color(1f, 1f, 1f, opacity);
            view.SetActive(true);
            AddTimedVisual(view, duration);
        }

        private void SpawnPhysicalHit(string name, Vector2 position, float radius)
        {
            ShowRing(name, position, radius, new Color(.95f, .82f, .55f, .85f), .035f, .08f);
        }

        private void AddTimedVisual(GameObject view, float duration)
        {
            var sprite = view.GetComponent<SpriteRenderer>();
            var line = sprite == null ? view.GetComponent<LineRenderer>() : null;
            timedVisuals.Add(new TimedVisual
            {
                View = view, Sprite = sprite, Line = line,
                Start = session.Clock.SimulationTime,
                Expiration = session.Clock.SimulationTime + duration,
                Opacity = sprite != null ? sprite.color.a : line != null ? line.startColor.a : 1f
            });
        }

        private void ClearTimedVisuals()
        {
            for (int i = timedVisuals.Count - 1; i >= 0; i--)
                RetireTimedVisual(timedVisuals[i]);
            timedVisuals.Clear();
        }

        private void RetireTimedVisual(TimedVisual visual)
        {
            if (visual.View == null) return;
            visual.View.SetActive(false);
            if (visual.Sprite != null) { freeImpactViews.Push(visual.View); return; }
            var line = visual.Line;
            line.name = "Pooled combat line";
            line.positionCount = 0;
            line.loop = false;
            line.useWorldSpace = false;
            line.startColor = line.endColor = Color.clear;
            line.widthMultiplier = 0;
            line.sortingOrder = 0;
            line.transform.localPosition = Vector3.zero;
            freeCombatLines.Push(line);
        }

        // Separate display keys keep changing counters from invalidating the shop and management panel.
        private GoldWallet displayedWallet;
        private (int health, int gold, int wave, int enemies, int shots, LevelState state, int speed) statusKey;
        private (bool hurt, bool gold, bool wave) emphasisKey;
        private (int wave, LevelState state, int spawned, bool expanded) previewKey;
        private (TowerRuntime tower, int level, bool enabled, bool affordA, bool affordB) managementKey;
        private (TowerDefinition pending, bool placed, Vector2 point, bool affordable, string message, int towers) detailKey;
        private (LevelState state, int speed, bool auto, bool expanded) controlKey;
        private (int gold, TowerDefinition pending, bool terminal) shopKey;
        private (int id, float health, float maximum, BossPhase phase) bossKey;
        private bool shopReady;

        private void Refresh()
        {
            if (session == null) return;
            if (selectedTower != null && !selectedTower.IsActive) ClearSelection();
            // A new attempt always owns a new wallet, even when starting gold is identical.
            bool reset = displayedWallet != session.Wallet;
            displayedWallet = session.Wallet;
            if (reset) shopReady = false;
            var status = (session.Enemies.Castle.Current, session.Wallet.Current, session.CurrentWaveNumber,
                session.Enemies.ActiveCount, session.Combat.ActiveProjectileCount, session.State, session.Clock.Speed);
            var emphasis = (Remaining(castleHit, .32f) > 0, goldTime > 0, waveTime > 0);
            if (reset || statusKey != status || emphasisKey != emphasis)
            {
                statusKey = status;
                emphasisKey = emphasis;
                statusText.text = HudValues() +
                    $"{session.State.ToString().ToUpperInvariant()}  •  {session.Clock.Speed}x  •  ENEMIES {session.Enemies.ActiveCount}  •  SHOTS {session.Combat.ActiveProjectileCount}";
            }

            var previewState = (session.CurrentWaveIndex, session.State, session.Wave.SpawnedCount, previewExpanded);
            if (reset || previewKey != previewState)
            {
                previewKey = previewState;
                RefreshWavePreview();
            }
            var management = (selectedTower, selectedTower?.Level ?? 0, session.CanManageTowers,
                shownUpgradeA != null && session.Wallet.CanSpend(shownUpgradeA.Cost),
                shownUpgradeB != null && session.Wallet.CanSpend(shownUpgradeB.Cost));
            bool changed = reset || managementKey.tower != selectedTower || managementKey.level != management.Item2 ||
                managementKey.enabled != session.CanManageTowers;
            var detail = (pendingTower, previewHasPosition, proposedPosition,
                pendingTower != null && session.Wallet.CanSpend(pendingTower.ToStats().PurchasePrice),
                message, session.Combat.ActiveTowerCount);
            if (changed || detail != detailKey)
            {
                detailKey = detail;
                SetPanelMode(selectedTower != null ? TowerPanelMode.Management : TowerPanelMode.Shop);
                RefreshDetails();
            }
            if (changed || managementKey != management)
            {
                RefreshManagement();
                managementKey = (selectedTower, selectedTower?.Level ?? 0, session.CanManageTowers,
                    shownUpgradeA != null && session.Wallet.CanSpend(shownUpgradeA.Cost),
                    shownUpgradeB != null && session.Wallet.CanSpend(shownUpgradeB.Cost));
            }
            bool terminal = session.State == LevelState.Victory || session.State == LevelState.Defeat;
            RefreshShopCards(terminal);
            var controls = (session.State, session.Clock.Speed, session.AutoStart, previewExpanded);
            if (reset || controls != controlKey)
            {
                controlKey = controls;
                RefreshControls(terminal);
            }
        }

        private void RefreshDetails()
        {
            if (selectedTower != null)
            {
                string specialization = session.Upgrades != null && session.Upgrades.TryGet(selectedTower.UpgradeId, out var currentUpgrade) && selectedTower.Level >= 4 ?
                    "\n" + (currentUpgrade.Name.EndsWith(" V", StringComparison.Ordinal) ?
                        currentUpgrade.Name.Substring(0, currentUpgrade.Name.Length - 2) : currentUpgrade.Name) : "";
                string towerDetails = $"{selectedTower.Stats.DisplayName}  •  LV {selectedTower.Level}{selectedTower.Path}" +
                    specialization + $"\nSELL +{session.GetSaleRefund(selectedTower)}G" +
                    (selectedTower.Level == 5 ? "  •  MAX LEVEL" : "");
                if (managementDetailsText != null)
                {
                    managementDetailsText.text = towerDetails;
                    detailsText.text = selectedTower.Level == 5 ? "Maximum level. Sell or close below." :
                        "Tower selected. Upgrade, sell, or close below.";
                }
                else detailsText.text = towerDetails;
            }
            else if (pendingTower != null)
                detailsText.text = previewHasPosition ? $"{pendingTower.DisplayName}: " +
                    (session.Wallet.CanSpend(pendingTower.ToStats().PurchasePrice) ?
                        FunctionalUiStyle.Placement(session.Combat.CheckPlacement(pendingTower.ToStats(), proposedPosition)) : "Insufficient gold") :
                    $"{pendingTower.DisplayName}: tap or drag onto the battlefield. {message}";
            else detailsText.text = message ?? "Tap a tower to upgrade or sell.";
        }

        private void RefreshWavePreview()
        {
            var upcoming = session.UpcomingWave;
            if (upcoming == null) wavePreviewText.text = session.State == LevelState.Combat || session.State == LevelState.TacticalPause ?
                $"Wave {session.CurrentWaveNumber}: {session.Wave.SpawnedCount}/{session.Wave.ScheduledCount} spawned  •  {session.Wave.PendingCount} pending" : "";
            else if (!previewExpanded) wavePreviewText.text = $"UPCOMING WAVE {session.CurrentWaveNumber}: {upcoming.TotalEnemies} enemies (tap PREVIEW)";
            else wavePreviewText.text = waveSummaries[session.CurrentWaveIndex];
        }

        private void RefreshManagement()
        {
            sellButton.interactable = session.CanManageTowers && selectedTower != null;
            shownUpgradeA = shownUpgradeB = null;
            if (selectedTower != null && session.Upgrades != null && selectedTower.Level < 5)
            {
                if (selectedTower.Level == 3)
                {
                    session.Upgrades.TryNext(selectedTower.Stats.Id, 3, "A", out shownUpgradeA);
                    session.Upgrades.TryNext(selectedTower.Stats.Id, 3, "B", out shownUpgradeB);
                }
                else session.Upgrades.TryNext(selectedTower.Stats.Id, selectedTower.Level,
                    selectedTower.Path, out shownUpgradeA);
            }
            if (upgradeButtonA != null)
            {
                upgradeButtonA.gameObject.SetActive(session.Upgrades != null && selectedTower != null && selectedTower.Level < 5);
                upgradeButtonA.interactable = shownUpgradeA != null && session.CanManageTowers &&
                    session.Wallet.CanSpend(shownUpgradeA.Cost);
                SetButtonText(upgradeLabelA, UpgradeLabel(shownUpgradeA));
                StyleUpgradeButton(upgradeButtonA, upgradeLabelA, shownUpgradeA);
                if (managementPanel != null)
                {
                    var rect = upgradeButtonA.GetComponent<RectTransform>();
                    rect.anchorMax = new Vector2(shownUpgradeB != null ? .49f : .98f, 1);
                }
            }
            if (upgradeButtonB != null)
            {
                upgradeButtonB.gameObject.SetActive(shownUpgradeB != null);
                upgradeButtonB.interactable = shownUpgradeB != null && session.CanManageTowers &&
                    session.Wallet.CanSpend(shownUpgradeB.Cost);
                SetButtonText(upgradeLabelB, UpgradeLabel(shownUpgradeB));
                StyleUpgradeButton(upgradeButtonB, upgradeLabelB, shownUpgradeB);
            }
            if (closeManagementButton != null) closeManagementButton.interactable = session.CanManageTowers && selectedTower != null;
        }

        private void RefreshControls(bool terminal)
        {
            startButton.interactable = session.CanStartWave;
            pauseButton.interactable = session.State == LevelState.Combat || session.State == LevelState.TacticalPause;
            speedButton.interactable = !terminal;
            autoButton.interactable = !terminal;
            previewButton.interactable = session.State == LevelState.Preparation;
            SetButtonText(autoLabel, session.AutoStart ? "AUTO ON" : "AUTO OFF");
            SetButtonText(speedLabel, $"SPEED {session.Clock.Speed}x");
            SetButtonText(pauseLabel, session.State == LevelState.TacticalPause ? "RESUME" : "PAUSE");
            SetButtonText(previewLabel, previewExpanded ? "HIDE PREVIEW" : "WAVE PREVIEW");
            if (terminal)
                resultText.text = $"{session.State.ToString().ToUpperInvariant()}\n" +
                    $"Waves {session.CompletedWaves}/{session.TotalWaves}   Castle {session.Enemies.Castle.Current}/{session.Enemies.Castle.Maximum}\n" +
                    $"Killed {session.Enemies.KilledCount}   Escaped {session.Enemies.ReachedCount}\n" +
                    $"Gold earned {session.Wallet.TotalEarned}   Spent {session.Wallet.TotalSpent}   Remaining {session.Wallet.Current}\n" +
                    $"Towers bought {session.TowersPurchased}   Sold {session.TowersSold}   Upgrades {session.UpgradesPurchased}\n" +
                    $"Actual damage {session.ActualDamageDealt:0}";
        }

        private string UpgradeLabel(UpgradeSpec upgrade)
        {
            if (upgrade == null || selectedTower == null) return "";
            string price = upgrade.Cost + "G";
            if (!session.Wallet.CanSpend(upgrade.Cost)) price = "<color=#FF7777>" + price + "</color>";
            if (selectedTower.Level == 3)
                return $"{upgrade.Name}\n{FunctionalUiStyle.SpecializationDescription(upgrade.Name)}\n{price}";
            return $"UPGRADE TO LV {upgrade.Level}{upgrade.Path}\n{price}";
        }

        private void StyleUpgradeButton(Button button, Text label, UpgradeSpec upgrade)
        {
            if (upgrade == null) return;
            bool affordable = session.Wallet.CanSpend(upgrade.Cost);
            var image = button.GetComponent<Image>();
            if (image != null) image.color = affordable ? FunctionalUiStyle.Ready : FunctionalUiStyle.Unaffordable;
            if (label == null) return;
            label.supportRichText = true;
            label.alignment = TextAnchor.MiddleCenter;
            label.fontSize = selectedTower.Level == 3 ? 20 : 24;
            label.color = FunctionalUiStyle.Text;
        }

        private void ApplyFunctionalLayout()
        {
            statusText.fontSize = 22;
            statusText.alignment = TextAnchor.MiddleCenter;
            detailsText.fontSize = 19;
            wavePreviewText.fontSize = 17;
            wavePreviewText.alignment = TextAnchor.MiddleCenter;
            resultText.fontSize = 29;
            if (managementDetailsText != null)
            {
                managementDetailsText.fontSize = 22;
                managementDetailsText.horizontalOverflow = HorizontalWrapMode.Wrap;
                managementDetailsText.verticalOverflow = VerticalWrapMode.Truncate;
            }
            foreach (var label in new[] { upgradeLabelA, upgradeLabelB })
                if (label != null)
                {
                    label.fontSize = 19;
                    label.horizontalOverflow = HorizontalWrapMode.Wrap;
                    label.verticalOverflow = VerticalWrapMode.Truncate;
                }
            if (shopPanel != null)
                foreach (var source in shopPanel.GetComponentsInChildren<TowerShopDragSource>(true))
                {
                    var label = source.GetComponentInChildren<Text>(true);
                    if (label == null) continue;
                    label.fontSize = 21;
                    label.color = FunctionalUiStyle.Text;
                    label.horizontalOverflow = HorizontalWrapMode.Wrap;
                    label.verticalOverflow = VerticalWrapMode.Truncate;
                }
            foreach (var button in new[] { startButton, pauseButton, speedButton, autoButton, previewButton,
                         sellButton, closeManagementButton })
            {
                if (button == null) continue;
                var label = button.GetComponentInChildren<Text>(true);
                if (label == null) continue;
                if (label.text.EndsWith(" Label", StringComparison.Ordinal))
                    label.text = label.text.Substring(0, label.text.Length - 6);
                label.color = FunctionalUiStyle.Text;
                label.fontSize = 20;
            }
            if (shopPanel != null)
                foreach (var label in shopPanel.parent.GetComponentsInChildren<Text>(true))
                    if (label.text.EndsWith(" Label", StringComparison.Ordinal))
                        label.text = label.text.Substring(0, label.text.Length - 6);
        }

        private sealed class ShopCard
        {
            public TowerShopDragSource Source;
            public Text Label;
            public Image Image;
            public Outline Border;
            public string Normal, Expensive;
            public int Price;
            public bool Available;
            public (bool affordable, bool selected, bool enabled) Display;
        }

        private readonly List<ShopCard> cards = new List<ShopCard>();

        private void CacheShopCards()
        {
            foreach (var source in shopPanel.GetComponentsInChildren<TowerShopDragSource>(true))
            {
                if (source.Definition == null) continue;
                var stats = source.Definition.ToStats();
                bool available = session.IsTowerAvailable(stats.Id);
                string name = stats.DisplayName.EndsWith(" Tower", StringComparison.OrdinalIgnoreCase) ?
                    stats.DisplayName.Substring(0, stats.DisplayName.Length - 6) : stats.DisplayName;
                string role = FunctionalUiStyle.Role(stats) + (available ? "" : "\nLOCKED");
                var label = source.GetComponentInChildren<Text>(true);
                if (label != null)
                {
                    label.supportRichText = true;
                    label.fontSize = available ? 21 : 19;
                }
                if (!source.TryGetComponent<Outline>(out var border)) border = source.gameObject.AddComponent<Outline>();
                border.effectColor = new Color(1f, .86f, .35f, 1f);
                border.effectDistance = new Vector2(3f, -3f);
                border.useGraphicAlpha = false;
                cards.Add(new ShopCard
                {
                    Source = source, Label = label, Image = source.GetComponent<Image>(), Border = border,
                    Available = available, Price = stats.PurchasePrice,
                    Normal = $"{name}\n{stats.PurchasePrice}G\n{role}",
                    Expensive = $"{name}\n<color=#FF7777>{stats.PurchasePrice}G</color>\n{role}"
                });
            }
        }

        private void RefreshShopCards(bool terminal)
        {
            if (shopPanel == null) return;
            var key = (session.Wallet.Current, pendingTower, terminal);
            if (shopReady && key == shopKey) return;
            if (cards.Count == 0) CacheShopCards();
            foreach (var card in cards)
            {
                bool enabled = card.Available && !terminal;
                bool affordable = !card.Available || session.Wallet.CanSpend(card.Price);
                bool selected = enabled && pendingTower == card.Source.Definition;
                if (shopReady && card.Display == (affordable, selected, enabled)) continue;
                card.Display = (affordable, selected, enabled);
                card.Source.enabled = enabled;
                if (card.Label != null) card.Label.text = affordable ? card.Normal : card.Expensive;
                if (card.Image != null) card.Image.color = !card.Available ? FunctionalUiStyle.Locked :
                    selected ? FunctionalUiStyle.Selected : affordable ? FunctionalUiStyle.Ready : FunctionalUiStyle.Unaffordable;
                card.Border.enabled = selected;
            }
            shopKey = key;
            shopReady = true;
        }

        private string[] BuildWaveSummaries()
        {
            var summaries = new string[level.Waves.Length];
            for (int i = 0; i < summaries.Length; i++)
            {
                var totals = new Dictionary<string, int>();
                var routeA = new Dictionary<string, int>();
                var routeB = new Dictionary<string, int>();
                var order = new List<string>();
                int total = 0;
                bool boss = false, support = false;
                foreach (var group in level.Waves[i].Groups)
                {
                    string name = group.Enemy.DisplayName;
                    if (!totals.ContainsKey(name)) order.Add(name);
                    totals[name] = totals.TryGetValue(name, out var count) ? count + group.Count : group.Count;
                    var routes = group.RouteId == "route_a" ? routeA : routeB;
                    routes[name] = routes.TryGetValue(name, out var routeCount) ? routeCount + group.Count : group.Count;
                    total += group.Count;
                    boss |= group.Enemy.IsBoss;
                    support |= group.Enemy.AuraRadius > 0;
                }
                string content = $"UPCOMING WAVE {i + 1}  •  {total} enemies" +
                    (boss ? "  •  BOSS" : "") + (support ? "  •  SUPPORT" : "");
                int shown = 0;
                foreach (var name in order)
                {
                    if (shown == 6) { content += "  •  MORE"; break; }
                    string routes = (routeA.TryGetValue(name, out var a) ? "A" + a : "") +
                        (routeB.TryGetValue(name, out var b) ? " B" + b : "");
                    content += (shown % 3 == 0 ? "\n" : "  •  ") + totals[name] + " " + name + " (" + routes.Trim() + ")";
                    shown++;
                }
                summaries[i] = content;
            }
            return summaries;
        }

        private static void SetButtonText(Text label, string text)
        {
            if (label != null && label.text != text) label.text = text;
        }

        private void OnApplicationFocus(bool focus)
        {
            if (!focus && session != null) { session.Clock.ClearAccumulator(); CancelActiveGesture(); }
        }
        private void OnApplicationPause(bool paused)
        {
            if (paused && session != null) { session.Clock.ClearAccumulator(); CancelActiveGesture(); }
        }
        private void CancelActiveGesture()
        {
            activePointer = int.MinValue;
            ClearGesturePreview();
        }
        private void OnDestroy()
        {
            if (session == null) return;
            if (circleMaterial != null) Destroy(circleMaterial);
            if (clippedRangeMaterial != null) Destroy(clippedRangeMaterial);
            if (campaignMap != null) DisposeFeedback();
            ClearTimedVisuals();
            foreach (var view in freeImpactViews) if (view != null) Destroy(view);
            freeImpactViews.Clear();
            foreach (var line in freeCombatLines) if (line != null) Destroy(line.gameObject);
            freeCombatLines.Clear();
            if (bossHealthRoot != null) { bossHealthRoot.SetActive(false); Destroy(bossHealthRoot); }
            foreach (var view in enemyViews.Values)
                if (view != null) { view.SetActive(false); Destroy(view); }
            foreach (var pool in enemyViewPools.Values)
                foreach (var view in pool)
                    if (view != null) Destroy(view);
            session.Enemies.Spawned -= OnEnemySpawned; session.Enemies.Removed -= OnEnemyRemoved;
            session.Combat.TowerPlaced -= OnTowerPlaced; session.Combat.TowerRemoved -= OnTowerRemoved;
            session.Combat.ProjectileLaunched -= OnProjectileLaunched; session.Combat.ProjectileRemoved -= OnProjectileRemoved;
            session.Combat.AreaTriggered -= OnAreaTriggered; session.Combat.ChainJumped -= OnChainJumped;
            session.StateChanged -= OnStateChanged;
            session.Retry();
        }
    }
}

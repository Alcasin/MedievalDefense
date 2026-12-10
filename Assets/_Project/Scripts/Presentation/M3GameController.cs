using System;
using System.Collections.Generic;
using MedievalDefense.Application;
using MedievalDefense.Domain;
using UnityEngine;
using UnityEngine.UI;

namespace MedievalDefense.Presentation
{
    public sealed class M3GameController : MonoBehaviour, IPlacementInputController
    {
        [SerializeField] private LevelDefinition level;
        [SerializeField] private EnemyDefinition goblin;
        [SerializeField] private TowerDefinition archer;
        [SerializeField] private TowerDefinition cannon;
        [SerializeField] private RouteAuthoring routeA;
        [SerializeField] private RouteAuthoring routeB;
        [SerializeField] private Camera worldCamera;
        [SerializeField] private Sprite squareSprite;
        [SerializeField] private Transform enemyContainer;
        [SerializeField] private Transform towerContainer;
        [SerializeField] private Transform projectileContainer;
        [SerializeField] private Text statusText;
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
        [SerializeField] private Rect buildableBounds = new Rect(-2.55f, -3.35f, 5.1f, 7f);
        [SerializeField] private Rect staticObstacle = new Rect(1.25f, 1.05f, 0.5f, 0.55f);
        [SerializeField] private float roadHalfWidth = 0.25f;

        private static Material circleMaterial;
        private readonly Dictionary<int, GameObject> enemyViews = new Dictionary<int, GameObject>();
        private readonly Dictionary<int, float> enemyHealth = new Dictionary<int, float>();
        private readonly Stack<GameObject> freeEnemyViews = new Stack<GameObject>();
        private readonly Dictionary<int, GameObject> towerViews = new Dictionary<int, GameObject>();
        private readonly Dictionary<int, GameObject> projectileViews = new Dictionary<int, GameObject>();
        private readonly Stack<GameObject> freeProjectileViews = new Stack<GameObject>();
        private LevelSession session;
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

        public LevelSession Session => session;
        public TowerDefinition Archer => archer;
        public TowerDefinition Cannon => cannon;
        public TowerDefinition PendingTower => pendingTower;
        public bool HasPreview => previewHasPosition;
        public Vector2 ProposedPosition => proposedPosition;
        public TowerRuntime SelectedTower => selectedTower;

        private void Awake()
        {
            if (level == null || goblin == null || archer == null || cannon == null || routeA == null || routeB == null ||
                worldCamera == null || squareSprite == null || enemyContainer == null || towerContainer == null ||
                projectileContainer == null || statusText == null || detailsText == null || wavePreviewText == null ||
                resultText == null || resultPanel == null || archerShopImage == null || cannonShopImage == null ||
                sellButton == null || startButton == null || pauseButton == null ||
                speedButton == null || autoButton == null || previewButton == null)
                throw new InvalidOperationException("M3 scene references are incomplete.");
            var a = routeA.BuildRoute();
            var b = routeB.BuildRoute();
            var plan = level.ToPlan(a, b);
            waveSummaries = BuildWaveSummaries();
            var placement = new PlacementValidator(buildableBounds, new[] { a, b }, roadHalfWidth,
                new[] { new PlacementCircle(a.Start, 0.4f), new PlacementCircle(b.Start, 0.4f) },
                new PlacementCircle(a.End, 0.55f), new[] { staticObstacle });
            session = new LevelSession(plan, a, b, placement);
            session.Enemies.Spawned += OnEnemySpawned;
            session.Enemies.Removed += OnEnemyRemoved;
            session.Combat.TowerPlaced += OnTowerPlaced;
            session.Combat.TowerRemoved += OnTowerRemoved;
            session.Combat.ProjectileLaunched += OnProjectileLaunched;
            session.Combat.ProjectileRemoved += OnProjectileRemoved;
            session.StateChanged += OnStateChanged;
            autoLabel = autoButton.GetComponentInChildren<Text>();
            speedLabel = speedButton.GetComponentInChildren<Text>();
            pauseLabel = pauseButton.GetComponentInChildren<Text>();
            previewLabel = previewButton.GetComponentInChildren<Text>();
            resultPanel.SetActive(false);
            Refresh();
        }

        private void Update()
        {
            session.AdvanceFrame(Time.unscaledDeltaTime);
            SyncViews();
            Refresh();
        }

        public int SimulateFrame(float unscaledDeltaTime)
        {
            int ticks = session.AdvanceFrame(unscaledDeltaTime);
            SyncViews(); Refresh(); return ticks;
        }

        private void SyncViews()
        {
            foreach (var lease in session.Enemies.Active)
            {
                if (!enemyViews.TryGetValue(lease.Enemy.RuntimeId, out var view)) continue;
                view.transform.position = lease.Enemy.Position;
                var renderer = view.GetComponent<SpriteRenderer>();
                float previous = enemyHealth[lease.Enemy.RuntimeId];
                renderer.color = lease.Enemy.Health < previous ? Color.red : goblin.PlaceholderPrefab.GetComponent<SpriteRenderer>().color;
                enemyHealth[lease.Enemy.RuntimeId] = lease.Enemy.Health;
            }
            foreach (var lease in session.Combat.Projectiles)
                if (projectileViews.TryGetValue(lease.Projectile.RuntimeId, out var view))
                    view.transform.position = lease.Projectile.Position;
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
            if (definition == null || !session.CanManageTowers) return;
            CancelPlacement();
            ClearSelection();
            pendingTower = definition;
            message = null;
            Refresh();
        }

        public void ProposeAtScreen(Vector2 screenPosition)
        {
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
            bool valid = session.Combat.CheckPlacement(pendingTower.ToStats(), position) == PlacementFailure.None;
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
                message = failure.ToString();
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
            var world = worldCamera.ScreenToWorldPoint(new Vector3(screenPosition.x, screenPosition.y,
                -worldCamera.transform.position.z));
            SelectTowerAt(world);
        }

        public void SelectTowerAt(Vector2 position)
        {
            if (!session.CanManageTowers) return;
            TowerRuntime found = null;
            float best = float.PositiveInfinity;
            foreach (var tower in session.Combat.Towers)
            {
                float distance = (tower.Position - position).sqrMagnitude;
                float radius = tower.Stats.FootprintRadius + 0.12f;
                if (distance <= radius * radius && distance < best) { found = tower; best = distance; }
            }
            ClearSelection();
            selectedTower = found;
            if (found != null)
                selectedRange = Circle("Selected Range", towerContainer, found.Position, found.Stats.Range,
                    new Color(1f, 0.95f, 0.35f, 0.85f));
            Refresh();
        }

        public bool SellSelectedTower()
        {
            if (selectedTower == null || !session.TrySell(selectedTower, out _)) return false;
            ClearSelection(); Refresh(); return true;
        }
        public void SellSelectedTowerButton() => SellSelectedTower();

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

        public void Retry()
        {
            activePointer = int.MinValue;
            CancelPlacement(); ClearSelection();
            session.Retry();
            previewExpanded = true; message = null;
            resultPanel.SetActive(false);
            Refresh();
        }

        private void OnStateChanged(LevelState state)
        {
            if (state == LevelState.Victory || state == LevelState.Defeat)
            {
                CancelPlacement(); ClearSelection();
                resultPanel.SetActive(true);
            }
            Refresh();
        }

        private void ClearSelection()
        {
            selectedTower = null;
            if (selectedRange != null) { selectedRange.gameObject.SetActive(false); Destroy(selectedRange.gameObject); }
            selectedRange = null;
        }

        private void CreatePreview()
        {
            preview = Instantiate(pendingTower.PlaceholderPrefab, towerContainer);
            preview.name = "Placement Preview";
            previewRenderer = preview.GetComponent<SpriteRenderer>();
            previewFootprint = Circle("Footprint", preview.transform, Vector2.zero,
                pendingTower.ToStats().FootprintRadius, Color.green, true);
            previewRange = Circle("Attack Range", preview.transform, Vector2.zero,
                pendingTower.ToStats().Range, Color.green, true);
        }

        private static LineRenderer Circle(string name, Transform parent, Vector2 position, float radius, Color color, bool local = false)
        {
            var obj = new GameObject(name, typeof(LineRenderer));
            obj.transform.SetParent(parent, false);
            obj.transform.position = local ? parent.position : new Vector3(position.x, position.y, 0);
            if (local) obj.transform.localScale = new Vector3(1f / parent.lossyScale.x, 1f / parent.lossyScale.y, 1);
            var line = obj.GetComponent<LineRenderer>();
            line.useWorldSpace = false; line.loop = true; line.positionCount = 48;
            line.widthMultiplier = 0.035f; line.startColor = line.endColor = color;
            if (circleMaterial == null) circleMaterial = new Material(Shader.Find("Sprites/Default"));
            line.sharedMaterial = circleMaterial; line.sortingOrder = 12;
            for (int i = 0; i < line.positionCount; i++)
            {
                float angle = i * Mathf.PI * 2 / line.positionCount;
                line.SetPosition(i, new Vector3(Mathf.Cos(angle) * radius, Mathf.Sin(angle) * radius, 0));
            }
            return line;
        }

        private void OnEnemySpawned(EnemyLease lease)
        {
            var view = freeEnemyViews.Count > 0 ? freeEnemyViews.Pop() : Instantiate(goblin.PlaceholderPrefab, enemyContainer);
            view.transform.position = lease.Enemy.Position;
            view.GetComponent<SpriteRenderer>().color = goblin.PlaceholderPrefab.GetComponent<SpriteRenderer>().color;
            view.SetActive(true);
            enemyViews.Add(lease.Enemy.RuntimeId, view);
            enemyHealth.Add(lease.Enemy.RuntimeId, lease.Enemy.Health);
        }
        private void OnEnemyRemoved(EnemyLease lease, EnemyOutcome outcome)
        {
            if (!enemyViews.Remove(lease.Enemy.RuntimeId, out var view)) return;
            enemyHealth.Remove(lease.Enemy.RuntimeId);
            view.SetActive(false); freeEnemyViews.Push(view);
        }
        private void OnTowerPlaced(TowerRuntime tower)
        {
            var definition = tower.Stats.Id == archer.TowerId ? archer : cannon;
            var view = Instantiate(definition.PlaceholderPrefab, towerContainer);
            view.transform.position = tower.Position;
            towerViews.Add(tower.RuntimeId, view);
        }
        private void OnTowerRemoved(TowerRuntime tower)
        {
            if (towerViews.Remove(tower.RuntimeId, out var view)) { view.SetActive(false); Destroy(view); }
            if (selectedTower == tower) ClearSelection();
        }
        private void OnProjectileLaunched(ProjectileLease lease)
        {
            var view = freeProjectileViews.Count > 0 ? freeProjectileViews.Pop() : new GameObject("Projectile", typeof(SpriteRenderer));
            view.transform.SetParent(projectileContainer, false);
            var definition = lease.Projectile.Source.Stats.Id == archer.TowerId ? archer : cannon;
            var renderer = view.GetComponent<SpriteRenderer>();
            renderer.sprite = squareSprite; renderer.color = definition.ProjectileColor; renderer.sortingOrder = 15;
            view.transform.localScale = Vector3.one * definition.ProjectileVisualSize;
            view.transform.position = lease.Projectile.Position;
            view.SetActive(true);
            projectileViews.Add(lease.Projectile.RuntimeId, view);
        }
        private void OnProjectileRemoved(ProjectileLease lease, ProjectileOutcome outcome)
        {
            if (!projectileViews.Remove(lease.Projectile.RuntimeId, out var view)) return;
            view.SetActive(false); freeProjectileViews.Push(view);
        }

        private void Refresh()
        {
            if (session == null) return;
            statusText.text = $"CASTLE {session.Enemies.Castle.Current}/{session.Enemies.Castle.Maximum}   GOLD {session.Wallet.Current}   WAVE {session.CurrentWaveNumber}/{session.TotalWaves}   {session.State}   {session.Clock.Speed}x\n" +
                $"ENEMIES {session.Enemies.ActiveCount}   TOWERS {session.Combat.ActiveTowerCount}   SHOTS {session.Combat.ActiveProjectileCount}   KILLS {session.Enemies.KilledCount}   ESCAPED {session.Enemies.ReachedCount}";
            if (selectedTower != null)
                detailsText.text = $"{selectedTower.Stats.DisplayName}  DMG {selectedTower.Stats.Damage}  INT {selectedTower.Stats.AttackInterval:0.0}s  RANGE {selectedTower.Stats.Range:0.0}  DEALT {selectedTower.TotalDamageDealt:0}  SELL +{session.GetSaleRefund(selectedTower)}";
            else if (pendingTower != null)
                detailsText.text = previewHasPosition ? $"{pendingTower.DisplayName}: {session.Combat.CheckPlacement(pendingTower.ToStats(), proposedPosition)}  {message ?? "Release to place"}" :
                    $"{pendingTower.DisplayName}: tap or drag onto the battlefield. {message}";
            else detailsText.text = message ?? "Select a tower to place, or tap a placed tower to inspect.";
            var upcoming = session.UpcomingWave;
            if (upcoming == null) wavePreviewText.text = session.State == LevelState.Combat || session.State == LevelState.TacticalPause ?
                $"Wave {session.CurrentWaveNumber}: {session.Wave.SpawnedCount}/{session.Wave.ScheduledCount} spawned  •  {session.Wave.PendingCount} pending" : "";
            else if (!previewExpanded) wavePreviewText.text = $"UPCOMING WAVE {session.CurrentWaveNumber}: {upcoming.TotalEnemies} enemies (tap PREVIEW)";
            else wavePreviewText.text = waveSummaries[session.CurrentWaveIndex];
            bool terminal = session.State == LevelState.Victory || session.State == LevelState.Defeat;
            archerShopImage.color = !terminal && session.Wallet.Current >= archer.ToStats().PurchasePrice ?
                new Color(0.36f, 0.48f, 0.37f) : new Color(0.25f, 0.26f, 0.27f);
            cannonShopImage.color = !terminal && session.Wallet.Current >= cannon.ToStats().PurchasePrice ?
                new Color(0.36f, 0.48f, 0.37f) : new Color(0.25f, 0.26f, 0.27f);
            sellButton.interactable = session.CanManageTowers && selectedTower != null;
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
                    $"Gold earned {session.Wallet.TotalEarned}   Spent {session.Wallet.TotalSpent}\n" +
                    $"Towers bought {session.TowersPurchased}   Sold {session.TowersSold}\n" +
                    $"Actual damage {session.ActualDamageDealt:0}";
        }

        private string[] BuildWaveSummaries()
        {
            var summaries = new string[level.Waves.Length];
            for (int i = 0; i < summaries.Length; i++)
            {
                var totals = new Dictionary<string, int>();
                int total = 0;
                foreach (var group in level.Waves[i].Groups)
                {
                    string name = group.Enemy.DisplayName;
                    totals[name] = totals.TryGetValue(name, out var count) ? count + group.Count : group.Count;
                    total += group.Count;
                }
                string content = $"UPCOMING WAVE {i + 1}: {total} total";
                foreach (var pair in totals) content += $"  •  {pair.Value} {pair.Key}";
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
            session.Enemies.Spawned -= OnEnemySpawned; session.Enemies.Removed -= OnEnemyRemoved;
            session.Combat.TowerPlaced -= OnTowerPlaced; session.Combat.TowerRemoved -= OnTowerRemoved;
            session.Combat.ProjectileLaunched -= OnProjectileLaunched; session.Combat.ProjectileRemoved -= OnProjectileRemoved;
            session.StateChanged -= OnStateChanged;
        }
    }
}

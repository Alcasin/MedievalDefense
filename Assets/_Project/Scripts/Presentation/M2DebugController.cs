using System;
using System.Collections.Generic;
using MedievalDefense.Application;
using MedievalDefense.Domain;
using UnityEngine;
using UnityEngine.UI;

namespace MedievalDefense.Presentation
{
    public sealed class M2DebugController : MonoBehaviour, IPlacementInputController
    {
        private static Material circleMaterial;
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
        [SerializeField] private Text statisticsText;
        [SerializeField] private Text selectedText;
        [SerializeField] private int startingCastleHealth = 20;
        [SerializeField] private float groupInterval = 0.35f;
        [SerializeField] private int groupSize = 10;
        [SerializeField] private int initialEnemyPoolCapacity = 24;
        [SerializeField] private int initialProjectilePoolCapacity = 32;
        [SerializeField] private float roadHalfWidth = 0.25f;
        [SerializeField] private Rect buildableBounds = new Rect(-2.55f, -3.35f, 5.1f, 7.0f);
        [SerializeField] private Rect staticObstacle = new Rect(1.25f, 1.05f, 0.5f, 0.55f);

        private readonly Dictionary<int, GameObject> enemyViews = new Dictionary<int, GameObject>();
        private readonly Dictionary<int, float> enemyHealth = new Dictionary<int, float>();
        private readonly Stack<GameObject> freeEnemyViews = new Stack<GameObject>();
        private readonly Dictionary<int, GameObject> towerViews = new Dictionary<int, GameObject>();
        private readonly Dictionary<int, GameObject> projectileViews = new Dictionary<int, GameObject>();
        private readonly Stack<GameObject> freeProjectileViews = new Stack<GameObject>();
        private CombatSession combat;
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

        public CombatSession Combat => combat;
        public EnemySession Enemies => combat.Enemies;
        public TowerDefinition Archer => archer;
        public TowerDefinition Cannon => cannon;
        public TowerDefinition PendingTower => pendingTower;
        public bool HasPreview => previewHasPosition;
        public Vector2 ProposedPosition => proposedPosition;
        public TowerRuntime SelectedTower => selectedTower;

        public bool TryBeginPointer(int pointerId)
        {
            if (activePointer != int.MinValue && activePointer != pointerId) return false;
            activePointer = pointerId;
            return true;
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
            if (overBattlefield && pendingTower != null)
            {
                ProposeAtScreen(screenPosition);
                ConfirmPlacement();
            }
            if (pendingTower != null) ClearGesturePreview();
        }

        private void Awake()
        {
            if (goblin == null || archer == null || cannon == null || routeA == null || routeB == null ||
                worldCamera == null || squareSprite == null || enemyContainer == null || towerContainer == null ||
                projectileContainer == null || statisticsText == null || selectedText == null)
                throw new InvalidOperationException("M2 scene references are incomplete.");
            var a = routeA.BuildRoute();
            var b = routeB.BuildRoute();
            var enemies = new EnemySession(goblin.ToStats(), a, b, startingCastleHealth, initialEnemyPoolCapacity);
            var placement = new PlacementValidator(buildableBounds, new[] { a, b }, roadHalfWidth,
                new[] { new PlacementCircle(a.Start, 0.4f), new PlacementCircle(b.Start, 0.4f) },
                new PlacementCircle(a.End, 0.55f), new[] { staticObstacle });
            combat = new CombatSession(enemies, placement, initialProjectilePoolCapacity);
            enemies.Spawned += OnEnemySpawned;
            enemies.Removed += OnEnemyRemoved;
            combat.TowerPlaced += OnTowerPlaced;
            combat.TowerRemoved += OnTowerRemoved;
            combat.ProjectileLaunched += OnProjectileLaunched;
            combat.ProjectileRemoved += OnProjectileRemoved;
            Refresh();
        }

        private void Update() => Simulate(Time.unscaledDeltaTime);

        private void OnApplicationFocus(bool focus)
        {
            if (!focus) { activePointer = int.MinValue; ClearGesturePreview(); }
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused) { activePointer = int.MinValue; ClearGesturePreview(); }
        }

        public void Simulate(float deltaTime)
        {
            combat.Tick(deltaTime);
            foreach (var lease in Enemies.Active)
            {
                if (!enemyViews.TryGetValue(lease.Enemy.RuntimeId, out var view)) continue;
                view.transform.position = lease.Enemy.Position;
                var renderer = view.GetComponent<SpriteRenderer>();
                float previous = enemyHealth[lease.Enemy.RuntimeId];
                renderer.color = lease.Enemy.Health < previous ? Color.red : goblin.PlaceholderPrefab.GetComponent<SpriteRenderer>().color;
                enemyHealth[lease.Enemy.RuntimeId] = lease.Enemy.Health;
            }
            foreach (var lease in combat.Projectiles)
                if (projectileViews.TryGetValue(lease.Projectile.RuntimeId, out var view))
                    view.transform.position = lease.Projectile.Position;
            Refresh();
        }

        public void SpawnRouteA() { Enemies.Spawn(0); Refresh(); }
        public void SpawnRouteB() { Enemies.Spawn(1); Refresh(); }
        public void SpawnGroup() { Enemies.QueueGroup(groupSize, groupInterval); Refresh(); }
        public void KillAllEnemies() { Enemies.KillAll(); Refresh(); }

        public void ChooseArcher() => ChooseTower(archer);
        public void ChooseCannon() => ChooseTower(cannon);
        public void ChooseTower(TowerDefinition definition)
        {
            if (definition == null) throw new ArgumentNullException(nameof(definition));
            CancelPlacement();
            pendingTower = definition;
            ClearSelection();
            Refresh();
        }

        public void BattlefieldPointer(Vector2 screenPosition)
        {
            if (pendingTower != null) ProposeAtScreen(screenPosition);
            else SelectAtScreen(screenPosition);
        }

        public void ProposeAtScreen(Vector2 screenPosition)
        {
            var world = worldCamera.ScreenToWorldPoint(new Vector3(screenPosition.x, screenPosition.y,
                -worldCamera.transform.position.z));
            ProposeAtWorld(world);
        }

        public void ProposeAtWorld(Vector2 position)
        {
            if (pendingTower == null) return;
            if (preview == null) CreatePreview();
            proposedPosition = position;
            previewHasPosition = true;
            preview.transform.position = position;
            var valid = combat.CheckPlacement(pendingTower.ToStats(), position) == PlacementFailure.None;
            var tint = valid ? new Color(0.3f, 1f, 0.45f, 0.58f) : new Color(1f, 0.25f, 0.25f, 0.58f);
            previewRenderer.color = tint;
            previewFootprint.startColor = previewFootprint.endColor = tint;
            previewRange.startColor = previewRange.endColor = tint;
            Refresh();
        }

        public bool ConfirmPlacement()
        {
            if (pendingTower == null || !previewHasPosition) return false;
            if (!combat.TryPlace(pendingTower.ToStats(), proposedPosition, out _, out _))
            {
                ProposeAtWorld(proposedPosition);
                return false;
            }
            CancelPlacement();
            Refresh();
            return true;
        }

        public void CancelPlacement()
        {
            activePointer = int.MinValue;
            pendingTower = null; previewHasPosition = false;
            if (preview != null)
            {
                preview.SetActive(false);
                Destroy(preview);
            }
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
            TowerRuntime found = null;
            float best = float.PositiveInfinity;
            foreach (var tower in combat.Towers)
            {
                float distance = (tower.Position - position).sqrMagnitude;
                float radius = tower.Stats.FootprintRadius + 0.12f;
                if (distance <= radius * radius && distance < best) { found = tower; best = distance; }
            }
            ClearSelection();
            selectedTower = found;
            if (found != null) selectedRange = MakeCircle("Selected Attack Range", towerContainer, found.Position, found.Stats.Range,
                new Color(1f, 0.95f, 0.35f, 0.85f));
            Refresh();
        }

        public bool RemoveSelectedTower()
        {
            if (selectedTower == null) return false;
            var tower = selectedTower;
            ClearSelection();
            bool removed = combat.RemoveTower(tower);
            Refresh();
            return removed;
        }

        public void RemoveSelectedTowerButton() => RemoveSelectedTower();

        public void ResetSession()
        {
            activePointer = int.MinValue;
            CancelPlacement();
            ClearSelection();
            combat.Reset();
            Refresh();
        }

        private void ClearSelection()
        {
            selectedTower = null;
            if (selectedRange != null)
            {
                selectedRange.gameObject.SetActive(false);
                Destroy(selectedRange.gameObject);
            }
            selectedRange = null;
        }

        private void CreatePreview()
        {
            preview = Instantiate(pendingTower.PlaceholderPrefab, towerContainer);
            preview.name = "Placement Preview";
            previewRenderer = preview.GetComponent<SpriteRenderer>();
            previewFootprint = MakeCircle("Footprint", preview.transform, Vector2.zero,
                pendingTower.ToStats().FootprintRadius, Color.green, true);
            previewRange = MakeCircle("Attack Range", preview.transform, Vector2.zero,
                pendingTower.ToStats().Range, Color.green, true);
        }

        private static LineRenderer MakeCircle(string name, Transform parent, Vector2 position, float radius, Color color, bool local = false)
        {
            var obj = new GameObject(name, typeof(LineRenderer));
            obj.transform.SetParent(parent, false);
            obj.transform.position = local ? parent.position : new Vector3(position.x, position.y, 0);
            if (local) obj.transform.localScale = new Vector3(1f / parent.lossyScale.x, 1f / parent.lossyScale.y, 1);
            var line = obj.GetComponent<LineRenderer>();
            line.useWorldSpace = false; line.loop = true; line.positionCount = 48;
            line.widthMultiplier = 0.035f; line.startColor = line.endColor = color;
            if (circleMaterial == null) circleMaterial = new Material(Shader.Find("Sprites/Default"));
            line.sharedMaterial = circleMaterial;
            line.sortingOrder = 12;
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
            view.SetActive(false);
            freeEnemyViews.Push(view);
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
            if (towerViews.Remove(tower.RuntimeId, out var view))
            {
                view.SetActive(false);
                Destroy(view);
            }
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
            view.SetActive(false);
            freeProjectileViews.Push(view);
        }

        private void Refresh()
        {
            if (combat == null) return;
            statisticsText.text = $"CASTLE {Enemies.Castle.Current}/{Enemies.Castle.Maximum}   ENEMIES {Enemies.ActiveCount}   TOWERS {combat.ActiveTowerCount}   SHOTS {combat.ActiveProjectileCount}\n" +
                $"SPAWNED {Enemies.SpawnedCount}   KILLED {Enemies.KilledCount}   REACHED {Enemies.ReachedCount}";
            if (selectedTower != null)
                selectedText.text = $"{selectedTower.Stats.DisplayName}  DMG {selectedTower.Stats.Damage}  INT {selectedTower.Stats.AttackInterval:0.0}s  RANGE {selectedTower.Stats.Range:0.0}  DEALT {selectedTower.TotalDamageDealt:0}";
            else if (pendingTower != null)
                selectedText.text = previewHasPosition ? $"{pendingTower.DisplayName}: {combat.CheckPlacement(pendingTower.ToStats(), proposedPosition)}  •  Release to place" :
                    $"{pendingTower.DisplayName}: tap or drag onto the battlefield";
            else selectedText.text = "Tap a tower to inspect it, or select Archer / Cannon to place.";
        }

        private void OnDestroy()
        {
            if (combat == null) return;
            Enemies.Spawned -= OnEnemySpawned; Enemies.Removed -= OnEnemyRemoved;
            combat.TowerPlaced -= OnTowerPlaced; combat.TowerRemoved -= OnTowerRemoved;
            combat.ProjectileLaunched -= OnProjectileLaunched; combat.ProjectileRemoved -= OnProjectileRemoved;
        }
    }
}

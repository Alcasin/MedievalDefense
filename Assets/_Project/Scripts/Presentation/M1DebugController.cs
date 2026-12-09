using System.Collections.Generic;
using MedievalDefense.Application;
using MedievalDefense.Domain;
using UnityEngine;
using UnityEngine.UI;

namespace MedievalDefense.Presentation
{
    public sealed class M1DebugController : MonoBehaviour
    {
        [SerializeField] private EnemyDefinition goblin;
        [SerializeField] private RouteAuthoring routeA;
        [SerializeField] private RouteAuthoring routeB;
        [SerializeField] private Transform enemyContainer;
        [SerializeField] private Text statisticsText;
        [SerializeField, Min(1)] private int startingCastleHealth = 20;
        [SerializeField, Min(0.01f)] private float groupInterval = 0.35f;
        [SerializeField, Min(1)] private int groupSize = 10;
        [SerializeField, Min(0)] private int initialPoolCapacity = 24;
        private readonly Dictionary<int, GameObject> visible = new Dictionary<int, GameObject>();
        private readonly Stack<GameObject> freeViews = new Stack<GameObject>();
        private EnemySession session;

        public EnemySession Session => session;
        public RouteAuthoring RouteA => routeA;
        public RouteAuthoring RouteB => routeB;
        public EnemyDefinition Goblin => goblin;

        private void Awake()
        {
            if (goblin == null || routeA == null || routeB == null || enemyContainer == null || statisticsText == null)
                throw new System.InvalidOperationException("M1 debug scene references are incomplete.");
            session = new EnemySession(goblin.ToStats(), routeA.BuildRoute(), routeB.BuildRoute(), startingCastleHealth, initialPoolCapacity);
            session.Spawned += OnSpawned;
            session.Removed += OnRemoved;
            Refresh();
        }

        private void Update() => Simulate(Time.unscaledDeltaTime);

        public void Simulate(float deltaTime)
        {
            session.Tick(deltaTime);
            foreach (var lease in session.Active)
            {
                if (visible.TryGetValue(lease.Enemy.RuntimeId, out var view))
                    view.transform.position = lease.Enemy.Position;
            }
            Refresh();
        }

        public void SpawnRouteA() { session.Spawn(0); Refresh(); }
        public void SpawnRouteB() { session.Spawn(1); Refresh(); }
        public void SpawnGroup() { session.QueueGroup(groupSize, groupInterval); Refresh(); }
        public void DamageFirst() { session.DamageFirstActive(10); Refresh(); }
        public void KillAll() { session.KillAll(); Refresh(); }
        public void ResetSession() { session.Reset(); Refresh(); }

        private void OnSpawned(EnemyLease lease)
        {
            var view = freeViews.Count > 0 ? freeViews.Pop() : Instantiate(goblin.PlaceholderPrefab, enemyContainer);
            view.name = "Goblin " + lease.Enemy.RuntimeId;
            view.transform.position = lease.Enemy.Position;
            view.transform.rotation = Quaternion.identity;
            view.transform.localScale = goblin.PlaceholderPrefab.transform.localScale;
            var renderer = view.GetComponent<SpriteRenderer>();
            if (renderer != null) renderer.color = goblin.PlaceholderPrefab.GetComponent<SpriteRenderer>().color;
            view.SetActive(true);
            visible.Add(lease.Enemy.RuntimeId, view);
        }

        private void OnRemoved(EnemyLease lease, EnemyOutcome outcome)
        {
            if (!visible.Remove(lease.Enemy.RuntimeId, out var view)) return;
            view.SetActive(false);
            view.transform.position = enemyContainer.position;
            freeViews.Push(view);
        }

        private void Refresh()
        {
            statisticsText.text = $"CASTLE  {session.Castle.Current}/{session.Castle.Maximum}     ACTIVE  {session.ActiveCount}\n" +
                                  $"SPAWNED  {session.SpawnedCount}     KILLED  {session.KilledCount}     REACHED  {session.ReachedCount}\n" +
                                  $"POOL  {session.Pool.Available} free / {session.Pool.Capacity} total     QUEUED  {session.PendingCount}";
        }

        private void OnDestroy()
        {
            if (session == null) return;
            session.Spawned -= OnSpawned;
            session.Removed -= OnRemoved;
        }
    }
}


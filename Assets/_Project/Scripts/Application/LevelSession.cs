using System;
using System.Collections.Generic;
using MedievalDefense.Domain;
using UnityEngine;

namespace MedievalDefense.Application
{
    public enum LevelState { Initialization, Preparation, Combat, TacticalPause, WaveComplete, Victory, Defeat }
    public enum PurchaseFailure { None, InvalidState, UnknownTower, Unaffordable, InvalidPlacement, CreationFailed }
    public enum UpgradeFailure { None, InvalidState, InvalidTower, InvalidTransition, Unaffordable }

    public sealed class LevelSession
    {
        private readonly LevelPlan plan;
        private readonly Dictionary<TowerRuntime, int> investments = new Dictionary<TowerRuntime, int>();
        private WaveScheduler wave;
        private GoldWallet wallet;
        private int nextWaveIndex;
        private int purchaseSerial;
        private bool autoStartReady;
        private readonly List<TowerRuntime> soldTowers = new List<TowerRuntime>();

        public EnemySession Enemies { get; }
        public CombatSession Combat { get; }
        public SimulationClock Clock { get; } = new SimulationClock();
        public GoldWallet Wallet => wallet;
        public WaveScheduler Wave => wave;
        public LevelState State { get; private set; } = LevelState.Initialization;
        public bool AutoStart { get; private set; }
        public int CurrentWaveIndex => nextWaveIndex;
        public int CurrentWaveNumber => Math.Min(nextWaveIndex + 1, plan.Waves.Length);
        public int TotalWaves => plan.Waves.Length;
        public int CompletedWaves { get; private set; }
        public int TowersPurchased { get; private set; }
        public int TowersSold { get; private set; }
        public int UpgradesPurchased { get; private set; }
        public UpgradeCatalog Upgrades => plan.Upgrades;
        public float ActualDamageDealt
        {
            get
            {
                float total = 0;
                foreach (var tower in Combat.Towers) total += tower.TotalDamageDealt;
                foreach (var tower in soldTowers) total += tower.TotalDamageDealt;
                return total;
            }
        }
        public WavePlan UpcomingWave => State == LevelState.Preparation && nextWaveIndex < plan.Waves.Length ? plan.Waves[nextWaveIndex] : null;
        public event Action<LevelState> StateChanged;
        public event Action<TowerRuntime> TowerPurchased;
        public event Action<TowerRuntime> TowerUpgraded;
        public event Action<Vector2, int> KillRewardCredited;
        public event Action<int> WaveRewardCredited;

        public LevelSession(LevelPlan plan, Route routeA, Route routeB, PlacementValidator placement,
            int enemyPoolCapacity = 24, int projectilePoolCapacity = 32, int startingBonusGold = 0)
        {
            this.plan = plan ?? throw new ArgumentNullException(nameof(plan));
            if (routeA == null || routeB == null) throw new ArgumentNullException(nameof(routeA));
            var defaultEnemy = plan.Waves[0].Groups[0].Enemy;
            Enemies = new EnemySession(defaultEnemy, routeA, routeB, plan.StartingCastleHealth, enemyPoolCapacity);
            Combat = new CombatSession(Enemies, placement, projectilePoolCapacity);
            Enemies.Removed += OnEnemyRemoved;
            Enemies.Castle.Depleted += OnCastleDepleted;
            Retry(startingBonusGold);
        }

        public bool CanManageTowers => State == LevelState.Preparation || State == LevelState.Combat || State == LevelState.TacticalPause;
        public bool IsTowerAvailable(string towerId) => plan.TryGetTower(towerId, out _);
        public bool CanStartWave => State == LevelState.Preparation && nextWaveIndex < plan.Waves.Length;

        public bool StartWave()
        {
            if (!CanStartWave || wave.IsActive) return false;
            wave = new WaveScheduler();
            if (!wave.Start(plan.Waves[nextWaveIndex])) return false;
            autoStartReady = false;
            SetState(LevelState.Combat);
            return true;
        }

        public bool SetAutoStart(bool enabled)
        {
            if (State == LevelState.Victory || State == LevelState.Defeat) return false;
            AutoStart = enabled; return true;
        }

        public bool SetSpeed(int speed) => State != LevelState.Victory && State != LevelState.Defeat && Clock.SetSpeed(speed);

        public bool Pause()
        {
            if (State != LevelState.Combat) return false;
            SetState(LevelState.TacticalPause); return true;
        }

        public bool Resume()
        {
            if (State != LevelState.TacticalPause) return false;
            SetState(LevelState.Combat); return true;
        }

        public int AdvanceFrame(float unscaledDeltaTime)
        {
            if (float.IsNaN(unscaledDeltaTime) || float.IsInfinity(unscaledDeltaTime) || unscaledDeltaTime < 0)
                throw new ArgumentOutOfRangeException(nameof(unscaledDeltaTime));
            if (State == LevelState.Preparation && AutoStart && autoStartReady && CompletedWaves > 0)
                StartWave();
            return State == LevelState.Combat ? Clock.AdvanceFrame(unscaledDeltaTime, FixedTick) : 0;
        }

        private bool FixedTick(float deltaTime)
        {
            wave.Tick(deltaTime, group => Enemies.Spawn(group.RouteIndex, group.Enemy));
            if (State == LevelState.Defeat) return false;
            Combat.Tick(deltaTime, () => State == LevelState.Defeat);
            if (State == LevelState.Defeat) return false;
            if (!wave.IsResolved) return true;
            if (!wave.Complete()) return true;
            CompletedWaves++;
            SetState(LevelState.WaveComplete);
            int completionReward = plan.Waves[nextWaveIndex].CompletionReward;
            if (!wallet.TryCredit(completionReward, "wave:" + nextWaveIndex))
                throw new InvalidOperationException("Wave reward could not be credited.");
            if (completionReward > 0) WaveRewardCredited?.Invoke(completionReward);
            nextWaveIndex++;
            Clock.ClearAccumulator();
            if (nextWaveIndex >= plan.Waves.Length)
            {
                SetState(LevelState.Victory);
                return false;
            }
            autoStartReady = true;
            SetState(LevelState.Preparation);
            return false;
        }

        public bool TryPurchase(string towerId, Vector2 position, out TowerRuntime tower, out PurchaseFailure failure)
        {
            tower = null;
            if (!CanManageTowers) { failure = PurchaseFailure.InvalidState; return false; }
            if (!plan.TryGetTower(towerId, out var stats)) { failure = PurchaseFailure.UnknownTower; return false; }
            if (Combat.CheckPlacement(stats, position) != PlacementFailure.None)
            { failure = PurchaseFailure.InvalidPlacement; return false; }
            if (!wallet.CanSpend(stats.PurchasePrice)) { failure = PurchaseFailure.Unaffordable; return false; }
            try
            {
                if (!Combat.TryPlace(stats, position, out tower, out _))
                { failure = PurchaseFailure.InvalidPlacement; return false; }
            }
            catch
            {
                tower = null; failure = PurchaseFailure.CreationFailed; return false;
            }
            string key = "buy:" + ++purchaseSerial;
            if (!wallet.TrySpend(stats.PurchasePrice, key))
            {
                Combat.RemoveTower(tower);
                tower = null; failure = PurchaseFailure.Unaffordable; return false;
            }
            investments.Add(tower, stats.PurchasePrice);
            TowersPurchased++;
            failure = PurchaseFailure.None;
            TowerPurchased?.Invoke(tower);
            return true;
        }

        public int GetSaleRefund(TowerRuntime tower)
        {
            return tower != null && tower.IsActive && investments.TryGetValue(tower, out var spent)
                ? (int)((long)spent * 70 / 100) : 0;
        }

        public bool TryUpgrade(TowerRuntime tower, int expectedLevel, string expectedPath, string upgradeId, out UpgradeFailure failure)
        {
            if (!CanManageTowers) { failure = UpgradeFailure.InvalidState; return false; }
            if (tower == null || !tower.IsActive || !investments.ContainsKey(tower))
            { failure = UpgradeFailure.InvalidTower; return false; }
            if (plan.Upgrades == null || tower.Level != expectedLevel || tower.Path != (expectedPath ?? "") ||
                !plan.Upgrades.TryGet(upgradeId, out var upgrade) || upgrade.TowerId != tower.Stats.Id ||
                upgrade.Level != expectedLevel + 1 || expectedLevel >= 5 ||
                (expectedLevel < 3 ? upgrade.Path != "" : expectedLevel == 3 ?
                    (upgrade.Path != "A" && upgrade.Path != "B") : upgrade.Path != expectedPath))
            { failure = UpgradeFailure.InvalidTransition; return false; }
            if (!wallet.CanSpend(upgrade.Cost)) { failure = UpgradeFailure.Unaffordable; return false; }
            if (investments[tower] > int.MaxValue - upgrade.Cost)
            { failure = UpgradeFailure.InvalidTransition; return false; }
            // All runtime validation precedes payment; the mutation is deterministic and cannot invoke user callbacks.
            tower.ApplyUpgrade(upgrade.Stats, upgrade.Level, upgrade.Path, upgrade.Id);
            string key = "upgrade:" + tower.RuntimeId + ":" + upgrade.Level;
            if (!wallet.TrySpend(upgrade.Cost, key))
                throw new InvalidOperationException("Validated upgrade payment failed.");
            investments[tower] += upgrade.Cost;
            UpgradesPurchased++;
            failure = UpgradeFailure.None;
            TowerUpgraded?.Invoke(tower);
            return true;
        }

        public int GetInvestment(TowerRuntime tower) =>
            tower != null && investments.TryGetValue(tower, out var amount) ? amount : 0;

        public bool TrySell(TowerRuntime tower, out int refund)
        {
            refund = 0;
            if (!CanManageTowers || tower == null || !tower.IsActive || !investments.TryGetValue(tower, out var spent)) return false;
            int amount = (int)((long)spent * 70 / 100);
            string key = "sell:" + tower.RuntimeId;
            if (wallet.HasTransaction(key) || !wallet.CanCredit(amount) || !Combat.RemoveTower(tower)) return false;
            if (!wallet.TryCredit(amount, key)) throw new InvalidOperationException("Sale refund could not be credited.");
            soldTowers.Add(tower);
            investments.Remove(tower);
            TowersSold++; refund = amount;
            return true;
        }

        public void Retry() => Retry(0);

        public void Retry(int startingBonusGold)
        {
            if (wave != null) wave.Stop();
            Combat.Reset();
            wave = new WaveScheduler();
            wallet = new GoldWallet(plan.StartingGold, startingBonusGold);
            Clock.Reset();
            nextWaveIndex = 0; purchaseSerial = 0; autoStartReady = false; AutoStart = false;
            CompletedWaves = 0; TowersPurchased = 0; TowersSold = 0; UpgradesPurchased = 0; soldTowers.Clear();
            investments.Clear();
            SetState(LevelState.Preparation);
        }

        private void OnEnemyRemoved(EnemyLease lease, EnemyOutcome outcome)
        {
            wave?.OnEnemyRemoved(lease, outcome);
            if (outcome != EnemyOutcome.Died || State != LevelState.Combat) return;
            int reward = lease.Enemy.KillReward;
            if (!wallet.TryCredit(reward, "kill:" + lease.Enemy.RuntimeId + ":" + lease.Generation))
                throw new InvalidOperationException("Kill reward could not be credited.");
            if (reward > 0) KillRewardCredited?.Invoke(lease.Enemy.Position, reward);
        }

        private void OnCastleDepleted()
        {
            if (State == LevelState.Victory || State == LevelState.Defeat || State == LevelState.Initialization) return;
            wave?.Stop();
            Clock.ClearAccumulator();
            SetState(LevelState.Defeat);
        }

        private void SetState(LevelState state)
        {
            if (State == state) return;
            State = state;
            if (state == LevelState.WaveComplete) Combat.CancelPendingClusters();
            if (state == LevelState.Victory || state == LevelState.Defeat)
            {
                Combat.ClearBeams();
                Combat.CancelProjectiles();
            }
            StateChanged?.Invoke(state);
        }
    }
}

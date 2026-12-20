using MedievalDefense.Application;
using MedievalDefense.Domain;
using UnityEngine;

namespace MedievalDefense.Presentation
{
    // Observes committed simulation events; no audio callback changes gameplay state.
    [DefaultExecutionOrder(1100)]
    public sealed class BattleAudioBridge : MonoBehaviour
    {
        private M3GameController gameplay;
        private CampaignBattleController campaign;
        private LevelSession session;
        private GameAudio audioSystem;
        private int lastReached;
        private bool bossActive;
        private int lastWaveCue = -1;
        private void Start()
        {
            gameplay = FindFirstObjectByType<M3GameController>();
            campaign = FindFirstObjectByType<CampaignBattleController>();
            if (gameplay == null || campaign == null || gameplay.Session == null) return;
            session = gameplay.Session;
            gameplay.TowerChosen += OnTowerChosen;
            audioSystem = GameAudio.Ensure();
            gameplay.Retrying += audioSystem.StopBattleEffects;
            audioSystem.SetMusic(GameAudio.RegionMusic(campaign.LevelId));
            session.StateChanged += OnState;
            session.TowerPurchased += OnPurchased;
            session.TowerUpgraded += OnUpgraded;
            session.Combat.ProjectileLaunched += OnLaunch;
            session.Combat.ProjectileRemoved += OnProjectileRemoved;
            session.Combat.AreaTriggered += OnArea;
            session.Combat.ChainJumped += OnChainJumped;
            session.Combat.TowerRemoved += OnTowerRemoved;
            session.Enemies.Removed += OnEnemyRemoved;
            session.Enemies.BossPhaseChanged += OnBossPhase;
        }
        private void Update()
        {
            if (session == null || audioSystem == null) return;
            if (session.State != LevelState.Combat) return;
            int reached = session.Enemies.ReachedCount;
            if (reached > lastReached) audioSystem.Play(AudioCue.Castle);
            lastReached = reached;
            bool active = false;
            foreach (var enemy in session.Enemies.Active)
                if (enemy.Enemy.IsBoss) { active = true; break; }
            if (active && !bossActive)
            {
                audioSystem.Play(AudioCue.BossSpawn);
                audioSystem.SetMusic("boss");
            }
            else if (!active && bossActive) audioSystem.SetMusic(GameAudio.RegionMusic(campaign.LevelId));
            bossActive = active;
            SyncBeam();
        }

        private readonly System.Collections.Generic.List<EnemyLease> targets = new System.Collections.Generic.List<EnemyLease>();
        private readonly System.Collections.Generic.List<int> stages = new System.Collections.Generic.List<int>();

        private void SyncBeam()
        {
            if (session.State == LevelState.Combat)
                for (int i = 0; i < session.Combat.Towers.Count; i++)
                {
                    var tower = session.Combat.Towers[i];
                    if (tower.Stats.Id != "inferno" || session.Combat.GetBeamTargets(tower, targets, stages) == 0) continue;
                    audioSystem.Play(AudioCue.Inferno);
                    return;
                }
            audioSystem.StopCue(AudioCue.Inferno);
        }
        private void OnState(LevelState state)
        {
            if (audioSystem == null) return;
            if (state == LevelState.Combat && session.CurrentWaveIndex != lastWaveCue)
            { lastWaveCue = session.CurrentWaveIndex; audioSystem.Play(AudioCue.Wave); }
            if (state != LevelState.Combat) audioSystem.StopCue(AudioCue.Inferno);
            if (state == LevelState.Victory || state == LevelState.Defeat)
            {
                audioSystem.StopEffects();
                audioSystem.SetMusic(null);
                audioSystem.Play(state == LevelState.Defeat ? AudioCue.Defeat :
                    campaign.LevelId == "ashlands_04" && CampaignRuntime.Progression.IsComplete ?
                        AudioCue.CampaignComplete : AudioCue.Victory);
            }
            else if (state == LevelState.Preparation)
            {
                if (session.CompletedWaves == 0) { lastWaveCue = -1; lastReached = 0; bossActive = false; }
                if (audioSystem.MusicId == "boss" || string.IsNullOrEmpty(audioSystem.MusicId))
                    audioSystem.SetMusic(GameAudio.RegionMusic(campaign.LevelId));
            }
        }
        private void OnPurchased(TowerRuntime tower) => audioSystem?.Play(AudioCue.Build);
        private void OnTowerChosen(TowerDefinition tower) => audioSystem?.Play(AudioCue.Select);
        private void OnUpgraded(TowerRuntime tower) => audioSystem?.Play(AudioCue.Upgrade);
        private void OnLaunch(ProjectileLease lease) => audioSystem?.Play(GameAudio.TowerCue(lease.Projectile.Source.Stats.Id));
        private void OnProjectileRemoved(ProjectileLease lease, ProjectileOutcome outcome)
        {
            if (outcome == ProjectileOutcome.Impact && lease.Projectile.Source.Stats.Id != "bomb") audioSystem?.Play(AudioCue.Impact);
        }
        private void OnArea(Vector2 center, float radius, AttackBehavior behavior) =>
            audioSystem?.Play(behavior == AttackBehavior.FrostBurst ? AudioCue.Frost : AudioCue.Explosion);
        private void OnChainJumped(Vector2 from, Vector2 to) => audioSystem?.Play(AudioCue.Tesla);
        private void OnTowerRemoved(TowerRuntime tower)
        {
            if (tower.Stats.Id != "inferno" || session == null) return;
            if (audioSystem != null) SyncBeam();
        }
        private void OnEnemyRemoved(EnemyLease lease, EnemyOutcome outcome)
        {
            if (outcome == EnemyOutcome.Died && session.State == LevelState.Combat)
                audioSystem?.Play(GameAudio.DeathCue(lease.Enemy.EnemyId));
        }
        private void OnBossPhase(EnemyLease lease, BossPhase phase)
        {
            if (phase == BossPhase.Enraged) audioSystem?.Play(AudioCue.BossEnraged);
            else if (phase == BossPhase.Berserk) audioSystem?.Play(AudioCue.BossBerserk);
        }
        private void OnDestroy()
        {
            if (session == null) return;
            if (audioSystem != null) audioSystem.StopCue(AudioCue.Inferno);
            session.StateChanged -= OnState;
            if (gameplay != null)
            {
                gameplay.TowerChosen -= OnTowerChosen;
                if (audioSystem != null) gameplay.Retrying -= audioSystem.StopBattleEffects;
            }
            session.TowerPurchased -= OnPurchased;
            session.TowerUpgraded -= OnUpgraded;
            session.Combat.ProjectileLaunched -= OnLaunch;
            session.Combat.ProjectileRemoved -= OnProjectileRemoved;
            session.Combat.AreaTriggered -= OnArea;
            session.Combat.ChainJumped -= OnChainJumped;
            session.Combat.TowerRemoved -= OnTowerRemoved;
            session.Enemies.Removed -= OnEnemyRemoved;
            session.Enemies.BossPhaseChanged -= OnBossPhase;
        }
    }
}

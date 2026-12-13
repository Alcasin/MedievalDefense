using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using MedievalDefense.Application;
using MedievalDefense.Domain;
using UnityEditor;
using UnityEngine;

namespace MedievalDefense.Editor
{
    // Runs authored campaign plans with temporary, in-memory value substitutions.
    // It never edits ScriptableObjects, scenes, player saves, or gameplay code.
    public static class M9BalanceTrialRunner
    {
        private const string CampaignPath = "Assets/_Project/Data/M7_Campaign/M7_Campaign.asset";
        private static readonly string[] TrialLevels =
            { "frostlands_01", "frostlands_03", "frostlands_04", "ashlands_02", "ashlands_04" };
        private static readonly Vector2[] Grid = BuildGrid();

        private sealed class Trial
        {
            public string Id, Kind, Level, Strategy;
            public int BossHealth;
            public float StartFactor = 1, RewardFactor = 1;
            public long[] StageCaps;
            public bool UseProductionBoss;
        }

        private sealed class Result
        {
            public Trial Trial;
            public string State;
            public int Waves, Kills, Arrivals, Health, Stars, Towers, Upgrades, BeforeFinal, FinalGold;
            public int FinalKillGold, FinalRewardGold;
            public float CoverageSum, CoverageUnique;
            public string Placements, WaveTowers, WaveUpgrades;
            public long Spent, Earned, BossSpawnInvestment;
            public int BossSpawnGold, BossOutcome, BossHasteTicks, BossActualHealth;
            public float BossSpawn, BossEnd, BossProgress, BossRemaining, BossSlowSeconds, BossFreezeSeconds;
            public float NormalSeconds, EnragedSeconds, BerserkSeconds;
            public string BossTowerDamage, WaveGold, WaveSpending;
            public long[] StageSpending;
            public float Duration;
        }

        [MenuItem("Medieval Defense/Run M9-B Balance Trials")]
        public static void Run()
        {
            var campaign = AssetDatabase.LoadAssetAtPath<CampaignDefinition>(CampaignPath);
            if (campaign == null) throw new InvalidOperationException("Campaign asset missing.");
            var levels = campaign.Validate().ToDictionary(l => l.LevelId);
            string output = Path.GetFullPath(Path.Combine(UnityEngine.Application.dataPath, "..", "Docs", "Balance"));
            Directory.CreateDirectory(output);
            var all = new List<Result>();
            var baseline = new Dictionary<string, Result>();
            foreach (var level in campaign.Validate())
            {
                var t = new Trial { Id = "baseline_" + level.LevelId, Kind = "baseline", Level = level.LevelId,
                    Strategy = "validated", BossHealth = 1500 };
                var r = Simulate(level, t); all.Add(r); baseline.Add(level.LevelId, r);
            }
            foreach (var levelId in new[] { "greenlands_04", "frostlands_04", "ashlands_04" })
            {
                int[] health = levelId == "greenlands_04" ? new[] { 1500 } :
                    levelId == "frostlands_04" ? new[] { 2000, 2500, 3000 } : new[] { 3000, 4000, 5000 };
                foreach (int hp in health)
                    if (hp != 1500) all.Add(Simulate(levels[levelId], new Trial { Id = "boss_" + levelId + "_" + hp,
                        Kind = "boss", Level = levelId, Strategy = "validated", BossHealth = hp }));
            }
            foreach (int hp in new[] { 1500, 3000, 4000, 5000 })
                all.Add(Simulate(levels["ashlands_04"], new Trial { Id = "boss_no_inferno_" + hp,
                    Kind = "boss_alternative", Level = "ashlands_04", Strategy = "no_inferno", BossHealth = hp }));
            foreach (int hp in new[] { 2500, 3000 })
                all.Add(Simulate(levels["frostlands_04"], new Trial { Id = "boss_tesla_no_inferno_" + hp,
                    Kind = "boss_alternative", Level = "frostlands_04", Strategy = "tesla_heavy", BossHealth = hp,
                    StageCaps = baseline["frostlands_04"].StageSpending }));
            foreach (int hp in new[] { 3250, 3500 })
                all.Add(Simulate(levels["ashlands_04"], new Trial { Id = "boss_ashlands_04_" + hp,
                    Kind = "boss", Level = "ashlands_04", Strategy = "validated", BossHealth = hp }));
            foreach (string levelId in new[] { "frostlands_01", "ashlands_02", "ashlands_03", "ashlands_04" })
            {
                foreach (int pct in new[] { 90, 85 })
                    all.Add(Simulate(levels[levelId], new Trial { Id = "start_" + levelId + "_" + pct,
                        Kind = "economy_start", Level = levelId, Strategy = "validated", BossHealth = 1500,
                        StartFactor = pct/100f }));
                foreach (int pct in new[] { 90, 85, 80 })
                    all.Add(Simulate(levels[levelId], new Trial { Id = "reward_" + levelId + "_" + pct,
                        Kind = "economy_reward", Level = levelId, Strategy = "validated", BossHealth = 1500,
                        RewardFactor = pct/100f }));
            }
            foreach (string levelId in TrialLevels)
                foreach (string strategy in new[] { "tesla_heavy", "inferno_heavy", "physical", "magical", "support", "no_inferno", "base_only", "upgrade_heavy" })
                {
                    if (levelId == "frostlands_01" && (strategy == "inferno_heavy" || strategy == "no_inferno")) continue;
                    if (strategy == "no_inferno" && levelId != "ashlands_04") continue;
                    if ((strategy == "base_only" || strategy == "upgrade_heavy") &&
                        levelId != "frostlands_01" && levelId != "frostlands_04" && levelId != "ashlands_04") continue;
                    all.Add(Simulate(levels[levelId], new Trial { Id = "strategy_" + levelId + "_" + strategy,
                        Kind = "strategy", Level = levelId, Strategy = strategy, BossHealth = 1500,
                        StageCaps = baseline[levelId].StageSpending }));
                }
            foreach (string levelId in new[] { "frostlands_04", "ashlands_04" })
                foreach (string strategy in new[] { "tesla_heavy", "inferno_heavy", "physical", "magical", "support" })
                    all.Add(Simulate(levels[levelId], new Trial { Id = "candidate_strategy_" + levelId + "_" + strategy,
                        Kind = "candidate_strategy", Level = levelId, Strategy = strategy,
                        BossHealth = levelId == "frostlands_04" ? 2500 : 3000,
                        StageCaps = baseline[levelId].StageSpending }));
            foreach (var combo in new[] {
                new Trial { Id="combo_frostlands_04_boss2500_reward90",Kind="combination",Level="frostlands_04",Strategy="validated",BossHealth=2500,RewardFactor=.9f },
                new Trial { Id="combo_ashlands_04_boss3000_start90",Kind="combination",Level="ashlands_04",Strategy="validated",BossHealth=3000,StartFactor=.9f },
                new Trial { Id="combo_ashlands_04_boss3000_reward90",Kind="combination",Level="ashlands_04",Strategy="validated",BossHealth=3000,RewardFactor=.9f },
                new Trial { Id="combo_ashlands_04_boss3000_start90_reward90",Kind="combination",Level="ashlands_04",Strategy="validated",BossHealth=3000,StartFactor=.9f,RewardFactor=.9f },
                new Trial { Id="combo_ashlands_04_boss3000_no_inferno_start90",Kind="combination",Level="ashlands_04",Strategy="no_inferno",BossHealth=3000,StartFactor=.9f }
            }) all.Add(Simulate(levels[combo.Level],combo));
            Export(Path.Combine(output, "m9b_campaign_trials.csv"), all);
            ExportWave(Path.Combine(output, "m9b_wave_gold.csv"), all);
            Debug.Log("M9-B completed " + all.Count + " authored campaign trial runs.");
        }

        [MenuItem("Medieval Defense/Run M9-C Production Validation")]
        public static void RunProduction()
        {
            var campaign = AssetDatabase.LoadAssetAtPath<CampaignDefinition>(CampaignPath);
            if (campaign == null) throw new InvalidOperationException("Campaign asset missing.");
            var levels = campaign.Validate();
            var results = new List<Result>();
            var byId = levels.ToDictionary(l => l.LevelId);
            foreach (var level in levels)
            {
                int hp = level.LevelId == "frostlands_04" ? 2500 : level.LevelId == "ashlands_04" ? 3000 : 1500;
                results.Add(Simulate(level,new Trial { Id="production_"+level.LevelId,Kind="production",
                    Level=level.LevelId,Strategy="validated",BossHealth=hp,UseProductionBoss=true }));
            }
            foreach (var pair in new[] { new { Level="frostlands_04", Strategy="tesla_heavy", Health=2500 },
                new { Level="ashlands_04", Strategy="no_inferno", Health=3000 } })
            {
                long[] caps = pair.Level == "frostlands_04" ?
                    results.First(r=>r.Trial.Level==pair.Level).StageSpending : null;
                results.Add(Simulate(byId[pair.Level],new Trial { Id="production_"+pair.Level+"_"+pair.Strategy,
                    Kind="production_alternative",Level=pair.Level,Strategy=pair.Strategy,
                    BossHealth=pair.Health,UseProductionBoss=true,StageCaps=caps }));
            }
            foreach (var r in results)
            {
                int expected = r.Trial.Level == "frostlands_04" ? 2500 :
                    r.Trial.Level == "ashlands_04" ? 3000 : r.Trial.Level == "greenlands_04" ? 1500 : 0;
                if (expected > 0 && (r.BossActualHealth != expected || r.BossOutcome != 1 ||
                    r.State != LevelState.Victory.ToString()))
                    throw new InvalidOperationException("Production boss validation failed: " + r.Trial.Id);
                if (expected == 0 && r.State != LevelState.Victory.ToString())
                    throw new InvalidOperationException("Production campaign level failed: " + r.Trial.Id);
            }
            string output = Path.GetFullPath(Path.Combine(UnityEngine.Application.dataPath,"..","Docs","Balance"));
            Directory.CreateDirectory(output);
            Export(Path.Combine(output,"m9c_production_validation.csv"),results);
            ExportWave(Path.Combine(output,"m9c_wave_gold.csv"),results);
            Debug.Log("M9-C completed " + results.Count + " production-content normal-play validations.");
        }

        private static Result Simulate(CampaignLevelDefinition level, Trial trial)
        {
            level.Map.BuildRoutes(out var routeA, out var routeB);
            var source = level.Battle.ToPlan(routeA, routeB);
            var plan = Adjust(source, trial);
            var session = new LevelSession(plan, routeA, routeB, level.Map.CreatePlacement());
            var result = new Result { Trial = trial, BeforeFinal = -1, BossSpawn = -1, BossEnd = -1, BossOutcome = -1 };
            var waveGold = new List<int>(); var waveSpending = new List<long>();
            var waveTowers = new List<int>(); var waveUpgrades = new List<int>();
            var boss = default(EnemyLease);
            var towerAtBoss = new Dictionary<TowerRuntime,float>();
            float time = 0, lastSample = 0, phaseStart = 0;
            BossPhase phase = BossPhase.Normal;
            session.Enemies.Spawned += lease =>
            {
                if (!lease.Enemy.IsBoss) return;
                boss = lease; result.BossSpawn = (float)session.Clock.SimulationTime;
                result.BossActualHealth = Mathf.RoundToInt(lease.Enemy.MaximumHealth);
                phaseStart = result.BossSpawn; lastSample = result.BossSpawn; phase = BossPhase.Normal;
                result.BossSpawnGold = session.Wallet.Current;
                result.BossSpawnInvestment = session.Wallet.TotalSpent;
                foreach (var tower in session.Combat.Towers) towerAtBoss[tower] = tower.TotalDamageDealt;
            };
            session.Enemies.Removed += (lease, outcome) =>
            {
                if (!lease.Enemy.IsBoss || outcome == EnemyOutcome.None) return;
                result.BossEnd = (float)session.Clock.SimulationTime;
                AddPhase(result,phase,result.BossEnd-phaseStart);
                result.BossOutcome = outcome == EnemyOutcome.Died ? 1 : 0;
                result.BossProgress = lease.Enemy.DistanceTravelled;
                result.BossRemaining = lease.Enemy.RemainingDistance;
                var contributions = new Dictionary<string,float>();
                foreach (var tower in session.Combat.Towers)
                {
                    towerAtBoss.TryGetValue(tower,out float before);
                    contributions.TryGetValue(tower.Stats.Id,out float total);
                    contributions[tower.Stats.Id] = total + tower.TotalDamageDealt - before;
                }
                result.BossTowerDamage = string.Join(";", contributions.OrderBy(p => p.Key).Select(p => p.Key + ":" + F(p.Value)));
            };
            session.Enemies.BossPhaseChanged += (lease, next) =>
            {
                if (!lease.Enemy.IsBoss) return;
                float now = (float)session.Clock.SimulationTime;
                AddPhase(result,phase,now-phaseStart);
                phase = next; phaseStart = now;
            };
            Spend(level,session,trial,0);
            waveGold.Add(session.Wallet.Current); waveSpending.Add(session.Wallet.TotalSpent);
            waveTowers.Add(session.TowersPurchased); waveUpgrades.Add(session.UpgradesPurchased);
            session.SetSpeed(3);
            for (int w = 0; w < plan.Waves.Length && session.State == LevelState.Preparation; w++)
            {
                if (w == plan.Waves.Length-1) result.BeforeFinal = session.Wallet.Current;
                if (!session.StartWave()) throw new InvalidOperationException("Wave start failed: " + trial.Id);
                int frames = 0;
                while (session.State == LevelState.Combat && frames++ < 4000)
                {
                    session.AdvanceFrame(.1f);
                    time = (float)session.Clock.SimulationTime;
                    if (boss.IsCurrent && boss.Enemy.State == EnemyLifecycle.Alive)
                    {
                        float dt = time - lastSample;
                        if (boss.Enemy.ActiveSlowCount > 0) result.BossSlowSeconds += dt;
                        if (boss.Enemy.IsFrozen) result.BossFreezeSeconds += dt;
                        if (boss.Enemy.Haste > 0) result.BossHasteTicks++;
                    }
                    lastSample = time;
                }
                if (frames >= 4000) throw new InvalidOperationException("Wave timeout: " + trial.Id + " wave " + (w+1));
                if (session.State == LevelState.Preparation)
                {
                    Spend(level,session,trial,w+1);
                    waveGold.Add(session.Wallet.Current); waveSpending.Add(session.Wallet.TotalSpent);
                    waveTowers.Add(session.TowersPurchased); waveUpgrades.Add(session.UpgradesPurchased);
                }
            }
            result.State = session.State.ToString(); result.Waves = session.CompletedWaves;
            result.Kills = session.Enemies.KilledCount; result.Arrivals = session.Enemies.ReachedCount;
            result.Health = session.Enemies.Castle.Current;
            CampaignStars.TryEvaluate(session.State == LevelState.Victory,result.Health,session.Enemies.Castle.Maximum,out result.Stars);
            result.Towers = session.TowersPurchased; result.Upgrades = session.UpgradesPurchased;
            result.Spent = session.Wallet.TotalSpent; result.Earned = session.Wallet.TotalEarned;
            result.FinalGold = session.Wallet.Current; result.Duration = time;
            result.FinalRewardGold = session.State == LevelState.Victory ? plan.Waves[plan.Waves.Length-1].CompletionReward : 0;
            result.FinalKillGold = result.BeforeFinal < 0 ? -1 : result.FinalGold-result.BeforeFinal-result.FinalRewardGold;
            result.WaveGold = string.Join(";",waveGold); result.WaveSpending = string.Join(";",waveSpending);
            result.WaveTowers = string.Join(";",waveTowers); result.WaveUpgrades = string.Join(";",waveUpgrades);
            result.StageSpending = waveSpending.ToArray();
            result.Placements = string.Join(";",session.Combat.Towers.Select(t=>
                t.Stats.Id+"@"+F(t.Position.x)+":"+F(t.Position.y)+":L"+t.Level+t.Path));
            var routes = level.Map.Routes.Length == 1 ? new[] { routeA } : new[] { routeA,routeB };
            foreach (var route in routes)
                for (float d=0;d<route.TotalLength;d+=.1f)
                {
                    int covered=0; var at=route.EvaluatePosition(d);
                    foreach (var tower in session.Combat.Towers)
                        if (Vector2.Distance(tower.Position,at)<=tower.Stats.Range) covered++;
                    result.CoverageSum += .1f*covered;
                    if (covered>0) result.CoverageUnique += .1f;
                }
            session.Retry();
            return result;
        }

        private static void AddPhase(Result result,BossPhase phase,float seconds)
        {
            if (phase==BossPhase.Normal) result.NormalSeconds += seconds;
            else if (phase==BossPhase.Enraged) result.EnragedSeconds += seconds;
            else result.BerserkSeconds += seconds;
        }

        private static LevelPlan Adjust(LevelPlan source, Trial trial)
        {
            var waves = new WavePlan[source.Waves.Length];
            for (int w = 0; w < waves.Length; w++)
            {
                var original = source.Waves[w];
                var groups = new SpawnPlan[original.Groups.Length];
                for (int g = 0; g < groups.Length; g++)
                {
                    var group = original.Groups[g]; var e = group.Enemy;
                    if (e.IsBoss && !trial.UseProductionBoss && e.MaximumHealth != trial.BossHealth)
                        e = new EnemyStats(e.Id,trial.BossHealth,e.BaseSpeed,e.CastleDamage,e.KillReward,
                            e.PhysicalArmor,e.CollisionRadius,e.RegenerationRate,e.RegenerationDelay,
                            e.AuraRadius,e.AuraHealingRate,e.AuraHaste,e.SlowResistance,e.IsBoss,
                            e.EnrageThreshold,e.BerserkThreshold,e.EnrageSpeedMultiplier,e.BerserkSpeedMultiplier);
                    groups[g] = new SpawnPlan(e,group.Count,group.Interval,group.Delay,group.RouteIndex);
                }
                int reward = w == waves.Length-1 ? original.CompletionReward :
                    Mathf.RoundToInt(original.CompletionReward*trial.RewardFactor);
                waves[w] = new WavePlan(original.Id,reward,groups);
            }
            int start = Mathf.RoundToInt(source.StartingGold*trial.StartFactor);
            return new LevelPlan(source.Id,source.DisplayName,start,source.StartingCastleHealth,
                waves,source.Towers,source.Upgrades == null ? null : source.Upgrades.All.ToArray());
        }

        private static void Spend(CampaignLevelDefinition level, LevelSession session, Trial trial, int stage)
        {
            int regionLevel = int.Parse(level.LevelId.Substring(level.LevelId.Length-2));
            string[] choices;
            int target;
            bool green = level.LevelId.StartsWith("greenlands_",StringComparison.Ordinal);
            bool ash = level.LevelId.StartsWith("ashlands_",StringComparison.Ordinal);
            if (green)
            {
                choices = regionLevel == 4 ? new[] { "cannon","cannon","bomb","frost" } :
                    regionLevel == 3 ? new[] { "cannon","bomb","archer","cannon" } :
                    regionLevel == 2 ? new[] { "archer","cannon","archer" } : new[] { "archer" };
                target = 30;
            }
            else if (trial.Strategy == "validated" || trial.Strategy == "no_inferno" ||
                trial.Strategy == "base_only" || trial.Strategy == "upgrade_heavy")
            {
                if (ash)
                {
                    choices = regionLevel == 1 ? new[] { "cannon","tesla","inferno","frost","ballista","bomb","archer" } :
                        regionLevel == 2 ? new[] { "inferno","cannon","tesla","ballista","frost","bomb","archer" } :
                        regionLevel == 3 ? new[] { "ballista","inferno","tesla","cannon","frost","bomb","archer" } :
                        trial.Strategy == "no_inferno" ? new[] { "ballista","cannon","tesla","bomb","frost","archer" } :
                        new[] { "inferno","ballista","cannon","tesla","frost","bomb","archer" };
                }
                else choices = regionLevel == 1 ? new[] { "tesla","cannon","frost","bomb","tesla","cannon" } :
                    regionLevel == 2 ? new[] { "ballista","tesla","cannon","frost","ballista","bomb" } :
                    regionLevel == 3 ? new[] { "inferno","tesla","cannon","frost","ballista","bomb" } :
                    new[] { "inferno","tesla","cannon","ballista","frost","bomb" };
                target = ash ? 7+stage*(regionLevel==4 ? 2 : 1) : 5+stage*(regionLevel==4 ? 2 : 1);
                if (trial.Strategy == "base_only") target += stage;
                if (trial.Strategy == "upgrade_heavy") target = ash ? 7+stage/2 : 5+stage/2;
            }
            else
            {
                choices = trial.Strategy == "tesla_heavy" ? new[] { "tesla","tesla","cannon","tesla","frost","ballista","bomb","archer" } :
                    trial.Strategy == "inferno_heavy" ? new[] { "inferno","inferno","tesla","inferno","frost","cannon","ballista","archer" } :
                    trial.Strategy == "physical" ? new[] { "cannon","ballista","archer","bomb","cannon","ballista","archer" } :
                    trial.Strategy == "magical" ? new[] { "tesla","inferno","frost","tesla","inferno","frost" } :
                    new[] { "frost","cannon","tesla","frost","ballista","archer","bomb" };
                target = ash ? 7+stage*(regionLevel==4 ? 2 : 1) : 5+stage*(regionLevel==4 ? 2 : 1);
            }
            long cap = trial.StageCaps != null && stage < trial.StageCaps.Length ?
                trial.StageCaps[stage]+Math.Max(150,trial.StageCaps[stage]/10) : long.MaxValue;
            int attempts = 0;
            while (session.TowersPurchased < target && attempts++ < (green ? 30 : ash ? 35 : 40))
            {
                if (green && regionLevel==4 && stage>=2 && TryUpgradeCannon(session,cap)) continue;
                bool bought = false;
                if (green)
                {
                    string type = choices[(session.TowersPurchased+stage)%choices.Length];
                    bought = TryBuy(level,session,type,green,cap) || (type!="archer" && regionLevel<4 && TryBuy(level,session,"archer",green,cap));
                }
                else
                {
                    for (int c = 0; c < choices.Length; c++)
                    {
                        string type = choices[(session.TowersPurchased+c)%choices.Length];
                        if (TryBuy(level,session,type,false,cap)) { bought = true; break; }
                    }
                    if (!bought && !ash) bought = TryBuy(level,session,"archer",false,cap);
                }
                if (!bought) break;
            }
            if (green || trial.Strategy == "base_only" || stage < (ash ? 2 : 3)) return;
            foreach (var tower in session.Combat.Towers)
            {
                int limit = ash ? stage>=10 ? 5 : stage>=7 ? 4 : 3 :
                    stage>=11 ? 5 : stage>=8 ? 4 : 3;
                if (tower.Level>=limit) continue;
                string path = tower.Level==3 ? ash && tower.Stats.Id=="inferno" && tower.Position.x>0 ? "B" : "A" : tower.Path;
                if (!session.Upgrades.TryNext(tower.Stats.Id,tower.Level,path,out var next) ||
                    session.Wallet.Current < next.Cost+100 || session.Wallet.TotalSpent+next.Cost>cap) continue;
                session.TryUpgrade(tower,tower.Level,tower.Path,next.Id,out _);
            }
        }

        private static bool TryUpgradeCannon(LevelSession session,long cap)
        {
            foreach (var tower in session.Combat.Towers)
            {
                if (tower.Stats.Id!="cannon" || tower.Level>=3 ||
                    !session.Upgrades.TryNext("cannon",tower.Level,tower.Path,out var next) ||
                    session.Wallet.Current<next.Cost || session.Wallet.TotalSpent+next.Cost>cap) continue;
                return session.TryUpgrade(tower,tower.Level,tower.Path,next.Id,out _);
            }
            return false;
        }

        private static bool TryBuy(CampaignLevelDefinition level,LevelSession session,string type,bool green,long cap)
        {
            if (!session.IsTowerAvailable(type) || !level.Battle.AvailableTowers.Any(t=>t.TowerId==type)) return false;
            var stats = level.Battle.AvailableTowers.First(t=>t.TowerId==type).ToStats();
            if (session.Wallet.Current<stats.PurchasePrice || session.Wallet.TotalSpent+stats.PurchasePrice>cap) return false;
            level.Map.BuildRoutes(out var a,out var b);
            var routes = green || level.Map.Routes.Length==1 ? new[] { a } : new[] { a,b };
            float best = float.NegativeInfinity; Vector2 point = default;
            foreach (var candidate in Grid)
            {
                if (session.Combat.Placement.Check(candidate,stats.FootprintRadius,session.Combat.Towers)!=PlacementFailure.None) continue;
                float score = 0;
                foreach (var route in routes)
                    for (float d=0;d<route.TotalLength;d+=green ? .3f : .35f)
                    {
                        var at = route.EvaluatePosition(d);
                        if (Vector2.Distance(candidate,at)>stats.Range) continue;
                        int covered = 0;
                        foreach (var existing in session.Combat.Towers)
                            if (Vector2.Distance(existing.Position,at)<=existing.Stats.Range) covered++;
                        score += green ? 1f/(1+covered*.4f) : 1f/(1+covered*covered);
                    }
                if (score>best) {best=score;point=candidate;}
            }
            return best>0 && session.TryPurchase(type,point,out _,out _);
        }

        private static Vector2[] BuildGrid()
        {
            var points = new List<Vector2>();
            for (float x=-2.1f;x<=2.11f;x+=.35f)
                for (float y=-2.9f;y<=3.21f;y+=.35f) points.Add(new Vector2(x,y));
            return points.ToArray();
        }
        private static string F(float x) => x.ToString("0.###",CultureInfo.InvariantCulture);
        private static void Export(string path,List<Result> results)
        {
            var lines = new List<string> { "trial,kind,level,strategy,boss_health,actual_boss_health,start_factor,reward_factor,state,waves,kills,arrivals,castle_health,stars,towers,upgrades,gold_spent,gold_earned,gold_before_final,final_gold,final_wave_kill_gold,final_wave_completion_gold,active_seconds,boss_spawn_seconds,boss_end_seconds,boss_lifetime,boss_outcome,boss_route_progress,boss_remaining_distance,boss_normal_seconds,boss_enraged_seconds,boss_berserk_seconds,boss_slow_seconds,boss_freeze_seconds,boss_haste_samples,boss_spawn_gold,boss_spawn_investment,boss_window_damage_by_tower,route_coverage_sum,route_coverage_unique,final_placements" };
            foreach (var r in results)
                lines.Add(string.Join(",",new[] { r.Trial.Id,r.Trial.Kind,r.Trial.Level,r.Trial.Strategy,r.Trial.BossHealth.ToString(),
                    r.BossActualHealth.ToString(),F(r.Trial.StartFactor),F(r.Trial.RewardFactor),
                    r.State,r.Waves.ToString(),r.Kills.ToString(),r.Arrivals.ToString(),r.Health.ToString(),r.Stars.ToString(),r.Towers.ToString(),
                    r.Upgrades.ToString(),r.Spent.ToString(),r.Earned.ToString(),r.BeforeFinal.ToString(),r.FinalGold.ToString(),
                    r.FinalKillGold.ToString(),r.FinalRewardGold.ToString(),F(r.Duration),
                    F(r.BossSpawn),F(r.BossEnd),F(r.BossEnd<0 ? -1 : r.BossEnd-r.BossSpawn),r.BossOutcome.ToString(),F(r.BossProgress),F(r.BossRemaining),
                    F(r.NormalSeconds),F(r.EnragedSeconds),F(r.BerserkSeconds),F(r.BossSlowSeconds),F(r.BossFreezeSeconds),r.BossHasteTicks.ToString(),
                    r.BossSpawnGold.ToString(),r.BossSpawnInvestment.ToString(),r.BossTowerDamage ?? "",
                    F(r.CoverageSum),F(r.CoverageUnique),r.Placements }));
            File.WriteAllLines(path,lines,new UTF8Encoding(false));
        }
        private static void ExportWave(string path,List<Result> results)
        {
            var lines = new List<string> { "trial,level,pre_wave,wallet_after_preparation,cumulative_spending,towers_purchased,upgrades_purchased" };
            foreach (var r in results)
            {
                var gold = r.WaveGold.Split(';'); var spending = r.WaveSpending.Split(';');
                var towers = r.WaveTowers.Split(';'); var upgrades = r.WaveUpgrades.Split(';');
                for (int i=0;i<gold.Length;i++) lines.Add(string.Join(",",new[] {
                    r.Trial.Id,r.Trial.Level,(i+1).ToString(),gold[i],spending[i],towers[i],upgrades[i] }));
            }
            File.WriteAllLines(path,lines,new UTF8Encoding(false));
        }
    }
}

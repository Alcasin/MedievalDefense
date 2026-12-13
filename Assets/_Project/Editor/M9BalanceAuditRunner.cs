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
    // Development-only extraction. This class never mutates production assets or player saves.
    public static class M9BalanceAuditRunner
    {
        private const string CampaignPath = "Assets/_Project/Data/M7_Campaign/M7_Campaign.asset";
        private static readonly string[] TowerIds = { "archer", "cannon", "bomb", "frost", "tesla", "ballista", "inferno" };
        private static readonly string[] EnemyIds =
            { "goblin", "skeleton", "armored_orc", "stone_golem", "troll", "dark_shaman", "ogre_warlord" };
        private readonly struct Config
        {
            public readonly TowerStats Stats;
            public readonly int Level, Price, UpgradeCost, Investment;
            public readonly string Path;
            public Config(TowerStats stats, int level, string path, int price, int upgradeCost, int investment)
            { Stats = stats; Level = level; Path = path; Price = price; UpgradeCost = upgradeCost; Investment = investment; }
            public string Id => Stats.Id + "_L" + Level + Path;
        }
        private readonly struct Spawn
        {
            public readonly string Enemy;
            public readonly int Count, Route;
            public readonly float Interval, Delay;
            public Spawn(string enemy, int count, float interval, float delay = 0, int route = 0)
            { Enemy = enemy; Count = count; Interval = interval; Delay = delay; Route = route; }
        }
        private sealed class Case
        {
            public string Id;
            public float Duration;
            public bool Stationary;
            public int Geometry;
            public Spawn[] Spawns;
            public Case(string id, float duration, bool stationary, int geometry, params Spawn[] spawns)
            { Id = id; Duration = duration; Stationary = stationary; Geometry = geometry; Spawns = spawns; }
        }
        private static readonly Case[] Cases =
        {
            new Case("single_goblin", 20, true, 0, new Spawn("goblin",1,1)),
            new Case("single_orc", 20, true, 0, new Spawn("armored_orc",1,1)),
            new Case("single_golem", 20, true, 0, new Spawn("stone_golem",1,1)),
            new Case("single_troll", 20, true, 0, new Spawn("troll",1,1)),
            new Case("single_boss", 20, true, 0, new Spawn("ogre_warlord",1,1)),
            new Case("dense_skeleton", 25, false, 0, new Spawn("skeleton",18,.22f)),
            new Case("goblin_swarm", 25, false, 0, new Spawn("goblin",18,.25f)),
            new Case("mixed_swarm", 25, false, 0, new Spawn("goblin",12,.3f),new Spawn("skeleton",12,.25f,1),new Spawn("armored_orc",4,.9f,2)),
            new Case("armored_group", 25, false, 0, new Spawn("armored_orc",8,.7f)),
            new Case("durable_group", 25, false, 0, new Spawn("stone_golem",4,1.1f),new Spawn("troll",4,1.1f,.6f)),
            new Case("supported_orcs", 25, false, 0, new Spawn("dark_shaman",2,2),new Spawn("armored_orc",8,.65f,.5f)),
            new Case("supported_trolls", 25, false, 0, new Spawn("dark_shaman",2,2),new Spawn("troll",7,.7f,.5f)),
            new Case("supported_golems", 25, false, 0, new Spawn("dark_shaman",2,2),new Spawn("stone_golem",6,.8f,.5f)),
            new Case("parallel_mixed", 25, false, 1, new Spawn("skeleton",12,.3f,0,0),new Spawn("goblin",12,.3f,0,1)),
            new Case("separated_mixed", 25, false, 2, new Spawn("skeleton",12,.3f,0,0),new Spawn("goblin",12,.3f,0,1)),
            new Case("short_exposure", 25, false, 3, new Spawn("armored_orc",8,.65f)),
            new Case("turn_mixed", 25, false, 4, new Spawn("goblin",10,.3f),new Spawn("armored_orc",6,.65f,.5f))
        };

        [MenuItem("Medieval Defense/Run M9 Balance Audit")]
        public static void Run()
        {
            string output = Path.GetFullPath(Path.Combine(UnityEngine.Application.dataPath, "..", "Docs", "Balance"));
            Directory.CreateDirectory(output);
            var towerAssets = LoadTowers();
            var enemies = LoadEnemies();
            var configurations = BuildConfigs(towerAssets);
            ExportConfigs(Path.Combine(output, "tower_configurations.csv"), configurations);
            ExportEnemies(Path.Combine(output, "enemy_definitions.csv"), enemies);
            ExportEconomy(Path.Combine(output, "campaign_economy.csv"));
            ExportBosses(Path.Combine(output, "boss_encounters.csv"));
            ExportCoverage(Path.Combine(output, "map_coverage.csv"), towerAssets);
            ExportControlled(Path.Combine(output, "controlled_combat.csv"), configurations, enemies);
            ExportCompositions(Path.Combine(output, "matched_compositions.csv"), configurations, enemies);
            Debug.Log("M9 balance audit exported " + configurations.Count + " configurations and " +
                configurations.Count * Cases.Length + " controlled combat runs.");
        }

        private static Dictionary<string, TowerDefinition> LoadTowers()
        {
            var result = new Dictionary<string, TowerDefinition>();
            foreach (var id in TowerIds)
            {
                string path = id == "archer" || id == "cannon"
                    ? "Assets/_Project/Data/" + char.ToUpperInvariant(id[0]) + id.Substring(1) + ".asset"
                    : "Assets/_Project/Data/M4_Towers/" + char.ToUpperInvariant(id[0]) + id.Substring(1) + ".asset";
                var asset = AssetDatabase.LoadAssetAtPath<TowerDefinition>(path);
                if (asset == null || asset.TowerId != id) throw new InvalidOperationException("Missing tower: " + path);
                result.Add(id, asset);
            }
            return result;
        }
        private static Dictionary<string, EnemyDefinition> LoadEnemies()
        {
            var result = new Dictionary<string, EnemyDefinition>();
            foreach (var id in EnemyIds)
            {
                string path = id == "goblin" ? "Assets/_Project/Data/Goblin.asset" :
                    "Assets/_Project/Data/M5_Enemies/" +
                    string.Join("_", id.Split('_').Select(part => char.ToUpperInvariant(part[0]) + part.Substring(1))) + ".asset";
                var asset = AssetDatabase.LoadAssetAtPath<EnemyDefinition>(path);
                if (asset == null || asset.EnemyId != id) throw new InvalidOperationException("Missing enemy: " + path);
                result.Add(id, asset);
            }
            return result;
        }
        private static List<Config> BuildConfigs(Dictionary<string, TowerDefinition> towers)
        {
            var specs = new Dictionary<string, UpgradeSpec>();
            foreach (var guid in AssetDatabase.FindAssets("t:TowerUpgradeDefinition", new[] { "Assets/_Project/Data/M6_Upgrades" }))
            {
                var upgrade = AssetDatabase.LoadAssetAtPath<TowerUpgradeDefinition>(AssetDatabase.GUIDToAssetPath(guid));
                if (upgrade == null) continue;
                var spec = upgrade.ToSpec(towers[upgrade.TowerId].ToStats());
                specs.Add(Key(spec.TowerId, spec.Level, spec.Path), spec);
            }
            if (specs.Count != 42) throw new InvalidOperationException("Expected 42 upgrade assets.");
            var result = new List<Config>();
            foreach (var id in TowerIds)
            {
                var baseline = towers[id].ToStats();
                int price = baseline.PurchasePrice;
                result.Add(new Config(baseline, 1, "", price, 0, price));
                int running = price;
                for (int level = 2; level <= 3; level++)
                {
                    var spec = specs[Key(id, level, "")]; running += spec.Cost;
                    result.Add(new Config(spec.Stats, level, "", price, spec.Cost, running));
                }
                foreach (var path in new[] { "A", "B" })
                {
                    int branch = running;
                    for (int level = 4; level <= 5; level++)
                    {
                        var spec = specs[Key(id, level, path)]; branch += spec.Cost;
                        result.Add(new Config(spec.Stats, level, path, price, spec.Cost, branch));
                    }
                }
            }
            if (result.Count != 49) throw new InvalidOperationException("Expected 49 configurations.");
            return result;
        }
        private static string Key(string id, int level, string path) => id + ":" + level + ":" + path;
        private static string F(float value) => value.ToString("0.######", CultureInfo.InvariantCulture);
        private static void Write(string path, IEnumerable<string> lines) =>
            File.WriteAllLines(path, lines, new UTF8Encoding(false));

        private static void ExportConfigs(string path, List<Config> configs)
        {
            var lines = new List<string> { "configuration,tower,level,path,purchase_price,upgrade_cost,cumulative_gold,behavior,damage_type,damage,attack_interval,nominal_single_dps,range,footprint,projectile_speed,effect_radius,slow_strength,slow_duration,max_targets,jump_distance,damage_falloff,max_travel,collision_radius,inferno_stage2_dps,inferno_stage3_dps,critical_every,critical_multiplier,armor_break_strength,armor_break_duration,cluster_count,cluster_radius,cluster_damage_fraction,cluster_delay,freeze_duration,bolt_count,spread_angle,beam_slots" };
            foreach (var c in configs)
            {
                var s = c.Stats;
                lines.Add(string.Join(",", new[] {
                    c.Id,s.Id,c.Level.ToString(),c.Path,c.Price.ToString(),c.UpgradeCost.ToString(),c.Investment.ToString(),
                    s.Behavior.ToString(),s.DamageType.ToString(),F(s.Damage),F(s.AttackInterval),
                    F(s.Behavior == AttackBehavior.InfernoBeam ? s.Damage : s.Damage/s.AttackInterval),
                    F(s.Range),F(s.FootprintRadius),F(s.ProjectileSpeed),F(s.EffectRadius),F(s.SlowStrength),F(s.SlowDuration),
                    s.MaxTargets.ToString(),F(s.JumpDistance),F(s.DamageFalloff),F(s.MaxTravelDistance),F(s.CollisionRadius),
                    F(s.Stage2Dps),F(s.Stage3Dps),s.CriticalEvery.ToString(),F(s.CriticalMultiplier),F(s.ArmorBreakStrength),
                    F(s.ArmorBreakDuration),s.ClusterCount.ToString(),F(s.ClusterRadius),F(s.ClusterDamageFraction),
                    F(s.ClusterDelay),F(s.FreezeDuration),s.BoltCount.ToString(),F(s.SpreadAngle),s.BeamSlots.ToString()
                }));
            }
            Write(path, lines);
        }
        private static void ExportEnemies(string path, Dictionary<string, EnemyDefinition> enemies)
        {
            var lines = new List<string> { "enemy,health,armor,speed,castle_damage,kill_reward,regeneration,regen_delay,aura_radius,aura_healing,aura_haste,slow_resistance,is_boss,enrage_threshold,berserk_threshold,enrage_speed,berserk_speed" };
            foreach (var id in EnemyIds)
            {
                var e = enemies[id];
                lines.Add(string.Join(",", new[] { id,F(e.MaximumHealth),F(e.PhysicalArmor),F(e.BaseSpeed),e.CastleDamage.ToString(),
                    e.KillReward.ToString(),F(e.RegenerationRate),F(e.RegenerationDelay),F(e.AuraRadius),
                    F(e.AuraHealingRate),F(e.AuraHaste),F(e.SlowResistance),e.IsBoss.ToString(),
                    F(e.EnrageThreshold),F(e.BerserkThreshold),F(e.EnrageSpeedMultiplier),F(e.BerserkSpeedMultiplier) }));
            }
            Write(path, lines);
        }
        private static void ExportEconomy(string path)
        {
            var campaign = AssetDatabase.LoadAssetAtPath<CampaignDefinition>(CampaignPath);
            var lines = new List<string> { "level,region,waves,enemies,starting_gold,potential_kill_gold,completion_gold,final_wave_completion_gold,max_total_gold,castle_health,bosses" };
            foreach (var level in campaign.Validate())
            {
                var map = level.Map; map.BuildRoutes(out var a, out var b);
                var plan = level.Battle.ToPlan(a, b);
                int enemies = 0, killGold = 0, reward = 0, bosses = 0;
                foreach (var wave in plan.Waves)
                {
                    reward += wave.CompletionReward;
                    foreach (var group in wave.Groups)
                    {
                        enemies += group.Count;
                        killGold += group.Count * group.Enemy.KillReward;
                        if (group.Enemy.IsBoss) bosses += group.Count;
                    }
                }
                lines.Add(string.Join(",", new[] { level.LevelId,map.RegionId,plan.Waves.Length.ToString(),enemies.ToString(),
                    plan.StartingGold.ToString(),killGold.ToString(),reward.ToString(),
                    plan.Waves[plan.Waves.Length-1].CompletionReward.ToString(),
                    (plan.StartingGold+killGold+reward).ToString(),plan.StartingCastleHealth.ToString(),bosses.ToString() }));
            }
            Write(path, lines);
        }
        private static void ExportCoverage(string path, Dictionary<string, TowerDefinition> towers)
        {
            var campaign = AssetDatabase.LoadAssetAtPath<CampaignDefinition>(CampaignPath);
            var lines = new List<string> { "level,map,tower,legal_grid_positions,median_route_coverage,max_route_coverage,max_over_median,best_x,best_y,best_a_coverage,best_b_coverage" };
            foreach (var level in campaign.Validate())
            {
                var map = level.Map; map.BuildRoutes(out var a, out var b);
                var routes = map.Routes.Length == 1 ? new[] { a } : new[] { a, b };
                var placement = map.CreatePlacement();
                foreach (var id in TowerIds)
                {
                    var stats = towers[id].ToStats();
                    var scores = new List<float>();
                    float best = -1, bestA = 0, bestB = 0;
                    Vector2 bestPoint = default;
                    for (float x = -2.1f; x <= 2.11f; x += .35f)
                        for (float y = -2.9f; y <= 3.21f; y += .35f)
                        {
                            var point = new Vector2(x,y);
                            if (placement.Check(point,stats.FootprintRadius,Array.Empty<TowerRuntime>()) != PlacementFailure.None) continue;
                            float total = 0, routeA = 0, routeB = 0;
                            for (int r = 0; r < routes.Length; r++)
                                for (float d = 0; d <= routes[r].TotalLength; d += .1f)
                                    if (Vector2.Distance(point,routes[r].EvaluatePosition(d)) <= stats.Range)
                                    { total += .1f; if (r == 0) routeA += .1f; else routeB += .1f; }
                            scores.Add(total);
                            if (total > best) { best = total; bestPoint = point; bestA = routeA; bestB = routeB; }
                        }
                    scores.Sort();
                    float median = scores.Count == 0 ? 0 : scores[scores.Count/2];
                    lines.Add(string.Join(",", new[] { level.LevelId,map.MapId,id,scores.Count.ToString(),F(median),F(best),
                        F(median > 0 ? best/median : 0),F(bestPoint.x),F(bestPoint.y),F(bestA),F(bestB) }));
                }
            }
            Write(path, lines);
        }

        private static void ExportBosses(string path)
        {
            var campaign = AssetDatabase.LoadAssetAtPath<CampaignDefinition>(CampaignPath);
            var lines = new List<string> { "level,wave,route,route_length,unmodified_travel_seconds,starting_gold,maximum_income_before_boss_wave,boss_health,boss_armor,boss_speed,other_enemies_in_boss_wave" };
            foreach (var level in campaign.Validate())
            {
                level.Map.BuildRoutes(out var a, out var b);
                var plan = level.Battle.ToPlan(a,b);
                int prior = plan.StartingGold;
                for (int w = 0; w < plan.Waves.Length; w++)
                {
                    var wave = plan.Waves[w];
                    foreach (var group in wave.Groups.Where(g => g.Enemy.IsBoss))
                    {
                        var route = group.RouteIndex == 0 ? a : b;
                        int others = wave.Groups.Where(g => !g.Enemy.IsBoss).Sum(g => g.Count);
                        lines.Add(string.Join(",", new[] { level.LevelId,(w+1).ToString(),group.RouteIndex == 0 ? "A" : "B",
                            F(route.TotalLength),F(route.TotalLength/group.Enemy.BaseSpeed),prior.ToString(),
                            F(group.Enemy.MaximumHealth),F(group.Enemy.PhysicalArmor),F(group.Enemy.BaseSpeed),others.ToString() }));
                    }
                    prior += wave.CompletionReward + wave.Groups.Sum(g => g.Count*g.Enemy.KillReward);
                }
            }
            Write(path,lines);
        }

        private static void ExportControlled(string path, List<Config> configs, Dictionary<string, EnemyDefinition> enemies)
        {
            var lines = new List<string> { "configuration,scenario,geometry,stationary,duration,investment,spawned,killed,arrived,actual_damage,damage_per_second,damage_per_100_gold,shots,target_available_seconds,first_kill_second,active_projectiles_end,pending_clusters_end" };
            foreach (var config in configs)
                foreach (var scenario in Cases)
                {
                    var result = Simulate(config, scenario, enemies);
                    lines.Add(string.Join(",", result));
                }
            Write(path, lines);
        }
        private static string[] Simulate(Config config, Case scenario, Dictionary<string, EnemyDefinition> definitions)
        {
            var a = new Route("route_a", scenario.Geometry == 4
                ? new[] { new Vector2(-6,0),new Vector2(-1,0),new Vector2(-1,2),new Vector2(6,2),new Vector2(6,6) }
                : new[] { new Vector2(-6,0),new Vector2(6,0),new Vector2(6,6) });
            float secondY = scenario.Geometry == 1 ? 2 : scenario.Geometry == 2 ? 5 : -4;
            var b = new Route("route_b", new[] { new Vector2(-6,secondY),new Vector2(6,secondY),new Vector2(6,6) });
            var enemySession = new EnemySession(definitions["goblin"].ToStats(), a, b, 10000);
            var placement = new PlacementValidator(new Rect(-10,-10,20,20),new[] { a,b },.25f,
                new[] { new PlacementCircle(a.Start,.4f),new PlacementCircle(b.Start,.4f) },
                new PlacementCircle(a.End,.55f),Array.Empty<Rect>());
            var combat = new CombatSession(enemySession,placement);
            Vector2 position = scenario.Geometry == 3 ? new Vector2(0,config.Stats.Range - .1f) : new Vector2(0,1);
            if (!combat.TryPlace(config.Stats,position,out var tower,out var reason))
                throw new InvalidOperationException("Audit placement failed: " + reason);
            int killed = 0, arrived = 0;
            float now = 0, firstKill = -1, availableSeconds = 0;
            enemySession.Removed += (_, outcome) =>
            {
                if (outcome == EnemyOutcome.Died) { killed++; if (firstKill < 0) firstKill = now; }
                if (outcome == EnemyOutcome.ReachedDestination) arrived++;
            };
            int[] spawned = new int[scenario.Spawns.Length];
            float step = 1f/30f;
            int ticks = Mathf.CeilToInt(scenario.Duration/step);
            for (int tick = 0; tick < ticks; tick++)
            {
                now = tick*step;
                for (int g = 0; g < scenario.Spawns.Length; g++)
                {
                    var group = scenario.Spawns[g];
                    while (spawned[g] < group.Count && now + .0001f >= group.Delay + spawned[g]*group.Interval)
                    {
                        var lease = enemySession.Spawn(group.Route,definitions[group.Enemy].ToStats());
                        if (scenario.Stationary)
                        {
                            lease.Tick(6f/lease.Enemy.BaseSpeed);
                            lease.SetSpeedMultiplier(0);
                        }
                        spawned[g]++;
                    }
                }
                foreach (var lease in enemySession.Active)
                    if ((lease.Enemy.Position-position).sqrMagnitude <= config.Stats.Range*config.Stats.Range)
                    { availableSeconds += step; break; }
                combat.Tick(step);
            }
            int totalSpawned = spawned.Sum();
            var row = new[] { config.Id,scenario.Id,scenario.Geometry.ToString(),scenario.Stationary.ToString(),F(scenario.Duration),
                config.Investment.ToString(),totalSpawned.ToString(),killed.ToString(),arrived.ToString(),
                F(tower.TotalDamageDealt),F(tower.TotalDamageDealt/scenario.Duration),
                F(tower.TotalDamageDealt*100f/config.Investment),tower.ShotsFired.ToString(),F(availableSeconds),
                F(firstKill),combat.ActiveProjectileCount.ToString(),combat.PendingClusterCount.ToString() };
            combat.Reset();
            return row;
        }

        private static void ExportCompositions(string path, List<Config> configs, Dictionary<string, EnemyDefinition> enemies)
        {
            var lookup = configs.ToDictionary(c => c.Id);
            var groups = new[]
            {
                new { Id = "physical_core", Towers = new[] { "archer_L3", "archer_L3" } },
                new { Id = "physical_frost", Towers = new[] { "archer_L3", "archer_L3", "frost_L1" } },
                new { Id = "physical_extra_damage", Towers = new[] { "archer_L3", "archer_L3", "archer_L2" } },
                new { Id = "physical_blizzard", Towers = new[] { "archer_L3", "archer_L3", "frost_L5A" } },
                new { Id = "physical_deep_freeze", Towers = new[] { "archer_L3", "archer_L3", "frost_L5B" } },
                new { Id = "physical_armor_breaker", Towers = new[] { "archer_L3", "archer_L3", "cannon_L5B" } },
                new { Id = "physical_siege_cannon", Towers = new[] { "archer_L3", "archer_L3", "cannon_L5A" } },
                new { Id = "physical_extra_archer", Towers = new[] { "archer_L3", "archer_L3", "archer_L5A" } },
                new { Id = "tesla_heavy", Towers = new[] { "tesla_L1", "tesla_L1", "tesla_L1" } },
                new { Id = "ballista_heavy", Towers = new[] { "ballista_L1", "ballista_L1", "ballista_L1" } },
                new { Id = "bomb_heavy", Towers = new[] { "bomb_L1", "bomb_L1", "bomb_L1" } },
                new { Id = "inferno_heavy", Towers = new[] { "inferno_L1", "inferno_L1", "inferno_L1" } },
                new { Id = "balanced", Towers = new[] { "archer_L1", "bomb_L1", "tesla_L1" } }
            };
            var selected = Cases.Where(c => new[] { "armored_group", "durable_group", "supported_orcs", "supported_trolls", "supported_golems", "parallel_mixed", "separated_mixed", "single_boss" }.Contains(c.Id));
            var lines = new List<string> { "composition,scenario,investment,spawned,killed,arrived,actual_damage,damage_per_100_gold,first_kill_second,slow_enemy_seconds,frozen_enemy_seconds,armor_broken_enemy_seconds,projectiles_end" };
            foreach (var group in groups)
                foreach (var scenario in selected)
                    lines.Add(string.Join(",", SimulateComposition(group.Id, group.Towers.Select(id => lookup[id]).ToArray(), scenario, enemies)));
            Write(path, lines);
        }

        private static string[] SimulateComposition(string id, Config[] configs, Case scenario, Dictionary<string, EnemyDefinition> definitions)
        {
            var a = new Route("route_a", new[] { new Vector2(-6,0),new Vector2(6,0),new Vector2(6,6) });
            float secondY = scenario.Geometry == 1 ? 2 : scenario.Geometry == 2 ? 5 : -4;
            var b = new Route("route_b", new[] { new Vector2(-6,secondY),new Vector2(6,secondY),new Vector2(6,6) });
            var enemySession = new EnemySession(definitions["goblin"].ToStats(), a, b, 10000);
            var placement = new PlacementValidator(new Rect(-10,-10,20,20),new[] { a,b },.25f,
                new[] { new PlacementCircle(a.Start,.4f),new PlacementCircle(b.Start,.4f) },
                new PlacementCircle(a.End,.55f),Array.Empty<Rect>());
            var combat = new CombatSession(enemySession,placement);
            var positions = new[] { new Vector2(-1.3f,1),new Vector2(0,1),new Vector2(1.3f,1) };
            var towers = new TowerRuntime[configs.Length];
            for (int i = 0; i < configs.Length; i++)
                if (!combat.TryPlace(configs[i].Stats,positions[i],out towers[i],out var reason))
                    throw new InvalidOperationException("Audit composition placement failed: " + id + ": " + reason);
            int killed = 0, arrived = 0;
            float now = 0, firstKill = -1, slowSeconds = 0, frozenSeconds = 0, brokenSeconds = 0;
            enemySession.Removed += (_, outcome) =>
            {
                if (outcome == EnemyOutcome.Died) { killed++; if (firstKill < 0) firstKill = now; }
                if (outcome == EnemyOutcome.ReachedDestination) arrived++;
            };
            int[] spawned = new int[scenario.Spawns.Length];
            float step = 1f/30f;
            for (int tick = 0; tick < Mathf.CeilToInt(scenario.Duration/step); tick++)
            {
                now = tick*step;
                for (int g = 0; g < scenario.Spawns.Length; g++)
                {
                    var group = scenario.Spawns[g];
                    while (spawned[g] < group.Count && now + .0001f >= group.Delay + spawned[g]*group.Interval)
                    {
                        var lease = enemySession.Spawn(group.Route,definitions[group.Enemy].ToStats());
                        if (scenario.Stationary) { lease.Tick(6f/lease.Enemy.BaseSpeed); lease.SetSpeedMultiplier(0); }
                        spawned[g]++;
                    }
                }
                foreach (var lease in enemySession.Active)
                {
                    if (lease.Enemy.ActiveSlowCount > 0) slowSeconds += step;
                    if (lease.Enemy.IsFrozen) frozenSeconds += step;
                    if (lease.Enemy.EffectivePhysicalArmor + .0001f < lease.Enemy.PhysicalArmor) brokenSeconds += step;
                }
                combat.Tick(step);
            }
            int investment = configs.Sum(c => c.Investment);
            float damage = towers.Sum(t => t.TotalDamageDealt);
            var row = new[] { id,scenario.Id,investment.ToString(),spawned.Sum().ToString(),killed.ToString(),arrived.ToString(),
                F(damage),F(damage*100f/investment),F(firstKill),F(slowSeconds),F(frozenSeconds),F(brokenSeconds),combat.ActiveProjectileCount.ToString() };
            combat.Reset();
            return row;
        }
    }
}

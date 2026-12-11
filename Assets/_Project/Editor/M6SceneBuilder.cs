using System;
using System.IO;
using System.Text;
using MedievalDefense.Application;
using MedievalDefense.Domain;
using MedievalDefense.Presentation;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace MedievalDefense.Editor
{
    public static class M6SceneBuilder
    {
        private const string ScenePath = "Assets/_Project/Scenes/M6_TowerUpgrades.unity";
        private const string LevelPath = "Assets/_Project/Data/M6_TowerUpgrades.asset";
        private const string UpgradeFolder = "Assets/_Project/Data/M6_Upgrades";
        private const string WaveFolder = "Assets/_Project/Data/M6_Waves";
        private readonly struct Spawn
        {
            public readonly int Enemy, Count, Route;
            public readonly float Interval, Delay;
            public Spawn(int enemy, int count, float interval, float delay, int route)
            { Enemy = enemy; Count = count; Interval = interval; Delay = delay; Route = route; }
        }

        public static void Build()
        {
            Ensure(UpgradeFolder); Ensure(WaveFolder);
            var towers = new[]
            {
                Load<TowerDefinition>("Assets/_Project/Data/Archer.asset"),
                Load<TowerDefinition>("Assets/_Project/Data/Cannon.asset"),
                Load<TowerDefinition>("Assets/_Project/Data/M4_Towers/Bomb.asset"),
                Load<TowerDefinition>("Assets/_Project/Data/M4_Towers/Frost.asset"),
                Load<TowerDefinition>("Assets/_Project/Data/M4_Towers/Tesla.asset"),
                Load<TowerDefinition>("Assets/_Project/Data/M4_Towers/Ballista.asset"),
                Load<TowerDefinition>("Assets/_Project/Data/M4_Towers/Inferno.asset")
            };
            var upgrades = new TowerUpgradeDefinition[42];
            var report = new StringBuilder("# M6 upgrade statistics\n\nAll values are final effective values. Cost is paid on entry; L1 cost is the purchase price.\n\n| Tower | Level | Path | Name | Cost | Damage / DPS | Interval | Range | Mechanic |\n|---|---:|---|---|---:|---:|---:|---:|---|\n");
            int index = 0;
            foreach (var definition in towers)
            {
                var baseline = definition.ToStats();
                report.AppendLine($"| {baseline.DisplayName} | 1 | — | Base | {baseline.PurchasePrice} | {baseline.Damage:0.##} | {baseline.AttackInterval:0.##} | {baseline.Range:0.##} | {Mechanic(baseline)} |");
                for (int level = 2; level <= 5; level++)
                {
                    int paths = level < 4 ? 1 : 2;
                    for (int p = 0; p < paths; p++)
                    {
                        string path = level < 4 ? "" : p == 0 ? "A" : "B";
                        string name = Name(baseline.Id, level, path);
                        string summary = Summary(baseline.Id, level, path);
                        var stats = Configure(baseline, level, path);
                        int cost = Mathf.RoundToInt(baseline.PurchasePrice * (level == 2 ? 0.8f : level == 3 ? 1.2f : level == 4 ? 2f : 3.5f));
                        string id = baseline.Id + "_l" + level + path.ToLowerInvariant();
                        string assetPath = UpgradeFolder + "/" + id + ".asset";
                        var asset = AssetDatabase.LoadAssetAtPath<TowerUpgradeDefinition>(assetPath);
                        if (asset == null) { asset = ScriptableObject.CreateInstance<TowerUpgradeDefinition>(); AssetDatabase.CreateAsset(asset, assetPath); }
                        var data = new SerializedObject(asset);
                        Set(data, "upgradeId", id); Set(data, "towerId", baseline.Id); Set(data, "displayName", name);
                        Set(data, "summary", summary); Set(data, "path", path); Set(data, "level", level); Set(data, "cost", cost);
                        Set(data, "damage", stats.Damage); Set(data, "attackInterval", stats.AttackInterval); Set(data, "range", stats.Range);
                        Set(data, "effectRadius", stats.EffectRadius); Set(data, "slowStrength", stats.SlowStrength);
                        Set(data, "slowDuration", stats.SlowDuration); Set(data, "maxTargets", stats.MaxTargets);
                        Set(data, "jumpDistance", stats.JumpDistance); Set(data, "damageFalloff", stats.DamageFalloff);
                        Set(data, "maxTravelDistance", stats.MaxTravelDistance); Set(data, "stage2Dps", stats.Stage2Dps);
                        Set(data, "stage3Dps", stats.Stage3Dps); Set(data, "criticalEvery", stats.CriticalEvery);
                        Set(data, "criticalMultiplier", stats.CriticalMultiplier); Set(data, "armorBreakStrength", stats.ArmorBreakStrength);
                        Set(data, "armorBreakDuration", stats.ArmorBreakDuration); Set(data, "clusterCount", stats.ClusterCount);
                        Set(data, "clusterRadius", stats.ClusterRadius); Set(data, "clusterDamageFraction", stats.ClusterDamageFraction);
                        Set(data, "clusterDelay", stats.ClusterDelay); Set(data, "freezeDuration", stats.FreezeDuration);
                        Set(data, "boltCount", stats.BoltCount); Set(data, "spreadAngle", stats.SpreadAngle);
                        Set(data, "beamSlots", stats.BeamSlots);
                        data.ApplyModifiedPropertiesWithoutUndo();
                        upgrades[index++] = asset;
                        report.AppendLine($"| {baseline.DisplayName} | {level} | {path} | {name} | {cost} | {stats.Damage:0.##}{(stats.Behavior == AttackBehavior.InfernoBeam ? $"/{stats.Stage2Dps:0.##}/{stats.Stage3Dps:0.##}" : "")} | {stats.AttackInterval:0.##} | {stats.Range:0.##} | {Mechanic(stats)} |");
                    }
                }
            }
            File.WriteAllText("Assets/_Project/M6UpgradeStatistics.md", report.ToString().Replace(',', '.'));
            BuildLevel(towers, upgrades);
            BuildScene();
            AssetDatabase.SaveAssets(); AssetDatabase.Refresh();
            Debug.Log("M6 tower upgrade scene and 42 upgrade assets generated.");
        }

        private static TowerStats Configure(TowerStats b, int level, string path)
        {
            float damage = b.Damage, interval = b.AttackInterval, range = b.Range;
            float radius = b.EffectRadius, slow = b.SlowStrength, duration = b.SlowDuration;
            int targets = b.MaxTargets, critEvery = 0, cluster = 0, bolts = 1, slots = 1;
            float jump = b.JumpDistance, falloff = b.DamageFalloff, travel = b.MaxTravelDistance;
            float stage2 = b.Stage2Dps, stage3 = b.Stage3Dps, crit = 1, armor = 0, armorTime = 0;
            float clusterRadius = 0, clusterFraction = 0, clusterDelay = 0, freeze = 0, spread = 0;
            if (level <= 3)
            {
                damage = Mathf.Round(b.Damage * (level == 2 ? 1.45f : 2f) * 10f) / 10f;
                interval = b.Behavior == AttackBehavior.InfernoBeam ? b.AttackInterval :
                    Mathf.Round(b.AttackInterval * (level == 2 ? .9f : .8f) * 100f) / 100f;
                range = Mathf.Round(b.Range * (level == 2 ? 1.05f : 1.1f) * 100f) / 100f;
                if (radius > 0) radius += level == 2 ? .1f : .2f;
                if (slow > 0) { slow += level == 2 ? .05f : .1f; duration += level == 2 ? .2f : .4f; }
                if (targets > 0) targets += level == 2 ? 0 : 1;
                if (jump > 0) jump += level == 2 ? .1f : .2f;
                if (travel > 0) travel += level == 2 ? .4f : .8f;
                if (stage2 > 0) { stage2 *= level == 2 ? 1.45f : 2f; stage3 *= level == 2 ? 1.45f : 2f; }
            }
            else
            {
                bool fifth = level == 5;
                switch (b.Id)
                {
                    case "archer":
                        damage = path == "A" ? (fifth ? 25 : 18) : (fifth ? 68 : 48);
                        interval = path == "A" ? (fifth ? .2f : .25f) : (fifth ? .9f : 1f);
                        range = path == "A" ? (fifth ? 3f : 2.9f) : (fifth ? 4.5f : 4f);
                        if (path == "B") { critEvery = 5; crit = fifth ? 2f : 1.75f; }
                        break;
                    case "cannon":
                        damage = path == "A" ? (fifth ? 130 : 90) : (fifth ? 70 : 50);
                        interval = path == "A" ? (fifth ? 1.9f : 2f) : (fifth ? .9f : 1f);
                        range = path == "A" ? (fifth ? 3.7f : 3.5f) : (fifth ? 3.6f : 3.4f);
                        if (path == "B") { armor = fifth ? .45f : .3f; armorTime = fifth ? 4f : 3f; }
                        break;
                    case "bomb":
                        damage = path == "A" ? (fifth ? 72 : 50) : (fifth ? 45 : 34);
                        interval = path == "A" ? (fifth ? 1.9f : 2f) : (fifth ? 1.4f : 1.6f);
                        range = path == "A" ? (fifth ? 3.4f : 3.2f) : (fifth ? 3.2f : 3f);
                        radius = path == "A" ? (fifth ? 1.6f : 1.35f) : (fifth ? 1f : .9f);
                        if (path == "B") { cluster = fifth ? 5 : 3; clusterRadius = fifth ? .55f : .5f;
                            clusterFraction = fifth ? .4f : .35f; clusterDelay = .1f; }
                        break;
                    case "frost":
                        damage = path == "A" ? (fifth ? 9 : 7) : (fifth ? 12 : 9);
                        interval = path == "A" ? (fifth ? 1f : 1.1f) : (fifth ? .9f : 1f);
                        range = path == "A" ? (fifth ? 3.2f : 3f) : (fifth ? 3f : 2.8f);
                        radius = path == "A" ? (fifth ? 1.65f : 1.4f) : (fifth ? .95f : .85f);
                        slow = path == "A" ? (fifth ? .45f : .4f) : (fifth ? .6f : .5f);
                        duration = path == "A" ? (fifth ? 3.5f : 3f) : (fifth ? 3f : 2.5f);
                        if (path == "B") freeze = fifth ? .9f : .6f;
                        break;
                    case "tesla":
                        damage = path == "A" ? (fifth ? 45 : 32) : (fifth ? 90 : 65);
                        interval = path == "A" ? (fifth ? 1f : 1.1f) : (fifth ? 1.1f : 1.25f);
                        range = path == "A" ? (fifth ? 3.4f : 3.1f) : (fifth ? 3.2f : 3f);
                        targets = path == "A" ? (fifth ? 8 : 6) : 3;
                        jump = path == "A" ? (fifth ? 1.8f : 1.6f) : (fifth ? 1.4f : 1.3f);
                        falloff = path == "A" ? (fifth ? .85f : .8f) : (fifth ? .92f : .9f);
                        break;
                    case "ballista":
                        damage = path == "A" ? (fifth ? 100 : 70) : (fifth ? 42 : 32);
                        interval = path == "A" ? (fifth ? 1.6f : 1.8f) : (fifth ? 1.5f : 1.7f);
                        range = path == "A" ? (fifth ? 4.8f : 4.5f) : (fifth ? 4.5f : 4.2f);
                        targets = path == "A" ? (fifth ? 8 : 6) : (fifth ? 3 : 2);
                        travel = path == "A" ? (fifth ? 7.5f : 6.5f) : (fifth ? 6f : 5.5f);
                        if (path == "B") { bolts = 3; spread = 12f; }
                        break;
                    case "inferno":
                        damage = path == "A" ? (fifth ? 36 : 24) : (fifth ? 36 : 24);
                        interval = .2f; range = fifth ? 3.2f : 3f;
                        stage2 = path == "A" ? (fifth ? 90 : 60) : damage;
                        stage3 = path == "A" ? (fifth ? 180 : 120) : damage;
                        if (path == "B") slots = 3;
                        break;
                    default: throw new ArgumentException("Unknown tower: " + b.Id);
                }
            }
            return new TowerStats(b.Id, b.DisplayName, damage, interval, range, b.FootprintRadius,
                b.ProjectileSpeed, b.PurchasePrice, b.Behavior, b.DamageType, radius, slow, duration,
                targets, jump, falloff, travel, b.CollisionRadius, stage2, stage3, critEvery, crit,
                armor, armorTime, cluster, clusterRadius, clusterFraction, clusterDelay, freeze,
                bolts, spread, slots);
        }

        private static string Name(string id, int level, string path)
        {
            if (level < 4) return "Level " + level;
            string name = id == "archer" ? (path == "A" ? "Rapid Archer" : "Marksman") :
                id == "cannon" ? (path == "A" ? "Siege Cannon" : "Armor Breaker") :
                id == "bomb" ? (path == "A" ? "Mega Bomb" : "Cluster Bomb") :
                id == "frost" ? (path == "A" ? "Blizzard" : "Deep Freeze") :
                id == "tesla" ? (path == "A" ? "Chain Storm" : "Thunder Strike") :
                id == "ballista" ? (path == "A" ? "Heavy Ballista" : "Multi-Bolt") :
                path == "A" ? "Focused Inferno" : "Multi Inferno";
            return level == 5 ? name + " V" : name;
        }
        private static string Summary(string id, int level, string path)
        {
            if (level < 4) return "Improved base attack";
            return id == "archer" ? (path == "A" ? "Rapid shots" : "Every fifth shot crits") :
                id == "cannon" ? (path == "A" ? "Heavy single hit" : "Reduces physical armor") :
                id == "bomb" ? (path == "A" ? "Wide blast" : "Delayed secondary blasts") :
                id == "frost" ? (path == "A" ? "Wide slow" : "Slow and Freeze") :
                id == "tesla" ? (path == "A" ? "Long chain" : "Heavy short chain") :
                id == "ballista" ? (path == "A" ? "Heavy pierce" : "Three spread bolts") :
                path == "A" ? "Ramping single beam" : "Three independent beams";
        }
        private static string Mechanic(TowerStats s) => s.Behavior == AttackBehavior.FixedAreaProjectile ?
            $"Blast {s.EffectRadius:0.##}; cluster {s.ClusterCount}×{s.ClusterDamageFraction:P0} r{s.ClusterRadius:0.##}" :
            s.Behavior == AttackBehavior.FrostBurst ? $"Burst {s.EffectRadius:0.##}; slow {s.SlowStrength:P0}/{s.SlowDuration:0.##}s; freeze {s.FreezeDuration:0.##}s" :
            s.Behavior == AttackBehavior.ChainLightning ? $"Chain {s.MaxTargets}; jump {s.JumpDistance:0.##}; retain {s.DamageFalloff:P0}" :
            s.Behavior == AttackBehavior.PiercingProjectile ? $"Pierce {s.MaxTargets}; travel {s.MaxTravelDistance:0.##}; bolts {s.BoltCount} at {s.SpreadAngle:0.#}°" :
            s.Behavior == AttackBehavior.InfernoBeam ? $"Beams {s.BeamSlots}" :
            s.CriticalEvery > 0 ? $"Every {s.CriticalEvery}th ×{s.CriticalMultiplier:0.##}" :
            s.ArmorBreakStrength > 0 ? $"Armor Break {s.ArmorBreakStrength:P0}/{s.ArmorBreakDuration:0.#}s" : "Single target";

        private static void BuildLevel(TowerDefinition[] towers, TowerUpgradeDefinition[] upgrades)
        {
            var enemies = new[]
            {
                Load<EnemyDefinition>("Assets/_Project/Data/Goblin.asset"),
                Load<EnemyDefinition>("Assets/_Project/Data/M5_Enemies/Skeleton.asset"),
                Load<EnemyDefinition>("Assets/_Project/Data/M5_Enemies/Armored_Orc.asset"),
                Load<EnemyDefinition>("Assets/_Project/Data/M5_Enemies/Stone_Golem.asset"),
                Load<EnemyDefinition>("Assets/_Project/Data/M5_Enemies/Troll.asset"),
                Load<EnemyDefinition>("Assets/_Project/Data/M5_Enemies/Dark_Shaman.asset"),
                Load<EnemyDefinition>("Assets/_Project/Data/M5_Enemies/Ogre_Warlord.asset")
            };
            var compositions = new[]
            {
                new[] { new Spawn(0, 12, .55f, 0, 0), new Spawn(0, 12, .55f, .2f, 1) },
                new[] { new Spawn(1, 20, .18f, 0, 0), new Spawn(1, 20, .18f, .15f, 1) },
                new[] { new Spawn(2, 5, .9f, 0, 0), new Spawn(2, 5, .9f, .4f, 1) },
                new[] { new Spawn(3, 3, 1.8f, 0, 0), new Spawn(3, 3, 1.8f, .5f, 1) },
                new[] { new Spawn(4, 4, 1.2f, 0, 0), new Spawn(4, 4, 1.2f, .5f, 1), new Spawn(0, 10, .4f, .3f, 0) },
                new[] { new Spawn(5, 3, 2f, 0, 0), new Spawn(5, 3, 2f, .5f, 1), new Spawn(2, 6, .8f, .2f, 0) },
                new[] { new Spawn(1, 20, .22f, 0, 0), new Spawn(2, 5, 1f, .2f, 1), new Spawn(3, 2, 2f, .5f, 0) },
                new[] { new Spawn(4, 6, 1f, 0, 0), new Spawn(3, 3, 1.6f, .4f, 1), new Spawn(5, 2, 2f, .7f, 1) },
                new[] { new Spawn(1, 30, .15f, 0, 0), new Spawn(0, 20, .2f, .2f, 1), new Spawn(5, 4, 1.5f, .5f, 0) },
                new[] { new Spawn(6, 1, 1f, 0, 0), new Spawn(5, 2, 2f, .4f, 1),
                    new Spawn(2, 6, .8f, .5f, 1), new Spawn(1, 16, .22f, 1f, 0) }
            };
            var waves = new WaveDefinition[compositions.Length];
            for (int i = 0; i < waves.Length; i++)
            {
                string path = WaveFolder + "/Wave_" + (i + 1).ToString("00") + ".asset";
                var wave = AssetDatabase.LoadAssetAtPath<WaveDefinition>(path);
                if (wave == null) { wave = ScriptableObject.CreateInstance<WaveDefinition>(); AssetDatabase.CreateAsset(wave, path); }
                var data = new SerializedObject(wave);
                Set(data, "waveId", "m6_wave_" + (i + 1).ToString("00")); Set(data, "completionReward", 500);
                var groups = data.FindProperty("groups"); groups.arraySize = compositions[i].Length;
                for (int j = 0; j < compositions[i].Length; j++)
                {
                    var spawn = compositions[i][j]; var group = groups.GetArrayElementAtIndex(j);
                    group.FindPropertyRelative("enemy").objectReferenceValue = enemies[spawn.Enemy];
                    group.FindPropertyRelative("count").intValue = spawn.Count;
                    group.FindPropertyRelative("interval").floatValue = spawn.Interval;
                    group.FindPropertyRelative("initialDelay").floatValue = spawn.Delay;
                    group.FindPropertyRelative("routeId").stringValue = spawn.Route == 0 ? "route_a" : "route_b";
                }
                data.ApplyModifiedPropertiesWithoutUndo(); waves[i] = wave;
            }
            var level = AssetDatabase.LoadAssetAtPath<LevelDefinition>(LevelPath);
            if (level == null) { level = ScriptableObject.CreateInstance<LevelDefinition>(); AssetDatabase.CreateAsset(level, LevelPath); }
            var serialized = new SerializedObject(level);
            Set(serialized, "levelId", "m6_tower_upgrades"); Set(serialized, "displayName", "Tower Upgrades Development Level");
            Set(serialized, "startingGold", 3500); Set(serialized, "startingCastleHealth", 30);
            Set(serialized, "routeAId", "route_a"); Set(serialized, "routeBId", "route_b");
            SetArray(serialized, "waves", waves); SetArray(serialized, "availableTowers", towers);
            SetArray(serialized, "availableUpgrades", upgrades);
            serialized.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.SaveAssets(); AssetDatabase.Refresh();
        }

        private static void BuildScene()
        {
            var source = EditorSceneManager.OpenScene("Assets/_Project/Scenes/M5_EnemyRoster.unity", OpenSceneMode.Single);
            if (!EditorSceneManager.SaveScene(source, ScenePath, true)) throw new InvalidOperationException("Could not copy M5 scene.");
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var controller = UnityEngine.Object.FindFirstObjectByType<M3GameController>();
            var level = Load<LevelDefinition>(LevelPath);
            var data = new SerializedObject(controller);
            data.FindProperty("level").objectReferenceValue = level;
            var safe = UnityEngine.Object.FindFirstObjectByType<Canvas>().transform.Find("Safe Area");
            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var controls = safe.Find("M4 Gameplay Controls");
            var shop = ContentPanel(controls, "M6 Tower Shop");
            var management = ContentPanel(controls, "M6 Tower Management");
            foreach (var tile in controls.GetComponentsInChildren<TowerShopDragSource>())
                tile.transform.SetParent(shop, false);
            controls.Find("CANCEL").SetParent(shop, false);
            var sell = controls.Find("SELL"); sell.SetParent(management, false);
            ActionRect(sell.GetComponent<RectTransform>(), .51f, .98f);
            MoveGlobalControl(controls.Find("START WAVE"), 4);
            var details = new GameObject("Management Details", typeof(RectTransform), typeof(Text));
            details.transform.SetParent(management, false);
            var detailsRect = details.GetComponent<RectTransform>();
            detailsRect.anchorMin = new Vector2(.02f, 1); detailsRect.anchorMax = new Vector2(.98f, 1);
            detailsRect.pivot = new Vector2(.5f, 1); detailsRect.sizeDelta = new Vector2(0, 78);
            detailsRect.anchoredPosition = new Vector2(0, -4);
            var detailsLabel = details.GetComponent<Text>(); detailsLabel.font = font; detailsLabel.fontSize = 19;
            detailsLabel.alignment = TextAnchor.MiddleCenter; detailsLabel.color = new Color(.95f, .92f, .78f);
            detailsLabel.horizontalOverflow = HorizontalWrapMode.Wrap; detailsLabel.verticalOverflow = VerticalWrapMode.Truncate;
            detailsLabel.raycastTarget = false;
            var a = Choice(management, font, "Upgrade A", .02f, .49f, controller.UpgradeButtonA, out var labelA);
            var b = Choice(management, font, "Upgrade B", .51f, .98f, controller.UpgradeButtonB, out var labelB);
            var close = ActionButton(management, font, "CLOSE", .02f, .49f, controller.CloseTowerManagement);
            data.FindProperty("shopPanel").objectReferenceValue = shop;
            data.FindProperty("managementPanel").objectReferenceValue = management;
            data.FindProperty("managementDetailsText").objectReferenceValue = detailsLabel;
            data.FindProperty("closeManagementButton").objectReferenceValue = close;
            data.FindProperty("upgradeButtonA").objectReferenceValue = a;
            data.FindProperty("upgradeButtonB").objectReferenceValue = b;
            data.FindProperty("upgradeLabelA").objectReferenceValue = labelA;
            data.FindProperty("upgradeLabelB").objectReferenceValue = labelB;
            data.ApplyModifiedPropertiesWithoutUndo();
            management.gameObject.SetActive(false);
            foreach (var text in UnityEngine.Object.FindFirstObjectByType<Canvas>().GetComponentsInChildren<Text>())
                if (text.text.StartsWith("MEDIEVAL DEFENSE")) text.text = "MEDIEVAL DEFENSE  /  TOWER UPGRADES";
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene, ScenePath)) throw new InvalidOperationException("Could not save M6 scene.");
            string yaml = File.ReadAllText(ScenePath);
            string reference = "level: {fileID: 11400000, guid: " + AssetDatabase.AssetPathToGUID(LevelPath) + ", type: 2}";
            if (yaml.Contains("level: {fileID: 0}")) File.WriteAllText(ScenePath, yaml.Replace("level: {fileID: 0}", reference));
            else if (!yaml.Contains(reference)) throw new InvalidOperationException("M6 scene level reference is invalid.");
            AssetDatabase.ImportAsset(ScenePath, ImportAssetOptions.ForceUpdate);
            var existing = EditorBuildSettings.scenes;
            if (!Array.Exists(existing, entry => entry.path == ScenePath))
            {
                var updated = new EditorBuildSettingsScene[existing.Length + 1]; Array.Copy(existing, updated, existing.Length);
                updated[existing.Length] = new EditorBuildSettingsScene(ScenePath, true);
                EditorBuildSettings.scenes = updated;
            }
        }

        private static RectTransform ContentPanel(Transform parent, string name)
        {
            var root = new GameObject(name, typeof(RectTransform), typeof(Image));
            root.transform.SetParent(parent, false);
            var rect = root.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0, 1); rect.anchorMax = new Vector2(1, 1);
            rect.pivot = new Vector2(.5f, 1); rect.sizeDelta = new Vector2(0, 264);
            rect.anchoredPosition = Vector2.zero;
            var background = root.GetComponent<Image>();
            background.color = new Color(.09f, .12f, .14f, .96f);
            background.raycastTarget = false;
            return rect;
        }
        private static void MoveGlobalControl(Transform control, int column)
        {
            var rect = control.GetComponent<RectTransform>();
            float left = .012f + column * .198f;
            rect.anchorMin = new Vector2(left, 1); rect.anchorMax = new Vector2(left + .187f, 1);
            rect.anchoredPosition = new Vector2(0, -15 - 2 * 132);
        }
        private static void ActionRect(RectTransform rect, float left, float right)
        {
            rect.anchorMin = new Vector2(left, 1); rect.anchorMax = new Vector2(right, 1);
            rect.pivot = new Vector2(.5f, 1); rect.sizeDelta = new Vector2(0, 55);
            rect.anchoredPosition = new Vector2(0, -202);
        }
        private static Button ActionButton(Transform parent, Font font, string name, float left, float right,
            UnityEngine.Events.UnityAction action)
        {
            var root = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            root.transform.SetParent(parent, false);
            ActionRect(root.GetComponent<RectTransform>(), left, right);
            root.GetComponent<Image>().color = new Color(.27f, .38f, .43f);
            var button = root.GetComponent<Button>(); UnityEventTools.AddPersistentListener(button.onClick, action);
            var label = new GameObject("Label", typeof(RectTransform), typeof(Text));
            label.transform.SetParent(root.transform, false);
            var rect = label.GetComponent<RectTransform>(); rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one; rect.offsetMin = rect.offsetMax = Vector2.zero;
            var text = label.GetComponent<Text>(); text.font = font; text.fontSize = 20;
            text.alignment = TextAnchor.MiddleCenter; text.color = Color.white; text.text = name;
            text.raycastTarget = false;
            return button;
        }
        private static Button Choice(Transform parent, Font font, string name, float left, float right,
            UnityEngine.Events.UnityAction action, out Text label)
        {
            var root = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            root.transform.SetParent(parent, false);
            var rect = root.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(left, 1); rect.anchorMax = new Vector2(right, 1);
            rect.pivot = new Vector2(.5f, 1); rect.sizeDelta = new Vector2(0, 108);
            rect.anchoredPosition = new Vector2(0, -86);
            root.GetComponent<Image>().color = new Color(.3f, .4f, .38f);
            var button = root.GetComponent<Button>(); UnityEventTools.AddPersistentListener(button.onClick, action);
            var text = new GameObject("Label", typeof(RectTransform), typeof(Text)); text.transform.SetParent(root.transform, false);
            var textRect = text.GetComponent<RectTransform>(); textRect.anchorMin = Vector2.zero; textRect.anchorMax = Vector2.one;
            textRect.offsetMin = textRect.offsetMax = Vector2.zero;
            label = text.GetComponent<Text>(); label.font = font; label.fontSize = 19;
            label.alignment = TextAnchor.MiddleCenter; label.color = Color.white;
            label.raycastTarget = false;
            return button;
        }
        private static T Load<T>(string path) where T : UnityEngine.Object =>
            AssetDatabase.LoadAssetAtPath<T>(path) ?? throw new InvalidOperationException("Missing asset: " + path);
        private static void Ensure(string path)
        {
            if (!AssetDatabase.IsValidFolder(path)) AssetDatabase.CreateFolder("Assets/_Project/Data", path.Substring(path.LastIndexOf('/') + 1));
        }
        private static void Set(SerializedObject obj, string name, string value) => obj.FindProperty(name).stringValue = value;
        private static void Set(SerializedObject obj, string name, int value) => obj.FindProperty(name).intValue = value;
        private static void Set(SerializedObject obj, string name, float value) => obj.FindProperty(name).floatValue = value;
        private static void SetArray<T>(SerializedObject obj, string name, T[] values) where T : UnityEngine.Object
        {
            var array = obj.FindProperty(name); array.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++) array.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
        }
    }
}

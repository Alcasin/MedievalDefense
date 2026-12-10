using System;
using System.IO;
using MedievalDefense.Application;
using MedievalDefense.Presentation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace MedievalDefense.Editor
{
    public static class M5SceneBuilder
    {
        private const string ScenePath = "Assets/_Project/Scenes/M5_EnemyRoster.unity";
        private const string EnemyFolder = "Assets/_Project/Data/M5_Enemies";
        private const string WaveFolder = "Assets/_Project/Data/M5_Waves";
        private const string LevelPath = "Assets/_Project/Data/M5_ProvisionalLevel.asset";

        private readonly struct Spawn
        {
            public readonly int Enemy, Count, Route;
            public readonly float Interval, Delay;
            public Spawn(int enemy, int count, float interval, float delay, int route)
            { Enemy = enemy; Count = count; Interval = interval; Delay = delay; Route = route; }
        }

        public static void Build()
        {
            EnsureFolder(EnemyFolder); EnsureFolder(WaveFolder);
            var goblin = AssetDatabase.LoadAssetAtPath<EnemyDefinition>("Assets/_Project/Data/Goblin.asset");
            if (goblin == null) throw new InvalidOperationException("Approved Goblin asset is missing.");
            var enemies = new[]
            {
                goblin,
                Enemy("Skeleton", 12, 1.6f, 0, 2, 1, 0.16f, new Color(0.92f, 0.91f, 0.78f)),
                Enemy("Armored Orc", 100, 1f, 12, 12, 2, 0.27f, new Color(0.31f, 0.38f, 0.42f)),
                Enemy("Stone Golem", 300, 0.65f, 4, 25, 4, 0.38f, new Color(0.53f, 0.53f, 0.5f)),
                Enemy("Troll", 160, 0.9f, 0, 16, 3, 0.3f, new Color(0.38f, 0.62f, 0.31f), 8, 2),
                Enemy("Dark Shaman", 80, 1.2f, 0, 18, 2, 0.23f, new Color(0.59f, 0.3f, 0.76f), 0, 0, 1.8f, 5, 0.2f),
                Enemy("Ogre Warlord", 1500, 0.55f, 10, 100, 20, 0.5f, new Color(0.55f, 0.16f, 0.16f), 0, 0, 0, 0, 0, 0.5f, true)
            };
            // Each group uses an existing route; overlap is deliberate for swarm and support inspection.
            var compositions = new[]
            {
                new[] { new Spawn(0, 6, 0.8f, 0, 0), new Spawn(0, 6, 0.8f, 0.3f, 1) },
                new[] { new Spawn(1, 18, 0.22f, 0, 0), new Spawn(1, 18, 0.22f, 0.12f, 1) },
                new[] { new Spawn(2, 2, 1.4f, 0, 0), new Spawn(2, 2, 1.4f, 0.35f, 1), new Spawn(0, 6, 0.45f, 0.5f, 0) },
                new[] { new Spawn(3, 1, 2.5f, 0, 0), new Spawn(3, 1, 2.5f, 0.5f, 1) },
                new[] { new Spawn(4, 2, 2.2f, 0, 0), new Spawn(4, 2, 2.2f, 0.7f, 1), new Spawn(0, 6, 0.55f, 0.4f, 0) },
                new[] { new Spawn(5, 1, 3f, 0.2f, 0), new Spawn(2, 2, 1.2f, 0, 0), new Spawn(5, 1, 3f, 0.5f, 1), new Spawn(4, 2, 1.8f, 0, 1) },
                new[] { new Spawn(1, 10, 0.28f, 0, 0), new Spawn(2, 2, 1.4f, 0.3f, 1), new Spawn(3, 1, 3f, 0.8f, 0), new Spawn(5, 2, 3f, 0.5f, 1), new Spawn(4, 1, 2f, 1.5f, 1) },
                new[] { new Spawn(6, 1, 1f, 0, 0), new Spawn(5, 1, 2.5f, 0.4f, 1), new Spawn(2, 2, 1.2f, 0.4f, 1), new Spawn(1, 8, 0.3f, 0.8f, 1) }
            };
            var waves = new WaveDefinition[compositions.Length];
            for (int i = 0; i < waves.Length; i++)
            {
                string path = WaveFolder + "/Wave_" + (i + 1).ToString("00") + ".asset";
                var wave = AssetDatabase.LoadAssetAtPath<WaveDefinition>(path);
                if (wave == null) { wave = ScriptableObject.CreateInstance<WaveDefinition>(); AssetDatabase.CreateAsset(wave, path); }
                var data = new SerializedObject(wave);
                data.FindProperty("waveId").stringValue = "m5_wave_" + (i + 1).ToString("00");
                data.FindProperty("completionReward").intValue = 300;
                var groups = data.FindProperty("groups"); groups.arraySize = compositions[i].Length;
                for (int j = 0; j < compositions[i].Length; j++)
                {
                    var spec = compositions[i][j]; var group = groups.GetArrayElementAtIndex(j);
                    group.FindPropertyRelative("enemy").objectReferenceValue = enemies[spec.Enemy];
                    group.FindPropertyRelative("count").intValue = spec.Count;
                    group.FindPropertyRelative("interval").floatValue = spec.Interval;
                    group.FindPropertyRelative("initialDelay").floatValue = spec.Delay;
                    group.FindPropertyRelative("routeId").stringValue = spec.Route == 0 ? "route_a" : "route_b";
                }
                data.ApplyModifiedPropertiesWithoutUndo(); waves[i] = wave;
            }
            var level = AssetDatabase.LoadAssetAtPath<LevelDefinition>(LevelPath);
            if (level == null) { level = ScriptableObject.CreateInstance<LevelDefinition>(); AssetDatabase.CreateAsset(level, LevelPath); }
            var levelData = new SerializedObject(level);
            levelData.FindProperty("levelId").stringValue = "m5_enemy_roster";
            levelData.FindProperty("displayName").stringValue = "Enemy Roster Development Level";
            levelData.FindProperty("startingGold").intValue = 1700;
            levelData.FindProperty("startingCastleHealth").intValue = 30;
            levelData.FindProperty("routeAId").stringValue = "route_a";
            levelData.FindProperty("routeBId").stringValue = "route_b";
            var waveList = levelData.FindProperty("waves"); waveList.arraySize = waves.Length;
            for (int i = 0; i < waves.Length; i++) waveList.GetArrayElementAtIndex(i).objectReferenceValue = waves[i];
            var towers = AssetDatabase.LoadAssetAtPath<LevelDefinition>("Assets/_Project/Data/M4_ProvisionalLevel.asset");
            var sourceData = new SerializedObject(towers).FindProperty("availableTowers");
            var towerList = levelData.FindProperty("availableTowers"); towerList.arraySize = sourceData.arraySize;
            for (int i = 0; i < sourceData.arraySize; i++)
                towerList.GetArrayElementAtIndex(i).objectReferenceValue = sourceData.GetArrayElementAtIndex(i).objectReferenceValue;
            levelData.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            level = AssetDatabase.LoadAssetAtPath<LevelDefinition>(LevelPath);
            if (level == null) throw new InvalidOperationException("M5 level asset failed to import.");
            var source = EditorSceneManager.OpenScene("Assets/_Project/Scenes/M4_AdvancedCombat.unity", OpenSceneMode.Single);
            if (!EditorSceneManager.SaveScene(source, ScenePath, true)) throw new InvalidOperationException("Could not copy M4 scene.");
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var controller = UnityEngine.Object.FindFirstObjectByType<M3GameController>();
            foreach (var authoredRoute in UnityEngine.Object.FindObjectsByType<RouteAuthoring>(FindObjectsSortMode.None))
            {
                if (authoredRoute.RouteId != "route_a") continue;
                var routeData = new SerializedObject(authoredRoute);
                var points = routeData.FindProperty("waypoints");
                var castle = points.GetArrayElementAtIndex(points.arraySize - 1).objectReferenceValue;
                var bend = new GameObject("M5 Route A Bend");
                bend.transform.SetParent(authoredRoute.transform, false);
                bend.transform.position = new Vector3(0.5f, 1.3f, 0);
                points.arraySize++;
                points.GetArrayElementAtIndex(points.arraySize - 2).objectReferenceValue = bend.transform;
                points.GetArrayElementAtIndex(points.arraySize - 1).objectReferenceValue = castle;
                routeData.ApplyModifiedPropertiesWithoutUndo();
            }
            var controllerData = new SerializedObject(controller);
            controllerData.FindProperty("level").objectReferenceValue = level;
            var safeArea = UnityEngine.Object.FindFirstObjectByType<Canvas>().transform.Find("Safe Area");
            var bossAreaObject = new GameObject("Boss Health Area", typeof(RectTransform));
            bossAreaObject.transform.SetParent(safeArea, false);
            var bossArea = bossAreaObject.GetComponent<RectTransform>();
            bossArea.anchorMin = new Vector2(0.08f, 1); bossArea.anchorMax = new Vector2(0.92f, 1);
            bossArea.pivot = new Vector2(0.5f, 1);
            bossArea.anchoredPosition = new Vector2(0, -296); bossArea.sizeDelta = new Vector2(0, 30);
            controllerData.FindProperty("bossHudArea").objectReferenceValue = bossArea;
            controllerData.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(controller);
            controllerData.Update();
            if (controllerData.FindProperty("level").objectReferenceValue != level)
                throw new InvalidOperationException("M5 controller level reference was not applied.");
            foreach (var label in UnityEngine.Object.FindFirstObjectByType<Canvas>().GetComponentsInChildren<Text>())
                if (label.text.StartsWith("MEDIEVAL DEFENSE")) label.text = "MEDIEVAL DEFENSE  /  ENEMY ROSTER";
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene, ScenePath)) throw new InvalidOperationException("Could not save M5 scene.");
            // A copied scene can lose a newly created ScriptableObject reference during batch import.
            // Bind the saved YAML to the imported asset GUID, then reimport the scene.
            string yaml = File.ReadAllText(ScenePath);
            string reference = "level: {fileID: 11400000, guid: " + AssetDatabase.AssetPathToGUID(LevelPath) + ", type: 2}";
            if (yaml.Contains("level: {fileID: 0}"))
                File.WriteAllText(ScenePath, yaml.Replace("level: {fileID: 0}", reference));
            else if (!yaml.Contains(reference))
                throw new InvalidOperationException("Copied M5 scene has an unexpected level reference.");
            AssetDatabase.ImportAsset(ScenePath, ImportAssetOptions.ForceUpdate);
            var existing = EditorBuildSettings.scenes;
            bool registered = Array.Exists(existing, entry => entry.path == ScenePath);
            if (!registered)
            {
                var buildScenes = new EditorBuildSettingsScene[existing.Length + 1];
                Array.Copy(existing, buildScenes, existing.Length);
                buildScenes[existing.Length] = new EditorBuildSettingsScene(ScenePath, true);
                EditorBuildSettings.scenes = buildScenes;
            }
            AssetDatabase.SaveAssets();
            Debug.Log("M5 enemy roster scene generated: " + ScenePath);
        }

        private static EnemyDefinition Enemy(string name, float health, float speed, float armor, int reward,
            int castleDamage, float radius, Color color, float regeneration = 0, float delay = 0,
            float auraRadius = 0, float auraHealing = 0, float auraHaste = 0, float resistance = 0, bool boss = false)
        {
            string path = EnemyFolder + "/" + name.Replace(' ', '_') + ".asset";
            var definition = AssetDatabase.LoadAssetAtPath<EnemyDefinition>(path);
            if (definition == null) { definition = ScriptableObject.CreateInstance<EnemyDefinition>(); AssetDatabase.CreateAsset(definition, path); }
            var data = new SerializedObject(definition);
            data.FindProperty("enemyId").stringValue = name.ToLowerInvariant().Replace(' ', '_');
            data.FindProperty("displayName").stringValue = name;
            data.FindProperty("maximumHealth").floatValue = health;
            data.FindProperty("baseSpeed").floatValue = speed;
            data.FindProperty("physicalArmor").floatValue = armor;
            data.FindProperty("killReward").intValue = reward;
            data.FindProperty("castleDamage").intValue = castleDamage;
            data.FindProperty("collisionRadius").floatValue = radius;
            data.FindProperty("regenerationRate").floatValue = regeneration;
            data.FindProperty("regenerationDelay").floatValue = delay;
            data.FindProperty("auraRadius").floatValue = auraRadius;
            data.FindProperty("auraHealingRate").floatValue = auraHealing;
            data.FindProperty("auraHaste").floatValue = auraHaste;
            data.FindProperty("slowResistance").floatValue = resistance;
            data.FindProperty("isBoss").boolValue = boss;
            data.FindProperty("enrageThreshold").floatValue = 0.5f;
            data.FindProperty("berserkThreshold").floatValue = 0.25f;
            data.FindProperty("enrageSpeedMultiplier").floatValue = 1.4f;
            data.FindProperty("berserkSpeedMultiplier").floatValue = 1.8f;
            data.FindProperty("placeholderPrefab").objectReferenceValue = Placeholder(name, radius, color);
            data.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(definition);
            return definition;
        }

        private static GameObject Placeholder(string name, float radius, Color color)
        {
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Project/Art/PlaceholderSquare.png");
            var root = new GameObject(name + " Placeholder", typeof(SpriteRenderer));
            root.transform.localScale = Vector3.one * radius * 2;
            var renderer = root.GetComponent<SpriteRenderer>(); renderer.sprite = sprite; renderer.color = color; renderer.sortingOrder = 9;
            var marker = new GameObject(name == "Armored Orc" ? "Armor Plate" : "Identity Marker", typeof(SpriteRenderer));
            marker.transform.SetParent(root.transform, false);
            marker.transform.localPosition = new Vector3(0, 0.25f, 0);
            marker.transform.localScale = name == "Skeleton" ? new Vector3(0.2f, 0.7f, 1) :
                name == "Stone Golem" ? new Vector3(0.8f, 0.2f, 1) :
                name == "Dark Shaman" ? new Vector3(0.35f, 0.8f, 1) : new Vector3(0.8f, 0.3f, 1);
            var emblem = marker.GetComponent<SpriteRenderer>(); emblem.sprite = sprite;
            emblem.color = new Color(0.08f, 0.1f, 0.14f); emblem.sortingOrder = 10;
            string path = "Assets/_Project/Prefabs/" + name.Replace(' ', '_') + "_Placeholder.prefab";
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            UnityEngine.Object.DestroyImmediate(root);
            return prefab;
        }

        private static void EnsureFolder(string path)
        {
            if (!AssetDatabase.IsValidFolder(path))
                AssetDatabase.CreateFolder("Assets/_Project/Data", path.Substring(path.LastIndexOf('/') + 1));
        }
    }
}

using MedievalDefense.Application;
using MedievalDefense.Domain;
using MedievalDefense.Presentation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace MedievalDefense.Editor
{
    public static class M4SceneBuilder
    {
        private const string M4 = "Assets/_Project/Scenes/M4_AdvancedCombat.unity";
        private const string Folder = "Assets/_Project/Data/M4_Towers";
        private const string Waves = "Assets/_Project/Data/M4_Waves";
        private const string LevelPath = "Assets/_Project/Data/M4_ProvisionalLevel.asset";

        public static void Build()
        {
            const string m3 = "Assets/_Project/Scenes/M3_WavesEconomyVerticalSlice.unity";
            var source = EditorSceneManager.OpenScene(m3, OpenSceneMode.Single);
            if (!EditorSceneManager.SaveScene(source, M4, true)) throw new System.InvalidOperationException("Could not copy M3 scene.");
            var scene = EditorSceneManager.OpenScene(M4, OpenSceneMode.Single);
            var square = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Project/Art/PlaceholderSquare.png");
            var goblin = AssetDatabase.LoadAssetAtPath<EnemyDefinition>("Assets/_Project/Data/Goblin.asset");
            var archer = AssetDatabase.LoadAssetAtPath<TowerDefinition>("Assets/_Project/Data/Archer.asset");
            var cannon = AssetDatabase.LoadAssetAtPath<TowerDefinition>("Assets/_Project/Data/Cannon.asset");
            if (square == null || goblin == null || archer == null || cannon == null)
                throw new System.InvalidOperationException("Base M3 assets missing.");
            EnsureFolder(Folder); EnsureFolder(Waves);
            var extras = new[]
            {
                Tower("Bomb", 18, 1.8f, 2.8f, 0.45f, 7, 220, AttackBehavior.FixedAreaProjectile,
                    DamageType.Physical, new Color(0.95f, 0.4f, 0.15f), 0.9f),
                Tower("Frost", 4, 1.2f, 2.4f, 0.35f, 1, 150, AttackBehavior.FrostBurst,
                    DamageType.Magical, new Color(0.3f, 0.82f, 1f), 0.8f, 0.3f, 2),
                Tower("Tesla", 16, 1.3f, 2.7f, 0.45f, 1, 300, AttackBehavior.ChainLightning,
                    DamageType.Magical, new Color(0.55f, 0.95f, 1f), 0, 0, 0, 4, 1.2f, 0.75f),
                Tower("Ballista", 22, 2f, 4f, 0.55f, 12, 280, AttackBehavior.PiercingProjectile,
                    DamageType.Physical, new Color(0.76f, 0.6f, 0.32f), 0, 0, 0, 4, 0, 0, 5, 0.08f),
                Tower("Inferno", 8, 0.2f, 2.8f, 0.45f, 1, 350, AttackBehavior.InfernoBeam,
                    DamageType.Magical, new Color(1f, 0.62f, 0.08f), 0, 0, 0, 0, 0, 0, 0, 0, 20, 40)
            };
            var level = CreateLevel(goblin, archer, cannon, extras);
            var controller = Object.FindFirstObjectByType<M3GameController>();
            var serialized = new SerializedObject(controller);
            serialized.FindProperty("level").objectReferenceValue = level;
            var extraProperty = serialized.FindProperty("extraTowers"); extraProperty.arraySize = extras.Length;
            for (int i = 0; i < extras.Length; i++) extraProperty.GetArrayElementAtIndex(i).objectReferenceValue = extras[i];
            var safe = Object.FindFirstObjectByType<Canvas>().transform.Find("Safe Area");
            var controls = safe.Find("M3 Gameplay Controls");
            controls.name = "M4 Gameplay Controls";
            controls.GetComponent<RectTransform>().sizeDelta = new Vector2(0, 410);
            Move(controls.Find("CANCEL"), 2, 1);
            Move(controls.Find("SELL"), 3, 1);
            Move(controls.Find("START WAVE"), 4, 1);
            Move(controls.Find("AUTO OFF"), 0, 2);
            Move(controls.Find("SPEED 1x"), 1, 2);
            Move(controls.Find("PAUSE"), 2, 2);
            Move(controls.Find("HIDE PREVIEW"), 3, 2);
            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var shops = new Image[5];
            for (int i = 0; i < extras.Length; i++)
                shops[i] = Shop(controls, font, extras[i], i < 3 ? i + 2 : i - 3, i < 3 ? 0 : 1, controller);
            var images = serialized.FindProperty("extraShopImages"); images.arraySize = shops.Length;
            for (int i = 0; i < shops.Length; i++) images.GetArrayElementAtIndex(i).objectReferenceValue = shops[i];
            serialized.ApplyModifiedPropertiesWithoutUndo();
            foreach (var text in safe.Find("M3 Gameplay HUD").GetComponentsInChildren<Text>())
                if (text.text.StartsWith("MEDIEVAL DEFENSE")) text.text = "MEDIEVAL DEFENSE  /  ADVANCED COMBAT";
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene, M4)) throw new System.InvalidOperationException("Could not save M4 scene.");
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene("Assets/_Project/Scenes/M0_Foundation.unity", true),
                new EditorBuildSettingsScene("Assets/_Project/Scenes/M1_RouteAndEnemy.unity", true),
                new EditorBuildSettingsScene("Assets/_Project/Scenes/M2_TowerPlacementAndCombat.unity", true),
                new EditorBuildSettingsScene(m3, true), new EditorBuildSettingsScene(M4, true)
            };
            AssetDatabase.SaveAssets();
            Debug.Log("M4 advanced combat scene generated: " + M4);
        }

        private static void EnsureFolder(string path)
        {
            if (!AssetDatabase.IsValidFolder(path)) AssetDatabase.CreateFolder("Assets/_Project/Data", path.Substring(path.LastIndexOf('/') + 1));
        }

        private static void Move(Transform control, int column, int row)
        {
            var rect = control.GetComponent<RectTransform>();
            float left = 0.012f + column * 0.198f;
            rect.anchorMin = new Vector2(left, 1); rect.anchorMax = new Vector2(left + 0.187f, 1);
            rect.anchoredPosition = new Vector2(0, -15 - row * 132);
        }

        private static Image Shop(Transform parent, Font font, TowerDefinition definition, int column, int row,
            M3GameController controller)
        {
            string label = definition.TowerId.ToUpperInvariant() + " " + definition.ToStats().PurchasePrice;
            var rect = M2SceneBuilder.ControlRect(parent, label, column, row);
            var source = rect.gameObject.AddComponent<TowerShopDragSource>();
            M2SceneBuilder.SetReference(source, "controller", controller);
            M2SceneBuilder.SetReference(source, "definition", definition);
            var text = M2SceneBuilder.TextLabel(rect, label + " Label", font, 19, 0, 110);
            text.text = label;
            var textRect = text.GetComponent<RectTransform>();
            textRect.anchorMin = Vector2.zero; textRect.anchorMax = Vector2.one;
            textRect.offsetMin = textRect.offsetMax = Vector2.zero;
            return rect.GetComponent<Image>();
        }

        private static TowerDefinition Tower(string name, float damage, float interval, float range, float footprint,
            float speed, int price, AttackBehavior behavior, DamageType type, Color color, float radius = 0,
            float slow = 0, float duration = 0, int maxTargets = 0, float jump = 0, float falloff = 0,
            float travel = 0, float collision = 0, float stage2 = 0, float stage3 = 0)
        {
            string path = Folder + "/" + name + ".asset";
            var definition = AssetDatabase.LoadAssetAtPath<TowerDefinition>(path);
            if (definition == null) { definition = ScriptableObject.CreateInstance<TowerDefinition>(); AssetDatabase.CreateAsset(definition, path); }
            var prefab = Placeholder(name, color);
            var data = new SerializedObject(definition);
            data.FindProperty("towerId").stringValue = name.ToLowerInvariant();
            data.FindProperty("displayName").stringValue = name + " Tower";
            data.FindProperty("damage").floatValue = damage;
            data.FindProperty("attackInterval").floatValue = interval;
            data.FindProperty("attackRange").floatValue = range;
            data.FindProperty("footprintRadius").floatValue = footprint;
            data.FindProperty("projectileSpeed").floatValue = speed;
            data.FindProperty("purchasePrice").intValue = price;
            data.FindProperty("attackBehavior").enumValueIndex = (int)behavior;
            data.FindProperty("damageType").enumValueIndex = (int)type;
            data.FindProperty("effectRadius").floatValue = radius;
            data.FindProperty("slowStrength").floatValue = slow;
            data.FindProperty("slowDuration").floatValue = duration;
            data.FindProperty("maxTargets").intValue = maxTargets;
            data.FindProperty("jumpDistance").floatValue = jump;
            data.FindProperty("damageFalloff").floatValue = falloff;
            data.FindProperty("maxTravelDistance").floatValue = travel;
            data.FindProperty("collisionRadius").floatValue = collision;
            data.FindProperty("stage2Dps").floatValue = stage2;
            data.FindProperty("stage3Dps").floatValue = stage3;
            data.FindProperty("placeholderPrefab").objectReferenceValue = prefab;
            data.FindProperty("projectileColor").colorValue = color;
            data.FindProperty("projectileVisualSize").floatValue = name == "Ballista" ? 0.16f : 0.19f;
            data.ApplyModifiedPropertiesWithoutUndo();
            return definition;
        }

        private static GameObject Placeholder(string name, Color color)
        {
            var square = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Project/Art/PlaceholderSquare.png");
            var root = new GameObject(name + " Placeholder", typeof(SpriteRenderer));
            root.transform.localScale = Vector3.one * (name == "Ballista" ? 0.72f : 0.62f);
            var sprite = root.GetComponent<SpriteRenderer>(); sprite.sprite = square; sprite.color = color; sprite.sortingOrder = 9;
            var marker = new GameObject("Attack Emblem", typeof(SpriteRenderer));
            marker.transform.SetParent(root.transform, false);
            marker.transform.localPosition = new Vector3(0, 0.35f, 0);
            marker.transform.localScale = name == "Ballista" ? new Vector3(1.1f, 0.18f, 1) :
                name == "Tesla" ? new Vector3(0.18f, 0.8f, 1) :
                name == "Inferno" ? new Vector3(0.38f, 0.65f, 1) : Vector3.one * 0.42f;
            var indicator = marker.GetComponent<SpriteRenderer>(); indicator.sprite = square;
            indicator.color = new Color(0.1f, 0.15f, 0.2f); indicator.sortingOrder = 10;
            string path = "Assets/_Project/Prefabs/" + name + "_Placeholder.prefab";
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            return prefab;
        }

        private static LevelDefinition CreateLevel(EnemyDefinition goblin, TowerDefinition archer,
            TowerDefinition cannon, TowerDefinition[] extras)
        {
            var specs = new[]
            {
                new[] { 6, 0 }, new[] { 0, 8 }, new[] { 6, 6 },
                new[] { 8, 8 }, new[] { 10, 10 }, new[] { 12, 12 }
            };
            var waves = new WaveDefinition[6];
            for (int i = 0; i < waves.Length; i++)
            {
                string path = Waves + "/Wave_" + (i + 1).ToString("00") + ".asset";
                var wave = AssetDatabase.LoadAssetAtPath<WaveDefinition>(path);
                if (wave == null) { wave = ScriptableObject.CreateInstance<WaveDefinition>(); AssetDatabase.CreateAsset(wave, path); }
                var data = new SerializedObject(wave);
                data.FindProperty("waveId").stringValue = "m4_wave_" + (i + 1).ToString("00");
                data.FindProperty("completionReward").intValue = 100;
                var groups = data.FindProperty("groups");
                groups.arraySize = specs[i][0] == 0 || specs[i][1] == 0 ? 1 : 2;
                for (int group = 0; group < groups.arraySize; group++)
                {
                    bool routeB = specs[i][0] == 0 || (specs[i][0] > 0 && group == 1);
                    var entry = groups.GetArrayElementAtIndex(group);
                    entry.FindPropertyRelative("enemy").objectReferenceValue = goblin;
                    entry.FindPropertyRelative("count").intValue = specs[i][routeB ? 1 : 0];
                    entry.FindPropertyRelative("interval").floatValue = i < 2 ? 1f : i < 4 ? 0.7f : 0.5f;
                    entry.FindPropertyRelative("initialDelay").floatValue = routeB && group == 1 ? 0.25f : 0;
                    entry.FindPropertyRelative("routeId").stringValue = routeB ? "route_b" : "route_a";
                }
                data.ApplyModifiedPropertiesWithoutUndo(); waves[i] = wave;
            }
            var level = AssetDatabase.LoadAssetAtPath<LevelDefinition>(LevelPath);
            if (level == null) { level = ScriptableObject.CreateInstance<LevelDefinition>(); AssetDatabase.CreateAsset(level, LevelPath); }
            var levelData = new SerializedObject(level);
            levelData.FindProperty("levelId").stringValue = "m4_advanced_combat";
            levelData.FindProperty("displayName").stringValue = "Advanced Combat Test Level";
            levelData.FindProperty("startingGold").intValue = 1700;
            levelData.FindProperty("startingCastleHealth").intValue = 30;
            levelData.FindProperty("routeAId").stringValue = "route_a";
            levelData.FindProperty("routeBId").stringValue = "route_b";
            var waveList = levelData.FindProperty("waves"); waveList.arraySize = waves.Length;
            for (int i = 0; i < waves.Length; i++) waveList.GetArrayElementAtIndex(i).objectReferenceValue = waves[i];
            var towers = levelData.FindProperty("availableTowers"); towers.arraySize = 7;
            towers.GetArrayElementAtIndex(0).objectReferenceValue = archer;
            towers.GetArrayElementAtIndex(1).objectReferenceValue = cannon;
            for (int i = 0; i < extras.Length; i++) towers.GetArrayElementAtIndex(i + 2).objectReferenceValue = extras[i];
            levelData.ApplyModifiedPropertiesWithoutUndo(); return level;
        }
    }
}

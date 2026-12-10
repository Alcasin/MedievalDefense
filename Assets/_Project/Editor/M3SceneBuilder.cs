using MedievalDefense.Application;
using MedievalDefense.Presentation;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace MedievalDefense.Editor
{
    public static class M3SceneBuilder
    {
        private const string M0 = "Assets/_Project/Scenes/M0_Foundation.unity";
        private const string M1 = "Assets/_Project/Scenes/M1_RouteAndEnemy.unity";
        private const string M2 = "Assets/_Project/Scenes/M2_TowerPlacementAndCombat.unity";
        private const string M3 = "Assets/_Project/Scenes/M3_WavesEconomyVerticalSlice.unity";
        private const string LevelPath = "Assets/_Project/Data/M3_ProvisionalLevel.asset";
        private const string WaveFolder = "Assets/_Project/Data/Waves";

        public static void Build()
        {
            var source = EditorSceneManager.OpenScene(M2, OpenSceneMode.Single);
            if (!EditorSceneManager.SaveScene(source, M3, true)) throw new System.InvalidOperationException("Could not copy M2 scene.");
            var scene = EditorSceneManager.OpenScene(M3, OpenSceneMode.Single);
            var goblin = AssetDatabase.LoadAssetAtPath<EnemyDefinition>("Assets/_Project/Data/Goblin.asset");
            var archer = AssetDatabase.LoadAssetAtPath<TowerDefinition>("Assets/_Project/Data/Archer.asset");
            var cannon = AssetDatabase.LoadAssetAtPath<TowerDefinition>("Assets/_Project/Data/Cannon.asset");
            var square = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Project/Art/PlaceholderSquare.png");
            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (goblin == null || archer == null || cannon == null || square == null || font == null)
                throw new System.InvalidOperationException("M2 assets missing.");
            var level = CreateLevel(goblin, archer, cannon);
            var oldController = Object.FindFirstObjectByType<M2DebugController>();
            if (oldController == null) throw new System.InvalidOperationException("M2 controller missing.");
            Object.DestroyImmediate(oldController.gameObject);
            var canvas = Object.FindFirstObjectByType<Canvas>();
            var safe = canvas.transform.Find("Safe Area");
            Object.DestroyImmediate(safe.Find("Battlefield Input Surface").gameObject);
            Object.DestroyImmediate(safe.Find("M2 Debug HUD").gameObject);
            Object.DestroyImmediate(safe.Find("M2 Debug Controls").gameObject);
            canvas.name = "M3 Gameplay Canvas";
            var routes = Object.FindObjectsByType<RouteAuthoring>(FindObjectsSortMode.None);
            RouteAuthoring a = null, b = null;
            foreach (var route in routes)
            {
                if (route.RouteId == "route_a") a = route;
                if (route.RouteId == "route_b") b = route;
            }
            if (a == null || b == null) throw new System.InvalidOperationException("Routes missing.");
            var controller = new GameObject("M3 Level Session").AddComponent<M3GameController>();
            var serialized = new SerializedObject(controller);
            serialized.FindProperty("level").objectReferenceValue = level;
            serialized.FindProperty("goblin").objectReferenceValue = goblin;
            serialized.FindProperty("archer").objectReferenceValue = archer;
            serialized.FindProperty("cannon").objectReferenceValue = cannon;
            serialized.FindProperty("routeA").objectReferenceValue = a;
            serialized.FindProperty("routeB").objectReferenceValue = b;
            serialized.FindProperty("worldCamera").objectReferenceValue = Object.FindFirstObjectByType<Camera>();
            serialized.FindProperty("squareSprite").objectReferenceValue = square;
            serialized.FindProperty("enemyContainer").objectReferenceValue = GameObject.Find("Active Goblins").transform;
            serialized.FindProperty("towerContainer").objectReferenceValue = GameObject.Find("Placed Towers and Preview").transform;
            serialized.FindProperty("projectileContainer").objectReferenceValue = GameObject.Find("Active Projectiles").transform;

            var surface = new GameObject("Battlefield Input Surface", typeof(RectTransform), typeof(Image), typeof(BattlefieldInputSurface));
            surface.transform.SetParent(safe, false);
            var surfaceRect = surface.GetComponent<RectTransform>();
            surfaceRect.anchorMin = Vector2.zero; surfaceRect.anchorMax = Vector2.one;
            surfaceRect.offsetMin = Vector2.zero; surfaceRect.offsetMax = Vector2.zero;
            surface.GetComponent<Image>().color = new Color(1, 1, 1, 0);
            M2SceneBuilder.SetReference(surface.GetComponent<BattlefieldInputSurface>(), "controller", controller);

            var header = M2SceneBuilder.Panel(safe, "M3 Gameplay HUD", true, 285);
            M2SceneBuilder.TextLabel(header.transform, "MEDIEVAL DEFENSE  /  PROVISIONAL LEVEL", font, 32, -7, 42);
            var status = M2SceneBuilder.TextLabel(header.transform, "Status", font, 24, -50, 75);
            var details = M2SceneBuilder.TextLabel(header.transform, "Tower Details", font, 22, -129, 68);
            var wavePreview = M2SceneBuilder.TextLabel(header.transform, "Wave Preview", font, 23, -205, 66);
            serialized.FindProperty("statusText").objectReferenceValue = status;
            serialized.FindProperty("detailsText").objectReferenceValue = details;
            serialized.FindProperty("wavePreviewText").objectReferenceValue = wavePreview;

            var controls = M2SceneBuilder.Panel(safe, "M3 Gameplay Controls", false, 280);
            var archerShop = Shop(controls.transform, font, "ARCHER 100", 0, archer, controller);
            var cannonShop = Shop(controls.transform, font, "CANNON 180", 1, cannon, controller);
            serialized.FindProperty("archerShopImage").objectReferenceValue = archerShop;
            serialized.FindProperty("cannonShopImage").objectReferenceValue = cannonShop;
            M2SceneBuilder.Button(controls.transform, font, "CANCEL", 2, 0, controller.CancelPlacement);
            var sell = Button(controls.transform, font, "SELL", 3, 0, controller.SellSelectedTowerButton);
            var start = Button(controls.transform, font, "START WAVE", 0, 1, controller.StartWaveButton);
            var auto = Button(controls.transform, font, "AUTO OFF", 1, 1, controller.ToggleAutoStart);
            var speed = Button(controls.transform, font, "SPEED 1x", 2, 1, controller.CycleSpeed);
            var pause = Button(controls.transform, font, "PAUSE", 3, 1, controller.TogglePause);
            var previewButton = Button(controls.transform, font, "HIDE PREVIEW", 4, 1, controller.ToggleWavePreview);
            serialized.FindProperty("sellButton").objectReferenceValue = sell;
            serialized.FindProperty("startButton").objectReferenceValue = start;
            serialized.FindProperty("autoButton").objectReferenceValue = auto;
            serialized.FindProperty("speedButton").objectReferenceValue = speed;
            serialized.FindProperty("pauseButton").objectReferenceValue = pause;
            serialized.FindProperty("previewButton").objectReferenceValue = previewButton;

            var resultPanel = new GameObject("Result Panel", typeof(RectTransform), typeof(Image));
            resultPanel.transform.SetParent(safe, false);
            var resultRect = resultPanel.GetComponent<RectTransform>();
            resultRect.anchorMin = resultRect.anchorMax = new Vector2(0.5f, 0.5f);
            resultRect.sizeDelta = new Vector2(920, 570);
            resultRect.anchoredPosition = Vector2.zero;
            resultPanel.GetComponent<Image>().color = new Color(0.08f, 0.12f, 0.15f, 0.97f);
            var resultText = M2SceneBuilder.TextLabel(resultPanel.transform, "Result", font, 31, -26, 425);
            var retryRect = M2SceneBuilder.ControlRect(resultPanel.transform, "RETRY", 1, 0);
            retryRect.anchorMin = retryRect.anchorMax = new Vector2(0.5f, 0);
            retryRect.pivot = new Vector2(0.5f, 0);
            retryRect.sizeDelta = new Vector2(260, 90);
            retryRect.anchoredPosition = new Vector2(0, 22);
            var retry = retryRect.gameObject.AddComponent<Button>();
            UnityEventTools.AddPersistentListener(retry.onClick, controller.Retry);
            var retryLabel = M2SceneBuilder.TextLabel(retryRect, "RETRY", font, 27, 0, 90);
            var retryLabelRect = retryLabel.GetComponent<RectTransform>();
            retryLabelRect.anchorMin = Vector2.zero; retryLabelRect.anchorMax = Vector2.one;
            retryLabelRect.offsetMin = retryLabelRect.offsetMax = Vector2.zero;
            serialized.FindProperty("resultPanel").objectReferenceValue = resultPanel;
            serialized.FindProperty("resultText").objectReferenceValue = resultText;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            resultPanel.SetActive(false);

            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene, M3)) throw new System.InvalidOperationException("Could not save M3 scene.");
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(M0, true), new EditorBuildSettingsScene(M1, true),
                new EditorBuildSettingsScene(M2, true), new EditorBuildSettingsScene(M3, true) };
            AssetDatabase.SaveAssets();
            Debug.Log("M3 vertical slice scene generated: " + M3);
        }

        private static Button Button(Transform parent, Font font, string label, int column, int row, UnityEngine.Events.UnityAction action)
        {
            M2SceneBuilder.Button(parent, font, label, column, row, action);
            return parent.Find(label).GetComponent<Button>();
        }

        private static Image Shop(Transform parent, Font font, string label, int column, TowerDefinition definition, M3GameController controller)
        {
            var rect = M2SceneBuilder.ControlRect(parent, label, column, 0);
            var image = rect.GetComponent<Image>();
            image.color = new Color(0.36f, 0.48f, 0.37f);
            var source = rect.gameObject.AddComponent<TowerShopDragSource>();
            M2SceneBuilder.SetReference(source, "controller", controller);
            M2SceneBuilder.SetReference(source, "definition", definition);
            var text = M2SceneBuilder.TextLabel(rect, label, font, 19, 0, 110);
            var textRect = text.GetComponent<RectTransform>();
            textRect.anchorMin = Vector2.zero; textRect.anchorMax = Vector2.one;
            textRect.offsetMin = textRect.offsetMax = Vector2.zero;
            return image;
        }

        private static LevelDefinition CreateLevel(EnemyDefinition goblin, TowerDefinition archer, TowerDefinition cannon)
        {
            if (!AssetDatabase.IsValidFolder(WaveFolder)) AssetDatabase.CreateFolder("Assets/_Project/Data", "Waves");
            var waves = new WaveDefinition[5];
            waves[0] = CreateWave(1, goblin, new[] { 8 }, new[] { "route_a" }, new[] { 1.1f }, new[] { 0f });
            waves[1] = CreateWave(2, goblin, new[] { 12 }, new[] { "route_b" }, new[] { 0.95f }, new[] { 0f });
            waves[2] = CreateWave(3, goblin, new[] { 8, 8 }, new[] { "route_a", "route_b" }, new[] { 0.85f, 0.85f }, new[] { 0f, 0.4f });
            waves[3] = CreateWave(4, goblin, new[] { 12, 10 }, new[] { "route_a", "route_b" }, new[] { 0.7f, 0.7f }, new[] { 0f, 1.1f });
            waves[4] = CreateWave(5, goblin, new[] { 15, 15 }, new[] { "route_a", "route_b" }, new[] { 0.6f, 0.6f }, new[] { 0f, 0.3f });
            var level = AssetDatabase.LoadAssetAtPath<LevelDefinition>(LevelPath);
            if (level == null) { level = ScriptableObject.CreateInstance<LevelDefinition>(); AssetDatabase.CreateAsset(level, LevelPath); }
            var serialized = new SerializedObject(level);
            serialized.FindProperty("levelId").stringValue = "m3_provisional_level";
            serialized.FindProperty("displayName").stringValue = "Medieval Defense - Provisional Level";
            serialized.FindProperty("startingGold").intValue = 400;
            serialized.FindProperty("startingCastleHealth").intValue = 20;
            serialized.FindProperty("routeAId").stringValue = "route_a";
            serialized.FindProperty("routeBId").stringValue = "route_b";
            var waveList = serialized.FindProperty("waves"); waveList.arraySize = waves.Length;
            for (int i = 0; i < waves.Length; i++) waveList.GetArrayElementAtIndex(i).objectReferenceValue = waves[i];
            var towers = serialized.FindProperty("availableTowers"); towers.arraySize = 2;
            towers.GetArrayElementAtIndex(0).objectReferenceValue = archer;
            towers.GetArrayElementAtIndex(1).objectReferenceValue = cannon;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return level;
        }

        private static WaveDefinition CreateWave(int number, EnemyDefinition enemy, int[] counts, string[] routes, float[] intervals, float[] delays)
        {
            string path = WaveFolder + "/Wave_" + number.ToString("00") + ".asset";
            var wave = AssetDatabase.LoadAssetAtPath<WaveDefinition>(path);
            if (wave == null)
            {
                AssetDatabase.DeleteAsset(path);
                wave = ScriptableObject.CreateInstance<WaveDefinition>();
                AssetDatabase.CreateAsset(wave, path);
            }
            var serialized = new SerializedObject(wave);
            serialized.FindProperty("waveId").stringValue = "wave_" + number.ToString("00");
            serialized.FindProperty("completionReward").intValue = 50;
            var groups = serialized.FindProperty("groups"); groups.arraySize = counts.Length;
            for (int i = 0; i < counts.Length; i++)
            {
                var group = groups.GetArrayElementAtIndex(i);
                group.FindPropertyRelative("enemy").objectReferenceValue = enemy;
                group.FindPropertyRelative("count").intValue = counts[i];
                group.FindPropertyRelative("interval").floatValue = intervals[i];
                group.FindPropertyRelative("initialDelay").floatValue = delays[i];
                group.FindPropertyRelative("routeId").stringValue = routes[i];
            }
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return wave;
        }
    }
}

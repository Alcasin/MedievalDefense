using MedievalDefense.Application;
using MedievalDefense.Presentation;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace MedievalDefense.Editor
{
    public static class M2SceneBuilder
    {
        private const string M0 = "Assets/_Project/Scenes/M0_Foundation.unity";
        private const string M1 = "Assets/_Project/Scenes/M1_RouteAndEnemy.unity";
        private const string M2 = "Assets/_Project/Scenes/M2_TowerPlacementAndCombat.unity";
        private const string ArcherAsset = "Assets/_Project/Data/Archer.asset";
        private const string CannonAsset = "Assets/_Project/Data/Cannon.asset";

        public static void Build()
        {
            var source = EditorSceneManager.OpenScene(M1, OpenSceneMode.Single);
            if (!EditorSceneManager.SaveScene(source, M2, true)) throw new System.InvalidOperationException("Could not copy M1 scene.");
            var scene = EditorSceneManager.OpenScene(M2, OpenSceneMode.Single);
            var square = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Project/Art/PlaceholderSquare.png");
            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (square == null || font == null) throw new System.InvalidOperationException("M0 assets missing.");
            var oldController = Object.FindFirstObjectByType<M1DebugController>();
            var goblin = AssetDatabase.LoadAssetAtPath<EnemyDefinition>("Assets/_Project/Data/Goblin.asset");
            var routes = Object.FindObjectsByType<RouteAuthoring>(FindObjectsSortMode.None);
            RouteAuthoring a = null, b = null;
            foreach (var route in routes)
            {
                if (route.RouteId == "route_a") a = route;
                if (route.RouteId == "route_b") b = route;
                foreach (Transform child in route.transform)
                {
                    if (!child.name.StartsWith("Route Segment")) continue;
                    var scale = child.localScale;
                    child.localScale = new Vector3(scale.x, 0.5f, scale.z);
                    var color = child.GetComponent<SpriteRenderer>().color;
                    color.a = 0.72f;
                    child.GetComponent<SpriteRenderer>().color = color;
                }
            }
            if (a == null || b == null || goblin == null) throw new System.InvalidOperationException("M1 route references missing.");
            Object.DestroyImmediate(oldController.gameObject);
            var safe = Object.FindFirstObjectByType<Canvas>().transform.Find("Safe Area");
            Object.DestroyImmediate(safe.Find("M1 Debug HUD").gameObject);
            Object.DestroyImmediate(safe.Find("Debug Controls").gameObject);
            Object.FindFirstObjectByType<Canvas>().name = "M2 Debug Canvas";
            var field = GameObject.Find("Battlefield");
            var buildOutline = new GameObject("Buildable Area Outline");
            buildOutline.transform.SetParent(field.transform, false);
            var outlineColor = new Color(0.77f, 0.82f, 0.62f, 0.7f);
            Block("Left Limit", buildOutline.transform, square, new Vector2(-2.55f, 0.15f), new Vector2(0.025f, 7f), outlineColor, 4);
            Block("Right Limit", buildOutline.transform, square, new Vector2(2.55f, 0.15f), new Vector2(0.025f, 7f), outlineColor, 4);
            Block("Top Limit", buildOutline.transform, square, new Vector2(0, 3.65f), new Vector2(5.1f, 0.025f), outlineColor, 4);
            Block("Bottom Limit", buildOutline.transform, square, new Vector2(0, -3.35f), new Vector2(5.1f, 0.025f), outlineColor, 4);
            Block("Static Placement Obstacle", field.transform, square, new Vector2(1.5f, 1.325f),
                new Vector2(0.5f, 0.55f), new Color(0.52f, 0.38f, 0.25f), 6);

            var archerPrefab = TowerPrefab("Archer Placeholder", square, new Color(0.42f, 0.72f, 0.96f), 0.55f, 0.36f);
            var cannonPrefab = TowerPrefab("Cannon Placeholder", square, new Color(0.64f, 0.55f, 0.78f), 0.75f, 0.7f);
            var archer = Definition(ArcherAsset, "archer", "Archer Tower", 8, 0.5f, 2.5f, 0.35f, 12, 100,
                archerPrefab, new Color(0.95f, 0.9f, 0.43f), 0.12f);
            var cannon = Definition(CannonAsset, "cannon", "Cannon Tower", 24, 1.5f, 3, 0.45f, 8, 180,
                cannonPrefab, new Color(1f, 0.48f, 0.25f), 0.2f);

            var enemyRoot = GameObject.Find("Active Goblins").transform;
            var towerRoot = new GameObject("Placed Towers and Preview").transform;
            var projectileRoot = new GameObject("Active Projectiles").transform;
            var controller = new GameObject("M2 Debug Session").AddComponent<M2DebugController>();

            var surface = new GameObject("Battlefield Input Surface", typeof(RectTransform), typeof(Image), typeof(BattlefieldInputSurface));
            surface.transform.SetParent(safe, false);
            var surfaceRect = surface.GetComponent<RectTransform>();
            surfaceRect.anchorMin = Vector2.zero; surfaceRect.anchorMax = Vector2.one;
            surfaceRect.offsetMin = Vector2.zero; surfaceRect.offsetMax = Vector2.zero;
            surface.GetComponent<Image>().color = new Color(1, 1, 1, 0);
            surface.GetComponent<Image>().raycastTarget = true;
            SetReference(surface.GetComponent<BattlefieldInputSurface>(), "controller", controller);

            var header = Panel(safe, "M2 Debug HUD", true, 220);
            TextLabel(header.transform, "TOWERS & COMBAT  /  M2", font, 34, -17, 45);
            var stats = TextLabel(header.transform, "Statistics", font, 25, -64, 78);
            var selected = TextLabel(header.transform, "Tower Details", font, 23, -151, 52);
            var controls = Panel(safe, "M2 Debug Controls", false, 280);
            Shop(controls.transform, font, "ARCHER", 0, archer, controller);
            Shop(controls.transform, font, "CANNON", 1, cannon, controller);
            Button(controls.transform, font, "CONFIRM", 2, 0, controller.ConfirmPlacementButton);
            Button(controls.transform, font, "CANCEL", 3, 0, controller.CancelPlacement);
            Button(controls.transform, font, "REMOVE TOWER", 4, 0, controller.RemoveSelectedTowerButton);
            Button(controls.transform, font, "SPAWN A", 0, 1, controller.SpawnRouteA);
            Button(controls.transform, font, "SPAWN B", 1, 1, controller.SpawnRouteB);
            Button(controls.transform, font, "GROUP A+B", 2, 1, controller.SpawnGroup);
            Button(controls.transform, font, "KILL ENEMIES", 3, 1, controller.KillAllEnemies);
            Button(controls.transform, font, "RESET", 4, 1, controller.ResetSession);

            var serialized = new SerializedObject(controller);
            serialized.FindProperty("goblin").objectReferenceValue = goblin;
            serialized.FindProperty("archer").objectReferenceValue = archer;
            serialized.FindProperty("cannon").objectReferenceValue = cannon;
            serialized.FindProperty("routeA").objectReferenceValue = a;
            serialized.FindProperty("routeB").objectReferenceValue = b;
            serialized.FindProperty("worldCamera").objectReferenceValue = Object.FindFirstObjectByType<Camera>();
            serialized.FindProperty("squareSprite").objectReferenceValue = square;
            serialized.FindProperty("enemyContainer").objectReferenceValue = enemyRoot;
            serialized.FindProperty("towerContainer").objectReferenceValue = towerRoot;
            serialized.FindProperty("projectileContainer").objectReferenceValue = projectileRoot;
            serialized.FindProperty("statisticsText").objectReferenceValue = stats;
            serialized.FindProperty("selectedText").objectReferenceValue = selected;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene, M2)) throw new System.InvalidOperationException("Could not save M2 scene.");
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(M0, true), new EditorBuildSettingsScene(M1, true), new EditorBuildSettingsScene(M2, true) };
            AssetDatabase.SaveAssets();
            Debug.Log("M2 tower and combat scene generated: " + M2);
        }

        private static GameObject TowerPrefab(string name, Sprite square, Color color, float size, float barrelWidth)
        {
            var root = new GameObject(name, typeof(SpriteRenderer));
            root.transform.localScale = Vector3.one * size;
            var renderer = root.GetComponent<SpriteRenderer>();
            renderer.sprite = square; renderer.color = color; renderer.sortingOrder = 9;
            var indicator = new GameObject("Attack Indicator", typeof(SpriteRenderer));
            indicator.transform.SetParent(root.transform, false);
            indicator.transform.localPosition = new Vector3(0, 0.37f, 0);
            indicator.transform.localScale = new Vector3(barrelWidth, 0.18f, 1);
            indicator.GetComponent<SpriteRenderer>().sprite = square;
            indicator.GetComponent<SpriteRenderer>().color = new Color(0.15f, 0.17f, 0.2f);
            indicator.GetComponent<SpriteRenderer>().sortingOrder = 10;
            var path = "Assets/_Project/Prefabs/" + name.Replace(' ', '_') + ".prefab";
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            return prefab;
        }

        private static TowerDefinition Definition(string path, string id, string displayName, float damage, float interval,
            float range, float footprint, float speed, int price, GameObject prefab, Color projectileColor, float projectileSize)
        {
            var definition = AssetDatabase.LoadAssetAtPath<TowerDefinition>(path);
            if (definition == null)
            {
                definition = ScriptableObject.CreateInstance<TowerDefinition>();
                AssetDatabase.CreateAsset(definition, path);
            }
            var serialized = new SerializedObject(definition);
            serialized.FindProperty("towerId").stringValue = id;
            serialized.FindProperty("displayName").stringValue = displayName;
            serialized.FindProperty("damage").floatValue = damage;
            serialized.FindProperty("attackInterval").floatValue = interval;
            serialized.FindProperty("attackRange").floatValue = range;
            serialized.FindProperty("footprintRadius").floatValue = footprint;
            serialized.FindProperty("projectileSpeed").floatValue = speed;
            serialized.FindProperty("purchasePrice").intValue = price;
            serialized.FindProperty("attackBehavior").enumValueIndex = 0;
            serialized.FindProperty("placeholderPrefab").objectReferenceValue = prefab;
            serialized.FindProperty("projectileColor").colorValue = projectileColor;
            serialized.FindProperty("projectileVisualSize").floatValue = projectileSize;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return definition;
        }

        private static GameObject Block(string name, Transform parent, Sprite sprite, Vector2 position, Vector2 scale, Color color, int order)
        {
            var obj = new GameObject(name, typeof(SpriteRenderer));
            obj.transform.SetParent(parent, false); obj.transform.position = position; obj.transform.localScale = scale;
            var renderer = obj.GetComponent<SpriteRenderer>();
            renderer.sprite = sprite; renderer.color = color; renderer.sortingOrder = order;
            return obj;
        }

        private static GameObject Panel(Transform parent, string name, bool top, float height)
        {
            var obj = new GameObject(name, typeof(RectTransform), typeof(Image));
            obj.transform.SetParent(parent, false);
            var rect = obj.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0, top ? 1 : 0); rect.anchorMax = new Vector2(1, top ? 1 : 0);
            rect.pivot = new Vector2(0.5f, top ? 1 : 0); rect.sizeDelta = new Vector2(0, height);
            rect.anchoredPosition = Vector2.zero;
            obj.GetComponent<Image>().color = new Color(0.09f, 0.12f, 0.14f, 0.96f);
            return obj;
        }

        private static Text TextLabel(Transform parent, string name, Font font, int size, float y, float height)
        {
            var obj = new GameObject(name, typeof(RectTransform), typeof(Text));
            obj.transform.SetParent(parent, false);
            var rect = obj.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0, 1); rect.anchorMax = new Vector2(1, 1);
            rect.pivot = new Vector2(0.5f, 1); rect.sizeDelta = new Vector2(-24, height);
            rect.anchoredPosition = new Vector2(0, y);
            var text = obj.GetComponent<Text>();
            text.font = font; text.fontSize = size; text.alignment = TextAnchor.MiddleCenter;
            text.color = new Color(0.95f, 0.92f, 0.78f); text.text = name;
            text.raycastTarget = false;
            return text;
        }

        private static RectTransform ControlRect(Transform parent, string name, int column, int row)
        {
            var obj = new GameObject(name, typeof(RectTransform), typeof(Image));
            obj.transform.SetParent(parent, false);
            var rect = obj.GetComponent<RectTransform>();
            float left = 0.012f + column * 0.198f;
            rect.anchorMin = new Vector2(left, 1); rect.anchorMax = new Vector2(left + 0.187f, 1);
            rect.pivot = new Vector2(0.5f, 1); rect.sizeDelta = new Vector2(0, 110);
            rect.anchoredPosition = new Vector2(0, -15 - row * 132);
            obj.GetComponent<Image>().color = new Color(0.27f, 0.38f, 0.43f);
            return rect;
        }

        private static void Button(Transform parent, Font font, string label, int column, int row, UnityEngine.Events.UnityAction action)
        {
            var rect = ControlRect(parent, label, column, row);
            var button = rect.gameObject.AddComponent<Button>();
            UnityEventTools.AddPersistentListener(button.onClick, action);
            var text = TextLabel(rect, label + " Label", font, 19, 0, 110);
            text.GetComponent<RectTransform>().anchorMin = Vector2.zero;
            text.GetComponent<RectTransform>().anchorMax = Vector2.one;
            text.GetComponent<RectTransform>().offsetMin = Vector2.zero;
            text.GetComponent<RectTransform>().offsetMax = Vector2.zero;
        }

        private static void Shop(Transform parent, Font font, string label, int column, TowerDefinition definition, M2DebugController controller)
        {
            var rect = ControlRect(parent, label, column, 0);
            rect.gameObject.GetComponent<Image>().color = new Color(0.36f, 0.48f, 0.37f);
            var source = rect.gameObject.AddComponent<TowerShopDragSource>();
            SetReference(source, "controller", controller);
            SetReference(source, "definition", definition);
            var text = TextLabel(rect, label + " Label", font, 19, 0, 110);
            text.GetComponent<RectTransform>().anchorMin = Vector2.zero;
            text.GetComponent<RectTransform>().anchorMax = Vector2.one;
            text.GetComponent<RectTransform>().offsetMin = Vector2.zero;
            text.GetComponent<RectTransform>().offsetMax = Vector2.zero;
        }

        private static void SetReference(Object target, string name, Object value)
        {
            var serialized = new SerializedObject(target);
            serialized.FindProperty(name).objectReferenceValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}

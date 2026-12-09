using MedievalDefense.Application;
using MedievalDefense.Presentation;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace MedievalDefense.Editor
{
    public static class M1SceneBuilder
    {
        private const string M0 = "Assets/_Project/Scenes/M0_Foundation.unity";
        private const string M1 = "Assets/_Project/Scenes/M1_RouteAndEnemy.unity";
        private const string PrefabPath = "Assets/_Project/Prefabs/GoblinPlaceholder.prefab";
        private const string DefinitionPath = "Assets/_Project/Data/Goblin.asset";

        public static void Build()
        {
            var source = EditorSceneManager.OpenScene(M0, OpenSceneMode.Single);
            if (!EditorSceneManager.SaveScene(source, M1, true)) throw new System.InvalidOperationException("Could not copy M0 scene.");
            var scene = EditorSceneManager.OpenScene(M1, OpenSceneMode.Single);
            var square = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Project/Art/PlaceholderSquare.png");
            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (square == null || font == null) throw new System.InvalidOperationException("M0 placeholder assets missing.");

            var canvas = Object.FindFirstObjectByType<Canvas>();
            var safe = canvas.transform.Find("Safe Area");
            Object.DestroyImmediate(safe.Find("Foundation HUD").gameObject);
            Object.DestroyImmediate(safe.Find("Foundation Footer").gameObject);
            canvas.name = "M1 Debug Canvas";
            var field = GameObject.Find("Battlefield");
            var marker = field.transform.Find("Center Marker");
            if (marker != null) Object.DestroyImmediate(marker.gameObject);

            var routesRoot = new GameObject("Authored Routes");
            var routeA = MakeRoute(routesRoot.transform, "Route A", "route_a", new Color(0.28f, 0.7f, 0.94f), square,
                new[] { new Vector2(-1.9f, -2.6f), new Vector2(-1.9f, -0.8f), new Vector2(-0.45f, -0.8f), new Vector2(-0.45f, 0.9f), new Vector2(0, 2.5f) });
            var routeB = MakeRoute(routesRoot.transform, "Route B", "route_b", new Color(0.96f, 0.61f, 0.23f), square,
                new[] { new Vector2(1.9f, -2.6f), new Vector2(1.9f, -1.4f), new Vector2(0.75f, -1.4f), new Vector2(0.75f, 0.6f), new Vector2(0, 2.5f) });
            MakeBlock("Shared Castle Destination", field.transform, square, new Vector2(0, 2.5f), new Vector2(0.75f, 0.65f), new Color(0.75f, 0.72f, 0.55f), 5);
            var enemyRoot = new GameObject("Active Goblins");
            var prefab = MakeGoblinPrefab(square);
            var definition = MakeDefinition(prefab);

            var header = MakePanel(safe, "M1 Debug HUD", new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, 205), Vector2.zero, new Color(0.09f, 0.12f, 0.14f, 0.96f));
            MakeText(header.transform, "ROUTES & ENEMIES  /  M1", font, 34, new Vector2(0, -28), new Vector2(-24, 42));
            var stats = MakeText(header.transform, "Statistics", font, 25, new Vector2(0, -78), new Vector2(-24, 115));

            var controls = MakePanel(safe, "Debug Controls", new Vector2(0, 0), new Vector2(1, 0), new Vector2(0.5f, 0), new Vector2(0, 320), Vector2.zero, new Color(0.09f, 0.12f, 0.14f, 0.96f));
            var controllerObject = new GameObject("M1 Debug Session");
            var controller = controllerObject.AddComponent<M1DebugController>();
            var serialized = new SerializedObject(controller);
            serialized.FindProperty("goblin").objectReferenceValue = definition;
            serialized.FindProperty("routeA").objectReferenceValue = routeA;
            serialized.FindProperty("routeB").objectReferenceValue = routeB;
            serialized.FindProperty("enemyContainer").objectReferenceValue = enemyRoot.transform;
            serialized.FindProperty("statisticsText").objectReferenceValue = stats;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            MakeButton(controls.transform, font, "SPAWN A", 0, 0, controller.SpawnRouteA);
            MakeButton(controls.transform, font, "SPAWN B", 1, 0, controller.SpawnRouteB);
            MakeButton(controls.transform, font, "GROUP A+B", 2, 0, controller.SpawnGroup);
            MakeButton(controls.transform, font, "DAMAGE FIRST", 0, 1, controller.DamageFirst);
            MakeButton(controls.transform, font, "KILL ALL", 1, 1, controller.KillAll);
            MakeButton(controls.transform, font, "RESET", 2, 1, controller.ResetSession);
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene, M1)) throw new System.InvalidOperationException("Could not save M1 scene.");
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(M0, true), new EditorBuildSettingsScene(M1, true) };
            AssetDatabase.SaveAssets();
            Debug.Log("M1 route and enemy scene generated: " + M1);
        }

        private static RouteAuthoring MakeRoute(Transform parent, string name, string id, Color color, Sprite square, Vector2[] points)
        {
            var root = new GameObject(name);
            root.transform.SetParent(parent, false);
            var waypoints = new Transform[points.Length];
            for (int i = 0; i < points.Length; i++)
            {
                var point = new GameObject("Waypoint " + i);
                point.transform.SetParent(root.transform, false);
                point.transform.position = points[i];
                waypoints[i] = point.transform;
                MakeBlock(i == 0 ? "Spawn Point" : "Waypoint Marker", point.transform, square, Vector2.zero,
                    i == 0 ? new Vector2(0.4f, 0.4f) : new Vector2(0.18f, 0.18f), color, 3);
                if (i == 0) continue;
                Vector2 delta = points[i] - points[i - 1];
                var segment = MakeBlock("Route Segment " + i, root.transform, square, (points[i] + points[i - 1]) * 0.5f,
                    new Vector2(delta.magnitude, 0.11f), color, 2);
                segment.transform.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg);
            }
            var authoring = root.AddComponent<RouteAuthoring>();
            var serialized = new SerializedObject(authoring);
            serialized.FindProperty("routeId").stringValue = id;
            serialized.FindProperty("gizmoColor").colorValue = color;
            var list = serialized.FindProperty("waypoints");
            list.arraySize = waypoints.Length;
            for (int i = 0; i < waypoints.Length; i++) list.GetArrayElementAtIndex(i).objectReferenceValue = waypoints[i];
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return authoring;
        }

        private static GameObject MakeBlock(string name, Transform parent, Sprite sprite, Vector2 position, Vector2 scale, Color color, int order)
        {
            var block = new GameObject(name, typeof(SpriteRenderer));
            block.transform.SetParent(parent, false);
            block.transform.position = position;
            block.transform.localScale = scale;
            var renderer = block.GetComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.color = color;
            renderer.sortingOrder = order;
            return block;
        }

        private static GameObject MakeGoblinPrefab(Sprite sprite)
        {
            var template = new GameObject("Goblin Placeholder", typeof(SpriteRenderer));
            template.transform.localScale = new Vector3(0.32f, 0.32f, 1);
            var renderer = template.GetComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.color = new Color(0.61f, 0.87f, 0.42f);
            renderer.sortingOrder = 7;
            var prefab = PrefabUtility.SaveAsPrefabAsset(template, PrefabPath);
            Object.DestroyImmediate(template);
            return prefab;
        }

        private static EnemyDefinition MakeDefinition(GameObject prefab)
        {
            var definition = AssetDatabase.LoadAssetAtPath<EnemyDefinition>(DefinitionPath);
            if (definition == null)
            {
                definition = ScriptableObject.CreateInstance<EnemyDefinition>();
                AssetDatabase.CreateAsset(definition, DefinitionPath);
            }
            var serialized = new SerializedObject(definition);
            serialized.FindProperty("enemyId").stringValue = "goblin";
            serialized.FindProperty("displayName").stringValue = "Goblin";
            serialized.FindProperty("maximumHealth").floatValue = 30;
            serialized.FindProperty("baseSpeed").floatValue = 1.4f;
            serialized.FindProperty("castleDamage").intValue = 1;
            serialized.FindProperty("killReward").intValue = 5;
            serialized.FindProperty("placeholderPrefab").objectReferenceValue = prefab;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return definition;
        }

        private static GameObject MakePanel(Transform parent, string name, Vector2 min, Vector2 max, Vector2 pivot, Vector2 size, Vector2 position, Color color)
        {
            var panel = new GameObject(name, typeof(RectTransform), typeof(Image));
            panel.transform.SetParent(parent, false);
            var rect = panel.GetComponent<RectTransform>();
            rect.anchorMin = min; rect.anchorMax = max; rect.pivot = pivot; rect.sizeDelta = size; rect.anchoredPosition = position;
            panel.GetComponent<Image>().color = color;
            return panel;
        }

        private static Text MakeText(Transform parent, string name, Font font, int size, Vector2 position, Vector2 dimensions)
        {
            var label = new GameObject(name, typeof(RectTransform), typeof(Text));
            label.transform.SetParent(parent, false);
            var rect = label.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0, 1); rect.anchorMax = new Vector2(1, 1); rect.pivot = new Vector2(0.5f, 1);
            rect.sizeDelta = dimensions; rect.anchoredPosition = position;
            var text = label.GetComponent<Text>();
            text.font = font; text.fontSize = size; text.color = new Color(0.95f, 0.92f, 0.78f);
            text.alignment = TextAnchor.MiddleCenter;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.text = name;
            return text;
        }

        private static void MakeButton(Transform parent, Font font, string label, int column, int row, UnityEngine.Events.UnityAction action)
        {
            var buttonObject = new GameObject(label, typeof(RectTransform), typeof(Image), typeof(Button));
            buttonObject.transform.SetParent(parent, false);
            var rect = buttonObject.GetComponent<RectTransform>();
            float left = 0.02f + column * 0.325f;
            rect.anchorMin = new Vector2(left, 1); rect.anchorMax = new Vector2(left + 0.305f, 1);
            rect.pivot = new Vector2(0.5f, 1); rect.sizeDelta = new Vector2(0, 118);
            rect.anchoredPosition = new Vector2(0, -25 - row * 145);
            buttonObject.GetComponent<Image>().color = new Color(0.27f, 0.38f, 0.43f);
            var button = buttonObject.GetComponent<Button>();
            UnityEventTools.AddPersistentListener(button.onClick, action);
            var text = MakeText(buttonObject.transform, label + " Label", font, 24, Vector2.zero, Vector2.zero);
            var textRect = text.GetComponent<RectTransform>();
            textRect.anchorMin = Vector2.zero; textRect.anchorMax = Vector2.one; textRect.pivot = new Vector2(0.5f, 0.5f);
            textRect.offsetMin = Vector2.zero; textRect.offsetMax = Vector2.zero;
            text.text = label;
        }
    }
}


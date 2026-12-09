using System.IO;
using MedievalDefense.Presentation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace MedievalDefense.Editor
{
    public static class FoundationSceneBuilder
    {
        private const string ScenePath = "Assets/_Project/Scenes/M0_Foundation.unity";
        private const string SpritePath = "Assets/_Project/Art/PlaceholderSquare.png";

        public static void Build()
        {
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            PlayerSettings.defaultScreenWidth = 1080;
            PlayerSettings.defaultScreenHeight = 1920;

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var sprite = CreatePlaceholderSprite();
            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            var cameraObject = new GameObject("Main Camera");
            cameraObject.tag = "MainCamera";
            cameraObject.transform.position = new Vector3(0, 0, -10);
            var camera = cameraObject.AddComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = 5.5f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.08f, 0.11f, 0.13f);
            cameraObject.AddComponent<UniversalAdditionalCameraData>();

            var battlefield = new GameObject("Battlefield");
            CreateBlock("Field Border", battlefield.transform, sprite, new Vector2(0, 0), new Vector2(5.45f, 8.65f), new Color(0.42f, 0.34f, 0.22f), 0);
            CreateBlock("Grass Placeholder", battlefield.transform, sprite, new Vector2(0, 0), new Vector2(5.25f, 8.45f), new Color(0.18f, 0.33f, 0.23f), 1);
            CreateBlock("Center Marker", battlefield.transform, sprite, new Vector2(0, 0), new Vector2(0.24f, 0.24f), new Color(0.75f, 0.72f, 0.53f), 2);

            var lighting = new GameObject("2D Lighting");
            var light = lighting.AddComponent<Light2D>();
            light.lightType = Light2D.LightType.Global;
            light.intensity = 1f;
            light.color = Color.white;

            var canvasObject = new GameObject("Foundation Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080, 1920);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            var safeObject = new GameObject("Safe Area", typeof(RectTransform));
            safeObject.transform.SetParent(canvasObject.transform, false);
            var safeRect = safeObject.GetComponent<RectTransform>();
            safeRect.anchorMin = Vector2.zero;
            safeRect.anchorMax = Vector2.one;
            safeRect.offsetMin = Vector2.zero;
            safeRect.offsetMax = Vector2.zero;
            safeObject.AddComponent<SafeAreaFitter>();

            var hud = new GameObject("Foundation HUD", typeof(RectTransform), typeof(Image));
            hud.transform.SetParent(safeObject.transform, false);
            var hudRect = hud.GetComponent<RectTransform>();
            hudRect.anchorMin = new Vector2(0, 1);
            hudRect.anchorMax = new Vector2(1, 1);
            hudRect.pivot = new Vector2(0.5f, 1);
            hudRect.sizeDelta = new Vector2(0, 150);
            hudRect.anchoredPosition = Vector2.zero;
            hud.GetComponent<Image>().color = new Color(0.09f, 0.12f, 0.14f, 0.95f);
            CreateLabel(hud.transform, font, "MEDIEVAL DEFENSE  /  M0", 40, new Vector2(0, -40));
            CreateLabel(hud.transform, font, "Foundation scene  •  placeholder only", 26, new Vector2(0, -95));

            var footer = new GameObject("Foundation Footer", typeof(RectTransform), typeof(Image));
            footer.transform.SetParent(safeObject.transform, false);
            var footerRect = footer.GetComponent<RectTransform>();
            footerRect.anchorMin = new Vector2(0, 0);
            footerRect.anchorMax = new Vector2(1, 0);
            footerRect.pivot = new Vector2(0.5f, 0);
            footerRect.sizeDelta = new Vector2(0, 110);
            footerRect.anchoredPosition = Vector2.zero;
            footer.GetComponent<Image>().color = new Color(0.09f, 0.12f, 0.14f, 0.95f);
            CreateLabel(footer.transform, font, "BATTLEFIELD PREVIEW", 30, new Vector2(0, -38));

            var eventSystem = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            eventSystem.GetComponent<InputSystemUIInputModule>().AssignDefaultActions();

            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene, ScenePath))
                throw new System.InvalidOperationException("Could not save foundation scene.");
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            AssetDatabase.SaveAssets();
            Debug.Log("M0 foundation scene generated: " + ScenePath);
        }

        private static Sprite CreatePlaceholderSprite()
        {
            var texture = new Texture2D(16, 16, TextureFormat.RGBA32, false);
            var pixels = new Color[16 * 16];
            for (var i = 0; i < pixels.Length; i++) pixels[i] = Color.white;
            texture.SetPixels(pixels);
            texture.Apply();
            File.WriteAllBytes(SpritePath, texture.EncodeToPNG());
            Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(SpritePath, ImportAssetOptions.ForceSynchronousImport);
            var importer = (TextureImporter)AssetImporter.GetAtPath(SpritePath);
            importer.textureType = TextureImporterType.Sprite;
            importer.spritePixelsPerUnit = 16;
            importer.filterMode = FilterMode.Point;
            importer.mipmapEnabled = false;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Sprite>(SpritePath);
        }

        private static void CreateBlock(string name, Transform parent, Sprite sprite, Vector2 position, Vector2 size, Color color, int sortingOrder)
        {
            var block = new GameObject(name, typeof(SpriteRenderer));
            block.transform.SetParent(parent, false);
            block.transform.localPosition = position;
            block.transform.localScale = size;
            var renderer = block.GetComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.color = color;
            renderer.sortingOrder = sortingOrder;
        }

        private static void CreateLabel(Transform parent, Font font, string content, int fontSize, Vector2 position)
        {
            var label = new GameObject(content, typeof(RectTransform), typeof(Text));
            label.transform.SetParent(parent, false);
            var rect = label.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0, 1);
            rect.anchorMax = new Vector2(1, 1);
            rect.pivot = new Vector2(0.5f, 1);
            rect.sizeDelta = new Vector2(-40, 48);
            rect.anchoredPosition = position;
            var text = label.GetComponent<Text>();
            text.font = font;
            text.fontSize = fontSize;
            text.alignment = TextAnchor.MiddleCenter;
            text.color = new Color(0.94f, 0.9f, 0.75f);
            text.text = content;
        }
    }
}


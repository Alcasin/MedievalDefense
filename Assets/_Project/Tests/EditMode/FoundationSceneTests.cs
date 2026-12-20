using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;
using MedievalDefense.Presentation;

namespace MedievalDefense.Tests.EditMode
{
    public class FoundationSceneTests
    {
        private const string ScenePath = "Assets/_Project/Scenes/M0_Foundation.unity";

        [Test]
        public void FoundationSceneHasRequiredMobileComponents()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            Assert.IsTrue(scene.IsValid() && scene.isLoaded);
            var camera = Object.FindFirstObjectByType<Camera>();
            Assert.IsNotNull(camera);
            Assert.IsTrue(camera.orthographic);
            Assert.AreEqual("MainCamera", camera.tag);
            Assert.IsNotNull(Object.FindFirstObjectByType<Light2D>());
            var canvas = Object.FindFirstObjectByType<Canvas>();
            Assert.IsNotNull(canvas);
            var scaler = canvas.GetComponent<CanvasScaler>();
            Assert.IsNotNull(scaler);
            Assert.AreEqual(CanvasScaler.ScaleMode.ScaleWithScreenSize, scaler.uiScaleMode);
            Assert.AreEqual(new Vector2(1080, 1920), scaler.referenceResolution);
            Assert.IsNotNull(Object.FindFirstObjectByType<SafeAreaFitter>());
            var eventSystem = Object.FindFirstObjectByType<EventSystem>();
            Assert.IsNotNull(eventSystem);
            Assert.IsNotNull(eventSystem.GetComponent<InputSystemUIInputModule>());
        }

        [Test]
        public void CampaignBuilderRegeneratesTheCheckedInSceneList()
        {
            var generated = MedievalDefense.Editor.M7CampaignBuilder.ProductionScenes();
            var actual = EditorBuildSettings.scenes;
            Assert.AreEqual(9, generated.Length);
            Assert.AreEqual(actual.Length, generated.Length);
            for (int i = 0; i < generated.Length; i++)
            {
                Assert.AreEqual(actual[i].path, generated[i].path);
                Assert.AreEqual(i < 2, generated[i].enabled);
                Assert.AreEqual(actual[i].enabled, generated[i].enabled);
                Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<SceneAsset>(generated[i].path));
            }
        }

        [Test]
        public void CampaignIsTheOnlyProductionEntryPoint()
        {
            var enabled = System.Array.FindAll(EditorBuildSettings.scenes, scene => scene.enabled);
            CollectionAssert.AreEqual(new[] { "Assets/_Project/Scenes/M7_CampaignSelection.unity",
                "Assets/_Project/Scenes/M7_CampaignBattle.unity" }, System.Array.ConvertAll(enabled, s => s.path));
            Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath));
            Assert.AreEqual(UIOrientation.Portrait, PlayerSettings.defaultInterfaceOrientation);
        }
    }
}


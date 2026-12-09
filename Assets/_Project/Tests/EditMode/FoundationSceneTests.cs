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
        public void FoundationSceneIsFirstEnabledBuildScene()
        {
            Assert.IsNotEmpty(EditorBuildSettings.scenes);
            Assert.IsTrue(EditorBuildSettings.scenes[0].enabled);
            Assert.AreEqual(ScenePath, EditorBuildSettings.scenes[0].path);
            Assert.AreEqual(UIOrientation.Portrait, PlayerSettings.defaultInterfaceOrientation);
        }
    }
}


#if (UNITY_EDITOR || UNITY_ANDROID) && !MEDIEVAL_DEFENSE_LIVE_ADS
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using MedievalDefense.Presentation;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace MedievalDefense.Tests.PlayMode
{
    public class RewardedAdDebugPanelPlayModeTests
    {
        private string directory;

        [UnityTest]
        public IEnumerator DiagnosticsOpenScrollAndCloseInCampaignAndBattle()
        {
            directory = Path.Combine(Path.GetTempPath(), "MedievalDefense-AdDebug-" + Guid.NewGuid().ToString("N"));
            CampaignRuntime.ResetForTests(directory);
            TutorialPreferences.ConfigureForTests(new MemoryTutorialPreferenceStore());
            SceneManager.LoadScene("M7_CampaignSelection");
            yield return null;
            CheckPanel();
            Assert.IsTrue(UnityEngine.Object.FindFirstObjectByType<CampaignSelectionController>().Launch("greenlands_01"));
            yield return null;
            CheckPanel();
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            CampaignRuntime.ResetForTests(null);
            TutorialPreferences.ConfigureForTests(null);
            if (Directory.Exists(directory) && Path.GetFileName(directory).StartsWith("MedievalDefense-AdDebug-", StringComparison.Ordinal))
                Directory.Delete(directory, true);
            DevelopmentScenes.Load("M6_TowerUpgrades");
            yield return null;
        }

        private static void CheckPanel()
        {
            var canvas = UnityEngine.Object.FindFirstObjectByType<Canvas>();
            var camera = UnityEngine.Object.FindFirstObjectByType<Camera>();
            var safe = canvas.transform.Find("Safe Area");
            safe.Find("Audio Settings").GetComponent<Button>().onClick.Invoke();
            var settings = safe.Find("Audio Settings Panel");
            var entry = settings.Find("AD DEBUG").GetComponent<Button>();
            Assert.IsTrue(entry.isActiveAndEnabled);
            entry.onClick.Invoke();
            Assert.IsFalse(settings.gameObject.activeSelf);
            var panel = safe.Find("Ad Diagnostics");
            var scroll = panel.GetComponentInChildren<ScrollRect>();
            var report = scroll.content.GetComponent<Text>();
            Assert.IsTrue(scroll.vertical);
            Assert.IsFalse(scroll.horizontal);
            Assert.IsFalse(report.supportRichText);
            Assert.IsNotEmpty(report.text);
            Assert.IsNotEmpty(panel.Find("Readiness/Reason").GetComponent<Text>().text);
            var scaler = canvas.GetComponent<CanvasScaler>();
            float scale = canvas.scaleFactor;
            int order = canvas.sortingOrder;
            scaler.enabled = false;
            try
            {
                foreach (int height in new[] { 1920, 2340, 2400 })
                {
                    var target = RenderTexture.GetTemporary(1080, height, 24);
                    try
                    {
                        camera.targetTexture = target;
                        camera.aspect = 1080f / height;
                        canvas.renderMode = RenderMode.ScreenSpaceCamera;
                        canvas.worldCamera = camera;
                        canvas.scaleFactor = Mathf.Sqrt(height / 1920f);
                        canvas.planeDistance = 1;
                        canvas.sortingOrder = 200;
                        Canvas.ForceUpdateCanvases();
                        if (SystemInfo.graphicsDeviceType != UnityEngine.Rendering.GraphicsDeviceType.Null)
                            camera.Render();
                        Assert.AreSame(scroll, TopHit(scroll.viewport, camera).GetComponentInParent<ScrollRect>());
                        Assert.AreSame(panel.gameObject, TopHit((RectTransform)safe.Find("Audio Settings"), camera));
                        foreach (string name in new[] { "REFRESH", "RETRY LOAD", "COPY DIAGNOSTICS", "CLOSE" })
                        {
                            var rect = (RectTransform)panel.Find(name);
                            Assert.AreSame(rect.gameObject, TopHit(rect, camera), name);
                            Assert.LessOrEqual(rect.GetComponentInChildren<Text>().preferredWidth, rect.rect.width, name);
                        }
                        Assert.GreaterOrEqual(scroll.content.rect.height + 1, report.preferredHeight);
                        if (scroll.content.rect.height > scroll.viewport.rect.height + 100)
                        {
                            scroll.verticalNormalizedPosition = .5f;
                            panel.Find("REFRESH").GetComponent<Button>().onClick.Invoke();
                            Canvas.ForceUpdateCanvases();
                            Assert.That(scroll.verticalNormalizedPosition, Is.EqualTo(.5f).Within(.05f));
                        }
                    }
                    finally
                    {
                        camera.targetTexture = null;
                        camera.ResetAspect();
                        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                        RenderTexture.ReleaseTemporary(target);
                    }
                }
            }
            finally
            {
                canvas.sortingOrder = order;
                canvas.scaleFactor = scale;
                scaler.enabled = true;
            }
            panel.Find("RETRY LOAD").GetComponent<Button>().onClick.Invoke();
            Assert.AreNotEqual(RewardedAdState.Showing, RewardedAds.Ensure().State);
            panel.Find("CLOSE").GetComponent<Button>().onClick.Invoke();
            Assert.IsFalse(panel.gameObject.activeSelf);
        }

        private static GameObject TopHit(RectTransform rect, Camera camera)
        {
            var center = camera.WorldToScreenPoint(rect.TransformPoint(rect.rect.center));
            var pointer = new PointerEventData(EventSystem.current) { position = center };
            var hits = new List<RaycastResult>();
            EventSystem.current.RaycastAll(pointer, hits);
            Assert.IsNotEmpty(hits, rect.name);
            return hits[0].gameObject;
        }
    }
}
#endif

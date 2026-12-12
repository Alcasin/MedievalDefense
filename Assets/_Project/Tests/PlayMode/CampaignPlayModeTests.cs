using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using MedievalDefense.Application;
using MedievalDefense.Domain;
using MedievalDefense.Presentation;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace MedievalDefense.Tests.PlayMode
{
    public class CampaignPlayModeTests
    {
        private string directory;
        private static CampaignSelectionController Selection => UnityEngine.Object.FindFirstObjectByType<CampaignSelectionController>();
        private static CampaignBattleController Battle => UnityEngine.Object.FindFirstObjectByType<CampaignBattleController>();
        private static M3GameController Gameplay => UnityEngine.Object.FindFirstObjectByType<M3GameController>();

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            directory = Path.Combine(Path.GetTempPath(), "MedievalDefense-M7-Play-" + Guid.NewGuid().ToString("N"));
            CampaignRuntime.ResetForTests(directory);
            Screen.SetResolution(1080, 1920, false);
            SceneManager.LoadScene("M7_CampaignSelection");
            yield return null;
            Canvas.ForceUpdateCanvases();
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            SceneManager.LoadScene("M6_TowerUpgrades"); yield return null;
            CampaignRuntime.ResetForTests(null);
            if (Directory.Exists(directory) && Path.GetFileName(directory).StartsWith("MedievalDefense-M7-Play-", StringComparison.Ordinal))
                Directory.Delete(directory, true);
        }

        private static void Click(Button button)
        {
            Canvas.ForceUpdateCanvases();
            var rect = button.GetComponent<RectTransform>();
            var screen = RectTransformUtility.WorldToScreenPoint(null, rect.TransformPoint(rect.rect.center));
            var data = new PointerEventData(EventSystem.current) { position = screen,
                button = PointerEventData.InputButton.Left, pointerId = 11 };
            var hits = new List<RaycastResult>(); EventSystem.current.RaycastAll(data, hits);
            GameObject top = hits.Count > 0 ? hits[0].gameObject : null;
            if (top == null)
            {
                var canvas = button.GetComponentInParent<Canvas>();
                var graphics = GraphicRegistry.GetGraphicsForCanvas(canvas);
                for (int i = 0; i < graphics.Count; i++)
                {
                    var graphic = graphics[i];
                    if (graphic != null && graphic.isActiveAndEnabled && graphic.raycastTarget &&
                        RectTransformUtility.RectangleContainsScreenPoint(graphic.rectTransform, screen) &&
                        graphic.Raycast(screen, null) && (top == null ||
                        HierarchyOrder(graphic.transform, top.transform) > 0)) top = graphic.gameObject;
                }
            }
            Assert.IsNotNull(top, "No pointer target for " + button.name);
            Assert.AreSame(button, top.GetComponentInParent<Button>(), "Another UI element intercepts " + button.name);
            data.pointerCurrentRaycast = new RaycastResult { gameObject = top, screenPosition = screen };
            ExecuteEvents.ExecuteHierarchy(top, data, ExecuteEvents.pointerDownHandler);
            ExecuteEvents.ExecuteHierarchy(top, data, ExecuteEvents.pointerUpHandler);
            ExecuteEvents.ExecuteHierarchy(top, data, ExecuteEvents.pointerClickHandler);
        }

        private static int HierarchyOrder(Transform left, Transform right)
        {
            var a = new List<int>(); var b = new List<int>();
            for (var node = left; node != null; node = node.parent) a.Add(node.GetSiblingIndex());
            for (var node = right; node != null; node = node.parent) b.Add(node.GetSiblingIndex());
            a.Reverse(); b.Reverse();
            for (int i = 0; i < Math.Min(a.Count, b.Count); i++)
                if (a[i] != b[i]) return a[i].CompareTo(b[i]);
            return a.Count.CompareTo(b.Count);
        }

        private static readonly Vector2[] ArcherPositions =
        {
            new Vector2(0,-2.5f), new Vector2(-.9f,-2.5f), new Vector2(.9f,-2.5f), new Vector2(0,-1.5f),
            new Vector2(-1.2f,1.5f), new Vector2(1.9f,2.4f), new Vector2(-1.5f,2.7f),
            new Vector2(.9f,3.1f), new Vector2(1.6f,-.3f), new Vector2(-1.35f,.5f)
        };

        private static void RunBattle(bool defend)
        {
            var session = Gameplay.Session;
            if (defend)
            {
                int purchases = 0;
                foreach (var position in ArcherPositions)
                    if (session.TryPurchase("archer", position, out _, out _)) purchases++;
                Assert.GreaterOrEqual(purchases, 6, "Provisional battle needs legal normal purchases.");
            }
            Assert.IsFalse(session.IsTowerAvailable("not_a_tower"));
            Assert.IsFalse(session.TryPurchase("not_a_tower", Vector2.zero, out _, out _));
            session.SetSpeed(3);
            for (int wave = 0; wave < session.TotalWaves && session.State != LevelState.Victory && session.State != LevelState.Defeat; wave++)
            {
                Assert.IsTrue(session.StartWave());
                int frames = 0;
                while (session.State == LevelState.Combat && frames++ < 4000)
                    Gameplay.SimulateFrame(.1f);
                Assert.Less(frames, 4000, "Wave did not resolve.");
            }
            Assert.AreEqual(defend ? LevelState.Victory : LevelState.Defeat, session.State);
        }

        [UnityTest]
        public IEnumerator SelectionRejectsLockedEntryAndLaunchesOnlyFirstLevel()
        {
            Assert.IsNotNull(Selection); Assert.AreEqual(12, Selection.LevelButtons.Length);
            for (int i = 0; i < 12; i++) Assert.AreEqual(i == 0, Selection.LevelButtons[i].interactable);
            Assert.IsFalse(Selection.Launch("frostlands_01"));
            Click(Selection.LevelButtons[1]); yield return null;
            Assert.IsNotNull(Selection);
            Click(Selection.LevelButtons[0]); yield return null;
            Assert.AreEqual("greenlands_01", Battle.LevelId);
            Assert.AreEqual(1, Gameplay.ActiveLevel.AvailableTowers.Length);
            var safe = UnityEngine.Object.FindFirstObjectByType<Canvas>().transform.Find("Safe Area");
            Assert.AreEqual("CAMPAIGN", safe.Find("M3 Gameplay HUD/Return to Campaign")
                .GetComponentInChildren<Text>().text);
            Assert.IsFalse(Gameplay.Session.TryPurchase("cannon", Vector2.zero, out _, out var failure));
            Assert.AreEqual(PurchaseFailure.UnknownTower, failure);
            Assert.IsFalse(Gameplay.Session.IsTowerAvailable("cannon"));
            Gameplay.ChooseTower(Gameplay.Cannon);
            Assert.IsNull(Gameplay.PendingTower);
            Battle.ReturnToCampaign(); yield return null;
            Assert.IsNotNull(Selection); Assert.AreEqual(0, CampaignRuntime.Progression.TotalStars);
        }

        [UnityTest]
        public IEnumerator DefeatAndRetryDoNotAwardProgress()
        {
            Assert.IsTrue(Selection.Launch("greenlands_01")); yield return null;
            RunBattle(false);
            Assert.AreEqual(0, CampaignRuntime.Progression.TotalStars);
            Assert.IsFalse(CampaignRuntime.Progression.IsUnlocked("greenlands_02"));
            var resultPanel = UnityEngine.Object.FindFirstObjectByType<Canvas>().transform.Find("Safe Area/Result Panel");
            Assert.IsTrue(resultPanel.gameObject.activeSelf);
            Click(resultPanel.Find("RETRY").GetComponent<Button>());
            Assert.AreEqual(LevelState.Preparation, Gameplay.Session.State);
            Assert.AreEqual("greenlands_01", Battle.LevelId);
            Battle.ReturnToCampaign(); yield return null;
            Assert.IsFalse(Selection.LevelButtons[1].interactable);
        }

        [UnityTest]
        public IEnumerator CampaignBattlePreservesContextualManagementAndUpgrade()
        {
            Assert.IsTrue(Selection.Launch("greenlands_01")); yield return null;
            var safe = UnityEngine.Object.FindFirstObjectByType<Canvas>().transform.Find("Safe Area");
            var controls = safe.Find("M4 Gameplay Controls");
            var shop = controls.Find("M6 Tower Shop");
            var management = controls.Find("M6 Tower Management");
            Assert.AreEqual(1, shop.GetComponentsInChildren<TowerShopDragSource>().Length);
            Assert.IsTrue(Gameplay.Session.TryPurchase("archer", ArcherPositions[0], out var tower, out _));
            Gameplay.SelectTowerAt(tower.Position);
            Assert.AreEqual(TowerPanelMode.Management, Gameplay.PanelMode);
            Assert.IsFalse(shop.gameObject.activeSelf); Assert.IsTrue(management.gameObject.activeSelf);
            Click(management.Find("Upgrade A").GetComponent<Button>());
            Assert.AreEqual(2, tower.Level);
            Click(management.Find("CLOSE").GetComponent<Button>());
            Assert.IsTrue(shop.gameObject.activeSelf); Assert.IsFalse(management.gameObject.activeSelf);
            Battle.ReturnToCampaign(); yield return null;
            Assert.AreEqual(0, CampaignRuntime.Progression.TotalStars);
        }

        [UnityTest]
        public IEnumerator TwelveProvisionalBattlesWinNormallyAndPersistAcrossContextReload()
        {
            Assert.IsTrue(Selection.Launch("greenlands_01")); yield return null;
            for (int i = 0; i < 12; i++)
            {
                Assert.AreEqual(Math.Min(i + 1, 7), Gameplay.ActiveLevel.AvailableTowers.Length);
                var shop = UnityEngine.Object.FindFirstObjectByType<Canvas>().transform.Find("Safe Area/M4 Gameplay Controls/M6 Tower Shop");
                Assert.AreEqual(Math.Min(i + 1, 7), shop.GetComponentsInChildren<TowerShopDragSource>().Length);
                RunBattle(true);
                Assert.AreEqual(3, Battle.AttemptStars);
                var result = GameObject.Find("Campaign Result").GetComponent<Text>();
                StringAssert.Contains("EARNED 3", result.text);
                Assert.AreEqual((i + 1) * 3, CampaignRuntime.Progression.TotalStars);
                Assert.IsTrue(CampaignRuntime.LastSaveSucceeded, CampaignRuntime.Warning);
                if (i == 3) Assert.IsTrue(CampaignRuntime.Progression.IsRegionUnlocked("frostlands"));
                if (i == 7) Assert.IsTrue(CampaignRuntime.Progression.IsRegionUnlocked("ashlands"));
                var next = UnityEngine.Object.FindFirstObjectByType<Canvas>().transform
                    .Find("Safe Area/Result Panel/NEXT LEVEL").GetComponent<Button>();
                Assert.AreEqual("NEXT LEVEL", next.GetComponentInChildren<Text>().text);
                Assert.AreEqual(i < 11, next.gameObject.activeSelf);
                if (i < 11) { Click(next); yield return null; }
            }
            Assert.IsTrue(CampaignRuntime.Progression.IsComplete);
            Battle.ReturnToCampaign(); yield return null;
            Assert.IsTrue(Selection.LevelButtons[0].interactable);
            Assert.IsTrue(Selection.LevelButtons[11].interactable);
            var campaign = Selection.Campaign;
            CampaignRuntime.ResetForTests(directory);
            CampaignRuntime.Ensure(campaign);
            Assert.AreEqual(36, CampaignRuntime.Progression.TotalStars);
            Assert.IsTrue(CampaignRuntime.Progression.IsComplete);
            Assert.IsTrue(Selection.Launch("greenlands_01")); yield return null;
            RunBattle(true);
            Assert.AreEqual(36, CampaignRuntime.Progression.TotalStars);
            Battle.ReturnToCampaign(); yield return null;
            Assert.AreEqual(36, CampaignRuntime.Progression.TotalStars);
        }

        [UnityTest]
        public IEnumerator DirectBattleSceneWithoutSelectionReturnsSafely()
        {
            SceneManager.LoadScene("M7_CampaignBattle"); yield return null;
            yield return null;
            Assert.IsNotNull(Selection);
            Assert.IsNull(Battle);
        }

        [UnityTest]
        public IEnumerator LeavingAnActiveBattleClearsItsSessionAndReopensFresh()
        {
            Assert.IsTrue(Selection.Launch("greenlands_01")); yield return null;
            var old = Gameplay.Session;
            Assert.IsTrue(old.TryPurchase("archer", ArcherPositions[0], out _, out _));
            Assert.IsTrue(old.StartWave());
            for (int i = 0; i < 30; i++) Gameplay.SimulateFrame(.1f);
            Assert.AreEqual(LevelState.Combat, old.State);
            Battle.ReturnToCampaign(); yield return null;
            Assert.AreEqual(0, old.Combat.ActiveTowerCount);
            Assert.AreEqual(0, old.Combat.ActiveProjectileCount);
            Assert.AreEqual(0, old.Enemies.ActiveCount);
            Assert.AreEqual(0, CampaignRuntime.Progression.TotalStars);
            Assert.IsTrue(Selection.Launch("greenlands_01")); yield return null;
            Assert.AreNotSame(old, Gameplay.Session);
            Assert.AreEqual(LevelState.Preparation, Gameplay.Session.State);
            Assert.AreEqual(0, Gameplay.Session.Combat.ActiveTowerCount);
        }
    }
}

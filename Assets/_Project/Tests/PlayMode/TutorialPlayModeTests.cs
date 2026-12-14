using System;
using System.Collections;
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
    public class TutorialPlayModeTests
    {
        private string directory;
        private MemoryTutorialPreferenceStore preferences;
        private static CampaignSelectionController Selection => UnityEngine.Object.FindFirstObjectByType<CampaignSelectionController>();
        private static CampaignBattleController Battle => UnityEngine.Object.FindFirstObjectByType<CampaignBattleController>();
        private static M3GameController Gameplay => UnityEngine.Object.FindFirstObjectByType<M3GameController>();
        private static TutorialBattleController Tutorial => Battle.Tutorial;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            directory = Path.Combine(Path.GetTempPath(), "MedievalDefense-M10B-" + Guid.NewGuid().ToString("N"));
            preferences = new MemoryTutorialPreferenceStore();
            TutorialPreferences.ConfigureForTests(preferences);
            CampaignRuntime.ResetForTests(directory);
            Screen.SetResolution(1080, 1920, false);
            SceneManager.LoadScene("M7_CampaignSelection");
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            SceneManager.LoadScene("M6_TowerUpgrades"); yield return null;
            CampaignRuntime.ResetForTests(null);
            TutorialPreferences.ConfigureForTests(null);
            if (Directory.Exists(directory) && Path.GetFileName(directory).StartsWith("MedievalDefense-M10B-", StringComparison.Ordinal))
                Directory.Delete(directory, true);
        }

        private static Vector2 LegalPlacement(TowerDefinition tower)
        {
            for (float y = -2.9f; y <= 3.1f; y += .3f)
                for (float x = -2.1f; x <= 2.1f; x += .3f)
                {
                    var point = new Vector2(x, y);
                    if (Gameplay.Session.Combat.CheckPlacement(tower.ToStats(), point) == PlacementFailure.None)
                        return point;
                }
            Assert.Fail("No legal position for " + tower.TowerId);
            return default;
        }

        private static void ResolveCurrentWave()
        {
            var session = Gameplay.Session;
            Assert.IsTrue(session.StartWave());
            int frames = 0;
            while (session.State == LevelState.Combat && frames++ < 4000)
            {
                Gameplay.SimulateFrame(.1f);
                session.Enemies.KillAll();
            }
            Assert.Less(frames, 4000);
            Assert.AreEqual(LevelState.Preparation, session.State);
        }

        private static Rect ScreenBounds(RectTransform rect)
        {
            var corners = new Vector3[4]; rect.GetWorldCorners(corners);
            return Rect.MinMaxRect(corners[0].x, corners[0].y, corners[2].x, corners[2].y);
        }

        private static void AssertHollowHighlight()
        {
            Canvas.ForceUpdateCanvases();
            var root = GameObject.Find("Tutorial Highlight");
            Assert.IsNotNull(root);
            Assert.IsNull(root.GetComponent<Graphic>(), "The highlight must not render a full-size quad.");
            Assert.IsNull(root.GetComponent<Outline>());
            var bounds = ScreenBounds(root.GetComponent<RectTransform>());
            var targetBounds = ScreenBounds(root.transform.parent as RectTransform);
            Assert.That(bounds.xMin, Is.EqualTo(targetBounds.xMin).Within(.01f));
            Assert.That(bounds.yMin, Is.EqualTo(targetBounds.yMin).Within(.01f));
            Assert.That(bounds.xMax, Is.EqualTo(targetBounds.xMax).Within(.01f));
            Assert.That(bounds.yMax, Is.EqualTo(targetBounds.yMax).Within(.01f));
            Assert.AreEqual(4, root.transform.childCount);
            foreach (RectTransform edge in root.transform)
            {
                var image = edge.GetComponent<Image>();
                Assert.IsNotNull(image);
                Assert.IsFalse(image.raycastTarget);
                Assert.Greater(image.color.a, .9f);
                Assert.IsFalse(ScreenBounds(edge).Contains(bounds.center), "The highlight interior must remain clear.");
                if (edge.name == "Top" || edge.name == "Bottom")
                    Assert.That(edge.rect.height, Is.EqualTo(4f).Within(.01f));
                else
                    Assert.That(edge.rect.width, Is.EqualTo(4f).Within(.01f));
            }
        }

        [UnityTest]
        public IEnumerator FreshTutorialRequiresCommittedActionsAndDoesNotInterceptInput()
        {
            Assert.IsTrue(Selection.Launch("greenlands_01")); yield return null;
            Assert.AreEqual("select_archer", Tutorial.ActiveStepId);
            Assert.IsTrue(Tutorial.HasHighlight);
            AssertHollowHighlight();
            var panel = GameObject.Find("Tutorial Guidance");
            Assert.IsNotNull(panel);
            Assert.IsFalse(panel.GetComponent<Image>().raycastTarget);
            Assert.IsFalse(panel.transform.Find("Instruction").GetComponent<Text>().raycastTarget);
            Assert.IsTrue(panel.transform.Find("SKIP").GetComponent<Button>().interactable);
            var safe = UnityEngine.Object.FindFirstObjectByType<Canvas>().transform.Find("Safe Area");
            var source = safe.Find("M4 Gameplay Controls/M6 Tower Shop").GetComponentInChildren<TowerShopDragSource>();
            source.OnPointerClick(new PointerEventData(EventSystem.current) { pointerId = 1 });
            Assert.AreEqual("place_tower", Tutorial.ActiveStepId);
            int gold = Gameplay.Session.Wallet.Current;
            Gameplay.ProposeAtWorld(new Vector2(100, 100));
            Assert.IsFalse(Gameplay.ConfirmPlacement());
            Assert.AreEqual(gold, Gameplay.Session.Wallet.Current);
            Assert.AreEqual("place_tower", Tutorial.ActiveStepId);
            var position = LegalPlacement(Gameplay.Archer);
            Gameplay.ProposeAtWorld(position);
            Assert.IsTrue(Gameplay.ConfirmPlacement());
            Assert.AreEqual("start_wave", Tutorial.ActiveStepId);
            Assert.AreEqual(gold - Gameplay.Archer.ToStats().PurchasePrice, Gameplay.Session.Wallet.Current);
            TowerRuntime placed = null;
            foreach (var tower in Gameplay.Session.Combat.Towers) { placed = tower; break; }
            Assert.IsNotNull(placed);
            Gameplay.StartWaveButton();
            Assert.AreEqual(LevelState.Combat, Gameplay.Session.State);
            Assert.AreEqual("earn_gold", Tutorial.ActiveStepId);
            for (int i = 0; i < 100 && Gameplay.Session.Enemies.ActiveCount == 0; i++) Gameplay.SimulateFrame(.1f);
            Assert.Greater(Gameplay.Session.Enemies.ActiveCount, 0);
            Gameplay.Session.Enemies.KillAll();
            Assert.AreEqual("select_placed", Tutorial.ActiveStepId);
            Gameplay.SelectTowerAt(placed.Position);
            Assert.AreEqual("upgrade_tower", Tutorial.ActiveStepId);
            AssertHollowHighlight();
            Assert.IsTrue(Gameplay.Session.Upgrades.TryNext("archer", 1, "", out var upgrade));
            int beforeUpgrade = Gameplay.Session.Wallet.Current;
            Assert.IsFalse(Gameplay.UpgradeSelected("archer_l5a", 1, ""));
            Assert.AreEqual(beforeUpgrade, Gameplay.Session.Wallet.Current);
            Assert.AreEqual("upgrade_tower", Tutorial.ActiveStepId);
            Assert.IsTrue(Gameplay.UpgradeSelected(upgrade.Id, 1, ""));
            Assert.AreEqual("final_guidance", Tutorial.ActiveStepId);
            Tutorial.Dismiss();
            Assert.IsFalse(Tutorial.IsVisible);
            Assert.IsTrue(TutorialPreferences.MainCompleted);
            Assert.IsFalse(Tutorial.HasHighlight);
        }

        [UnityTest]
        public IEnumerator DirectShopDragAlsoCompletesSuccessfulPlacementStep()
        {
            Assert.IsTrue(Selection.Launch("greenlands_01")); yield return null;
            var source = UnityEngine.Object.FindFirstObjectByType<TowerShopDragSource>();
            var data = new PointerEventData(EventSystem.current) { pointerId = 44,
                button = PointerEventData.InputButton.Left };
            source.OnBeginDrag(data);
            Assert.AreEqual("place_tower", Tutorial.ActiveStepId);
            var point = LegalPlacement(Gameplay.Archer);
            Gameplay.ProposeAtWorld(point);
            data.position = Camera.main.WorldToScreenPoint(point);
            data.pointerCurrentRaycast = new RaycastResult { gameObject = GameObject.Find("Battlefield Input Surface"),
                screenPosition = data.position };
            source.OnEndDrag(data);
            Assert.AreEqual("start_wave", Tutorial.ActiveStepId);
            Assert.AreEqual(1, Gameplay.Session.Combat.ActiveTowerCount);
        }

        [UnityTest]
        public IEnumerator ActionsCompletedBeforeTheirPromptAreRecognizedWithoutRepeating()
        {
            Assert.IsTrue(Selection.Launch("greenlands_01")); yield return null;
            Gameplay.ChooseTower(Gameplay.Archer);
            var point = LegalPlacement(Gameplay.Archer);
            Gameplay.ProposeAtWorld(point);
            Assert.IsTrue(Gameplay.ConfirmPlacement());
            TowerRuntime tower = null;
            foreach (var placed in Gameplay.Session.Combat.Towers) { tower = placed; break; }
            Assert.IsNotNull(tower);
            Assert.IsTrue(Gameplay.Session.StartWave());
            Assert.AreEqual("earn_gold", Tutorial.ActiveStepId);
            Gameplay.SelectTowerAt(point);
            Assert.IsTrue(Gameplay.Session.Upgrades.TryNext("archer", 1, "", out var upgrade));
            Assert.IsTrue(Gameplay.UpgradeSelected(upgrade.Id, 1, ""));
            Assert.AreEqual("earn_gold", Tutorial.ActiveStepId);
            for (int i = 0; i < 100 && Gameplay.Session.Enemies.ActiveCount == 0; i++) Gameplay.SimulateFrame(.1f);
            Assert.Greater(Gameplay.Session.Enemies.ActiveCount, 0);
            Gameplay.Session.Enemies.KillAll();
            Assert.AreEqual("final_guidance", Tutorial.ActiveStepId);
        }

        [UnityTest]
        public IEnumerator SkipRetryAndReplayPreserveCampaignAndBattleState()
        {
            Assert.IsTrue(Selection.Launch("greenlands_01")); yield return null;
            int gold = Gameplay.Session.Wallet.Current;
            Tutorial.Skip();
            Assert.IsTrue(TutorialPreferences.Skipped);
            Assert.IsFalse(Tutorial.IsVisible);
            Assert.AreEqual(gold, Gameplay.Session.Wallet.Current);
            Assert.AreEqual(0, Gameplay.Session.Combat.ActiveTowerCount);
            Battle.Retry();
            Assert.IsFalse(Tutorial.IsVisible);
            Assert.AreEqual(gold, Gameplay.Session.Wallet.Current);
            Battle.ReturnToCampaign(); yield return null;
            Assert.AreEqual(0, CampaignRuntime.Progression.TotalStars);
            Assert.IsNotNull(GameObject.Find("Replay Tutorial"));
            Assert.IsTrue(Selection.ReplayTutorial()); yield return null;
            Assert.AreEqual("select_archer", Tutorial.ActiveStepId);
            Assert.IsTrue(Tutorial.IsMainActive);
            Assert.AreEqual(0, CampaignRuntime.Progression.TotalStars);
            Assert.AreEqual(gold, Gameplay.Session.Wallet.Current);
            Assert.AreEqual(0, Gameplay.Session.Combat.ActiveTowerCount);
            Assert.IsTrue(Gameplay.Session.Enemies.Castle.ApplyDamage(1000));
            Assert.IsFalse(Tutorial.IsVisible);
            Assert.IsFalse(Tutorial.HasHighlight);
            Battle.Retry();
            Assert.AreEqual("select_archer", Tutorial.ActiveStepId);
            Battle.ReturnToCampaign(); yield return null;
            Assert.IsNull(GameObject.Find("Tutorial Guidance"));
        }

        [UnityTest]
        public IEnumerator ProgressedSaveShowsTowerTipWithoutForcingMainAndSpecializationTipDefers()
        {
            Assert.IsTrue(CampaignRuntime.TryRecordVictory("greenlands_01", "prior-win", 20, 20, out _));
            Selection.Refresh();
            Assert.IsTrue(Selection.Launch("greenlands_02")); yield return null;
            Assert.IsFalse(Tutorial.IsMainActive);
            Assert.AreEqual("tower:cannon", Tutorial.ActiveStepId);
            StringAssert.Contains("Cannon", Tutorial.ActiveMessage);
            AssertHollowHighlight();
            Tutorial.Dismiss();
            Battle.Retry();
            Assert.AreNotEqual("tower:cannon", Tutorial.ActiveStepId);
            Battle.ReturnToCampaign(); yield return null;
            TutorialPreferences.CompleteMain();
            Assert.IsTrue(Selection.Launch("greenlands_01")); yield return null;
            Tutorial.Dismiss(); // Archer introduction, if present.
            var point = LegalPlacement(Gameplay.Archer);
            Assert.IsTrue(Gameplay.Session.TryPurchase("archer", point, out var tower, out _));
            foreach (var id in new[] { "archer_l2", "archer_l3" })
                Assert.IsTrue(Gameplay.Session.TryUpgrade(tower, tower.Level, tower.Path, id, out _));
            Gameplay.SelectTowerAt(point);
            Assert.AreEqual("specialization", Tutorial.ActiveStepId);
            StringAssert.Contains("different ability", Tutorial.ActiveMessage);
            AssertHollowHighlight();
            Tutorial.Dismiss();
            Gameplay.CloseTowerManagement();
            Assert.IsFalse(Tutorial.IsVisible);
            Assert.IsTrue(TutorialPreferences.HasSeenTip("specialization"));
        }

        [UnityTest]
        public IEnumerator OptionalControlTipDoesNotChangeControlsOrBlockTacticalPause()
        {
            TutorialPreferences.CompleteMain();
            TutorialPreferences.MarkTipSeen("tower:archer");
            Assert.IsTrue(Selection.Launch("greenlands_01")); yield return null;
            Assert.IsFalse(Tutorial.IsVisible);
            Assert.IsTrue(Gameplay.Session.StartWave());
            Assert.AreEqual("control:pause", Tutorial.ActiveStepId);
            AssertHollowHighlight();
            Assert.IsFalse(Gameplay.Session.AutoStart);
            Assert.AreEqual(1, Gameplay.Session.Clock.Speed);
            Assert.IsTrue(Gameplay.Session.Pause());
            Assert.AreEqual(LevelState.TacticalPause, Gameplay.Session.State);
            Tutorial.Dismiss();
            Assert.IsFalse(Tutorial.IsVisible);
            Assert.IsTrue(Gameplay.Session.Resume());
            Assert.AreEqual(LevelState.Combat, Gameplay.Session.State);
        }

        [UnityTest]
        public IEnumerator SpeedAndAutoHighlightsRemainHollowAndCleanUp()
        {
            TutorialPreferences.CompleteMain();
            TutorialPreferences.MarkTipSeen("tower:archer");
            TutorialPreferences.MarkTipSeen("control:pause");
            Assert.IsTrue(Selection.Launch("greenlands_01")); yield return null;
            Assert.IsTrue(Gameplay.Session.StartWave());
            Assert.AreEqual("control:speed", Tutorial.ActiveStepId);
            AssertHollowHighlight();
            Battle.ReturnToCampaign(); yield return null;
            Assert.IsNull(GameObject.Find("Tutorial Highlight"));
            Assert.IsTrue(Selection.Launch("greenlands_01")); yield return null;
            Assert.IsTrue(Gameplay.Session.StartWave());
            Assert.AreEqual("control:auto", Tutorial.ActiveStepId);
            AssertHollowHighlight();
            Tutorial.Dismiss();
            Assert.IsNull(GameObject.Find("Tutorial Highlight"));
        }

        [UnityTest]
        public IEnumerator CompletedAndSkippedPreferencesDoNotReplaceExplicitReplay()
        {
            TutorialPreferences.CompleteMain();
            Assert.IsTrue(Selection.Launch("greenlands_01")); yield return null;
            Assert.IsFalse(Tutorial.IsMainActive);
            Assert.AreEqual("tower:archer", Tutorial.ActiveStepId);
            Battle.ReturnToCampaign(); yield return null;
            Assert.IsTrue(Selection.ReplayTutorial()); yield return null;
            Assert.IsTrue(Tutorial.IsMainActive);
            Assert.AreEqual("select_archer", Tutorial.ActiveStepId);
            Tutorial.Skip();
            Battle.ReturnToCampaign(); yield return null;
            Assert.IsTrue(Selection.Launch("greenlands_01")); yield return null;
            Assert.IsFalse(Tutorial.IsVisible);
            Battle.ReturnToCampaign(); yield return null;
            Assert.IsTrue(Selection.ReplayTutorial()); yield return null;
            Assert.AreEqual("select_archer", Tutorial.ActiveStepId);
        }

        [UnityTest]
        public IEnumerator EnemyAndBossTipsUseActualUpcomingWaves()
        {
            TutorialPreferences.CompleteMain();
            foreach (var id in new[] { "archer", "cannon", "bomb", "frost" })
                TutorialPreferences.MarkTipSeen("tower:" + id);
            foreach (var id in new[] { "pause", "speed", "auto" })
                TutorialPreferences.MarkTipSeen("control:" + id);
            foreach (var id in new[] { "armored_orc", "stone_golem", "troll", "dark_shaman" })
                TutorialPreferences.MarkTipSeen("enemy:" + id);
            for (int i = 1; i <= 3; i++)
                Assert.IsTrue(CampaignRuntime.TryRecordVictory("greenlands_" + i.ToString("00"),
                    "tutorial-prerequisite-" + i, 20, 20, out _));
            Selection.Refresh();
            var second = Selection.Campaign.FindLevel("greenlands_02");
            int skeletonWave = -1;
            for (int w = 0; w < second.Battle.Waves.Length; w++)
                foreach (var group in second.Battle.Waves[w].Groups)
                    if (group.Enemy.EnemyId == "skeleton" && skeletonWave < 0) skeletonWave = w;
            Assert.GreaterOrEqual(skeletonWave, 0);
            Assert.IsTrue(Selection.Launch("greenlands_02")); yield return null;
            while (Gameplay.Session.CurrentWaveIndex < skeletonWave) ResolveCurrentWave();
            Assert.AreEqual("enemy:skeleton", Tutorial.ActiveStepId);
            StringAssert.Contains("Skeletons", Tutorial.ActiveMessage);
            Battle.ReturnToCampaign(); yield return null;
            TutorialPreferences.MarkTipSeen("enemy:skeleton");
            Assert.IsTrue(Selection.Launch("greenlands_04")); yield return null;
            while (Gameplay.Session.CurrentWaveIndex < Gameplay.Session.TotalWaves - 1) ResolveCurrentWave();
            Assert.AreEqual("enemy:ogre_warlord", Tutorial.ActiveStepId);
            StringAssert.Contains("Ogre Warlord", Tutorial.ActiveMessage);
            bool authoredBoss = false;
            foreach (var group in Gameplay.ActiveLevel.Waves[Gameplay.Session.CurrentWaveIndex].Groups)
                authoredBoss |= group.Enemy.IsBoss;
            Assert.IsTrue(authoredBoss);
        }

        [UnityTest]
        public IEnumerator TutorialUiStaysInsideSafeAreaAfterPortraitResolutionRequests()
        {
            foreach (int height in new[] { 1920, 2340, 2400 })
            {
                Screen.SetResolution(1080, height, false); yield return null;
                Canvas.ForceUpdateCanvases();
                var safe = UnityEngine.Object.FindFirstObjectByType<Canvas>().transform.Find("Safe Area") as RectTransform;
                var replay = safe.Find("Replay Tutorial") as RectTransform;
                var lastLevel = safe.Find("Level 12") as RectTransform;
                Assert.IsTrue(ScreenBounds(safe).Contains(ScreenBounds(replay).min));
                Assert.IsTrue(ScreenBounds(safe).Contains(ScreenBounds(replay).max));
                Assert.IsFalse(ScreenBounds(replay).Overlaps(ScreenBounds(lastLevel)));
            }
            Assert.IsTrue(Selection.Launch("greenlands_01")); yield return null;
            foreach (int height in new[] { 1920, 2340, 2400 })
            {
                Screen.SetResolution(1080, height, false); yield return null;
                Canvas.ForceUpdateCanvases();
                var safe = UnityEngine.Object.FindFirstObjectByType<Canvas>().transform.Find("Safe Area") as RectTransform;
                var guidance = safe.Find("Tutorial Guidance") as RectTransform;
                var boss = safe.Find("Boss Health Area") as RectTransform;
                var controls = safe.Find("M4 Gameplay Controls") as RectTransform;
                Assert.IsTrue(ScreenBounds(safe).Contains(ScreenBounds(guidance).min));
                Assert.IsTrue(ScreenBounds(safe).Contains(ScreenBounds(guidance).max));
                Assert.IsFalse(ScreenBounds(guidance).Overlaps(ScreenBounds(boss)));
                Assert.IsFalse(ScreenBounds(guidance).Overlaps(ScreenBounds(controls)));
                Assert.IsTrue(ScreenBounds(guidance).Contains(ScreenBounds(guidance.Find("SKIP") as RectTransform).center));
            }
        }
    }
}

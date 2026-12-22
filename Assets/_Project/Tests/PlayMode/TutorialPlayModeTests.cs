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
            DevelopmentScenes.Load("M6_TowerUpgrades"); yield return null;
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
            Assert.AreEqual("select_placed", Tutorial.ActiveStepId);
            Assert.AreEqual("Tap your tower to upgrade it.", Tutorial.ActiveMessage);
            Assert.AreEqual(gold - Gameplay.Archer.ToStats().PurchasePrice, Gameplay.Session.Wallet.Current);
            TowerRuntime placed = null;
            foreach (var tower in Gameplay.Session.Combat.Towers) { placed = tower; break; }
            Assert.IsNotNull(placed);
            Assert.IsNotNull(GameObject.Find("Tutorial Upgrade Arrow"));
            Gameplay.SelectTowerAt(placed.Position);
            Assert.AreEqual("upgrade_tower", Tutorial.ActiveStepId);
            Assert.AreEqual("Upgrade your tower.", Tutorial.ActiveMessage);
            Assert.IsNull(GameObject.Find("Tutorial Upgrade Arrow"));
            AssertHollowHighlight();
            Assert.IsTrue(Gameplay.Session.Upgrades.TryNext("archer", 1, "", out var upgrade));
            int beforeUpgrade = Gameplay.Session.Wallet.Current;
            Assert.IsFalse(Gameplay.UpgradeSelected("archer_l5a", 1, ""));
            Assert.AreEqual(beforeUpgrade, Gameplay.Session.Wallet.Current);
            Assert.AreEqual("upgrade_tower", Tutorial.ActiveStepId);
            Assert.IsTrue(Gameplay.UpgradeSelected(upgrade.Id, 1, ""));
            Assert.AreEqual(beforeUpgrade - upgrade.Cost, Gameplay.Session.Wallet.Current);
            Assert.AreEqual(2, placed.Level);
            Assert.AreEqual("start_wave", Tutorial.ActiveStepId);
            Assert.IsNull(GameObject.Find("Tutorial Upgrade Arrow"));
            Assert.IsFalse(GameObject.Find("Upgrade A")?.transform.Find("Tutorial Highlight")?.gameObject.activeSelf ?? false);
            Gameplay.StartWaveButton();
            Assert.AreEqual(LevelState.Combat, Gameplay.Session.State);
            Assert.AreEqual("earn_gold", Tutorial.ActiveStepId);
            for (int i = 0; i < 100 && Gameplay.Session.Enemies.ActiveCount == 0; i++) Gameplay.SimulateFrame(.1f);
            Assert.Greater(Gameplay.Session.Enemies.ActiveCount, 0);
            Gameplay.Session.Enemies.KillAll();
            Assert.AreEqual("final_guidance", Tutorial.ActiveStepId);
            ClickSkip();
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
            Assert.AreEqual("select_placed", Tutorial.ActiveStepId);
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
            Assert.AreEqual("select_placed", Tutorial.ActiveStepId);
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
        public IEnumerator UpgradeGuidanceWaitsForAffordabilityAndClearsOnSkipDefeatAndExit()
        {
            Assert.IsTrue(Selection.Launch("greenlands_01")); yield return null;
            var session = Gameplay.Session;
            Assert.IsTrue(session.Upgrades.TryNext("archer", 1, "", out var upgrade));
            int price = Gameplay.Archer.ToStats().PurchasePrice;
            Assert.IsTrue(session.Wallet.TrySpend(session.Wallet.Current - price - upgrade.Cost + 1, "test-spend"));
            var point = PlaceTutorialArcher();
            Assert.AreEqual("start_wave", Tutorial.ActiveStepId);
            Assert.IsNull(GameObject.Find("Tutorial Upgrade Arrow"));
            Assert.IsTrue(session.Wallet.TryCredit(1, "test-earned"));
            Assert.AreEqual("select_placed", Tutorial.ActiveStepId);
            Assert.IsNotNull(GameObject.Find("Tutorial Upgrade Arrow"));
            session.Wallet.TrySpend(1, "test-spend-after-prompt");
            Assert.AreEqual("select_placed", Tutorial.ActiveStepId);
            Gameplay.SelectTowerAt(point);
            Assert.AreEqual("upgrade_tower", Tutorial.ActiveStepId);
            Assert.IsFalse(Gameplay.UpgradeSelected(upgrade.Id, 1, ""));
            Assert.AreEqual("upgrade_tower", Tutorial.ActiveStepId);
            Gameplay.CloseTowerManagement();
            Assert.IsNotNull(GameObject.Find("Tutorial Upgrade Arrow"));
            ClickSkip();
            Assert.IsNull(GameObject.Find("Tutorial Upgrade Arrow"));
            Assert.IsFalse(Tutorial.HasHighlight);

            Battle.ReturnToCampaign(); yield return null;
            Assert.IsTrue(Selection.ReplayTutorial()); yield return null;
            PlaceTutorialArcher();
            Assert.AreEqual("select_placed", Tutorial.ActiveStepId);
            Assert.IsNotNull(GameObject.Find("Tutorial Upgrade Arrow"));
            Assert.IsTrue(Gameplay.Session.Enemies.Castle.ApplyDamage(1000));
            Assert.IsNull(GameObject.Find("Tutorial Upgrade Arrow"));
            Assert.IsFalse(Tutorial.HasHighlight);
            Battle.Retry();
            Gameplay.SelectTowerAt(PlaceTutorialArcher());
            Assert.IsTrue(Tutorial.HasHighlight);
            Battle.ReturnToCampaign(); yield return null;
            Assert.IsNull(GameObject.Find("Tutorial Highlight"));
            Assert.IsNull(GameObject.Find("Tutorial Upgrade Arrow"));
        }

        private static Vector2 PlaceTutorialArcher()
        {
            Gameplay.ChooseTower(Gameplay.Archer);
            var point = LegalPlacement(Gameplay.Archer);
            Gameplay.ProposeAtWorld(point);
            Assert.IsTrue(Gameplay.ConfirmPlacement());
            return point;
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
            ClickSkip();
            Battle.Retry();
            Assert.AreNotEqual("tower:cannon", Tutorial.ActiveStepId);
            Battle.ReturnToCampaign(); yield return null;
            TutorialPreferences.CompleteMain();
            Assert.IsTrue(Selection.Launch("greenlands_01")); yield return null;
            if (Tutorial.IsVisible) ClickSkip(); // Archer introduction, if present.
            var point = LegalPlacement(Gameplay.Archer);
            Assert.IsTrue(Gameplay.Session.TryPurchase("archer", point, out var tower, out _));
            foreach (var id in new[] { "archer_l2", "archer_l3" })
                Assert.IsTrue(Gameplay.Session.TryUpgrade(tower, tower.Level, tower.Path, id, out _));
            Gameplay.SelectTowerAt(point);
            Assert.AreEqual("specialization", Tutorial.ActiveStepId);
            StringAssert.Contains("different ability", Tutorial.ActiveMessage);
            AssertHollowHighlight();
            ClickSkip();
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
            ClickSkip();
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
            ClickSkip();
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
        public IEnumerator PortraitHudAndTutorialLeavePlayableFieldClear()
        {
            Assert.IsTrue(Selection.Launch("greenlands_01"));
            yield return null;
            var canvas = UnityEngine.Object.FindFirstObjectByType<Canvas>();
            var camera = UnityEngine.Object.FindFirstObjectByType<Camera>();
            var safe = (RectTransform)canvas.transform.Find("Safe Area");
            var hud = (RectTransform)safe.Find("M3 Gameplay HUD");
            var campaign = (RectTransform)hud.Find("Return to Campaign");
            var audio = (RectTransform)safe.Find("Audio Settings");
            var audioPanel = (RectTransform)safe.Find("Audio Settings Panel");
            var guidance = (RectTransform)safe.Find("Tutorial Guidance");
            var skip = (RectTransform)guidance.Find("SKIP");
            Assert.AreEqual(1, guidance.GetComponentsInChildren<Button>().Length);
            Assert.IsFalse(guidance.GetComponent<Image>().raycastTarget);
            Assert.IsFalse(guidance.Find("Instruction").GetComponent<Text>().raycastTarget);
            Assert.GreaterOrEqual(campaign.rect.height, 72);
            Assert.GreaterOrEqual(audio.rect.height, 72);

            var scaler = canvas.GetComponent<CanvasScaler>();
            scaler.enabled = false;
            int sortingOrder = canvas.sortingOrder;
            var corners = new Vector3[4];
            Rect Bounds(RectTransform rect)
            {
                rect.GetWorldCorners(corners);
                Vector2 min = camera.WorldToScreenPoint(corners[0]);
                Vector2 max = camera.WorldToScreenPoint(corners[2]);
                return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
            }

            void AssertHit<T>(RectTransform rect) where T : Component
            {
                var point = Bounds(rect).center;
                var hits = new System.Collections.Generic.List<RaycastResult>();
                var data = new PointerEventData(EventSystem.current)
                {
                    position = new Vector2(Mathf.Round(point.x), Mathf.Round(point.y))
                };
                EventSystem.current.RaycastAll(data, hits);
                Assert.IsNotEmpty(hits, rect.name);
                Assert.AreEqual(rect.GetComponent<T>(), hits[0].gameObject.GetComponentInParent<T>(),
                    $"{rect.name} top hit: {hits[0].gameObject.name}");
            }

            void Capture(RenderTexture target, string state)
            {
                var output = Environment.GetEnvironmentVariable("M14B2_CAPTURE_DIR");
                if (string.IsNullOrEmpty(output)) return;
                var previous = RenderTexture.active;
                var picture = new Texture2D(target.width, target.height, TextureFormat.RGB24, false);
                try
                {
                    camera.Render();
                    RenderTexture.active = target;
                    picture.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
                    File.WriteAllBytes(Path.Combine(output, $"{state}-{target.height}.png"), picture.EncodeToPNG());
                }
                finally
                {
                    RenderTexture.active = previous;
                    UnityEngine.Object.Destroy(picture);
                }
            }

            foreach (var height in new[] { 1920, 2340, 2400 })
            {
                var target = RenderTexture.GetTemporary(1080, height, 24);
                try
                {
                    camera.targetTexture = target;
                    camera.aspect = 1080f / height;
                    canvas.renderMode = RenderMode.ScreenSpaceCamera;
                    canvas.worldCamera = camera;
                    canvas.planeDistance = 1;
                    canvas.sortingOrder = 200;
                    canvas.scaleFactor = Mathf.Sqrt(height / 1920f);
                    Canvas.ForceUpdateCanvases();
                    Gameplay.SimulateFrame(0);
                    camera.Render();
                    var safeBounds = Bounds(safe);
                    foreach (var control in new[] { campaign, audio, skip })
                    {
                        var bounds = Bounds(control);
                        Assert.IsTrue(safeBounds.Contains(bounds.min));
                        Assert.IsTrue(safeBounds.Contains(bounds.max));
                        AssertHit<Button>(control);
                    }
                    Assert.IsFalse(Bounds(campaign).Overlaps(Bounds(audio)));
                    var status = (RectTransform)hud.Find("Status");
                    Assert.IsFalse(Bounds(status).Overlaps(Bounds(campaign)));
                    Assert.IsFalse(Bounds(status).Overlaps(Bounds(audio)));
                    var mapTop = camera.WorldToScreenPoint(Gameplay.ActiveMap.Battlefield.max).y;
                    Assert.Greater(Bounds(guidance).yMin, mapTop);
                    audio.GetComponent<Button>().onClick.Invoke();
                    Canvas.ForceUpdateCanvases();
                    camera.Render();
                    Assert.IsFalse(Bounds(audioPanel).Overlaps(Bounds(hud)));
                    Assert.IsFalse(Bounds(audioPanel).Overlaps(Bounds(guidance)));
                    foreach (var slider in audioPanel.GetComponentsInChildren<Slider>())
                    {
                        var row = (RectTransform)slider.transform;
                        Assert.GreaterOrEqual(row.rect.height, 72);
                        AssertHit<Slider>(row);
                    }
                    audio.GetComponent<Button>().onClick.Invoke();

                    var towerPoint = PlaceTutorialArcher();
                    yield return null; // Project the cue after the battlefield camera has fitted its inset.
                    Assert.AreEqual("select_placed", Tutorial.ActiveStepId);
                    var arrow = GameObject.Find("Tutorial Upgrade Arrow").GetComponent<RectTransform>();
                    var arrowBounds = Bounds(arrow);
                    Assert.IsTrue(safeBounds.Contains(arrowBounds.min));
                    Assert.IsTrue(safeBounds.Contains(arrowBounds.max));
                    Assert.Greater(Bounds(guidance).yMin, arrowBounds.yMax);
                    Assert.IsFalse(arrow.GetComponent<CanvasGroup>().blocksRaycasts);
                    foreach (var graphic in arrow.GetComponentsInChildren<Graphic>())
                        Assert.IsFalse(graphic.raycastTarget);
                    var left = (RectTransform)arrow.Find("Left");
                    var right = (RectTransform)arrow.Find("Right");
                    Vector3 StrokeEnd(RectTransform stroke, float y) =>
                        camera.WorldToScreenPoint(stroke.TransformPoint(new Vector3(0, y)));
                    var leftTip = StrokeEnd(left, left.rect.yMin);
                    var rightTip = StrokeEnd(right, right.rect.yMin);
                    Assert.Greater(leftTip.x, StrokeEnd(left, left.rect.yMax).x);
                    Assert.Less(rightTip.x, StrokeEnd(right, right.rect.yMax).x);
                    Assert.That(leftTip.x, Is.EqualTo(rightTip.x).Within(4f));
                    Assert.That(leftTip.y, Is.EqualTo(rightTip.y).Within(.1f));
                    var towerArt = GameObject.Find("Archer_Placeholder(Clone)").GetComponent<SpriteRenderer>().bounds;
                    var towerTop = camera.WorldToScreenPoint(new Vector3(towerArt.center.x, towerArt.max.y, towerArt.center.z));
                    Assert.That((leftTip.x + rightTip.x) * .5f, Is.EqualTo(towerTop.x).Within(1f));
                    Assert.Greater(arrowBounds.yMin, towerTop.y);
                    Capture(target, "tap-tower");

                    var towerScreen = camera.WorldToScreenPoint(towerPoint);
                    var touch = new PointerEventData(EventSystem.current)
                    {
                        position = towerScreen, pointerId = 101, button = PointerEventData.InputButton.Left
                    };
                    var hits = new System.Collections.Generic.List<RaycastResult>();
                    EventSystem.current.RaycastAll(touch, hits);
                    Assert.IsNotEmpty(hits);
                    touch.pointerCurrentRaycast = hits[0];
                    var input = hits[0].gameObject.GetComponentInParent<BattlefieldInputSurface>();
                    Assert.IsNotNull(input);
                    input.OnPointerDown(touch);
                    input.OnPointerUp(touch);
                    yield return null; // Let the newly opened management panel submit its graphics for hit testing.
                    Canvas.ForceUpdateCanvases();
                    Assert.AreEqual("upgrade_tower", Tutorial.ActiveStepId);
                    Assert.IsNull(GameObject.Find("Tutorial Upgrade Arrow"));
                    var upgrade = (RectTransform)safe.Find("M4 Gameplay Controls/M6 Tower Management/Upgrade A");
                    Assert.IsNotNull(upgrade.Find("Tutorial Highlight"));
                    Assert.IsFalse(Bounds(upgrade).Overlaps(Bounds(guidance)));
                    Capture(target, "upgrade-tower");
                    AssertHit<Button>(upgrade);
                    upgrade.GetComponent<Button>().onClick.Invoke();
                    Assert.AreEqual(2, Gameplay.SelectedTower.Level);
                    Assert.IsFalse(upgrade.Find("Tutorial Highlight")?.gameObject.activeSelf ?? false);
                    Battle.Retry();
                }
                finally
                {
                    camera.targetTexture = null;
                    camera.ResetAspect();
                    canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                    canvas.sortingOrder = sortingOrder;
                    RenderTexture.ReleaseTemporary(target);
                }
            }
            scaler.enabled = true;
            ClickSkip();
            Assert.IsTrue(TutorialPreferences.Skipped);
        }

        private static void ClickSkip()
        {
            var panel = GameObject.Find("Tutorial Guidance");
            Assert.IsNotNull(panel);
            var buttons = panel.GetComponentsInChildren<Button>();
            Assert.AreEqual(1, buttons.Length);
            Assert.AreEqual("SKIP", buttons[0].name);
            buttons[0].onClick.Invoke();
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

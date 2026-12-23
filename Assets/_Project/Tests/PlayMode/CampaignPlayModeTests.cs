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
            TutorialPreferences.ConfigureForTests(new MemoryTutorialPreferenceStore());
            TutorialPreferences.SkipAll();
            Screen.SetResolution(1080, 1920, false);
            SceneManager.LoadScene("M7_CampaignSelection");
            yield return null;
            Canvas.ForceUpdateCanvases();
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            DevelopmentScenes.Load("M6_TowerUpgrades"); yield return null;
            CampaignRuntime.ResetForTests(null);
            TutorialPreferences.ConfigureForTests(null);
            if (Directory.Exists(directory) && Path.GetFileName(directory).StartsWith("MedievalDefense-M7-Play-", StringComparison.Ordinal))
                Directory.Delete(directory, true);
        }

        [UnityTest]
        public IEnumerator CampaignBrandFitsPortraitHeaderAndPublishedPolicyIsAvailable()
        {
            var canvas = Selection.GetComponentInChildren<Canvas>() ?? UnityEngine.Object.FindFirstObjectByType<Canvas>();
            var safe = canvas.transform.Find("Safe Area");
            var title = safe.Find("Campaign Title").GetComponent<Text>();
            var audio = safe.Find("Audio Settings").GetComponent<Button>();
            var camera = UnityEngine.Object.FindFirstObjectByType<Camera>();
            var scaler = canvas.GetComponent<CanvasScaler>();
            float originalScale = canvas.scaleFactor;
            Assert.AreEqual("BASTIONBOUND", title.text);
            Assert.IsNull(safe.Find("Age Screening"));
            audio.onClick.Invoke();
            var policy = safe.Find("Audio Settings Panel/Privacy Policy");
            Assert.IsNotNull(policy);
            Assert.IsTrue(policy.GetComponent<Button>().IsInteractable());
            Assert.AreEqual("PRIVACY POLICY", policy.GetComponentInChildren<Text>().text);
            audio.onClick.Invoke();

            scaler.enabled = false;
            try
            {
                foreach (int height in new[] { 1920, 2340, 2400 })
                {
                    var target = RenderTexture.GetTemporary(1080, height, 24);
                    try
                    {
                        camera.targetTexture = target;
                        canvas.renderMode = RenderMode.ScreenSpaceCamera;
                        canvas.worldCamera = camera;
                        canvas.scaleFactor = Mathf.Sqrt(height / 1920f);
                        canvas.planeDistance = 1;
                        yield return null;
                        Canvas.ForceUpdateCanvases();
                        if (SystemInfo.graphicsDeviceType != UnityEngine.Rendering.GraphicsDeviceType.Null)
                            camera.Render();
                        Assert.LessOrEqual(title.preferredWidth, title.rectTransform.rect.width);
                        Assert.LessOrEqual(title.preferredHeight, title.rectTransform.rect.height);
                        float textRight = safe.InverseTransformPoint(title.rectTransform.TransformPoint(title.rectTransform.rect.center)).x
                            + title.preferredWidth / 2;
                        var audioRect = (RectTransform)audio.transform;
                        float audioLeft = safe.InverseTransformPoint(audioRect.TransformPoint(audioRect.rect.min)).x;
                        Assert.Less(textRight, audioLeft);
                    }
                    finally
                    {
                        camera.targetTexture = null;
                        RenderTexture.ReleaseTemporary(target);
                    }
                }
            }
            finally
            {
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                canvas.worldCamera = null;
                canvas.scaleFactor = originalScale;
                scaler.enabled = true;
            }
        }

#if UNITY_EDITOR
        private static IEnumerator WaitForAd(RewardedAdState state)
        {
            float end = Time.realtimeSinceStartup + 8;
            while (RewardedAds.Ensure().State != state && Time.realtimeSinceStartup < end) yield return null;
            Assert.AreEqual(state, RewardedAds.Ensure().State);
        }

        private static Button BonusButton() =>
            UnityEngine.Object.FindFirstObjectByType<Canvas>().transform
                .Find("Safe Area/Result Panel/Rewarded Bonus").GetComponent<Button>();

        [UnityTest]
        public IEnumerator RecoveryRunsDuringCombatAndTacticalPauseAndRefreshesOpenResults()
        {
            var ads = RewardedAds.Ensure();
            var fake = new ControlledRewardedProvider();
            double now = 0;
            bool offline = false;
            try
            {
                Assert.IsTrue(Selection.Launch("greenlands_01"));
                yield return null;
                ads.InstallForTests(fake, () => now, () => new AdConnectivity(offline, "Test network"));
                Assert.IsTrue(Gameplay.Session.StartWave());
                yield return null;
                yield return null;
                foreach (int speed in new[] { 1, 2, 3 })
                {
                    Gameplay.Session.SetSpeed(speed);
                    fake.Resolve(AdAttempt.TemporaryFailure);
                    now += speed == 1 ? 5 : speed == 2 ? 15 : 30;
                    yield return null;
                    Assert.AreEqual(speed + 1, fake.Loads.Count);
                }
                Gameplay.TogglePause();
                Assert.AreEqual(LevelState.TacticalPause, Gameplay.Session.State);
                fake.Resolve(AdAttempt.TemporaryFailure);
                now += 60;
                yield return null;
                Assert.AreEqual(5, fake.Loads.Count);
                Gameplay.TogglePause();
                offline = true;
                Assert.IsTrue(Gameplay.Session.Enemies.Castle.ApplyDamage(1000));
                var bonus = BonusButton();
                var label = bonus.GetComponentInChildren<Text>();
                StringAssert.Contains("OFFLINE", label.text);
                Assert.IsFalse(bonus.interactable);
                offline = false;
                now += 2;
                yield return null;
                yield return null;
                StringAssert.Contains("LOADING AD", label.text);
                Assert.AreEqual(5, fake.Loads.Count);
                fake.Resolve(AdAttempt.Success);
                yield return null;
                Assert.IsTrue(bonus.interactable);
                AssertBonusOffer(32);
                Assert.AreEqual(LevelState.Defeat, Gameplay.Session.State);
                Assert.Zero(Gameplay.Session.Wallet.StartingBonusGold);
            }
            finally { ads.SetEditorScenario(EditorRewardedScenario.Unavailable); }
        }

        [UnityTest]
        public IEnumerator RewardedResultActionsFitAndReceiveInputAtPortraitSizes()
        {
            var ads = RewardedAds.Ensure();
            ads.SetEditorScenario(EditorRewardedScenario.Earn);
            yield return WaitForAd(RewardedAdState.Ready);
            try
            {
                Assert.IsTrue(Selection.Launch("greenlands_01"));
                yield return null;
                foreach (bool win in new[] { false, true })
                {
                    RunBattle(win);
                    Assert.IsTrue(BonusButton().interactable);
                    VerifyResultPortraitLayout(true);
                    ads.SetEditorScenario(EditorRewardedScenario.Unavailable);
                    yield return null;
                    Assert.IsFalse(BonusButton().interactable);
                    StringAssert.Contains("UNAVAILABLE", BonusButton().GetComponentInChildren<Text>().text);
                    VerifyResultPortraitLayout(true);
                    Battle.Retry();
                    ads.SetEditorScenario(EditorRewardedScenario.Earn);
                    yield return WaitForAd(RewardedAdState.Ready);
                }
            }
            finally { ads.SetEditorScenario(EditorRewardedScenario.Unavailable); }
        }

        private static void VerifyResultPortraitLayout(bool hasBonus)
        {
            var canvas = UnityEngine.Object.FindFirstObjectByType<Canvas>();
            var cam = UnityEngine.Object.FindFirstObjectByType<Camera>();
            var scaler = canvas.GetComponent<CanvasScaler>();
            float scale = canvas.scaleFactor;
            var bonus = BonusButton();
            var panel = (RectTransform)bonus.transform.parent;
            var safeArea = (RectTransform)panel.parent;
            Assert.AreEqual(hasBonus, bonus.gameObject.activeSelf);
            var actions = panel.GetComponentsInChildren<Button>();
            var stats = panel.GetComponentsInChildren<Text>();
            var corners = new Vector3[4];
            Rect ScreenBounds(RectTransform rect)
            {
                rect.GetWorldCorners(corners);
                Vector2 min = cam.WorldToScreenPoint(corners[0]);
                Vector2 max = cam.WorldToScreenPoint(corners[2]);
                return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
            }

            scaler.enabled = false;
            try
            {
                foreach (int height in new[] { 1920, 2340, 2400 })
                {
                    var target = RenderTexture.GetTemporary(1080, height, 24);
                    try
                    {
                        cam.targetTexture = target;
                        cam.aspect = 1080f / height;
                        canvas.renderMode = RenderMode.ScreenSpaceCamera;
                        canvas.scaleFactor = Mathf.Sqrt(height / 1920f);
                        canvas.worldCamera = cam;
                        canvas.planeDistance = 1;
                        canvas.sortingOrder = 200;
                        Canvas.ForceUpdateCanvases();
                        Gameplay.SimulateFrame(0);
                        Canvas.ForceUpdateCanvases();
                        if (SystemInfo.graphicsDeviceType != UnityEngine.Rendering.GraphicsDeviceType.Null)
                            cam.Render();
                        var safe = ScreenBounds(safeArea);
                        var bounds = ScreenBounds(panel);
                        Assert.GreaterOrEqual(bounds.xMin, safe.xMin);
                        Assert.GreaterOrEqual(bounds.yMin, safe.yMin);
                        Assert.LessOrEqual(bounds.xMax, safe.xMax);
                        Assert.LessOrEqual(bounds.yMax, safe.yMax);
                        var bonusBounds = ScreenBounds((RectTransform)bonus.transform);
                        foreach (var action in actions)
                        {
                            var rect = (RectTransform)action.transform;
                            if (hasBonus && action != bonus) Assert.IsFalse(bonusBounds.Overlaps(ScreenBounds(rect)), action.name);
                            Vector2 point = ScreenBounds(rect).center;
                            var pointer = new PointerEventData(EventSystem.current)
                            {
                                position = new Vector2(Mathf.Round(point.x), Mathf.Round(point.y))
                            };
                            var hits = new List<RaycastResult>();
                            EventSystem.current.RaycastAll(pointer, hits);
                            Assert.IsNotEmpty(hits, action.name);
                            Assert.AreSame(action, hits[0].gameObject.GetComponentInParent<Button>());
                        }
                        if (hasBonus)
                        {
                            var label = bonus.GetComponentInChildren<Text>();
                            foreach (var text in stats)
                                if (text != label && text.enabled)
                                    Assert.IsFalse(bonusBounds.Overlaps(ScreenBounds(text.rectTransform)), text.name);
                            Assert.IsFalse(label.raycastTarget);
                            var bonusRect = (RectTransform)bonus.transform;
                            Assert.GreaterOrEqual(bonusRect.rect.width, 650);
                            Assert.GreaterOrEqual(bonusRect.rect.height, 100);
                            Assert.LessOrEqual(label.preferredHeight, label.rectTransform.rect.height);
                            Assert.LessOrEqual(label.preferredWidth, label.rectTransform.rect.width);
                        }
                    }
                    finally
                    {
                        cam.targetTexture = null;
                        cam.ResetAspect();
                        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                        RenderTexture.ReleaseTemporary(target);
                    }
                }
            }
            finally
            {
                canvas.scaleFactor = scale;
                scaler.enabled = true;
            }
        }

        private static void AssertBonusOffer(int gold)
        {
            StringAssert.Contains($"WATCH AD · +{gold} GOLD", BonusButton().GetComponentInChildren<Text>().text);
        }

        private static void AssertBonusWallet(int authored)
        {
            var wallet = Gameplay.Session.Wallet;
            Assert.AreEqual(authored, wallet.StartingGold);
            Assert.AreEqual(authored / 10, wallet.StartingBonusGold);
            Assert.AreEqual(authored + authored / 10, wallet.Current);
            Assert.Zero(wallet.TotalEarned);
        }

        [UnityTest]
        public IEnumerator BonusRetryUsesOneFreshWalletAndRestoresAudio()
        {
            var ads = RewardedAds.Ensure();
            ads.SetEditorScenario(EditorRewardedScenario.DuplicateCallbacks);
            try
            {
                yield return WaitForAd(RewardedAdState.Ready);
                Assert.IsTrue(Selection.Launch("greenlands_01"));
                yield return null;
                RunBattle(false);
                var oldWallet = Gameplay.Session.Wallet;
                var bonus = BonusButton();
                Assert.IsTrue(bonus.interactable);
                AssertBonusOffer(32);
                Click(bonus);
                bonus.onClick.Invoke();
                Assert.AreEqual(RewardedAdState.Showing, ads.State);
                Assert.IsTrue(AudioListener.pause);
                Assert.AreSame(oldWallet, Gameplay.Session.Wallet);
                ads.SendMessage("OnApplicationPause", true);
                yield return null;
                yield return null;
                Assert.AreEqual(LevelState.Defeat, Gameplay.Session.State);
                ads.SendMessage("OnApplicationPause", false);
                yield return WaitForAd(RewardedAdState.Ready);
                Assert.AreEqual(LevelState.Preparation, Gameplay.Session.State);
                Assert.IsFalse(AudioListener.pause);
                AssertBonusWallet(325);
                var awardedWallet = Gameplay.Session.Wallet;
                yield return null;
                Assert.AreSame(awardedWallet, Gameplay.Session.Wallet);
                Assert.AreEqual(1, UnityEngine.Object.FindObjectsByType<RewardedAds>(FindObjectsSortMode.None).Length);
                Assert.AreEqual(1, UnityEngine.Object.FindObjectsByType<GameAudio>(FindObjectsSortMode.None).Length);
                Battle.Retry();
                Assert.AreEqual(325, Gameplay.Session.Wallet.Current);
                Assert.Zero(Gameplay.Session.Wallet.StartingBonusGold);
                Assert.Zero(CampaignRuntime.Progression.TotalStars);

                Assert.IsTrue(CampaignRuntime.Progression.TryRecordVictory("greenlands_01", "unlock-retry", 20, 20, out _));
                Battle.ReturnToCampaign();
                yield return null;
                Assert.IsTrue(Selection.Launch("greenlands_02"));
                yield return null;
                RunBattle(false);
                AssertBonusOffer(50);
                Click(BonusButton());
                yield return WaitForAd(RewardedAdState.Ready);
                Assert.AreEqual("greenlands_02", Battle.LevelId);
                AssertBonusWallet(500);
            }
            finally
            {
                ads.SendMessage("OnApplicationPause", false);
                if (ads.State != RewardedAdState.Showing) ads.SetEditorScenario(EditorRewardedScenario.Unavailable);
            }
        }

        [UnityTest]
        public IEnumerator BonusNextUsesDestinationGoldAndPreservesStars()
        {
            var ads = RewardedAds.Ensure();
            ads.SetEditorScenario(EditorRewardedScenario.Earn);
            try
            {
                yield return WaitForAd(RewardedAdState.Ready);
                int nextGold = Selection.Campaign.FindLevel("greenlands_02").Battle.StartingGold;
                Assert.IsTrue(Selection.Launch("greenlands_01"));
                yield return null;
                RunBattle(true);
                Assert.Greater(Battle.AttemptStars, 0);
                int stars = CampaignRuntime.Progression.TotalStars;
                AssertBonusOffer(nextGold / 10);
                Click(BonusButton());
                yield return WaitForAd(RewardedAdState.Ready);
                yield return null;
                Assert.AreEqual("greenlands_02", Battle.LevelId);
                AssertBonusWallet(nextGold);
                Assert.AreEqual(stars, CampaignRuntime.Progression.TotalStars);
                Battle.Retry();
                Assert.AreEqual(nextGold, Gameplay.Session.Wallet.Current);
                Assert.Zero(Gameplay.Session.Wallet.StartingBonusGold);

                RunBattle(true);
                yield return null;
                AssertBonusOffer(70);
                Click(BonusButton(), roundToPixel: true);
                yield return WaitForAd(RewardedAdState.Ready);
                yield return null;
                Assert.AreEqual("greenlands_03", Battle.LevelId);
                AssertBonusWallet(700);
            }
            finally
            {
                if (ads.State != RewardedAdState.Showing) ads.SetEditorScenario(EditorRewardedScenario.Unavailable);
            }
        }

        [UnityTest]
        public IEnumerator CancelledFailedAndInterruptedAdsKeepDefeatUsable()
        {
            Assert.IsTrue(Selection.Launch("greenlands_01"));
            yield return null;
            RunBattle(false);
            var wallet = Gameplay.Session.Wallet;
            var ads = RewardedAds.Ensure();
            try
            {
                foreach (var scenario in new[] { EditorRewardedScenario.CloseWithoutReward,
                             EditorRewardedScenario.ShowFailure, EditorRewardedScenario.ApplicationInterruption })
                {
                    ads.SetEditorScenario(scenario);
                    yield return WaitForAd(RewardedAdState.Ready);
                    yield return null;
                    Click(BonusButton());
                    yield return WaitForAd(RewardedAdState.Loading);
                    Assert.IsFalse(AudioListener.pause);
                    Assert.AreSame(wallet, Gameplay.Session.Wallet);
                    Assert.AreEqual(LevelState.Defeat, Gameplay.Session.State);
                }
                ads.SetEditorScenario(EditorRewardedScenario.ConsentDenied);
                Assert.AreEqual(RewardedAdState.Unavailable, ads.State);
                yield return null;
                Assert.IsFalse(BonusButton().interactable);
                ads.SetEditorScenario(EditorRewardedScenario.LoadFailure);
                yield return WaitForAd(RewardedAdState.Failed);
                Assert.AreSame(wallet, Gameplay.Session.Wallet);
                ads.SetEditorScenario(EditorRewardedScenario.LoadingDelay);
                Battle.ReturnToCampaign();
                yield return null;
                Assert.IsNotNull(Selection);
                Assert.AreEqual(0, CampaignRuntime.Progression.TotalStars);
            }
            finally
            {
                if (ads.State != RewardedAdState.Showing) ads.SetEditorScenario(EditorRewardedScenario.Unavailable);
            }
        }

        [UnityTest]
        public IEnumerator LateAdAfterNavigationCannotRewardAnotherBattle()
        {
            var ads = RewardedAds.Ensure();
            ads.SetEditorScenario(EditorRewardedScenario.LateCallback);
            try
            {
                yield return WaitForAd(RewardedAdState.Ready);
                Assert.IsTrue(Selection.Launch("greenlands_01"));
                yield return null;
                RunBattle(false);
                Click(BonusButton());
                Battle.ReturnToCampaign();
                yield return null;
                Assert.IsTrue(Selection.Launch("greenlands_01"));
                yield return null;
                var wallet = Gameplay.Session.Wallet;
                yield return WaitForAd(RewardedAdState.Ready);
                Assert.AreSame(wallet, Gameplay.Session.Wallet);
                Assert.AreEqual(325, wallet.Current);
                Assert.Zero(wallet.StartingBonusGold);
                Assert.IsFalse(AudioListener.pause);
            }
            finally
            {
                if (ads.State != RewardedAdState.Showing) ads.SetEditorScenario(EditorRewardedScenario.Unavailable);
            }
        }
#endif

        private static void Click(Button button, bool roundToPixel = false)
        {
            Canvas.ForceUpdateCanvases();
            var rect = button.GetComponent<RectTransform>();
            var screen = RectTransformUtility.WorldToScreenPoint(null, rect.TransformPoint(rect.rect.center));
            if (roundToPixel) screen = new Vector2(Mathf.Round(screen.x), Mathf.Round(screen.y));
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
            Assert.AreSame(button, top.GetComponentInParent<Button>(), $"Another UI element intercepts {button.name} at {screen}: {top.name}");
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
        private static readonly List<string> GreenlandsActions = new List<string>();
        private static int greenlandsStage;
        private static float lastBattleSeconds;
        private static int lastGoldBeforeFinalWave;
        private static bool lastShamanHasteObserved;
        private static bool lastTrollRegenerationObserved;
        private static bool lastBossHasteObserved;

        private static void RunBattle(bool defend)
        {
            var session = Gameplay.Session;
            lastBattleSeconds = 0;
            lastGoldBeforeFinalWave = -1;
            lastShamanHasteObserved = false;
            lastTrollRegenerationObserved = false;
            lastBossHasteObserved = false;
            var previousTrollHealth = new Dictionary<EnemyLease, float>();
            if (defend)
            {
                if (Gameplay.ActiveMap == null)
                {
                    int purchases = 0;
                    foreach (var position in ArcherPositions)
                        if (session.TryPurchase("archer", position, out _, out _)) purchases++;
                    Assert.GreaterOrEqual(purchases, 6, "Provisional battle needs legal normal purchases.");
                }
                else if (Battle.LevelId.StartsWith("ashlands_", StringComparison.Ordinal)) SpendAshlandsGold(0);
                else if (Battle.LevelId.StartsWith("frostlands_", StringComparison.Ordinal)) SpendFrostlandsGold(0);
                else SpendGreenlandsGold(0);
            }
            Assert.IsFalse(session.IsTowerAvailable("not_a_tower"));
            Assert.IsFalse(session.TryPurchase("not_a_tower", Vector2.zero, out _, out _));
            session.SetSpeed(3);
            for (int wave = 0; wave < session.TotalWaves && session.State != LevelState.Victory && session.State != LevelState.Defeat; wave++)
            {
                if (wave == session.TotalWaves - 1) lastGoldBeforeFinalWave = session.Wallet.Current;
                Assert.IsTrue(session.StartWave());
                int frames = 0;
                while (session.State == LevelState.Combat && frames++ < 4000)
                {
                    Gameplay.SimulateFrame(.1f);
                    lastBattleSeconds += .3f;
                    foreach (var lease in session.Enemies.Active)
                    {
                        if (lease.Enemy.Haste > 0 && !lease.Enemy.IsSupport) lastShamanHasteObserved = true;
                        if (lease.Enemy.IsBoss && lease.Enemy.Haste > 0) lastBossHasteObserved = true;
                        if (lease.Enemy.EnemyId != "troll") continue;
                        if (previousTrollHealth.TryGetValue(lease, out var previous) && lease.Enemy.Health > previous + .01f)
                            lastTrollRegenerationObserved = true;
                        previousTrollHealth[lease] = lease.Enemy.Health;
                    }
                }
                Assert.Less(frames, 4000, "Wave did not resolve.");
                if (defend && Gameplay.ActiveMap != null && session.State == LevelState.Preparation)
                {
                    if (Battle.LevelId.StartsWith("ashlands_", StringComparison.Ordinal)) SpendAshlandsGold(wave + 1);
                    else if (Battle.LevelId.StartsWith("frostlands_", StringComparison.Ordinal)) SpendFrostlandsGold(wave + 1);
                    else SpendGreenlandsGold(wave + 1);
                }
            }
            Assert.AreEqual(defend ? LevelState.Victory : LevelState.Defeat, session.State);
        }

        private static void SpendGreenlandsGold(int stage)
        {
            var session = Gameplay.Session;
            greenlandsStage = stage;
            int level = int.Parse(Battle.LevelId.Substring(Battle.LevelId.Length - 2));
            string[][] priority =
            {
                new[] { "archer" },
                new[] { "archer", "cannon", "archer" },
                new[] { "cannon", "bomb", "archer", "cannon" },
                new[] { "cannon", "cannon", "bomb", "frost" }
            };
            var choices = priority[level - 1];
            int attempts = 0;
            while (attempts++ < 30)
            {
                if (level == 4 && stage >= 2 && TryUpgradeCannon(session)) continue;
                string type = choices[(session.TowersPurchased + stage) % choices.Length];
                if (TryBuyBest(type)) continue;
                if (type != "archer" && level < 4 && TryBuyBest("archer")) continue;
                break;
            }
        }

        private static bool TryUpgradeCannon(LevelSession session)
        {
            foreach (var tower in session.Combat.Towers)
            {
                if (tower.Stats.Id != "cannon" || tower.Level >= 3 ||
                    !session.Upgrades.TryNext("cannon", tower.Level, tower.Path, out var next) ||
                    session.Wallet.Current < next.Cost) continue;
                bool upgraded = session.TryUpgrade(tower, tower.Level, tower.Path, next.Id, out _);
                if (upgraded) GreenlandsActions.Add("after wave " + greenlandsStage + " upgrade cannon at " + tower.Position + " to " + tower.Level);
                return upgraded;
            }
            return false;
        }

        private static bool TryBuyBest(string type)
        {
            var map = Gameplay.ActiveMap;
            var session = Gameplay.Session;
            TowerDefinition definition = null;
            foreach (var tower in Gameplay.ActiveLevel.AvailableTowers)
                if (tower.TowerId == type) definition = tower;
            if (definition == null || session.Wallet.Current < definition.ToStats().PurchasePrice) return false;
            float radius = definition.ToStats().FootprintRadius;
            float range = definition.ToStats().Range;
            map.BuildRoutes(out var route, out _);
            Vector2 best = default; float bestScore = float.NegativeInfinity;
            var placement = session.Combat.Placement;
            for (float x = -2.1f; x <= 2.11f; x += .35f)
                for (float y = -2.9f; y <= 3.21f; y += .35f)
                {
                    var point = new Vector2(x, y);
                    if (placement.Check(point, radius, session.Combat.Towers) != PlacementFailure.None) continue;
                    float score = 0;
                    for (float d = 0; d < route.TotalLength; d += .3f)
                    {
                        var routePoint = route.EvaluatePosition(d);
                        if (Vector2.Distance(point, routePoint) > range) continue;
                        int nearby = 0;
                        foreach (var existing in session.Combat.Towers)
                            if (Vector2.Distance(existing.Position, routePoint) <= existing.Stats.Range) nearby++;
                        score += 1f / (1 + nearby * .4f);
                    }
                    if (score > bestScore) { best = point; bestScore = score; }
                }
            if (bestScore <= 0 || !session.TryPurchase(type, best, out _, out _)) return false;
            GreenlandsActions.Add("after wave " + greenlandsStage + " buy " + type + " at " + best);
            return true;
        }

        private static readonly List<string> FrostlandsActions = new List<string>();
        private static void SpendFrostlandsGold(int stage)
        {
            var session = Gameplay.Session;
            int level = int.Parse(Battle.LevelId.Substring(Battle.LevelId.Length - 2));
            string[][] types =
            {
                new[] { "tesla", "cannon", "frost", "bomb", "tesla", "cannon" },
                new[] { "ballista", "tesla", "cannon", "frost", "ballista", "bomb" },
                new[] { "inferno", "tesla", "cannon", "frost", "ballista", "bomb" },
                new[] { "inferno", "tesla", "cannon", "ballista", "frost", "bomb" }
            };
            int target = 5 + stage * (level == 4 ? 2 : 1);
            int attempts = 0;
            while (session.TowersPurchased < target && attempts++ < 40)
            {
                bool bought = false;
                for (int choice = 0; choice < types[level - 1].Length; choice++)
                {
                    string type = types[level - 1][(session.TowersPurchased + choice) % types[level - 1].Length];
                    if (TryBuyFrostlands(type, stage)) { bought = true; break; }
                }
                if (!bought && !TryBuyFrostlands("archer", stage)) break;
            }
            if (stage < 3) return;
            foreach (var tower in session.Combat.Towers)
            {
                if (tower.Level >= (stage >= 11 ? 5 : stage >= 8 ? 4 : 3) ||
                    !session.Upgrades.TryNext(tower.Stats.Id, tower.Level, tower.Level == 3 ? "A" : tower.Path, out var next) ||
                    session.Wallet.Current < next.Cost + 100) continue;
                if (session.TryUpgrade(tower, tower.Level, tower.Path, next.Id, out _))
                    FrostlandsActions.Add("after wave " + stage + " upgrade " + tower.Stats.Id + " " + tower.Position + " to " + tower.Level + tower.Path);
            }
        }

        [UnityTest]
        public IEnumerator FrostlandsFourNormalWinsAndFourNoDefenseLosses()
        {
            var progression = CampaignRuntime.Progression;
            for (int i = 1; i <= 4; i++)
                Assert.IsTrue(progression.TryRecordVictory("greenlands_" + i.ToString("00"),
                    Guid.NewGuid().ToString("N"), 20, 20, out _));
            for (int i = 0; i < 4; i++)
            {
                string id = "frostlands_" + (i + 1).ToString("00");
                Assert.IsTrue(Selection.Launch(id)); yield return null;
                Assert.IsNotNull(Gameplay.ActiveMap);
                Assert.AreEqual(id + "_map", Gameplay.ActiveMap.MapId);
                Assert.AreEqual(i < 2 ? 1 : 2, Gameplay.ActiveMap.Routes.Length);
                FrostlandsActions.Clear();
                var session = Gameplay.Session;
                int bossSpawned = 0, bossKilled = 0, bossReached = 0;
                float bossSpawnSecond = -1, bossDeathSecond = -1;
                var phases = new HashSet<string>();
                session.Enemies.Spawned += lease => { if (lease.Enemy.EnemyId == "ogre_warlord")
                    { bossSpawned++; bossSpawnSecond = lastBattleSeconds; } };
                session.Enemies.BossPhaseChanged += (_, phase) => phases.Add(phase.ToString());
                session.Enemies.Removed += (lease, outcome) =>
                {
                    if (lease.Enemy.EnemyId != "ogre_warlord") return;
                    if (outcome == EnemyOutcome.Died) { bossKilled++; bossDeathSecond = lastBattleSeconds; }
                    if (outcome == EnemyOutcome.ReachedDestination) bossReached++;
                };
                RunBattle(true);
                Assert.AreEqual(new[] { 12, 14, 15, 16 }[i], session.CompletedWaves);
                if (i >= 2) Assert.IsTrue(lastShamanHasteObserved, "Shaman support was not observed in " + id);
                if (i == 3)
                {
                    Assert.AreEqual(1, bossSpawned);
                    Assert.AreEqual(1, bossKilled);
                    Assert.AreEqual(0, bossReached);
                    Assert.GreaterOrEqual(phases.Count, 2);
                }
                Debug.Log("M8B_WIN " + id + " waves=" + session.CompletedWaves +
                    " towers=" + session.TowersPurchased + " upgrades=" + session.UpgradesPurchased +
                    " kills=" + session.Enemies.KilledCount + " escaped=" + session.Enemies.ReachedCount +
                    " health=" + session.Enemies.Castle.Current + "/" + session.Enemies.Castle.Maximum +
                    " stars=" + Battle.AttemptStars + " earned=" + session.Wallet.TotalEarned +
                    " spent=" + session.Wallet.TotalSpent + " remaining=" + session.Wallet.Current +
                    " goldBeforeFinal=" + lastGoldBeforeFinalWave +
                    " seconds1x=" + lastBattleSeconds + " bossSeconds=" +
                    (bossDeathSecond >= 0 ? bossDeathSecond - bossSpawnSecond : -1) +
                    " bossSpawned=" + bossSpawned +
                    " bossKilled=" + bossKilled + " bossReached=" + bossReached +
                    " phases=" + string.Join(",", phases) +
                    " shamanHaste=" + lastShamanHasteObserved +
                    " trollRegenerated=" + lastTrollRegenerationObserved +
                    " actions=" + string.Join("; ", FrostlandsActions));
                Battle.Retry();
                session = Gameplay.Session;
                Assert.AreEqual(id + "_map", Gameplay.ActiveMap.MapId);
                RunBattle(false);
                Debug.Log("M8B_LOSS " + id + " waves=" + session.CompletedWaves +
                    " kills=" + session.Enemies.KilledCount + " escaped=" + session.Enemies.ReachedCount +
                    " health=" + session.Enemies.Castle.Current + "/" + session.Enemies.Castle.Maximum +
                    " seconds1x=" + lastBattleSeconds);
                Battle.ReturnToCampaign(); yield return null;
                Assert.IsNull(Gameplay);
            }
            Assert.IsTrue(CampaignRuntime.Progression.IsRegionUnlocked("ashlands"));
        }

        [UnityTest]
        public IEnumerator AuthoredTrollWaveRegeneratesAfterNormalTowerDamage()
        {
            var progression = CampaignRuntime.Progression;
            for (int i = 1; i <= 4; i++)
                Assert.IsTrue(progression.TryRecordVictory("greenlands_" + i.ToString("00"),
                    Guid.NewGuid().ToString("N"), 20, 20, out _));
            Assert.IsTrue(progression.TryRecordVictory("frostlands_01", Guid.NewGuid().ToString("N"), 20, 20, out _));
            Assert.IsTrue(Selection.Launch("frostlands_02")); yield return null;
            var session = Gameplay.Session;
            SpendFrostlandsGold(0);
            session.SetSpeed(3);
            Assert.IsTrue(session.StartWave());
            int frames = 0;
            while (session.State == LevelState.Combat && frames++ < 4000) Gameplay.SimulateFrame(.1f);
            Assert.AreEqual(LevelState.Preparation, session.State);
            Assert.AreEqual(1, session.CompletedWaves);
            var purchased = new List<TowerRuntime>(session.Combat.Towers);
            foreach (var tower in purchased) Assert.IsTrue(session.TrySell(tower, out _));
            Assert.IsTrue(session.TryPurchase("frost", new Vector2(-1.4f, -1.85f), out _, out var failure), failure.ToString());
            Assert.IsTrue(session.StartWave());
            var previousHealth = new Dictionary<EnemyLease, float>();
            bool damagedTroll = false, regeneratedTroll = false;
            frames = 0;
            while (session.State == LevelState.Combat && frames++ < 4000)
            {
                Gameplay.SimulateFrame(.1f);
                foreach (var lease in session.Enemies.Active)
                {
                    if (lease.Enemy.EnemyId != "troll") continue;
                    if (lease.Enemy.Health < lease.Enemy.MaximumHealth) damagedTroll = true;
                    if (previousHealth.TryGetValue(lease, out var previous) && lease.Enemy.Health > previous + .01f)
                        regeneratedTroll = true;
                    previousHealth[lease] = lease.Enemy.Health;
                }
            }
            Assert.IsTrue(damagedTroll);
            Assert.IsTrue(regeneratedTroll, "The authored second wave did not expose Troll regeneration.");
            Battle.ReturnToCampaign(); yield return null;
        }

        private static bool TryBuyFrostlands(string type, int stage, List<string> actions = null)
        {
            var session = Gameplay.Session;
            TowerDefinition definition = null;
            foreach (var tower in Gameplay.ActiveLevel.AvailableTowers)
                if (tower.TowerId == type) definition = tower;
            if (definition == null || session.Wallet.Current < definition.ToStats().PurchasePrice) return false;
            var map = Gameplay.ActiveMap;
            map.BuildRoutes(out var a, out var b);
            var routes = map.Routes.Length == 1 ? new[] { a } : new[] { a, b };
            float range = definition.ToStats().Range;
            float radius = definition.ToStats().FootprintRadius;
            Vector2 best = default; float bestScore = float.NegativeInfinity;
            for (float x = -2.1f; x <= 2.11f; x += .35f)
                for (float y = -2.9f; y <= 3.21f; y += .35f)
                {
                    var point = new Vector2(x, y);
                    if (session.Combat.Placement.Check(point, radius, session.Combat.Towers) != PlacementFailure.None) continue;
                    float score = 0;
                    foreach (var route in routes)
                        for (float d = 0; d < route.TotalLength; d += .35f)
                        {
                            var routePoint = route.EvaluatePosition(d);
                            if (Vector2.Distance(point, routePoint) > range) continue;
                            int covered = 0;
                            foreach (var existing in session.Combat.Towers)
                                if (Vector2.Distance(existing.Position, routePoint) <= existing.Stats.Range) covered++;
                            score += 1f / (1 + covered * covered);
                        }
                    if (score > bestScore) { bestScore = score; best = point; }
                }
            if (bestScore <= 0 || !session.TryPurchase(type, best, out _, out _)) return false;
            (actions ?? FrostlandsActions).Add("after wave " + stage + " buy " + type + " " + best);
            return true;
        }

        private static readonly List<string> AshlandsActions = new List<string>();
        private static bool ashlandsAvoidInferno;
        private static void SpendAshlandsGold(int stage)
        {
            var session = Gameplay.Session;
            int level = int.Parse(Battle.LevelId.Substring(Battle.LevelId.Length - 2));
            string[][] priorities =
            {
                new[] { "cannon", "tesla", "inferno", "frost", "ballista", "bomb", "archer" },
                new[] { "inferno", "cannon", "tesla", "ballista", "frost", "bomb", "archer" },
                new[] { "ballista", "inferno", "tesla", "cannon", "frost", "bomb", "archer" },
                new[] { "inferno", "ballista", "cannon", "tesla", "frost", "bomb", "archer" }
            };
            if (level == 4 && ashlandsAvoidInferno)
                priorities[3] = new[] { "ballista", "cannon", "tesla", "bomb", "frost", "archer" };
            int target = 7 + stage * (level == 4 ? 2 : 1);
            int attempts = 0;
            while (session.TowersPurchased < target && attempts++ < 35)
            {
                bool bought = false;
                for (int choice = 0; choice < priorities[level - 1].Length; choice++)
                {
                    var type = priorities[level - 1][(session.TowersPurchased + choice) % priorities[level - 1].Length];
                    if (TryBuyFrostlands(type, stage, AshlandsActions)) { bought = true; break; }
                }
                if (!bought) break;
            }
            if (stage < 2) return;
            foreach (var tower in session.Combat.Towers)
            {
                if (tower.Level >= (stage >= 10 ? 5 : stage >= 7 ? 4 : 3)) continue;
                string path = tower.Level == 3 ? tower.Stats.Id == "inferno" && tower.Position.x > 0 ? "B" : "A" : tower.Path;
                if (!session.Upgrades.TryNext(tower.Stats.Id, tower.Level, path, out var next) ||
                    session.Wallet.Current < next.Cost + 100) continue;
                if (session.TryUpgrade(tower, tower.Level, tower.Path, next.Id, out _))
                    AshlandsActions.Add("after wave " + stage + " upgrade " + tower.Stats.Id + " " + tower.Position + " to " + tower.Level + tower.Path);
            }
        }

        [UnityTest]
        public IEnumerator AshlandsFourNormalWinsAndFourNoDefenseLosses()
        {
            var progression = CampaignRuntime.Progression;
            for (int i = 0; i < 8; i++)
            {
                string prior = i < 4 ? "greenlands_" + (i + 1).ToString("00") :
                    "frostlands_" + (i - 3).ToString("00");
                Assert.IsTrue(progression.TryRecordVictory(prior, Guid.NewGuid().ToString("N"), 20, 20, out _));
            }
            for (int i = 0; i < 4; i++)
            {
                string id = "ashlands_" + (i + 1).ToString("00");
                Assert.IsTrue(Selection.Launch(id)); yield return null;
                var map = Gameplay.ActiveMap;
                Assert.IsNotNull(map);
                Assert.AreEqual(id + "_map", map.MapId);
                var view = GameObject.Find("Loaded Campaign Map " + map.MapId);
                Assert.IsNotNull(view);
                int renderedObstacles = 0;
                foreach (Transform child in view.transform)
                {
                    if (child.name != "Placement Obstacle") continue;
                    var bounds = map.Obstacles[renderedObstacles++];
                    Assert.AreEqual(bounds.center, (Vector2)child.position);
                    var renderer = child.GetComponent<SpriteRenderer>();
                    Assert.AreEqual(bounds.size.x, renderer.bounds.size.x, .005f);
                    Assert.AreEqual(bounds.size.y, renderer.bounds.size.y, .005f);
                    var theme = RegionalEnvironmentCatalog.Resolve(map);
                    var expected = bounds.height > bounds.width * 1.3f ? theme.ObstacleTall :
                        bounds.width > bounds.height * 1.25f ? theme.ObstacleWide : theme.ObstacleCompact;
                    Assert.AreSame(expected, renderer.sprite);
                    Assert.AreNotEqual(PlacementFailure.None,
                        Gameplay.Session.Combat.Placement.Check(bounds.center, .18f, Gameplay.Session.Combat.Towers));
                }
                Assert.AreEqual(map.Obstacles.Length, renderedObstacles);
                AshlandsActions.Clear();
                var session = Gameplay.Session;
                int bossSpawned = 0, bossKilled = 0, bossReached = 0;
                float bossSpawnSecond = -1, bossDeathSecond = -1;
                var phases = new HashSet<string>();
                bool bossHasted = false;
                session.Enemies.Spawned += lease => { if (lease.Enemy.EnemyId == "ogre_warlord")
                    { bossSpawned++; bossSpawnSecond = lastBattleSeconds; } };
                session.Enemies.BossPhaseChanged += (_, phase) => phases.Add(phase.ToString());
                session.Enemies.Removed += (lease, outcome) =>
                {
                    if (lease.Enemy.EnemyId != "ogre_warlord") return;
                    if (outcome == EnemyOutcome.Died) { bossKilled++; bossDeathSecond = lastBattleSeconds; }
                    if (outcome == EnemyOutcome.ReachedDestination) bossReached++;
                };
                RunBattle(true);
                bossHasted = lastBossHasteObserved;
                Assert.AreEqual(new[] { 16, 18, 18, 20 }[i], session.CompletedWaves);
                if (i == 3)
                {
                    Assert.AreEqual(1, bossSpawned);
                    Assert.AreEqual(1, bossKilled);
                    Assert.AreEqual(0, bossReached);
                    Assert.GreaterOrEqual(phases.Count, 2);
                    Assert.IsTrue(CampaignRuntime.Progression.IsComplete);
#if UNITY_EDITOR
                    Assert.IsFalse(BonusButton().gameObject.activeSelf);
#endif
                }
                Debug.Log("M8C_WIN " + id + " waves=" + session.CompletedWaves +
                    " towers=" + session.TowersPurchased + " upgrades=" + session.UpgradesPurchased +
                    " kills=" + session.Enemies.KilledCount + " escaped=" + session.Enemies.ReachedCount +
                    " health=" + session.Enemies.Castle.Current + "/" + session.Enemies.Castle.Maximum +
                    " stars=" + Battle.AttemptStars + " earned=" + session.Wallet.TotalEarned +
                    " spent=" + session.Wallet.TotalSpent + " remaining=" + session.Wallet.Current +
                    " goldBeforeFinal=" + lastGoldBeforeFinalWave + " seconds1x=" + lastBattleSeconds +
                    " bossSeconds=" + (bossDeathSecond >= 0 ? bossDeathSecond - bossSpawnSecond : -1) +
                    " bossSpawned=" + bossSpawned + " bossKilled=" + bossKilled +
                    " bossReached=" + bossReached + " bossHasted=" + bossHasted +
                    " phases=" + string.Join(",", phases) + " shamanHaste=" + lastShamanHasteObserved +
                    " actions=" + string.Join("; ", AshlandsActions));
                Battle.Retry();
                session = Gameplay.Session;
                Assert.AreEqual(id + "_map", Gameplay.ActiveMap.MapId);
                RunBattle(false);
                Debug.Log("M8C_LOSS " + id + " waves=" + session.CompletedWaves +
                    " kills=" + session.Enemies.KilledCount + " escaped=" + session.Enemies.ReachedCount +
                    " health=" + session.Enemies.Castle.Current + "/" + session.Enemies.Castle.Maximum +
                    " seconds1x=" + lastBattleSeconds);
                Battle.ReturnToCampaign(); yield return null;
                Assert.IsNull(Gameplay);
            }
        }

        [UnityTest]
        public IEnumerator FinalSiegeCanBeWonWithoutInferno()
        {
            var progression = CampaignRuntime.Progression;
            for (int i = 0; i < 11; i++)
            {
                string id = i < 4 ? "greenlands_" + (i + 1).ToString("00") :
                    i < 8 ? "frostlands_" + (i - 3).ToString("00") :
                    "ashlands_" + (i - 7).ToString("00");
                Assert.IsTrue(progression.TryRecordVictory(id, Guid.NewGuid().ToString("N"), 20, 20, out _));
            }
            Assert.IsTrue(Selection.Launch("ashlands_04")); yield return null;
            int bossKilled = 0, bossReached = 0;
            var session = Gameplay.Session;
            session.Enemies.Removed += (lease, outcome) =>
            {
                if (lease.Enemy.EnemyId != "ogre_warlord") return;
                if (outcome == EnemyOutcome.Died) bossKilled++;
                if (outcome == EnemyOutcome.ReachedDestination) bossReached++;
            };
            AshlandsActions.Clear();
            ashlandsAvoidInferno = true;
            try { RunBattle(true); }
            finally { ashlandsAvoidInferno = false; }
            Assert.AreEqual(20, session.CompletedWaves);
            Assert.AreEqual(1, bossKilled);
            Assert.AreEqual(0, bossReached);
            foreach (var tower in session.Combat.Towers)
                Assert.AreNotEqual("inferno", tower.Stats.Id);
            Debug.Log("M8C_ALTERNATIVE towers=" + session.TowersPurchased +
                " upgrades=" + session.UpgradesPurchased + " kills=" + session.Enemies.KilledCount +
                " escaped=" + session.Enemies.ReachedCount + " health=" + session.Enemies.Castle.Current +
                " stars=" + Battle.AttemptStars + " earned=" + session.Wallet.TotalEarned +
                " spent=" + session.Wallet.TotalSpent + " remaining=" + session.Wallet.Current +
                " goldBeforeFinal=" + lastGoldBeforeFinalWave + " seconds1x=" + lastBattleSeconds +
                " actions=" + string.Join("; ", AshlandsActions));
            Battle.ReturnToCampaign(); yield return null;
        }

        [UnityTest]
        public IEnumerator GreenlandsFourNormalWinsAndFourNoDefenseLosses()
        {
            Assert.IsTrue(Selection.Launch("greenlands_01")); yield return null;
            for (int i = 0; i < 4; i++)
            {
                GreenlandsActions.Clear();
                var session = Gameplay.Session;
                int bossKilled = 0, bossReached = 0;
                session.Enemies.Removed += (lease, outcome) =>
                {
                    if (lease.Enemy.EnemyId != "ogre_warlord") return;
                    if (outcome == EnemyOutcome.Died) bossKilled++;
                    if (outcome == EnemyOutcome.ReachedDestination) bossReached++;
                };
                RunBattle(true);
                Assert.AreEqual(new[] { 5, 8, 10, 12 }[i], session.CompletedWaves);
                if (i == 3) { Assert.AreEqual(1, bossKilled); Assert.AreEqual(0, bossReached); }
                Debug.Log("M8_WIN " + Battle.LevelId + " waves=" + session.CompletedWaves +
                    " kills=" + session.Enemies.KilledCount + " escaped=" + session.Enemies.ReachedCount +
                    " health=" + session.Enemies.Castle.Current + "/" + session.Enemies.Castle.Maximum +
                    " stars=" + Battle.AttemptStars + " goldEarned=" + session.Wallet.TotalEarned +
                    " goldSpent=" + session.Wallet.TotalSpent + " goldRemaining=" + session.Wallet.Current +
                    " bossKilled=" + bossKilled + " actions=" + string.Join("; ", GreenlandsActions));
                Battle.Retry();
                session = Gameplay.Session;
                RunBattle(false);
                Debug.Log("M8_LOSS " + Battle.LevelId + " waves=" + session.CompletedWaves +
                    " kills=" + session.Enemies.KilledCount + " escaped=" + session.Enemies.ReachedCount +
                    " health=" + session.Enemies.Castle.Current + "/" + session.Enemies.Castle.Maximum);
                Battle.ReturnToCampaign(); yield return null;
                if (i < 3)
                {
                    Assert.IsTrue(Selection.Launch("greenlands_" + (i + 2).ToString("00")));
                    yield return null;
                }
            }
        }

        [UnityTest]
        public IEnumerator EachAuthoredMapLoadsWithAlignedRoadsAndRetryKeepsItsGeometry()
        {
            for (int i = 0; i < 4; i++)
            {
                string id = "greenlands_" + (i + 1).ToString("00");
                if (i > 0)
                    Assert.IsTrue(CampaignRuntime.Progression.TryRecordVictory(
                        "greenlands_" + i.ToString("00"), Guid.NewGuid().ToString("N"), 20, 20, out _));
                Assert.IsTrue(Selection.Launch(id)); yield return null;
                var map = Gameplay.ActiveMap;
                Assert.IsNotNull(map); Assert.AreEqual(id + "_map", map.MapId);
                Assert.IsNotNull(GameObject.Find("Loaded Campaign Map " + map.MapId));
                Assert.IsNull(GameObject.Find("Authored Routes"));
                Assert.IsNull(GameObject.Find("Static Placement Obstacle"));
                foreach (var authored in map.Routes)
                {
                    var road = GameObject.Find("Road " + authored.RouteId).GetComponent<LineRenderer>();
                    var edgeObject = GameObject.Find("Road Edge " + authored.RouteId);
                    var boundary = edgeObject != null ? edgeObject.GetComponent<LineRenderer>() : road;
                    Assert.AreEqual(map.RoadHalfWidth * 2, boundary.startWidth, .0001f);
                    if (RegionalEnvironmentCatalog.Resolve(map).Road != null)
                    {
                        Assert.IsNotNull(edgeObject);
                        Assert.Less(road.startWidth, boundary.startWidth);
                        Assert.AreEqual(authored.Waypoints.Length, boundary.positionCount);
                    }
                    Assert.AreEqual(authored.Waypoints.Length, road.positionCount);
                    for (int point = 0; point < road.positionCount; point++)
                    {
                        Assert.AreEqual((Vector3)authored.Waypoints[point], road.GetPosition(point));
                        Assert.AreEqual((Vector3)authored.Waypoints[point], boundary.GetPosition(point));
                    }
                    Assert.AreEqual(authored.Waypoints[0],
                        (Vector2)GameObject.Find("Spawn " + authored.RouteId).transform.position);
                }
                Assert.AreEqual(map.CastlePosition,
                    (Vector2)GameObject.Find("Shared Castle Destination").transform.position);
                var placement = Gameplay.Session.Combat.Placement;
                Assert.AreEqual(PlacementFailure.Road,
                    placement.Check(map.Routes[0].Waypoints[1], .35f, Gameplay.Session.Combat.Towers));
                Assert.IsTrue(Gameplay.Session.StartWave());
                for (int frame = 0; frame < 20; frame++) Gameplay.SimulateFrame(.1f);
                Assert.Greater(Gameplay.Session.Enemies.SpawnedCount, 0);
                foreach (var lease in Gameplay.Session.Enemies.Active)
                    Assert.AreEqual(map.CastlePosition, lease.Enemy.Route.End);
                Battle.Retry();
                Assert.AreSame(map, Gameplay.ActiveMap);
                Assert.IsNotNull(GameObject.Find("Loaded Campaign Map " + map.MapId));
                Assert.AreEqual(LevelState.Preparation, Gameplay.Session.State);
                Battle.ReturnToCampaign(); yield return null;
                Assert.IsNull(GameObject.Find("Loaded Campaign Map " + map.MapId));
            }
        }

        [UnityTest]
        public IEnumerator LevelOneNormalVictoryWorksWithTutorialEnabledCompletedAndSkipped()
        {
            TutorialPreferences.ConfigureForTests(new MemoryTutorialPreferenceStore());
            Assert.IsTrue(Selection.Launch("greenlands_01")); yield return null;
            Assert.IsTrue(Battle.Tutorial.IsMainActive);
            RunBattle(true);
            Assert.AreEqual(LevelState.Victory, Gameplay.Session.State);
            Assert.IsFalse(Battle.Tutorial.IsVisible);
            Assert.IsFalse(Battle.Tutorial.HasHighlight);
            Assert.IsNull(GameObject.Find("Tutorial Upgrade Arrow"));
            Assert.IsFalse(TutorialPreferences.MainCompleted, "A victory without a paid upgrade must not complete the lesson.");
            int stars = CampaignRuntime.Progression.TotalStars;
            Battle.ReturnToCampaign(); yield return null;
            TutorialPreferences.CompleteMain();
            Assert.IsTrue(Selection.Launch("greenlands_01")); yield return null;
            Assert.IsFalse(Battle.Tutorial.IsMainActive);
            RunBattle(true);
            Assert.GreaterOrEqual(CampaignRuntime.Progression.TotalStars, stars);
            Battle.ReturnToCampaign(); yield return null;
            TutorialPreferences.ConfigureForTests(new MemoryTutorialPreferenceStore());
            TutorialPreferences.SkipAll();
            Assert.IsTrue(Selection.Launch("greenlands_01")); yield return null;
            Assert.IsFalse(Battle.Tutorial.IsVisible);
            RunBattle(true);
            Assert.AreEqual(LevelState.Victory, Gameplay.Session.State);
        }

        [UnityTest]
        public IEnumerator CampaignArtworkAndProgressionStatesStayDataDriven()
        {
            var safe = UnityEngine.Object.FindFirstObjectByType<Canvas>().transform.Find("Safe Area");
            Assert.IsNotNull(safe.Find("Campaign Background").GetComponent<Image>().sprite);
            Assert.IsNull(CampaignMenuArtCatalog.Region("unknown"));
            var ids = new[] { "greenlands", "frostlands", "ashlands" };
            for (int region = 0; region < 3; region++)
            {
                var card = safe.Find(Selection.Campaign.Regions[region].DisplayName + " Card");
                Assert.IsNotNull(card);
                Assert.AreSame(CampaignMenuArtCatalog.Region(ids[region]).texture,
                    card.Find("Region Artwork").GetComponent<RawImage>().texture);
                Assert.IsFalse(card.Find("Region Artwork").GetComponent<RawImage>().raycastTarget);
                Assert.IsFalse(card.Find("Title Backplate").GetComponent<Image>().raycastTarget);
                Assert.IsNotNull(safe.Find(Selection.Campaign.Regions[region].DisplayName + " Title"));
            }
            Assert.AreEqual(12, Selection.LevelButtons.Length);
            for (int i = 0; i < 12; i++)
            {
                var button = Selection.LevelButtons[i];
                Assert.AreEqual("Level " + (i + 1).ToString("00"), button.name);
                StringAssert.Contains((i + 1).ToString("00"), button.GetComponentInChildren<Text>().text);
                Assert.AreEqual(i == 0, button.interactable);
                Assert.AreEqual(i != 0, button.transform.Find("Lock Icon").gameObject.activeSelf);
                Assert.AreEqual(i == 0 ? "☆☆☆" : "", button.transform.Find("Stars").GetComponent<Text>().text);
            }
            Assert.IsNotNull(safe.Find("Replay Tutorial").GetComponent<Button>());
            StringAssert.Contains("0 / 36", safe.Find("Total Stars").GetComponent<Text>().text);

            var progression = CampaignRuntime.Progression;
            Assert.IsTrue(progression.TryRecordVictory("greenlands_01", Guid.NewGuid().ToString("N"),
                20, 20, out _));
            Selection.Refresh();
            var record = progression.GetRecord("greenlands_01");
            Assert.AreEqual(new string('★', record.bestStars) + new string('☆', 3 - record.bestStars),
                Selection.LevelButtons[0].transform.Find("Stars").GetComponent<Text>().text);
            Assert.IsTrue(Selection.LevelButtons[1].interactable);
            Assert.IsFalse(Selection.LevelButtons[1].transform.Find("Lock Icon").gameObject.activeSelf);
            StringAssert.Contains(progression.TotalStars + " / 36", safe.Find("Total Stars").GetComponent<Text>().text);
            yield return null;
        }

        [UnityTest]
        public IEnumerator BattleArtworkUsesSharedFramesAndOriginalTowerIcons()
        {
            Assert.IsNull(BattleUiArtCatalog.Tower("not_a_tower"));
            Assert.IsTrue(Selection.Launch("greenlands_01")); yield return null;
            var safe = UnityEngine.Object.FindFirstObjectByType<Canvas>().transform.Find("Safe Area");
            Assert.IsNotNull(UnityEngine.Object.FindFirstObjectByType<BattleUiArtwork>());
            foreach (var path in new[] { "M3 Gameplay HUD", "M4 Gameplay Controls",
                         "M4 Gameplay Controls/M6 Tower Shop", "Result Panel" })
            {
                var image = safe.Find(path).GetComponent<Image>();
                Assert.AreSame(BattleUiArtCatalog.Panel, image.sprite);
                Assert.AreEqual(Image.Type.Sliced, image.type);
                Assert.IsFalse(image.raycastTarget);
            }
            var shop = safe.Find("M4 Gameplay Controls/M6 Tower Shop");
            var sources = shop.GetComponentsInChildren<TowerShopDragSource>(true);
            Assert.AreEqual(7, sources.Length);
            foreach (var source in sources)
            {
                var icon = source.transform.Find("Tower Icon").GetComponent<Image>();
                Assert.AreSame(BattleUiArtCatalog.Tower(source.Definition.TowerId), icon.sprite);
                Assert.IsFalse(icon.raycastTarget);
                Assert.AreSame(BattleUiArtCatalog.Button, source.GetComponent<Image>().sprite);
                Assert.IsTrue(source.GetComponent<Image>().raycastTarget);
                Assert.IsFalse(source.transform.Find("Art Surface").GetComponent<Image>().raycastTarget);
                Assert.AreEqual(source.Definition.TowerId == "archer", source.enabled);
            }
            var start = safe.Find("M4 Gameplay Controls/START WAVE");
            Assert.AreSame(BattleUiArtCatalog.Button, start.GetComponent<Image>().sprite);
            Assert.IsTrue(start.GetComponent<Image>().raycastTarget);
            Assert.IsFalse(start.Find("Art Surface").GetComponent<Image>().raycastTarget);
            Battle.ReturnToCampaign(); yield return null;
        }

        [UnityTest]
        public IEnumerator AudioSettingsRemainAccessibleAndIndependentAcrossScenes()
        {
            var audio = GameAudio.Ensure();
            bool hadMusic = PlayerPrefs.HasKey("MedievalDefense.Audio.v1.Music");
            bool hadSfx = PlayerPrefs.HasKey("MedievalDefense.Audio.v1.Sfx");
            float originalMusic = audio.MusicVolume, originalSfx = audio.SfxVolume;
            try
            {
                var safe = UnityEngine.Object.FindFirstObjectByType<Canvas>().transform.Find("Safe Area");
                var entry = safe.Find("Audio Settings").GetComponent<Button>();
                var panel = safe.Find("Audio Settings Panel");
                Assert.IsFalse(panel.gameObject.activeSelf);
                entry.onClick.Invoke();
                Assert.IsTrue(panel.gameObject.activeSelf);
                var music = panel.Find("MUSIC Slider").GetComponent<Slider>();
                var sfx = panel.Find("SFX Slider").GetComponent<Slider>();
                music.value = .2f;
                Assert.AreEqual(.2f, audio.MusicVolume, .0001f);
                Assert.AreEqual(originalSfx, audio.SfxVolume, .0001f);
                sfx.value = .4f;
                Assert.AreEqual(.4f, audio.SfxVolume, .0001f);
                Assert.AreEqual(.2f, audio.MusicVolume, .0001f);
                Assert.IsTrue(Selection.Launch("greenlands_01")); yield return null;
                safe = UnityEngine.Object.FindFirstObjectByType<Canvas>().transform.Find("Safe Area");
                Assert.IsNotNull(safe.Find("Audio Settings").GetComponent<Button>());
                Assert.AreEqual(1, UnityEngine.Object.FindObjectsByType<GameAudio>(FindObjectsSortMode.None).Length);
                Battle.ReturnToCampaign(); yield return null;
            }
            finally
            {
                audio.MusicVolume = originalMusic;
                audio.SfxVolume = originalSfx;
                if (!hadMusic) PlayerPrefs.DeleteKey("MedievalDefense.Audio.v1.Music");
                if (!hadSfx) PlayerPrefs.DeleteKey("MedievalDefense.Audio.v1.Sfx");
            }
        }

        [UnityTest]
        public IEnumerator SelectionRejectsLockedEntryAndLaunchesOnlyFirstLevel()
        {
            Assert.IsNotNull(Selection); Assert.AreEqual(12, Selection.LevelButtons.Length);
            for (int i = 0; i < 12; i++) Assert.AreEqual(i == 0, Selection.LevelButtons[i].interactable);
            var safe = UnityEngine.Object.FindFirstObjectByType<Canvas>().transform.Find("Safe Area");
            StringAssert.Contains("0/4 COMPLETE", safe.Find("Greenlands Title").GetComponent<Text>().text);
            StringAssert.Contains("LOCKED", safe.Find("Frostlands Title").GetComponent<Text>().text);
            StringAssert.Contains("LOCKED", safe.Find("Ashlands Title").GetComponent<Text>().text);
            StringAssert.Contains("LOCKED", Selection.LevelButtons[1].GetComponentInChildren<Text>().text);
            Assert.IsFalse(Selection.Launch("frostlands_01"));
            Click(Selection.LevelButtons[1]); yield return null;
            Assert.IsNotNull(Selection);
            Click(Selection.LevelButtons[0]); yield return null;
            Assert.AreEqual("greenlands_01", Battle.LevelId);
            Assert.AreEqual(1, Gameplay.ActiveLevel.AvailableTowers.Length);
            safe = UnityEngine.Object.FindFirstObjectByType<Canvas>().transform.Find("Safe Area");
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
        public IEnumerator PortraitFieldsAndEdgeInputCoverEveryMapAndTower()
        {
            var levels = CampaignRuntime.Progression.OrderedLevels;
            for (int i = 0; i < 11; i++)
                Assert.IsTrue(CampaignRuntime.Progression.TryRecordVictory(levels[i].LevelId,
                    Guid.NewGuid().ToString("N"), 20, 20, out _));
            TowerStats[] families = null;
            for (int i = 11; i >= 0; i--)
            {
                Assert.IsTrue(Selection.Launch(levels[i].LevelId));
                yield return null;
                var game = Gameplay;
                if (families == null)
                    families = Array.ConvertAll(game.ActiveLevel.AvailableTowers, tower => tower.ToStats());
                Assert.AreEqual(7, families.Length);
                var field = game.ActiveMap.Battlefield;
                var camera = UnityEngine.Object.FindFirstObjectByType<Camera>();
                var canvas = UnityEngine.Object.FindFirstObjectByType<Canvas>();
                canvas.GetComponent<CanvasScaler>().enabled = false;
                game.Session.Wallet.TryCredit(10000, "edge");
                var edges = new Vector2[4];
                foreach (var stats in families)
                {
                    int count = 0;
                    for (int y = -67; y <= 73; y++)
                    for (int x = -51; x <= 51; x++)
                    {
                        var pos = new Vector2(x * .05f, y * .05f);
                        if (game.Session.Combat.CheckPlacement(stats, pos) != PlacementFailure.None) continue;
                        float radius = stats.FootprintRadius;
                        if (pos.x - radius < field.xMin - .0001f || pos.y - radius < field.yMin - .0001f ||
                            pos.x + radius > field.xMax + .0001f || pos.y + radius > field.yMax + .0001f)
                            Assert.Fail(stats.Id + " outside " + field);
                        if (stats.Id == game.Archer.TowerId)
                        {
                            if (count == 0 || pos.x < edges[0].x) edges[0] = pos;
                            if (count == 0 || pos.x > edges[1].x) edges[1] = pos;
                            if (count == 0 || pos.y < edges[2].y) edges[2] = pos;
                            if (count == 0 || pos.y > edges[3].y) edges[3] = pos;
                        }
                        count++;
                    }
                    Assert.Positive(count);
                }
                // The orthographic projection is affine. Containing the complete field
                // contains every footprint above, including between sample points.
                foreach (int height in new[] { 1920, 2340, 2400 })
                {
                    var target = RenderTexture.GetTemporary(1080, height, 24);
                    try
                    {
                        camera.targetTexture = target;
                        camera.aspect = 1080f / height;
                        canvas.scaleFactor = Mathf.Sqrt(height / 1920f);
                        game.SimulateFrame(0);
                        var min = camera.WorldToViewportPoint(field.min);
                        var max = camera.WorldToViewportPoint(field.max);
                        Assert.Greater(min.x, 0);
                        Assert.Less(max.x, 1);
                        Assert.Greater(min.y * height, 410 * canvas.scaleFactor);
                        Assert.Less(max.y * height, height - 326 * canvas.scaleFactor);
                        for (int edge = 0; edge < 4; edge++)
                        {
                            Vector2 pixel = camera.WorldToScreenPoint(edges[edge]);
                            game.ChooseTower(game.Archer);
                            game.ProposeAtScreen(pixel);
                            Assert.Less(Vector2.Distance(game.ProposedPosition, edges[edge]), .0001f);
                            var shader = Resources.Load<Shader>("BattlefieldClippedRange");
                            Assert.AreSame(shader, GameObject.Find("Attack Range").GetComponent<LineRenderer>().sharedMaterial.shader);
                            Assert.IsTrue(game.TryBeginPointer(edge));
                            game.ReleasePointer(edge, pixel, true);
                            game.SelectAtScreen(pixel);
                            Assert.IsNotNull(game.SelectedTower, levels[i].LevelId + " " + edges[edge]);
                            Assert.AreSame(shader, GameObject.Find("Selected Range").GetComponent<LineRenderer>().sharedMaterial.shader);
                            Assert.IsTrue(game.SellSelectedTower());
                        }
                        game.ChooseTower(game.Archer);
                        game.ProposeAtScreen(camera.WorldToScreenPoint(field.min));
                        Assert.IsFalse(game.ConfirmPlacement());
                        game.CancelPlacement();
                    }
                    finally
                    {
                        camera.targetTexture = null;
                        camera.ResetAspect();
                        RenderTexture.ReleaseTemporary(target);
                    }
                }
                Battle.ReturnToCampaign();
                yield return null;
            }
        }

        [UnityTest]
        public IEnumerator StableHudReusesTextAndTracksLiveBattleValues()
        {
            Assert.IsTrue(Selection.Launch("greenlands_01"));
            yield return null;
            var game = Gameplay;
            var session = game.Session;
            var hud = Array.Find(UnityEngine.Object.FindObjectsByType<Text>(FindObjectsSortMode.None),
                t => t.text.Contains("ENEMIES "));
            var card = Array.Find(UnityEngine.Object.FindObjectsByType<TowerShopDragSource>(FindObjectsSortMode.None),
                t => t.Definition == game.Archer).GetComponentInChildren<Text>();
            var original = hud.text;
            int writes = 0;
            hud.RegisterDirtyVerticesCallback(() => writes++);
            card.RegisterDirtyVerticesCallback(() => writes++);
            for (int i = 0; i < 20; i++) game.SimulateFrame(0);
            Assert.AreSame(original, hud.text);
            Assert.Zero(writes);
            Assert.IsTrue(session.Wallet.TrySpend(session.Wallet.Current, "empty"));
            game.SimulateFrame(0);
            StringAssert.Contains("GOLD 0", hud.text);
            StringAssert.Contains("#FF7777", card.text);
            session.Wallet.TryCredit(500, "credit");
            game.SimulateFrame(0);
            StringAssert.DoesNotContain("#FF7777", card.text);
            SpendGreenlandsGold(0);
            Assert.IsTrue(session.StartWave());
            bool fired = false;
            for (int i = 0; i < 600 && session.State == LevelState.Combat; i++)
            {
                game.SimulateFrame(1f / 30);
                StringAssert.Contains($"ENEMIES {session.Enemies.ActiveCount}  •  SHOTS {session.Combat.ActiveProjectileCount}", hud.text);
                StringAssert.Contains($"WAVE {session.CurrentWaveNumber}/", hud.text);
                if (session.Combat.ActiveProjectileCount > 0) fired = true;
            }
            Assert.IsTrue(fired);
            Battle.Retry();
            StringAssert.Contains("PREPARATION", hud.text);
            StringAssert.Contains("GOLD " + session.Wallet.Current, hud.text);
            StringAssert.DoesNotContain("#FF7777", card.text);
        }

        [UnityTest]
        public IEnumerator CombatLinePoolResetsAndReleasesAcrossAttempts()
        {
            Assert.IsTrue(Selection.Launch("greenlands_01"));
            yield return null;
            var game = Gameplay;
            var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
            var arc = (Action<Vector2, Vector2>)Delegate.CreateDelegate(typeof(Action<Vector2, Vector2>),
                game, typeof(M3GameController).GetMethod("OnChainJumped", flags));
            var ring = (Action<Vector2, float, AttackBehavior>)Delegate.CreateDelegate(typeof(Action<Vector2, float, AttackBehavior>),
                game, typeof(M3GameController).GetMethod("OnAreaTriggered", flags));
            Assert.IsTrue(game.Session.StartWave());
            arc(Vector2.zero, Vector2.one);
            var line = GameObject.Find("Tesla Arc").GetComponent<LineRenderer>();
            var material = line.sharedMaterial;
            Assert.IsTrue(game.Session.Pause());
            game.SimulateFrame(1);
            Assert.IsTrue(line.gameObject.activeSelf);
            Assert.IsTrue(line.useWorldSpace);
            game.Session.Resume();
            for (int i = 0; i < 10; i++) game.SimulateFrame(.05f);
            Assert.IsFalse(line.gameObject.activeSelf);
            Assert.Zero(line.positionCount);
            Assert.IsFalse(line.useWorldSpace);
            ring(Vector2.one, 1, AttackBehavior.FrostBurst);
            Assert.AreSame(line, GameObject.Find("Frost Burst").GetComponent<LineRenderer>());
            Assert.IsTrue(line.loop);
            Assert.AreEqual(48, line.positionCount);
            Assert.AreSame(material, line.sharedMaterial);
            for (int i = 0; i < 100; i++) arc(Vector2.one, Vector2.zero);
            Assert.AreEqual(47, Array.FindAll(UnityEngine.Object.FindObjectsByType<LineRenderer>(FindObjectsSortMode.None),
                l => l.name == "Tesla Arc").Length);
            game.Session.Enemies.Castle.ApplyDamage(game.Session.Enemies.Castle.Maximum);
            Assert.IsFalse(line.gameObject.activeSelf);
            Assert.IsNull(GameObject.Find("Tesla Arc"));
            Battle.Retry();
            arc(Vector2.one, Vector2.zero);
            Battle.Retry();
            Assert.IsNull(GameObject.Find("Tesla Arc"));
            Battle.ReturnToCampaign();
            yield return null;
            yield return null;
            Assert.IsTrue(line == null && material == null);
        }


        [UnityTest]
        public IEnumerator TerminalAudioStopsImmediatelyOnRetry()
        {
            Assert.IsTrue(Selection.Launch("greenlands_01"));
            yield return null;
            var audio = GameAudio.Ensure();
            foreach (bool win in new[] { false, true })
            {
                RunBattle(win);
                string cue = win ? "Victory" : "Defeat";
                var voice = Array.Find(audio.GetComponents<AudioSource>(), a => a.clip && a.clip.name == cue);
                Assert.IsNotNull(voice);
                Battle.Retry();
                Assert.IsFalse(voice.isPlaying);
                Assert.AreEqual("greenlands", audio.MusicId);
                Assert.AreSame(audio, GameAudio.Ensure());
                Assert.LessOrEqual(audio.ActiveVoiceCount, GameAudio.MaximumVoices);
            }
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
            var controls = UnityEngine.Object.FindFirstObjectByType<Canvas>().transform.Find("Safe Area/M4 Gameplay Controls");
            Assert.IsFalse(controls.gameObject.activeSelf);
            Assert.AreEqual("DEFEAT", resultPanel.Find("Outcome Heading").GetComponent<Text>().text);
            Assert.Less(resultPanel.GetComponent<CanvasGroup>().alpha, 1);
            Assert.IsNull(GameObject.Find("Fallen silhouette"));
            StringAssert.Contains("WAVES", resultPanel.Find("Outcome Summary").GetComponent<Text>().text);
            StringAssert.Contains("Gold earned", resultPanel.Find("Economy Statistics").GetComponent<Text>().text);
            Click(resultPanel.Find("RETRY").GetComponent<Button>());
            Assert.AreEqual(1, resultPanel.GetComponent<CanvasGroup>().alpha);
            Assert.IsTrue(controls.gameObject.activeSelf);
            Assert.AreEqual(LevelState.Preparation, Gameplay.Session.State);
            Assert.AreEqual("greenlands_01", Battle.LevelId);
            Battle.ReturnToCampaign(); yield return null;
            Assert.IsFalse(Selection.LevelButtons[1].interactable);
        }

        [UnityTest]
        public IEnumerator PurchaseUpgradeAndRecoilStaySeparateFromSimulation()
        {
            Assert.IsTrue(Selection.Launch("greenlands_01")); yield return null;
            var game = Gameplay;
            var s = game.Session;
            Assert.IsFalse(s.TryPurchase("archer", Vector2.one * 100, out _, out _));
            Assert.IsNull(GameObject.Find("Ground contact"));
            Assert.IsTrue(s.StartWave());
            Assert.IsTrue(s.Pause());
            var point = ArcherPositions[0];
            int gold = s.Wallet.Current;
            Assert.IsTrue(s.TryPurchase("archer", point, out var tower, out _));
            var art = GameObject.Find("Archer_Placeholder(Clone)").GetComponent<SpriteRenderer>();
            Assert.Greater(art.transform.position.y, point.y);
            Assert.IsNotNull(GameObject.Find("Ground contact"));
            Assert.AreEqual(point, tower.Position);
            Assert.AreEqual(gold - tower.Stats.PurchasePrice, s.Wallet.Current);
            game.SimulateFrame(.22f);
            Assert.IsNull(GameObject.Find("Ground contact"));
            Assert.AreEqual(point, (Vector2)art.transform.position);
            Assert.IsTrue(s.Upgrades.TryNext("archer", 1, "", out var next));
            gold = s.Wallet.Current;
            Assert.IsTrue(s.TryUpgrade(tower, 1, "", next.Id, out _));
            Assert.AreEqual(gold - next.Cost, s.Wallet.Current);
            Assert.AreNotEqual(Color.white, art.color);
            game.SimulateFrame(.32f);
            Assert.AreEqual(Color.white, art.color);
            Assert.AreEqual(0, tower.ShotsFired);
            Assert.AreEqual(0, s.Clock.TotalTicks);
            Assert.AreEqual(1, UnityEngine.Object.FindObjectsByType<BattleAudioBridge>(FindObjectsSortMode.None).Length);
            foreach (string cue in new[] { "Build", "Upgrade" })
            {
                var clip = Resources.Load<AudioClip>("Audio/Sfx/" + cue);
                Assert.IsNotNull(clip);
                Assert.LessOrEqual(Array.FindAll(GameAudio.Ensure().GetComponents<AudioSource>(),
                    source => source.isPlaying && source.clip == clip).Length, 1);
            }
            Vector2 origin = Vector2.zero;
            s.Combat.ProjectileLaunched += lease => origin = lease.Projectile.Position;
            Assert.IsTrue(s.Resume());
            for (int i = 0; i < 700 && tower.ShotsFired == 0; i++)
            {
                Assert.AreEqual(point, (Vector2)art.transform.position);
                game.SimulateFrame(SimulationClock.FixedStep);
            }
            Assert.AreEqual(1, tower.ShotsFired);
            Assert.AreEqual(point, origin);
            Assert.AreEqual(point, tower.Position);
            var recoil = art.transform.position;
            Assert.AreNotEqual(point, (Vector2)recoil);
            Assert.IsTrue(s.Pause());
            game.SimulateFrame(1);
            Assert.AreEqual(recoil, art.transform.position);
            Battle.ReturnToCampaign(); yield return null;
            Assert.IsTrue(art == null);
        }


        [UnityTest]
        public IEnumerator HitDeathAndCreditAreBoundedAcrossPauseSpeedAndReuse()
        {
            Assert.IsTrue(Selection.Launch("greenlands_01")); yield return null;
            var game = Gameplay;
            var s = game.Session;
            var enemies = s.Enemies;
            var lease = enemies.Spawn(0);
            enemies.Damage(lease, float.MaxValue);
            Assert.IsNull(GameObject.Find("Credited gold"));
            Assert.IsTrue(s.StartWave());
            lease = enemies.Spawn(0);
            var art = GameObject.Find("GoblinPlaceholder(Clone)").GetComponent<SpriteRenderer>();
            Assert.IsTrue(enemies.Damage(lease, 1));
            game.SimulateFrame(0);
            Assert.Less(art.color.g, .95f);
            int gold = s.Wallet.Current;
            int reward = lease.Enemy.KillReward;
            enemies.Damage(lease, float.MaxValue);
            Assert.AreEqual(gold + reward, s.Wallet.Current);
            var echo = GameObject.Find("Fallen silhouette").GetComponent<SpriteRenderer>();
            var label = GameObject.Find("Credited gold").GetComponent<Text>();
            Assert.AreEqual("+" + reward + "G", label.text);
            Assert.IsFalse(label.raycastTarget);
            Assert.IsFalse(art.gameObject.activeSelf);
            var reused = enemies.Spawn(1);
            Assert.AreSame(lease.Enemy, reused.Enemy);
            Assert.AreEqual(Color.white, art.color);
            Assert.AreNotSame(art, echo);
            for (int i = 0; i < 48; i++) enemies.Damage(enemies.Spawn(0), float.MaxValue);
            Assert.AreEqual(7, Array.FindAll(UnityEngine.Object.FindObjectsByType<SpriteRenderer>(FindObjectsSortMode.None),
                r => r.name == "Fallen silhouette").Length);
            Assert.AreEqual(1, Array.FindAll(UnityEngine.Object.FindObjectsByType<Text>(FindObjectsSortMode.None),
                t => t.name == "Credited gold").Length);
            Assert.IsTrue(s.Pause());
            var pos = label.transform.position;
            game.SimulateFrame(1);
            Assert.AreEqual(pos, label.transform.position);
            Assert.AreEqual(1, echo.color.a);
            Assert.IsTrue(s.Resume());
            foreach (int speed in new[] { 1, 2, 3 })
            {
                s.SetSpeed(speed);
                float before = echo.color.a;
                game.SimulateFrame(SimulationClock.FixedStep);
                Assert.AreEqual(speed * SimulationClock.FixedStep / .23f, before - echo.color.a, .001f);
            }
            Assert.Greater(label.transform.position.y, pos.y);
            game.SimulateFrame(.1f);
            game.SimulateFrame(.1f);
            Assert.IsFalse(echo.gameObject.activeSelf);
            Assert.IsFalse(label.gameObject.activeSelf);
            enemies.Damage(reused, float.MaxValue);
            Assert.IsTrue(label.gameObject.activeSelf);
            Battle.Retry();
            Assert.IsNull(GameObject.Find("Credited gold"));
            Assert.IsNull(GameObject.Find("Fallen silhouette"));
            Battle.ReturnToCampaign(); yield return null;
            Assert.IsTrue(label == null && echo == null);
        }

        [UnityTest]
        public IEnumerator EachFamilyRespondsToItsFirstShotOrLiveBeam()
        {
            var progress = CampaignRuntime.Progression;
            for (int i = 0; i < 11; i++)
                Assert.IsTrue(progress.TryRecordVictory(progress.OrderedLevels[i].LevelId,
                    Guid.NewGuid().ToString("N"), 20, 20, out _));
            Assert.IsTrue(Selection.Launch("ashlands_04")); yield return null;
            var game = Gameplay;
            var s = game.Session;
            var waves = game.ActiveLevel.Waves;
            var group = Array.Find(waves[waves.Length - 1].Groups, g => g.Enemy.IsBoss);
            foreach (var id in TowerVisualCatalog.Families)
            {
                var boss = s.Enemies.Spawn(0, group.Enemy.ToStats());
                TowerRuntime tower = null;
                for (float x = -1; x <= 1 && tower == null; x += .15f)
                    for (float y = -1; y <= 1 && tower == null; y += .15f)
                        s.TryPurchase(id, boss.Enemy.Position + new Vector2(x, y), out tower, out _);
                Assert.IsNotNull(tower, id);
                game.SimulateFrame(.3f);
                var art = Array.Find(UnityEngine.Object.FindObjectsByType<SpriteRenderer>(FindObjectsSortMode.None),
                    r => r.sprite == TowerVisualCatalog.Resolve(id, 1, ""));
                Assert.IsNotNull(art, id);
                Assert.AreEqual(tower.Position, (Vector2)art.transform.position);
                Assert.AreEqual(Color.white, art.color);
                Assert.IsTrue(s.StartWave());
                for (int i = 0; i < 90 && tower.ShotsFired == 0 && !s.Combat.TryGetBeam(tower, out _, out _); i++)
                    game.SimulateFrame(SimulationClock.FixedStep);
                Assert.IsTrue(id == "inferno" ? s.Combat.TryGetBeam(tower, out _, out _) : tower.ShotsFired > 0, id);
                Assert.IsTrue(art.color != Color.white || (Vector2)art.transform.position != tower.Position, id);
                Battle.Retry();
                Assert.IsFalse(art.gameObject.activeSelf);
            }
        }

        [UnityTest]
        public IEnumerator ArrivalsEmphasizeCastleAndOnlyWaveCreditEmphasizesGold()
        {
            Assert.IsTrue(Selection.Launch("greenlands_01")); yield return null;
            var game = Gameplay;
            var s = game.Session;
            var castle = GameObject.Find("Shared Castle Destination").GetComponent<SpriteRenderer>();
            var normal = castle.color;
            var status = GameObject.Find("Status").GetComponent<Text>();
            int gold = s.Wallet.Current;
            int bonus = s.UpcomingWave.CompletionReward;
            Assert.Greater(bonus, 0);
            Assert.IsTrue(s.StartWave());
            for (int i = 0; i < 2000 && s.Enemies.ReachedCount == 0; i++)
                game.SimulateFrame(SimulationClock.FixedStep);
            Assert.Greater(s.Enemies.ReachedCount, 0);
            Assert.AreNotEqual(normal, castle.color);
            StringAssert.Contains(">CASTLE ", status.text);
            Assert.AreEqual(gold, s.Wallet.Current);
            Assert.IsNull(GameObject.Find("Fallen silhouette"));
            Assert.IsNull(GameObject.Find("Credited gold"));
            for (int i = 0; i < 2000 && s.State == LevelState.Combat; i++)
                game.SimulateFrame(SimulationClock.FixedStep);
            Assert.AreEqual(LevelState.Preparation, s.State);
            Assert.AreEqual(gold + bonus, s.Wallet.Current);
            StringAssert.Contains(">GOLD ", status.text);
            Assert.AreEqual(normal, castle.color);
            game.SimulateFrame(.6f);
            StringAssert.DoesNotContain(">GOLD ", status.text);
        }

        [UnityTest]
        public IEnumerator CampaignBattlePreservesContextualManagementAndUpgrade()
        {
            Assert.IsTrue(Selection.Launch("greenlands_01")); yield return null;
            var safe = UnityEngine.Object.FindFirstObjectByType<Canvas>().transform.Find("Safe Area");
            var controls = safe.Find("M4 Gameplay Controls");
            var shop = controls.Find("M6 Tower Shop");
            var management = controls.Find("M6 Tower Management");
            Assert.AreEqual(1, Array.FindAll(shop.GetComponentsInChildren<TowerShopDragSource>(), source => source.enabled).Length);
            foreach (var source in shop.GetComponentsInChildren<TowerShopDragSource>())
                if (!source.enabled)
                {
                    StringAssert.Contains("LOCKED", source.GetComponentInChildren<Text>().text);
                    Assert.IsFalse(source.GetComponent<Outline>().enabled);
                }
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
        public IEnumerator InfernoSharesOneVoiceAndReleasesItAcrossBattleTransitions()
        {
            var progression = CampaignRuntime.Progression;
            for (int i = 0; i < 11; i++)
                Assert.IsTrue(progression.TryRecordVictory(progression.OrderedLevels[i].LevelId,
                    Guid.NewGuid().ToString("N"), 20, 20, out _));
            Assert.IsTrue(Selection.Launch("ashlands_04"));
            yield return null;
            var session = Gameplay.Session;
            var audio = GameAudio.Ensure();
            var sources = audio.GetComponents<AudioSource>();
            var clip = Resources.Load<AudioClip>("Audio/Sfx/Inferno");
            int Flames() => Array.FindAll(sources, s => s.clip == clip && s.loop).Length;
            const string key = "MedievalDefense.Audio.v1.Sfx";
            bool existed = PlayerPrefs.HasKey(key);
            float volume = audio.SfxVolume;
            try
            {
                audio.SfxVolume = .5f;
                foreach (string action in new[] { "sale", "retry", "defeat", "return" })
                {
                    var waves = Gameplay.ActiveLevel.Waves;
                    var boss = Array.Find(waves[waves.Length - 1].Groups, g => g.Enemy.IsBoss);
                    var enemy = session.Enemies.Spawn(0, boss.Enemy.ToStats());
                    TowerRuntime tower = null;
                    for (float x = -1; x <= 1 && tower == null; x += .15f)
                        for (float y = -1; y <= 1 && tower == null; y += .15f)
                            session.TryPurchase("inferno", enemy.Enemy.Position + new Vector2(x, y), out tower, out _);
                    Assert.IsNotNull(tower);
                    Assert.IsTrue(session.StartWave());
                    Gameplay.SimulateFrame(.1f);
                    yield return null;
                    yield return null;
                    Assert.AreEqual(1, Flames(), action);
                    if (action == "sale")
                    {
                        Assert.IsTrue(session.Pause());
                        Assert.AreEqual(0, Flames());
                        Assert.IsTrue(session.Resume());
                        yield return null;
                        yield return null;
                        Assert.AreEqual(1, Flames());
                        Assert.IsTrue(session.TrySell(tower, out _));
                    }
                    if (action == "defeat") session.Enemies.Castle.ApplyDamage(session.Enemies.Castle.Maximum);
                    if (action == "return") { Battle.ReturnToCampaign(); yield return null; }
                    if (action == "retry") Battle.Retry();
                    Assert.AreEqual(0, Flames(), action);
                    if (action == "sale" || action == "defeat") Battle.Retry();
                }
            }
            finally
            {
                audio.SfxVolume = volume;
                if (!existed) PlayerPrefs.DeleteKey(key);
            }
        }

        [UnityTest]
        public IEnumerator RegionalBossHudUsesConfiguredHealthAndRetryClearsItsView()
        {
            var progression = CampaignRuntime.Progression;
            for (int i = 0; i < 11; i++)
            {
                string prior = i < 4 ? "greenlands_" + (i + 1).ToString("00") :
                    i < 8 ? "frostlands_" + (i - 3).ToString("00") :
                    "ashlands_" + (i - 7).ToString("00");
                Assert.IsTrue(progression.TryRecordVictory(prior,Guid.NewGuid().ToString("N"),20,20,out _));
            }
            foreach (var item in new[] { new { Id="greenlands_04",Health=1500 },
                new { Id="frostlands_04",Health=2500 },new { Id="ashlands_04",Health=3000 } })
            {
                Assert.IsTrue(Selection.Launch(item.Id)); yield return null;
                var session = Gameplay.Session;
                var waves = Gameplay.ActiveLevel.Waves;
                var bossGroup = Array.Find(waves[waves.Length-1].Groups,g=>g.Enemy.IsBoss);
                Assert.IsNotNull(bossGroup);
                var boss = session.Enemies.Spawn(0,bossGroup.Enemy.ToStats());
                Gameplay.SimulateFrame(0);
                var bar = GameObject.Find("Boss Health Bar");
                Assert.IsNotNull(bar);
                Assert.AreSame(BattleUiArtCatalog.Button, bar.GetComponent<Image>().sprite);
                Assert.Less(bar.GetComponent<CanvasGroup>().alpha, 1);
                var label = bar.transform.Find("Label").GetComponent<Text>();
                var fill = bar.transform.Find("Fill").GetComponent<Image>();
                StringAssert.Contains(item.Health+"/"+item.Health,label.text);
                StringAssert.Contains("NORMAL",label.text);
                Assert.AreEqual(1,fill.fillAmount,0.0001f);
                Assert.IsTrue(session.Enemies.Damage(boss,item.Health/2f));
                Gameplay.SimulateFrame(0);
                StringAssert.Contains((item.Health/2)+"/"+item.Health,label.text);
                StringAssert.Contains("ENRAGED",label.text);
                Assert.Less(label.color.b, .5f);
                Assert.AreEqual(.5f,fill.fillAmount,0.0001f);
                Gameplay.Retry(); Gameplay.SimulateFrame(0);
                Assert.IsNull(GameObject.Find("Boss Health Bar"));
                var retryBoss=Gameplay.Session.Enemies.Spawn(0,bossGroup.Enemy.ToStats());
                Gameplay.SimulateFrame(0);
                StringAssert.Contains(item.Health+"/"+item.Health,
                    GameObject.Find("Boss Health Bar").transform.Find("Label").GetComponent<Text>().text);
                Assert.AreEqual(item.Health,retryBoss.Enemy.MaximumHealth);
                Battle.ReturnToCampaign(); yield return null;
                Assert.IsNull(Gameplay);
            }
        }

        [UnityTest]
        public IEnumerator CompleteTwelveLevelCampaignWinsNormallyAndPersistsAcrossContextReload()
        {
            Assert.IsTrue(Selection.Launch("greenlands_01")); yield return null;
            int totalStars = 0, completedWaves = 0, bossKills = 0;
            for (int i = 0; i < 12; i++)
            {
                Assert.AreEqual(Math.Min(i + 1, 7), Gameplay.ActiveLevel.AvailableTowers.Length);
                var shop = UnityEngine.Object.FindFirstObjectByType<Canvas>().transform.Find("Safe Area/M4 Gameplay Controls/M6 Tower Shop");
                Assert.AreEqual(Math.Min(i + 1, 7), Array.FindAll(shop.GetComponentsInChildren<TowerShopDragSource>(), source => source.enabled).Length);
                Gameplay.Session.Enemies.Removed += (lease, outcome) =>
                { if (lease.Enemy.EnemyId == "ogre_warlord" && outcome == EnemyOutcome.Died) bossKills++; };
                RunBattle(true);
                completedWaves += Gameplay.Session.CompletedWaves;
                Assert.GreaterOrEqual(Battle.AttemptStars, 1);
                totalStars += Battle.AttemptStars;
                var result = GameObject.Find("Campaign Result").GetComponent<Text>();
                StringAssert.Contains("EARNED " + Battle.AttemptStars, result.text);
                var panel = result.transform.parent;
                Assert.AreEqual("VICTORY", panel.Find("Outcome Heading").GetComponent<Text>().text);
                Assert.Less(panel.GetComponent<CanvasGroup>().alpha, 1);
                Assert.IsTrue(panel.GetComponent<CanvasGroup>().interactable);
                Assert.IsNull(GameObject.Find("Credited gold"));
                Assert.IsNull(GameObject.Find("Fallen silhouette"));
                Assert.AreEqual(new string('★', Battle.AttemptStars) + new string('☆', 3 - Battle.AttemptStars),
                    panel.Find("Earned Stars").GetComponent<Text>().text);
                Assert.AreEqual(totalStars, CampaignRuntime.Progression.TotalStars);
                Assert.IsTrue(CampaignRuntime.LastSaveSucceeded, CampaignRuntime.Warning);
                if (i == 3) Assert.IsTrue(CampaignRuntime.Progression.IsRegionUnlocked("frostlands"));
                if (i == 7) Assert.IsTrue(CampaignRuntime.Progression.IsRegionUnlocked("ashlands"));
                var next = UnityEngine.Object.FindFirstObjectByType<Canvas>().transform
                    .Find("Safe Area/Result Panel/NEXT LEVEL").GetComponent<Button>();
                Assert.AreEqual("NEXT LEVEL", next.GetComponentInChildren<Text>().text);
                Assert.AreEqual(i < 11, next.gameObject.activeSelf);
                if (i < 11)
                {
                    Click(next); yield return null;
                    Assert.IsTrue(panel == null);
                    Assert.IsNull(GameObject.Find("Ground contact"));
                }
                else
                {
                    yield return null;
                    yield return null;
                    Assert.Greater(panel.GetComponent<CanvasGroup>().alpha, .86f);
#if UNITY_EDITOR
                    VerifyResultPortraitLayout(false);
#endif
                }
            }
            Assert.IsTrue(CampaignRuntime.Progression.IsComplete);
            Assert.AreEqual(164, completedWaves);
            Assert.AreEqual(3, bossKills);
            Assert.LessOrEqual(totalStars, 36);
            StringAssert.Contains("CAMPAIGN COMPLETE", GameObject.Find("Campaign Result").GetComponent<Text>().text);
            Debug.Log("M8C_FULL_CAMPAIGN waves=" + completedWaves + " bossesKilled=" + bossKills +
                " stars=" + totalStars + " complete=" + CampaignRuntime.Progression.IsComplete);
            Battle.ReturnToCampaign(); yield return null;
            Assert.IsTrue(Selection.LevelButtons[0].interactable);
            Assert.IsTrue(Selection.LevelButtons[11].interactable);
            var campaign = Selection.Campaign;
            CampaignRuntime.ResetForTests(directory);
            CampaignRuntime.Ensure(campaign);
            Assert.AreEqual(totalStars, CampaignRuntime.Progression.TotalStars);
            Assert.IsTrue(CampaignRuntime.Progression.IsComplete);
            Assert.IsTrue(Selection.Launch("greenlands_01")); yield return null;
            RunBattle(true);
            Assert.AreEqual(totalStars, CampaignRuntime.Progression.TotalStars);
            Battle.ReturnToCampaign(); yield return null;
            Assert.AreEqual(totalStars, CampaignRuntime.Progression.TotalStars);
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

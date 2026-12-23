#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using MedievalDefense.Presentation;
using NUnit.Framework;
using UnityEngine;

namespace MedievalDefense.Tests.PlayMode
{
    internal sealed class ControlledRewardedProvider : IRewardedAdProvider
    {
        public bool CanRequest { get; set; } = true;
        public bool CanShow { get; set; }
        public bool PrivacyRequired { get; set; }
        internal int ConsentUpdates, Initializations, Disposals;
        internal AdAttempt ConsentResult = AdAttempt.Success;
        internal AdAttempt InitializationResult = AdAttempt.Success;
        internal readonly List<Action<AdAttempt>> Loads = new List<Action<AdAttempt>>();
        internal Action Earn;
        internal Action<bool> Close;

        public void UpdateConsent(Action<AdAttempt> completed)
        {
            ConsentUpdates++;
            completed(ConsentResult);
        }

        public void Initialize(Action<AdAttempt> completed)
        {
            Initializations++;
            completed(InitializationResult);
        }

        public void Load(Action<AdAttempt> completed) => Loads.Add(completed);

        internal void Resolve(AdAttempt result)
        {
            CanShow = result == AdAttempt.Success;
            Loads[Loads.Count - 1](result);
        }

        public void Show(Action earned, Action<bool> finished)
        {
            CanShow = false;
            Earn = earned;
            Close = finished;
        }

        public void ShowPrivacyOptions(Action<AdAttempt> completed) => completed(ConsentResult);
        public void Discard() { Disposals++; CanShow = false; }
        public void Dispose() => Discard();
    }

    public sealed class RewardedRecoveryTests
    {
        private RewardedAds ads;
        private ControlledRewardedProvider source;
        private double now;
        private bool offline;

        [SetUp]
        public void SetUp()
        {
            now = 0;
            offline = false;
            ads = RewardedAds.Ensure();
            source = new ControlledRewardedProvider();
        }

        [TearDown]
        public void TearDown()
        {
            ads.SendMessage("OnApplicationFocus", true);
            ads.SendMessage("OnApplicationPause", false);
            ads.CancelReward();
            Advance(601);
            ads.SetEditorScenario(EditorRewardedScenario.Unavailable);
        }

        private void StartService()
        {
            ads.InstallForTests(source, () => now, () => new AdConnectivity(offline, "Test network"));
            Advance(0);
            Advance(0);
        }

        private void Advance(double seconds)
        {
            now += seconds;
            ads.SendMessage("Update");
        }

        [Test]
        public void LegacyAgeCleanupDeletesOnlyItsObsoleteFile()
        {
            string folder = System.IO.Path.Combine(System.IO.Path.GetTempPath(), Guid.NewGuid().ToString("N"));
            System.IO.Directory.CreateDirectory(folder);
            try
            {
                string age = System.IO.Path.Combine(folder, "ad-age-category");
                string unrelated = System.IO.Path.Combine(folder, "other-preference");
                System.IO.File.WriteAllText(age, "2");
                System.IO.File.WriteAllText(unrelated, "keep");
                Assert.IsTrue(LegacyAdAgeCleanup.DeleteAndroidCategory(folder));
                Assert.IsFalse(System.IO.File.Exists(age));
                Assert.IsFalse(LegacyAdAgeCleanup.DeleteAndroidCategory(folder));
                Assert.AreEqual("keep", System.IO.File.ReadAllText(unrelated));
            }
            finally
            {
                System.IO.File.Delete(System.IO.Path.Combine(folder, "ad-age-category"));
                System.IO.File.Delete(System.IO.Path.Combine(folder, "other-preference"));
                System.IO.Directory.Delete(folder);
            }
        }

        [TestCase(3)]
        [TestCase(8)]
        public void FailedLoadsBackOffRecoverAndResetAfterSuccess(int attempts)
        {
            StartService();
            int[] delays = { 5, 15, 30, 60, 120, 120, 120, 120 };
            for (int i = 0; i < attempts; i++)
            {
                source.Resolve(AdAttempt.TemporaryFailure);
                ads.RequestRecovery();
                Advance(delays[i] - 1);
                Assert.AreEqual(i + 1, source.Loads.Count);
                Advance(1);
                Assert.AreEqual(i + 2, source.Loads.Count);
            }
            source.Resolve(AdAttempt.Success);
            Assert.IsTrue(ads.CanShow);
            source.CanShow = false;
            Assert.IsFalse(ads.CanShow);
            ads.RequestRecovery();
            Assert.AreEqual(attempts + 2, source.Loads.Count);
            source.Resolve(AdAttempt.TemporaryFailure);
            Advance(5);
            Assert.AreEqual(attempts + 3, source.Loads.Count);
            Assert.AreEqual(1, source.Initializations);
        }

        [Test]
        public void PriorConsentRequiresActualUmpEligibilityAfterAnUpdateError()
        {
            Assert.AreEqual(AdAttempt.Success, AdMobRewardedAds.ConsentOutcome(true, 2));
            Assert.AreEqual(AdAttempt.TemporaryFailure, AdMobRewardedAds.ConsentOutcome(false, 2));
            Assert.AreEqual(AdAttempt.Ineligible, AdMobRewardedAds.ConsentOutcome(false, null));
            Assert.AreEqual(AdAttempt.InvalidConfiguration, AdMobRewardedAds.ConsentOutcome(false, 3));
        }

        [Test]
        public void ConsentFailureRetriesAndRespectsEligibilityAndPrivacyChanges()
        {
            source.CanRequest = false;
            source.ConsentResult = AdAttempt.TemporaryFailure;
            StartService();
            Assert.IsEmpty(source.Loads);
            Assert.AreEqual(0, source.Initializations);
            Advance(4);
            Assert.AreEqual(1, source.ConsentUpdates);
            source.ConsentResult = AdAttempt.Ineligible;
            Advance(1);
            Assert.AreEqual(2, source.ConsentUpdates);
            Advance(600);
            Assert.AreEqual(2, source.ConsentUpdates);
            Assert.AreEqual(RewardedAdState.Unavailable, ads.State);
            Assert.AreEqual(0, source.Initializations);
            source.PrivacyRequired = true;
            source.CanRequest = true;
            source.ConsentResult = AdAttempt.Success;
            ads.ShowPrivacyOptions();
            Advance(0);
            Advance(0);
            Assert.AreEqual(1, source.Initializations);
            source.Resolve(AdAttempt.Success);
            Assert.IsTrue(ads.CanShow);
            source.CanRequest = false;
            source.ConsentResult = AdAttempt.Ineligible;
            ads.ShowPrivacyOptions();
            Assert.IsFalse(ads.CanShow);
            Advance(300);
            Assert.AreEqual(1, source.Loads.Count);
        }

        [Test]
        public void TransientConsentErrorThenSuccessfulRefreshInitializesAndLoadsOnce()
        {
            source.ConsentResult = AdAttempt.TemporaryFailure;
            StartService();
            Assert.IsEmpty(source.Loads);
            source.ConsentResult = AdAttempt.Success;
            Advance(5);
            Advance(0);
            Advance(0);
            Assert.AreEqual(2, source.ConsentUpdates);
            Assert.AreEqual(1, source.Initializations);
            Assert.AreEqual(1, source.Loads.Count);
        }

        [Test]
        public void SdkFailureRecoversWithoutAskingForConsentAgain()
        {
            source.InitializationResult = AdAttempt.TemporaryFailure;
            StartService();
            ads.RequestRecovery();
            Assert.AreEqual(1, source.Initializations);
            Assert.IsEmpty(source.Loads);
            source.InitializationResult = AdAttempt.Success;
            Advance(5);
            Advance(0);
            Assert.AreEqual(1, source.ConsentUpdates);
            Assert.AreEqual(2, source.Initializations);
            Assert.AreEqual(1, source.Loads.Count);
        }

        [Test]
        public void OfflineStartupWaitsForForegroundAndExpiresCachedAdWhileAway()
        {
            offline = true;
            StartService();
            Advance(500);
            Assert.Zero(source.ConsentUpdates);
            ads.SendMessage("OnApplicationPause", true);
            ads.SendMessage("OnApplicationFocus", false);
            offline = false;
            Advance(2);
            ads.SendMessage("OnApplicationPause", false);
            ads.RequestRecovery();
            Assert.Zero(source.ConsentUpdates);
            ads.SendMessage("OnApplicationFocus", true);
            Advance(0);
            Advance(0);
            Advance(0);
            source.Resolve(AdAttempt.Success);
            Assert.IsTrue(ads.CanShow);
            ads.SendMessage("OnApplicationPause", true);
            Assert.IsFalse(ads.CanShow);
            Advance(3301);
            Assert.AreEqual(1, source.Loads.Count);
            ads.SendMessage("OnApplicationPause", false);
            Advance(0);
            Assert.IsFalse(ads.CanShow);
            Assert.AreEqual(1, source.Disposals);
            Assert.AreEqual(2, source.Loads.Count);
        }

        [Test]
        public void DuplicateTriggersAndStaleCallbacksCannotReplaceCurrentLoad()
        {
            StartService();
            for (int i = 0; i < 5; i++) ads.RequestRecovery();
            Advance(95);
            Assert.IsFalse(ads.Loading);
            ads.RequestRecovery();
            Assert.AreEqual(1, source.Loads.Count);
            source.Resolve(AdAttempt.TemporaryFailure);
            Advance(5);
            source.Loads[0](AdAttempt.Success);
            Assert.AreEqual(RewardedAdState.Loading, ads.State);
            source.Resolve(AdAttempt.Success);
            source.Loads[1](AdAttempt.TemporaryFailure);
            Assert.IsTrue(ads.CanShow);
            var old = source;
            source = new ControlledRewardedProvider();
            StartService();
            old.Loads[1](AdAttempt.Success);
            Assert.AreEqual(RewardedAdState.Loading, ads.State);
            source.Resolve(AdAttempt.InvalidConfiguration);
            Advance(600);
            ads.RequestRecovery();
            Assert.AreEqual(1, source.Loads.Count);
            Assert.IsFalse(ads.CanShow);
        }

        [TestCase(true)]
        [TestCase(false)]
        public void OnlyOneConfirmedRewardCanSettleOnEitherSideOfClose(bool rewardFirst)
        {
            StartService();
            source.Resolve(AdAttempt.Success);
            int grants = 0;
            Assert.IsTrue(ads.TryShow(success => { if (success) grants++; }));
            if (rewardFirst) source.Earn();
            source.Close(true);
            source.Close(true);
            if (!rewardFirst)
            {
                Advance(.1);
                Assert.Zero(grants);
                source.Earn();
            }
            source.Earn();
            Advance(.1);
            Advance(0);
            source.Earn();
            source.Close(true);
            Assert.AreEqual(1, grants);
            Assert.AreEqual(2, source.Loads.Count);
        }

        [Test]
        public void LateRewardCannotConvertDismissalOrFailedShowToGold()
        {
            StartService();
            source.Resolve(AdAttempt.Success);
            int grants = 0;
            Assert.IsTrue(ads.TryShow(success => { if (success) grants++; }));
            source.Close(true);
            var staleEarn = source.Earn;
            Advance(1);
            Advance(0);
            source.Resolve(AdAttempt.Success);
            Assert.IsTrue(ads.TryShow(success => { if (success) grants++; }));
            staleEarn();
            source.Earn();
            source.Close(false);
            Advance(1);
            Assert.Zero(grants);
#if !MEDIEVAL_DEFENSE_LIVE_ADS
            StringAssert.Contains("Retry in 5s • Presentation failed", ads.ReadinessBlocker);
#endif
            Assert.AreEqual(2, source.Loads.Count);
            Advance(5);
            Assert.AreEqual(3, source.Loads.Count);
        }

#if !MEDIEVAL_DEFENSE_LIVE_ADS
        [Test]
        public void DiagnosticHistoryIsBoundedAndSensitiveErrorDetailsAreRemoved()
        {
            string safe = RewardedAdDiagnostics.SafeMessage(
                "Network error at https://host/?id=abc 192.0.2.1 example@example.org token secret");
            StringAssert.Contains("Network error", safe);
            foreach (string sensitive in new[] { "https:", "abc", "192.0.2.1", "example.org", "secret" })
                StringAssert.DoesNotContain(sensitive, safe);
            StartService();
            for (int i = 0; i < 40; i++) RewardedAdDiagnostics.Trace("Test event " + i);
            string report = ads.DebugReport();
            StringAssert.DoesNotContain("Test event 0", report);
            StringAssert.Contains("Test event 39", report);
        }
#endif
    }
}
#endif

using MedievalDefense.Editor;
using MedievalDefense.Presentation;
using NUnit.Framework;
using UnityEditor.Build;

namespace MedievalDefense.Tests.EditMode
{
    public sealed class RewardedAdBuildValidationTests
    {
        private const string BastionboundApp = "ca-app-pub-9252333231127265~1460185500";
        private const string StagedUnit = "ca-app-pub-9252333231127265/5862978299";
        private const string SampleApp = "ca-app-pub-3940256099942544~3347511713";
        private const string SampleUnit = "ca-app-pub-3940256099942544/5224354917";
        // Synthetic format fixtures, never loaded by the SDK.
        private const string FixtureApp = "ca-app-pub-0000000000000000~0000000000";
        private const string FixtureUnit = "ca-app-pub-0000000000000000/0000000000";

        [Test]
        public void QaUsesBastionboundAppAndOnlyGoogleRewardedTestInventory()
        {
            RewardedAdBuildValidation.ValidateIds(false, false, BastionboundApp, SampleUnit, false);
            RewardedAdBuildValidation.ValidateIds(false, true, BastionboundApp, SampleUnit, false);
            Assert.Throws<BuildFailedException>(() =>
                RewardedAdBuildValidation.ValidateIds(false, false, SampleApp, SampleUnit, false));
            Assert.Throws<BuildFailedException>(() =>
                RewardedAdBuildValidation.ValidateIds(false, false, BastionboundApp, StagedUnit, false));
            Assert.Throws<BuildFailedException>(() =>
                RewardedAdBuildValidation.ValidateIds(false, false, BastionboundApp, SampleUnit, true));
        }

        [Test]
        public void ProductionRejectsSamplesMismatchedPublishersAndMissingOrMalformedValues()
        {
            RewardedAdBuildValidation.ValidateIds(true, false, FixtureApp, FixtureUnit, false);
            Assert.Throws<BuildFailedException>(() =>
                RewardedAdBuildValidation.ValidateIds(true, false, SampleApp, SampleUnit, false));
            Assert.Throws<BuildFailedException>(() =>
                RewardedAdBuildValidation.ValidateIds(true, false, FixtureApp, SampleUnit, false));
            Assert.Throws<BuildFailedException>(() =>
                RewardedAdBuildValidation.ValidateIds(true, false, FixtureApp, FixtureUnit.Replace('0', '1'), false));
            Assert.Throws<BuildFailedException>(() =>
                RewardedAdBuildValidation.ValidateIds(true, false, FixtureApp, null, false));
            Assert.Throws<BuildFailedException>(() =>
                RewardedAdBuildValidation.ValidateIds(true, false, FixtureUnit, FixtureApp, false));
        }

        [Test]
        public void ProductionBlocksDevelopmentAndConsentDebugOverrides()
        {
            Assert.Throws<BuildFailedException>(() =>
                RewardedAdBuildValidation.ValidateIds(true, true, FixtureApp, FixtureUnit, false));
            Assert.Throws<BuildFailedException>(() =>
                RewardedAdBuildValidation.ValidateIds(true, false, FixtureApp, FixtureUnit, true));
        }

#if !MEDIEVAL_DEFENSE_LIVE_ADS
        [Test]
        public void CurrentQaAssemblyAndSettingsPassQaAndAreRejectedForProduction()
        {
            var assembly = typeof(RewardedAds).Assembly.Location;
            RewardedAdBuildValidation.ValidatePlayer(assembly, false);
            RewardedAdBuildValidation.ValidateSettings(false, false);
            var failure = Assert.Throws<BuildFailedException>(() =>
                RewardedAdBuildValidation.ValidatePlayer(assembly, true));
            StringAssert.Contains("AD DEBUG", failure.Message);
            Assert.Throws<BuildFailedException>(() => RewardedAdBuildValidation.ValidateSettings(true, false));
        }
#endif
    }
}

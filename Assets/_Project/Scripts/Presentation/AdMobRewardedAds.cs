using System;
using GoogleMobileAds.Api;
using GoogleMobileAds.Ump.Api;
using UnityEngine;

namespace MedievalDefense.Presentation
{
    internal static class RewardedAdConfiguration
    {
        // Sample inventory can validate a consent-gated, non-personalized flow.
        // Live eligibility requires a verified regional and unknown-age policy.
        internal static bool RewardedOffersEnabled =>
#if (UNITY_EDITOR || UNITY_ANDROID) && !MEDIEVAL_DEFENSE_LIVE_ADS
            true;
#else
            false;
#endif

#if !MEDIEVAL_DEFENSE_LIVE_ADS
        internal const string AndroidTestUnit = "ca-app-pub-3940256099942544/5224354917";
#endif
        internal static string AndroidUnitId()
        {
#if !MEDIEVAL_DEFENSE_LIVE_ADS
            return AndroidTestUnit;
#elif !DEVELOPMENT_BUILD && !UNITY_EDITOR
            return Resources.Load<TextAsset>("AdMobProductionRewardedUnit")?.text.Trim();
#else
            return null;
#endif
        }
    }

    internal sealed class AdMobRewardedAds : IRewardedAdProvider
    {
        private readonly string unitId;
        private readonly Action<Action> post;
        private RewardedAd loaded;
        private RewardedAd presenting;
        private bool disposed;
        private int loadGeneration;
        private int consentGeneration;
#if UNITY_ANDROID && !UNITY_EDITOR && !MEDIEVAL_DEFENSE_LIVE_ADS
        internal bool ForceEeaForQa { get; private set; }

        internal void ResetConsentForQa(bool forceEea)
        {
            ConsentInformation.Reset();
            ForceEeaForQa = forceEea;
        }
#endif

        internal AdMobRewardedAds(string unitId, Action<Action> post)
        {
            this.unitId = unitId;
            this.post = post;
        }

        public bool CanRequest => !disposed && ConsentInformation.CanRequestAds();
        public bool CanShow => !disposed && loaded != null && loaded.CanShowAd();
        public bool PrivacyRequired => !disposed &&
            ConsentInformation.PrivacyOptionsRequirementStatus == PrivacyOptionsRequirementStatus.Required;

        public void UpdateConsent(Action<AdAttempt> completed)
        {
            int generation = ++consentGeneration;
            RewardedAdDiagnostics.ConsentStarted();
            var request = new ConsentRequestParameters();
#if UNITY_ANDROID && !UNITY_EDITOR && !MEDIEVAL_DEFENSE_LIVE_ADS
            if (ForceEeaForQa)
                request.ConsentDebugSettings = new ConsentDebugSettings { DebugGeography = DebugGeography.EEA };
#endif
            ConsentInformation.Update(request, error => post(() =>
            {
                if (disposed || generation != consentGeneration) return;
                int form = ++consentGeneration;
                RewardedAdDiagnostics.ConsentUpdated(error);
                if (error != null)
                {
                    FinishConsent(error, completed);
                    return;
                }
                try
                {
                    ConsentForm.LoadAndShowConsentFormIfRequired(formError => post(() =>
                    {
                        if (disposed || form != consentGeneration) return;
                        consentGeneration++;
                        RewardedAdDiagnostics.FormEnded(formError, false);
                        FinishConsent(formError, completed);
                    }));
                }
                catch (Exception exception)
                {
                    consentGeneration++;
                    RewardedAdDiagnostics.Trace($"Consent form threw {exception.GetType().Name}");
                    completed(AdAttempt.TemporaryFailure);
                }
            }));
        }

        private void FinishConsent(FormError error, Action<AdAttempt> completed)
        {
            // UMP can authorise requests using a prior valid choice even after an update error.
            bool eligible = CanRequest;
            RewardedAdDiagnostics.Trace($"UMP completed. canRequest={eligible}, privacy={PrivacyRequired}");
            completed(ConsentOutcome(eligible, error?.ErrorCode));
        }

        internal static AdAttempt ConsentOutcome(bool eligible, int? formErrorCode)
        {
            if (eligible) return AdAttempt.Success;
            if (formErrorCode == null) return AdAttempt.Ineligible;
            // UMP INVALID_OPERATION signals incorrect SDK usage or configuration.
            return formErrorCode == 3 ? AdAttempt.InvalidConfiguration : AdAttempt.TemporaryFailure;
        }

        public void Initialize(Action<AdAttempt> completed)
        {
            if (!CanRequest) { completed(AdAttempt.Ineligible); return; }
            MobileAds.SetRequestConfiguration(new RequestConfiguration
            {
                MaxAdContentRating = MaxAdContentRating.T,
                AgeRestrictedTreatment = AgeRestrictedTreatment.Unspecified,
                PublisherPrivacyPersonalizationState = PublisherPrivacyPersonalizationState.Disabled
            });
            RewardedAdDiagnostics.Trace("Configured maximum ad content rating T, age unspecified, personalization disabled");
            MobileAds.Initialize(status => post(() =>
            {
                if (disposed) return;
                RewardedAdDiagnostics.Initialized(status);
                completed(status != null ? AdAttempt.Success : AdAttempt.TemporaryFailure);
            }));
        }

        public void Load(Action<AdAttempt> completed)
        {
            Discard();
            if (!CanRequest) { completed(AdAttempt.Ineligible); return; }
            int generation = loadGeneration;
            RewardedAdDiagnostics.LoadStarted(generation);
            RewardedAd.Load(unitId, new AdRequest(), (ad, error) => post(() =>
            {
                if (disposed || generation != loadGeneration)
                {
                    if (ad != loaded && ad != presenting) ad?.Destroy();
                    return;
                }
                loadGeneration++;
                bool eligible = CanRequest;
                bool ready = eligible && error == null && ad != null && ad.CanShowAd();
                RewardedAdDiagnostics.LoadEnded(ready, ad, error);
                if (ready)
                {
                    loaded = ad;
                    completed(AdAttempt.Success);
                    return;
                }
                ad?.Destroy();
                if (!eligible) completed(AdAttempt.Ineligible);
                else if (error != null && error.GetCode() == 1 && error.GetDomain() == "com.google.android.gms.ads")
                    completed(AdAttempt.InvalidConfiguration);
                else completed(AdAttempt.TemporaryFailure);
            }));
        }

        public void Show(Action earned, Action<bool> finished)
        {
            if (!CanRequest || !CanShow)
            {
                RewardedAdDiagnostics.Trace($"Show rejected by SDK state. adLoaded={loaded != null}, eligible={CanRequest}");
                Discard();
                finished(false);
                return;
            }
            var ad = presenting = loaded;
            loaded = null;
            void End(bool closed)
            {
                if (presenting != ad) return;
                RewardedAdDiagnostics.Trace($"SDK presentation ended. closed={closed}");
                // The host releases this object after the reward/close callbacks settle.
                finished(closed);
            }

            ad.OnAdFullScreenContentClosed += () => post(() => End(true));
            ad.OnAdFullScreenContentFailed += error => post(() =>
            {
                RewardedAdDiagnostics.Trace($"Show failed. code={error?.GetCode()}");
                End(false);
            });
            RewardedAdDiagnostics.Trace("Calling SDK Show");
            ad.Show(_ => post(() =>
            {
                RewardedAdDiagnostics.Trace($"SDK reward. active={presenting == ad}");
                if (presenting == ad) earned();
            }));
        }

        public void ShowPrivacyOptions(Action<AdAttempt> completed)
        {
            int generation = ++consentGeneration;
            ConsentForm.ShowPrivacyOptionsForm(error => post(() =>
            {
                if (disposed || generation != consentGeneration) return;
                consentGeneration++;
                RewardedAdDiagnostics.FormEnded(error, true);
                FinishConsent(error, completed);
            }));
        }

        public void Discard()
        {
            loadGeneration++;
            loaded?.Destroy();
            presenting?.Destroy();
            loaded = null;
            presenting = null;
        }

        public void Dispose()
        {
            disposed = true;
            Discard();
        }
    }
}

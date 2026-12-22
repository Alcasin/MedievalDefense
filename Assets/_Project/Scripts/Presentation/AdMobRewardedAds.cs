using System;
using GoogleMobileAds.Api;
using GoogleMobileAds.Ump.Api;
using UnityEngine;

namespace MedievalDefense.Presentation
{
    internal static class RewardedAdConfiguration
    {
        internal const string AndroidTestUnit = "ca-app-pub-3940256099942544/5224354917";

        internal static string AndroidUnitId()
        {
#if MEDIEVAL_DEFENSE_LIVE_ADS && !DEVELOPMENT_BUILD && !UNITY_EDITOR
            return Resources.Load<TextAsset>("AdMobProductionRewardedUnit")?.text.Trim();
#else
            return AndroidTestUnit;
#endif
        }
    }

    internal sealed class AdMobRewardedAds : IRewardedAdProvider
    {
        private readonly string unitId;
        private readonly Action<Action> post;
        private RewardedAd loaded;
        private RewardedAd presenting;
        private bool initialized;
        private bool disposed;
        private int loadGeneration;

        internal AdMobRewardedAds(string unitId, Action<Action> post)
        {
            this.unitId = unitId;
            this.post = post;
        }

        public bool CanRequest => !disposed && initialized && ConsentInformation.CanRequestAds();
        public bool PrivacyRequired => !disposed &&
            ConsentInformation.PrivacyOptionsRequirementStatus == PrivacyOptionsRequirementStatus.Required;

        public void Initialize(Action completed)
        {
            ConsentInformation.Update(new ConsentRequestParameters(), error => post(() =>
            {
                if (disposed) return;
                RewardedAdDiagnostics.Trace($"UMP update. failed={error != null}, status={ConsentInformation.ConsentStatus}," +
                    $" canRequest={ConsentInformation.CanRequestAds()}, privacy={PrivacyRequired}");
                if (error != null) InitializeIfEligible(completed);
                else ConsentForm.LoadAndShowConsentFormIfRequired(_ => post(() => InitializeIfEligible(completed)));
            }));
        }

        private void InitializeIfEligible(Action completed)
        {
            if (disposed) return;
            bool eligible = ConsentInformation.CanRequestAds();
            RewardedAdDiagnostics.Trace($"UMP completed. canRequest={eligible}, privacy={PrivacyRequired}");
            if (!eligible || initialized) { completed(); return; }
            MobileAds.Initialize(status => post(() =>
            {
                if (disposed) return;
                initialized = status != null;
                RewardedAdDiagnostics.Trace($"SDK initialized={initialized}");
                completed();
            }));
        }

        public void Load(Action<bool> completed)
        {
            int generation = ++loadGeneration;
            loaded?.Destroy();
            loaded = null;
            presenting?.Destroy();
            presenting = null;
            if (!CanRequest) { completed(false); return; }
            RewardedAdDiagnostics.Trace($"Load requested. generation={generation}");
            RewardedAd.Load(unitId, new AdRequest(), (ad, error) => post(() =>
            {
                if (disposed || generation != loadGeneration || !CanRequest || error != null || ad == null)
                {
                    RewardedAdDiagnostics.Trace($"Load discarded. code={error?.GetCode()}, generation={generation}");
                    ad?.Destroy();
                    completed(false);
                    return;
                }
                loaded = ad;
                bool ready = ad.CanShowAd();
                RewardedAdDiagnostics.Trace($"Load complete. ready={ready}");
                completed(ready);
            }));
        }

        public void Show(Action earned, Action<bool> finished)
        {
            var ad = loaded;
            loaded = null;
            if (!CanRequest || ad == null || !ad.CanShowAd())
            {
                RewardedAdDiagnostics.Trace($"Show rejected by SDK state. adLoaded={ad != null}, eligible={CanRequest}");
                ad?.Destroy();
                finished(false);
                return;
            }

            presenting = ad;
            void End(bool closed)
            {
                RewardedAdDiagnostics.Trace($"SDK presentation ended. closed={closed}, active={presenting == ad}");
                if (presenting != ad) return;
                presenting = null;
                ad.Destroy();
                finished(closed);
            }

            ad.OnAdFullScreenContentClosed += () => post(() => End(true));
            ad.OnAdFullScreenContentFailed += error => post(() =>
            {
                RewardedAdDiagnostics.Trace($"Show failed. code={error.GetCode()}");
                End(false);
            });
            RewardedAdDiagnostics.Trace("Calling SDK Show");
            ad.Show(_ => post(() =>
            {
                RewardedAdDiagnostics.Trace($"SDK reward. active={presenting == ad}");
                if (presenting == ad) earned();
            }));
        }

        public void ShowPrivacyOptions(Action completed)
        {
            loadGeneration++;
            loaded?.Destroy();
            loaded = null;
            ConsentForm.ShowPrivacyOptionsForm(_ => post(() => InitializeIfEligible(completed)));
        }

        public void Dispose()
        {
            disposed = true;
            loaded?.Destroy();
            presenting?.Destroy();
            loaded = null;
            presenting = null;
        }
    }
}

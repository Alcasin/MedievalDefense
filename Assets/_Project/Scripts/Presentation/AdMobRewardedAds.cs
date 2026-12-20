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
                if (error != null) InitializeIfEligible(completed);
                else ConsentForm.LoadAndShowConsentFormIfRequired(_ => post(() => InitializeIfEligible(completed)));
            }));
        }

        private void InitializeIfEligible(Action completed)
        {
            if (disposed) return;
            if (!ConsentInformation.CanRequestAds() || initialized) { completed(); return; }
            MobileAds.Initialize(status => post(() =>
            {
                if (disposed) return;
                initialized = status != null;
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
            RewardedAd.Load(unitId, new AdRequest(), (ad, error) => post(() =>
            {
                if (disposed || generation != loadGeneration || !CanRequest || error != null || ad == null)
                {
                    ad?.Destroy();
                    completed(false);
                    return;
                }
                loaded = ad;
                completed(ad.CanShowAd());
            }));
        }

        public void Show(Action earned, Action<bool> finished)
        {
            var ad = loaded;
            loaded = null;
            if (!CanRequest || ad == null || !ad.CanShowAd())
            {
                ad?.Destroy();
                finished(false);
                return;
            }

            presenting = ad;
            void End(bool closed)
            {
                if (presenting != ad) return;
                presenting = null;
                ad.Destroy();
                finished(closed);
            }

            ad.OnAdFullScreenContentClosed += () => post(() => End(true));
            ad.OnAdFullScreenContentFailed += _ => post(() => End(false));
            ad.Show(_ => post(() => { if (presenting == ad) earned(); }));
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

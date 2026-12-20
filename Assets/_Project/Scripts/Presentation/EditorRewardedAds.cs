#if UNITY_EDITOR
using System;
using System.Collections;
using UnityEngine;

namespace MedievalDefense.Presentation
{
    public enum EditorRewardedScenario
    {
        Unavailable, Earn, CloseWithoutReward, LoadingDelay, LoadFailure, ShowFailure,
        DuplicateCallbacks, LateCallback, ApplicationInterruption, ConsentDenied
    }

    internal sealed class EditorRewardedAds : IRewardedAdProvider
    {
        private readonly RewardedAds host;
        private readonly EditorRewardedScenario scenario;
        private bool disposed;

        internal EditorRewardedAds(RewardedAds host, EditorRewardedScenario scenario = EditorRewardedScenario.Unavailable)
        {
            this.host = host;
            this.scenario = scenario;
        }

        public bool CanRequest => !disposed && scenario != EditorRewardedScenario.Unavailable &&
            scenario != EditorRewardedScenario.ConsentDenied;
        public bool PrivacyRequired => false;
        public void Initialize(Action completed) => completed();

        public void Load(Action<bool> completed) =>
            host.StartCoroutine(After(scenario == EditorRewardedScenario.LoadingDelay ? 3 : 0,
                () => completed(CanRequest && scenario != EditorRewardedScenario.LoadFailure)));

        public void Show(Action earned, Action<bool> finished) =>
            host.StartCoroutine(After(scenario == EditorRewardedScenario.LateCallback ? 2 : 0, () =>
            {
                if (scenario == EditorRewardedScenario.ShowFailure) { finished(false); return; }
                if (scenario != EditorRewardedScenario.CloseWithoutReward &&
                    scenario != EditorRewardedScenario.ApplicationInterruption) earned();
                if (scenario == EditorRewardedScenario.DuplicateCallbacks) earned();
                finished(true);
                if (scenario == EditorRewardedScenario.DuplicateCallbacks) finished(true);
            }));

        private IEnumerator After(float delay, Action action)
        {
            if (delay > 0) yield return new WaitForSecondsRealtime(delay);
            else yield return null;
            if (!disposed) action();
        }

        public void ShowPrivacyOptions(Action completed) => completed();
        public void Dispose() => disposed = true;

        [UnityEditor.MenuItem("Medieval Defense/Rewarded Ads/Simulate Earned Reward")]
        private static void EnableEarn() => Select(EditorRewardedScenario.Earn);

        [UnityEditor.MenuItem("Medieval Defense/Rewarded Ads/Simulate Close Without Reward")]
        private static void EnableClose() => Select(EditorRewardedScenario.CloseWithoutReward);

        [UnityEditor.MenuItem("Medieval Defense/Rewarded Ads/Simulate Unavailable")]
        private static void EnableUnavailable() => Select(EditorRewardedScenario.Unavailable);

        private static void Select(EditorRewardedScenario value)
        {
            if (UnityEngine.Application.isPlaying) RewardedAds.Ensure().SetEditorScenario(value);
        }
    }
}
#endif

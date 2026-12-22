using System;
using System.Collections.Concurrent;
using UnityEngine;

namespace MedievalDefense.Presentation
{
    public enum RewardedAdState { Uninitialized, Loading, Ready, Showing, Unavailable, Failed }

    internal interface IRewardedAdProvider : IDisposable
    {
        bool CanRequest { get; }
        bool PrivacyRequired { get; }
        void Initialize(Action completed);
        void Load(Action<bool> completed);
        void Show(Action earned, Action<bool> finished);
        void ShowPrivacyOptions(Action completed);
    }

    public sealed class RewardedAds : MonoBehaviour
    {
        private static RewardedAds instance;
        private readonly ConcurrentQueue<Action> callbacks = new ConcurrentQueue<Action>();
        private IRewardedAdProvider provider;
        private int failures;
        private float loadAt = float.PositiveInfinity;
        private float readyUntil;
        private bool paused;
        private bool focused = true;
        private bool previousListenerPause;
        private bool privacyOpen;
        private bool consentResolved;
        private int loadVersion;
        private Presentation showing;

        private sealed class Presentation
        {
            public Action<bool> Completed;
            public bool Earned;
            public bool Finished;
            public bool Closed;
            public int FinishFrame;
            public float Expires;
        }

        public RewardedAdState State { get; private set; }
        public bool PrivacyRequired => provider != null && provider.PrivacyRequired;
        public bool CanShowPrivacyOptions => PrivacyRequired && consentResolved && !privacyOpen && showing == null;
        public bool CanShow => State == RewardedAdState.Ready && !privacyOpen && !paused && focused &&
            Time.realtimeSinceStartup < readyUntil && provider != null && provider.CanRequest;

        public static RewardedAds Ensure()
        {
            if (instance != null) return instance;
            instance = new GameObject("Rewarded Ads").AddComponent<RewardedAds>();
            DontDestroyOnLoad(instance.gameObject);
#if UNITY_EDITOR
            instance.Install(new EditorRewardedAds(instance));
#elif UNITY_ANDROID
            var unitId = RewardedAdConfiguration.AndroidUnitId();
            if (!string.IsNullOrWhiteSpace(unitId)) instance.Install(new AdMobRewardedAds(unitId, instance.Post));
#endif
            if (instance.provider == null) instance.State = RewardedAdState.Unavailable;
            return instance;
        }

        private void Install(IRewardedAdProvider value)
        {
            provider = value;
            consentResolved = false;
            State = RewardedAdState.Loading;
            value.Initialize(() =>
            {
                if (provider != value) return;
                consentResolved = true;
                ScheduleLoad(0);
            });
        }

        internal void Post(Action action) => callbacks.Enqueue(action);

        private void ScheduleLoad(float delay)
        {
            State = provider.CanRequest ? RewardedAdState.Loading : RewardedAdState.Unavailable;
            loadAt = provider.CanRequest ? Time.realtimeSinceStartup + delay : float.PositiveInfinity;
        }

        private void Load()
        {
            loadAt = float.PositiveInfinity;
            var source = provider;
            if (!source.CanRequest) { State = RewardedAdState.Unavailable; return; }
            int version = ++loadVersion;
            source.Load(success =>
            {
                if (provider != source || version != loadVersion || privacyOpen) return;
                if (success)
                {
                    failures = 0;
                    readyUntil = Time.realtimeSinceStartup + 55 * 60;
                    State = RewardedAdState.Ready;
                }
                else
                {
                    failures++;
                    State = RewardedAdState.Failed;
                    if (failures < 3) loadAt = Time.realtimeSinceStartup + 10 * failures;
                }
            });
        }

        internal bool TryShow(Action<bool> onCompleted)
        {
            if (!CanShow || onCompleted == null) return false;
            var request = new Presentation { Completed = onCompleted, Expires = Time.realtimeSinceStartup + 600 };
            showing = request;
            State = RewardedAdState.Showing;
            previousListenerPause = AudioListener.pause;
            AudioListener.pause = true;
            provider.Show(
                () => { if (showing == request && !request.Finished) request.Earned = true; },
                closed =>
                {
                    if (showing != request || request.Finished) return;
                    request.Closed = closed;
                    request.Finished = true;
                    request.FinishFrame = Time.frameCount;
                });
            return true;
        }

        internal void CancelReward() { if (showing != null) showing.Completed = null; }

        internal void ShowPrivacyOptions()
        {
            if (!CanShowPrivacyOptions) return;
            loadVersion++;
            privacyOpen = true;
            State = RewardedAdState.Unavailable;
            loadAt = float.PositiveInfinity;
            provider.ShowPrivacyOptions(() =>
            {
                privacyOpen = false;
                failures = 0;
                ScheduleLoad(0);
            });
        }

        private void Update()
        {
            while (callbacks.TryDequeue(out var callback)) callback();
            float now = Time.realtimeSinceStartup;
            if (paused || !focused || privacyOpen || provider == null) return;
            if (showing != null)
            {
                if (showing.Finished && Time.frameCount > showing.FinishFrame) Complete(showing.Closed);
                else if (!showing.Finished && now >= showing.Expires) Complete(false);
                return;
            }
            if (State == RewardedAdState.Ready && now >= readyUntil) ScheduleLoad(0);
            if (now >= loadAt) Load();
        }

        private void Complete(bool closed)
        {
            var request = showing;
            showing = null;
            AudioListener.pause = previousListenerPause;
            ScheduleLoad(closed ? 0 : 10);
            RewardedAdDiagnostics.Trace($"Presentation finalized. closed={closed}, earned={request.Earned}, destinationActive={request.Completed != null}");
            request.Completed?.Invoke(closed && request.Earned);
        }

        private void OnApplicationPause(bool value)
        {
            paused = value;
            RewardedAdDiagnostics.Trace($"Application pause={value}, state={State}");
        }

        private void OnApplicationFocus(bool value)
        {
            focused = value;
            RewardedAdDiagnostics.Trace($"Application focus={value}, state={State}");
        }

        private void OnDestroy()
        {
            if (instance != this) return;
            if (showing != null) AudioListener.pause = previousListenerPause;
            showing = null;
            provider?.Dispose();
            instance = null;
        }

#if UNITY_EDITOR
        public void SetEditorScenario(EditorRewardedScenario scenario)
        {
            if (showing != null) throw new InvalidOperationException("A rewarded ad is already open.");
            provider?.Dispose();
            loadAt = float.PositiveInfinity;
            failures = 0;
            Install(new EditorRewardedAds(this, scenario));
        }
#endif
    }
}

using System;
using System.Collections.Concurrent;
using UnityEngine;

#if UNITY_EDITOR
[assembly: System.Runtime.CompilerServices.InternalsVisibleTo("MedievalDefense.Tests.PlayMode")]
#endif

namespace MedievalDefense.Presentation
{
    public enum RewardedAdState { Uninitialized, Loading, Ready, Showing, Unavailable, Failed }
    internal enum AdAttempt { Success, TemporaryFailure, Ineligible, InvalidConfiguration }

    internal interface IRewardedAdProvider : IDisposable
    {
        bool CanRequest { get; }
        bool CanShow { get; }
        bool PrivacyRequired { get; }
        void UpdateConsent(Action<AdAttempt> completed);
        void Initialize(Action<AdAttempt> completed);
        void Load(Action<AdAttempt> completed);
        void Discard();
        void Show(Action earned, Action<bool> finished);
        void ShowPrivacyOptions(Action<AdAttempt> completed);
    }

    public sealed partial class RewardedAds : MonoBehaviour
    {
        private enum Operation { None, Consent, Privacy, Initialization, Load }
        private static readonly int[] RetrySeconds = { 5, 15, 30, 60, 120 };
        private static RewardedAds instance;
        private readonly ConcurrentQueue<Action> callbacks = new ConcurrentQueue<Action>();
        private IRewardedAdProvider provider;
        private Operation pending;
        private double operationStarted;
#if (UNITY_EDITOR || UNITY_ANDROID) && !MEDIEVAL_DEFENSE_LIVE_ADS
        private string lastFailure;
#endif
        private int requestVersion;
        private int failures;
        private double retryAt;
        private double readyUntil;
        private bool consentResolved;
        private bool initialized;
        private bool invalidConfiguration;
        private bool paused;
        private bool focused = true;
        private bool previousListenerPause;
        private Presentation showing;
        private double nextNetworkCheck;
        private AdConnectivity network;
        private Func<AdConnectivity> readNetwork = AdConnectivity.Read;
        private Func<double> clock = () => Time.realtimeSinceStartupAsDouble;

        private sealed class Presentation
        {
            public Action<bool> Completed;
            public bool Earned;
            public bool Finished;
            public bool Closed;
            public double SettleAt;
            public double Expires;
        }

        public RewardedAdState State { get; private set; }
        public bool PrivacyRequired => RewardedAdConfiguration.RewardedOffersEnabled && provider != null && provider.PrivacyRequired;
        public bool CanShowPrivacyOptions => PrivacyRequired && pending == Operation.None && showing == null && Foreground;
        private bool Foreground => !paused && focused;
        internal bool Offline => network.Offline;
        internal bool Loading => State == RewardedAdState.Loading &&
            (pending == Operation.None || clock() - operationStarted < 90);
        public bool CanShow => RewardedAdConfiguration.RewardedOffersEnabled && State == RewardedAdState.Ready && Foreground && !Offline &&
            clock() < readyUntil && initialized && provider.CanRequest && provider.CanShow;

        public static RewardedAds Ensure()
        {
            if (instance == null)
            {
                instance = new GameObject("Rewarded Ads").AddComponent<RewardedAds>();
                DontDestroyOnLoad(instance.gameObject);
                instance.State = RewardedAdState.Unavailable;
            }
            if (!RewardedAdConfiguration.RewardedOffersEnabled || instance.provider != null) return instance;
#if UNITY_EDITOR
            instance.SetEditorScenario(EditorRewardedScenario.Unavailable);
#elif UNITY_ANDROID
            var unitId = RewardedAdConfiguration.AndroidUnitId();
            if (!string.IsNullOrWhiteSpace(unitId)) instance.Install(new AdMobRewardedAds(unitId, instance.Post));
#endif
            return instance;
        }

        private void Install(IRewardedAdProvider value)
        {
            provider?.Dispose();
            provider = value;
            requestVersion++;
            pending = Operation.None;
            consentResolved = initialized = invalidConfiguration = false;
            failures = 0;
            retryAt = 0;
            State = provider == null ? RewardedAdState.Unavailable : RewardedAdState.Loading;
            RequestRecovery();
        }

        private void Post(Action action) => callbacks.Enqueue(action);

        // Result entry, QA retry and resume share the same in-flight and cooldown gates.
        internal void RequestRecovery()
        {
            nextNetworkCheck = 0;
            if (RewardedAdConfiguration.RewardedOffersEnabled && Foreground && provider != null && showing == null) Reconcile(clock());
        }

        private void Update()
        {
            // Consent UI and all SDK continuations run on Unity's foreground thread.
            if (!RewardedAdConfiguration.RewardedOffersEnabled || !Foreground) return;
            while (callbacks.TryDequeue(out var callback)) callback();
            if (provider == null) return;
            double now = clock();
            if (showing != null)
            {
                if (showing.Finished && (!showing.Closed || showing.Earned || now >= showing.SettleAt))
                    Complete(showing.Closed);
                else if (!showing.Finished && now >= showing.Expires) Complete(false);
                return;
            }
            Reconcile(now);
        }

        private void Reconcile(double now)
        {
            bool check = now >= nextNetworkCheck;
            if (check)
            {
                bool wasOffline = Offline;
                network = readNetwork();
                nextNetworkCheck = now + 1;
                if (wasOffline != Offline) RewardedAdDiagnostics.Trace(Offline ? "Network offline" : "Network restored");
            }
            if (pending != Operation.None || invalidConfiguration) return;
            if (State == RewardedAdState.Ready)
            {
                if (now < readyUntil && (!check || (provider.CanRequest && provider.CanShow))) return;
                RewardedAdDiagnostics.Trace("Cached ad expired or no longer usable");
                provider.Discard();
                State = RewardedAdState.Loading;
            }
            if (Offline || now < retryAt || (State == RewardedAdState.Unavailable && !check)) return;
            if (!consentResolved) Begin(Operation.Consent);
            else if (!provider.CanRequest) State = RewardedAdState.Unavailable;
            else if (!initialized) Begin(Operation.Initialization);
            else Begin(Operation.Load);
        }

        private void Begin(Operation operation)
        {
            pending = operation;
            operationStarted = clock();
            State = RewardedAdState.Loading;
            int version = ++requestVersion;
            RewardedAdDiagnostics.Trace($"Starting {operation}");
            void Done(AdAttempt result)
            {
                if (version != requestVersion || pending != operation) return;
                pending = Operation.None;
                if (operation == Operation.Consent || operation == Operation.Privacy)
                    consentResolved = result == AdAttempt.Success || result == AdAttempt.Ineligible;
                if (result == AdAttempt.Ineligible)
                {
                    State = RewardedAdState.Unavailable;
                    RewardedAdDiagnostics.Trace("UMP does not allow ad requests");
                    return;
                }
                if (result != AdAttempt.Success)
                {
#if (UNITY_EDITOR || UNITY_ANDROID) && !MEDIEVAL_DEFENSE_LIVE_ADS
                    lastFailure = operation.ToString();
#endif
                    failures++;
                    invalidConfiguration = result == AdAttempt.InvalidConfiguration;
                    int delay = RetrySeconds[Math.Min(failures - 1, RetrySeconds.Length - 1)];
                    retryAt = invalidConfiguration ? double.PositiveInfinity : clock() + delay;
                    State = RewardedAdState.Failed;
                    RewardedAdDiagnostics.Trace(invalidConfiguration ? $"{operation}: invalid configuration" :
                        $"{operation} failed. Attempt {failures}, retry in {delay}s");
                    return;
                }
                if (operation == Operation.Initialization) initialized = true;
                if (operation == Operation.Load)
                {
                    failures = 0;
                    readyUntil = clock() + 55 * 60;
                    State = RewardedAdState.Ready;
                    RewardedAdDiagnostics.Trace("Rewarded ad ready");
                }
                retryAt = 0;
            }
            try
            {
                switch (operation)
                {
                    case Operation.Consent: provider.UpdateConsent(Done); break;
                    case Operation.Privacy: provider.ShowPrivacyOptions(Done); break;
                    case Operation.Initialization: provider.Initialize(Done); break;
                    case Operation.Load: provider.Load(Done); break;
                }
            }
            catch (Exception error)
            {
                RewardedAdDiagnostics.Trace($"{operation} threw {error.GetType().Name}");
                Done(AdAttempt.TemporaryFailure);
            }
        }

        internal bool TryShow(Action<bool> onCompleted)
        {
            if (State == RewardedAdState.Ready) RequestRecovery();
            if (!CanShow || onCompleted == null) return false;
            var request = new Presentation { Completed = onCompleted, Expires = clock() + 600 };
            showing = request;
            State = RewardedAdState.Showing;
            previousListenerPause = AudioListener.pause;
            AudioListener.pause = true;
            void Finish(bool closed)
            {
                if (showing != request || request.Finished) return;
                request.Closed = closed;
                request.Finished = true;
                // Allow already queued reward events to follow the close callback.
                request.SettleAt = clock() + .5;
            }
            try
            {
                provider.Show(() =>
                {
                    if (showing == request && (!request.Finished || (request.Closed && clock() <= request.SettleAt)))
                        request.Earned = true;
                }, Finish);
            }
            catch (Exception error)
            {
                RewardedAdDiagnostics.Trace($"Show threw {error.GetType().Name}");
                Finish(false);
            }
            return true;
        }

        internal void CancelReward() { if (showing != null) showing.Completed = null; }

        internal void ShowPrivacyOptions()
        {
            if (!CanShowPrivacyOptions) return;
            provider.Discard();
            Begin(Operation.Privacy);
        }

#if UNITY_ANDROID && !UNITY_EDITOR && !MEDIEVAL_DEFENSE_LIVE_ADS
        internal bool CanResetConsentForQa => Foreground && pending == Operation.None && showing == null &&
            provider is AdMobRewardedAds;

        internal void ResetConsentForQa(bool forceEea)
        {
            if (!CanResetConsentForQa || !(provider is AdMobRewardedAds native)) return;
            provider.Discard();
            State = RewardedAdState.Loading;
            consentResolved = false;
            try
            {
                native.ResetConsentForQa(forceEea);
                invalidConfiguration = false;
                failures = 0;
                retryAt = 0;
                RewardedAdDiagnostics.Trace(forceEea ? "QA consent reset; EEA debug requested" : "QA consent reset; device geography");
                RequestRecovery();
            }
            catch (Exception error)
            {
                invalidConfiguration = true;
                State = RewardedAdState.Failed;
                RewardedAdDiagnostics.Trace($"QA consent reset failed ({error.GetType().Name})");
            }
        }
#endif

        private void Complete(bool closed)
        {
            var request = showing;
            showing = null;
            AudioListener.pause = previousListenerPause;
            provider.Discard();
            State = RewardedAdState.Loading;
            retryAt = clock() + (closed ? 0 : 5);
#if (UNITY_EDITOR || UNITY_ANDROID) && !MEDIEVAL_DEFENSE_LIVE_ADS
            if (!closed) lastFailure = "Presentation";
#endif
            RewardedAdDiagnostics.Trace($"Presentation finalized. closed={closed}, earned={request.Earned}, destinationActive={request.Completed != null}");
            request.Completed?.Invoke(RewardedAdConfiguration.RewardedOffersEnabled && closed && request.Earned);
        }

        private void OnApplicationPause(bool value)
        {
            paused = value;
            nextNetworkCheck = 0;
            RewardedAdDiagnostics.Trace($"Application pause={value}, state={State}");
        }

        private void OnApplicationFocus(bool value)
        {
            focused = value;
            nextNetworkCheck = 0;
            RewardedAdDiagnostics.Trace($"Application focus={value}, state={State}");
        }

        private void OnDestroy()
        {
            if (instance != this) return;
            requestVersion++;
            if (showing != null) AudioListener.pause = previousListenerPause;
            showing = null;
            provider?.Dispose();
            instance = null;
        }

#if UNITY_EDITOR
        public void SetEditorScenario(EditorRewardedScenario scenario) =>
            InstallForTests(new EditorRewardedAds(this, scenario), () => Time.realtimeSinceStartupAsDouble, () => default);

        internal void InstallForTests(IRewardedAdProvider value, Func<double> time, Func<AdConnectivity> connectivity)
        {
            if (showing != null) throw new InvalidOperationException("A rewarded ad is already open.");
            clock = time;
            readNetwork = connectivity;
            Install(value);
        }
#endif
    }
}

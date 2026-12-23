using GoogleMobileAds.Api;
using GoogleMobileAds.Ump.Api;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
#if (UNITY_EDITOR || UNITY_ANDROID) && !MEDIEVAL_DEFENSE_LIVE_ADS
using System;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;
#endif

namespace MedievalDefense.Presentation
{
    internal sealed class RewardedAdDiagnostics : MonoBehaviour, IPointerDownHandler
    {
#if (UNITY_EDITOR || UNITY_ANDROID) && !MEDIEVAL_DEFENSE_LIVE_ADS
        private static readonly Queue<string> history = new Queue<string>();
        private static bool updateAttempted, updateCompleted, loadRequested;
        private static string form = "Not checked";
        private static string umpError = "None";
        private static string sdk = "Not started";
        private static string loadError = "None";
        private static string cause = "None";
        private static string response = "None";
        private static string lastSuccess = "Never";
        private static string UtcTime => DateTime.UtcNow.ToString("HH:mm:ss") + " UTC";

        internal static void Trace(string message)
        {
            if (history.Count == 32) history.Dequeue();
            history.Enqueue(UtcTime + "  " + message);
#if UNITY_ANDROID && !UNITY_EDITOR
            Debug.Log("[RewardedQA] " + message);
#endif
        }

        internal static void ConsentStarted()
        {
            updateAttempted = true;
            updateCompleted = false;
            form = "Waiting for update";
        }

        internal static void ConsentUpdated(FormError error)
        {
            updateCompleted = true;
            form = error == null ? "Checking required form" : "Update failed";
            RecordConsent("UMP update", error);
        }

        internal static void FormEnded(FormError error, bool privacy)
        {
            form = (privacy ? "Privacy options" : "Required form check") +
                (error == null ? " completed" : " failed");
            RecordConsent(form, error);
        }

        private static void RecordConsent(string stage, FormError error)
        {
            if (error != null) umpError = $"{error.ErrorCode} / {SafeMessage(error.Message)}";
            Trace($"{stage}. status={ConsentInformation.ConsentStatus}, canRequest={ConsentInformation.CanRequestAds()}" +
                (error == null ? "" : ", error=" + umpError));
        }

        internal static void Initialized(InitializationStatus status)
        {
            sdk = status == null ? "Failed (no status)" : "Completed";
            Trace($"SDK initialized={status != null}");
        }

        internal static void LoadStarted(int generation)
        {
            loadRequested = true;
            Trace($"Load requested. generation={generation}");
        }

        internal static void LoadEnded(bool ready, RewardedAd ad, LoadAdError error)
        {
            if (ready) lastSuccess = DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss") + " UTC";
            try
            {
                if (!ready)
                {
                    loadError = error == null ? "No usable ad returned" : Describe(error);
                    var underlying = error?.GetCause();
                    cause = underlying == null ? "None supplied" : Describe(underlying);
                }
                // Deliberately omit response IDs, adapter credentials, extras and request data.
                var info = error == null ? ad?.GetResponseInfo() : error.GetResponseInfo();
                response = info == null ? "None supplied" :
                    $"Adapter responses: {info.GetAdapterResponses()?.Count ?? 0}, loaded adapter: " +
                    (info.GetLoadedAdapterResponseInfo() == null ? "No" : "Yes");
            }
            catch (Exception exception)
            {
                response = "SDK details unavailable (" + exception.GetType().Name + ")";
            }
            Trace(ready ? "Load complete. ready=True" : "Load failed. " + loadError);
        }

        private static string Describe(AdError error) =>
            $"{SafeMessage(error.GetDomain())} / {error.GetCode()} / {SafeMessage(error.GetMessage())}";

        internal static string SafeMessage(string message)
        {
            if (string.IsNullOrWhiteSpace(message)) return "No message";
            // Keep diagnostic prose. Suppress payloads, addresses, long IDs and opaque tokens.
            string clean = Regex.Replace(message, @"(?i)\b(?:token|password|consent_string|credentials?|api[_-]?key|authorization|advertising[_-]?id|android_id|device[_-]?id)\b.*", "[redacted]", RegexOptions.Singleline);
            clean = Regex.Replace(clean, @"(?i)\S*(?:https?://|@|ca-app-pub-|[?=]|[a-z0-9+/]{24}|\d{5}|\d+\.\d+\.\d+\.\d+|[0-9a-f]{8}-[0-9a-f]{4})\S*", "[redacted]");
            clean = Regex.Replace(clean, @"\s+", " ").Trim();
            return clean.Length <= 200 ? clean : clean.Substring(0, 200) + "...";
        }

        internal static void AppendTo(StringBuilder text)
        {
            text.AppendLine("\nCONSENT");
            if (!RewardedAdConfiguration.RewardedOffersEnabled)
            {
                text.AppendLine("Advertising consent and SDK requests are disabled.");
                return;
            }
            text.AppendLine($"Update attempted: {updateAttempted}   Completed: {updateCompleted}");
#if UNITY_ANDROID && !UNITY_EDITOR
            text.AppendLine($"Consent status: {ConsentInformation.ConsentStatus}");
            text.AppendLine($"CanRequestAds: {ConsentInformation.CanRequestAds()}");
            text.AppendLine($"Form available: {ConsentInformation.IsConsentFormAvailable()}");
            text.AppendLine($"Privacy options: {ConsentInformation.PrivacyOptionsRequirementStatus}");
#else
            text.AppendLine("Editor simulation • no native UMP");
#endif
            text.AppendLine($"Form: {form}");
            text.AppendLine($"Last UMP error (code / message): {umpError}");
            text.AppendLine("\nSDK AND LOAD DETAILS");
            text.AppendLine($"Initialization callback: {sdk}");
            text.AppendLine($"Load requested: {loadRequested}");
            text.AppendLine("Last successful load: " + lastSuccess);
            text.AppendLine("Last load error (domain / code / message): " + loadError);
            text.AppendLine("Underlying error: " + cause);
            text.AppendLine("ResponseInfo: " + response);
            text.AppendLine("\nRECENT EVENTS");
            foreach (string entry in history) text.AppendLine(entry);
        }
#else
        internal static void Trace(string message) { }
        internal static void ConsentStarted() { }
        internal static void ConsentUpdated(FormError error) { }
        internal static void FormEnded(FormError error, bool privacy) { }
        internal static void Initialized(InitializationStatus status) { }
        internal static void LoadStarted(int generation) { }
        internal static void LoadEnded(bool ready, RewardedAd ad, LoadAdError error) { }
#endif

        public void OnPointerDown(PointerEventData eventData)
        {
            var button = GetComponent<Button>();
            var ads = RewardedAds.Ensure();
            Trace($"Bonus touch. interactable={button.IsInteractable()}, state={ads.State}, ready={ads.CanShow}");
        }
    }

#if (UNITY_EDITOR || UNITY_ANDROID) && !MEDIEVAL_DEFENSE_LIVE_ADS
    public sealed partial class RewardedAds
    {
        internal string ReadinessBlocker
        {
            get
            {
                if (!RewardedAdConfiguration.RewardedOffersEnabled) return "Rewarded ads are disabled in this build";
                if (provider == null) return "Missing ad configuration";
                if (invalidConfiguration) return "Invalid request or configuration • check error below";
                if (!Foreground) return "Waiting for foreground";
                if (showing != null) return "Ad presentation in progress";
                if (Offline) return "Offline • waiting for connectivity";
                if (pending != Operation.None)
                    return $"Waiting for {pending} callback ({Math.Floor(clock() - operationStarted)}s)";
                if (retryAt > clock()) return $"Retry in {Countdown} • {lastFailure} failed";
                if (!consentResolved) return "Waiting for consent update";
                if (!provider.CanRequest) return "UMP does not permit ad requests";
                if (!initialized) return "Waiting for SDK initialization";
                return CanShow ? "Ready to show" : "Waiting for a usable ad";
            }
        }

        private string Countdown => Math.Ceiling(Math.Max(0, retryAt - clock())) + "s";

        internal string DebugReport()
        {
            var text = new StringBuilder();
            text.AppendLine("Rewarded ads • " + ReadinessBlocker);
            text.AppendLine($"State: {State}   SDK initialized: {initialized}");
            text.AppendLine($"Loading: {pending == Operation.Load}   Loaded: {State == RewardedAdState.Ready}");
            text.AppendLine($"CanShowAd: {provider != null && provider.CanShow}");
            text.AppendLine($"Consecutive failures: {failures}");
            string next = invalidConfiguration ? "Stopped: configuration" :
                Offline ? "Waiting for network" : retryAt > clock() ? Countdown : "None scheduled";
            text.AppendLine($"Next retry: {next}");
            text.AppendLine("\nBUILD");
            text.AppendLine($"Version: {UnityEngine.Application.version}   M14-C.8");
#if UNITY_ANDROID && !UNITY_EDITOR
            text.AppendLine("Mode: QA • Bastionbound UMP • Google sample ads");
            if (provider is AdMobRewardedAds native)
                text.AppendLine(native.ForceEeaForQa ? "UMP geography: EEA debug requested" : "UMP geography: device default");
            using var version = new AndroidJavaClass("android.os.Build$VERSION");
            text.AppendLine($"Android: {version.GetStatic<string>("RELEASE")}   API {version.GetStatic<int>("SDK_INT")}");
            text.AppendLine($"Model: {SystemInfo.deviceModel}");
#else
            text.AppendLine("Mode: Editor simulation");
#endif
            if (RewardedAdConfiguration.RewardedOffersEnabled)
                text.AppendLine($"Google Mobile Ads Unity: {MobileAds.GetVersion()}");
            text.AppendLine("\nNETWORK");
            text.AppendLine("Unity: " + UnityEngine.Application.internetReachability);
            text.AppendLine("Android: " + network.Description);
            text.AppendLine($"Focused: {focused}   Paused: {paused}");
            RewardedAdDiagnostics.AppendTo(text);
            return text.ToString();
        }
    }
#endif
}

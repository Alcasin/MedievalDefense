using UnityEngine;

namespace MedievalDefense.Presentation
{
    // Reachability is only a transport hint. The SDK's response determines ad availability.
    internal readonly struct AdConnectivity
    {
        public readonly bool Offline;
        public readonly string Description;

        internal AdConnectivity(bool offline, string description)
        {
            Offline = offline;
            Description = description;
        }

        public static AdConnectivity Read()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                using var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
                using var activity = player.GetStatic<AndroidJavaObject>("currentActivity");
                using var manager = activity.Call<AndroidJavaObject>("getSystemService", "connectivity");
                using var active = manager.Call<AndroidJavaObject>("getActiveNetwork");
                if (active == null) return new AdConnectivity(true, "No active network");
                using var caps = manager.Call<AndroidJavaObject>("getNetworkCapabilities", active);
                if (caps != null)
                {
                    bool internet = caps.Call<bool>("hasCapability", 12); // NET_CAPABILITY_INTERNET
                    bool validated = caps.Call<bool>("hasCapability", 16); // NET_CAPABILITY_VALIDATED
                    string transport = caps.Call<bool>("hasTransport", 4) ? "VPN" :
                        caps.Call<bool>("hasTransport", 1) ? "Wi-Fi" :
                        caps.Call<bool>("hasTransport", 0) ? "Cellular" : "Other";
                    return new AdConnectivity(!internet, $"{transport}, internet={internet}, validated={validated}");
                }
            }
            catch (AndroidJavaException)
            {
                // An unavailable connectivity service leaves Unity's offline hint as the fallback.
            }
#endif
            return new AdConnectivity(UnityEngine.Application.internetReachability == NetworkReachability.NotReachable,
                "Android capabilities unavailable");
        }
    }
}

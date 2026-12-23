using System.IO;
using UnityEngine;

namespace MedievalDefense.Presentation
{
    internal static class LegacyAdAgeCleanup
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void RemoveObsoleteCategory()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                using var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
                using var activity = player.GetStatic<AndroidJavaObject>("currentActivity");
                using var directory = activity.Call<AndroidJavaObject>("getNoBackupFilesDir");
                if (DeleteAndroidCategory(directory.Call<string>("getAbsolutePath")))
                    RewardedAdDiagnostics.Trace("Removed obsolete local age category");
            }
            catch (System.Exception)
            {
                Debug.LogWarning("Could not remove the obsolete local age category. Will retry next launch.");
            }
#else
            const string legacyKey = "bastionbound.adAgeCategory";
            if (PlayerPrefs.HasKey(legacyKey))
            {
                PlayerPrefs.DeleteKey(legacyKey);
                PlayerPrefs.Save();
            }
#endif
        }

        internal static bool DeleteAndroidCategory(string directory)
        {
            string path = Path.Combine(directory, "ad-age-category");
            if (!File.Exists(path)) return false;
            File.Delete(path);
            return true;
        }
    }
}

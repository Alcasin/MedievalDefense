using System;
using System.Collections.Generic;
using UnityEngine;

namespace MedievalDefense.Presentation
{
    public interface ITutorialPreferenceStore
    {
        string Read(string key);
        void Write(string key, string value);
    }

    public sealed class MemoryTutorialPreferenceStore : ITutorialPreferenceStore
    {
        private readonly Dictionary<string, string> values = new Dictionary<string, string>();
        public string Read(string key) => values.TryGetValue(key, out var value) ? value : "";
        public void Write(string key, string value) => values[key] = value;
    }

    [Serializable]
    public sealed class TutorialPreferenceRecord
    {
        public int version = 1;
        public bool mainCompleted;
        public bool skipped;
        public List<string> seenTips = new List<string>();
    }

    public static class TutorialPreferences
    {
        public const string Key = "MedievalDefense.Tutorial.v1";
        private sealed class PlayerPrefsStore : ITutorialPreferenceStore
        {
            public string Read(string key) => PlayerPrefs.GetString(key, "");
            public void Write(string key, string value) { PlayerPrefs.SetString(key, value); PlayerPrefs.Save(); }
        }

        private static readonly ITutorialPreferenceStore playerStore = new PlayerPrefsStore();
        private static ITutorialPreferenceStore testStore;
        private static TutorialPreferenceRecord record;
        private static bool replayRequested;
        public static bool LastSaveSucceeded { get; private set; } = true;
        public static bool MainCompleted => Current.mainCompleted;
        public static bool Skipped => Current.skipped;
        public static bool ReplayRequested => replayRequested;

        private static TutorialPreferenceRecord Current
        {
            get
            {
                if (record != null) return record;
                try
                {
                    var json = (testStore ?? playerStore).Read(Key);
                    record = string.IsNullOrEmpty(json) ? new TutorialPreferenceRecord() :
                        JsonUtility.FromJson<TutorialPreferenceRecord>(json);
                    if (record == null || record.version != 1 || record.seenTips == null)
                        record = new TutorialPreferenceRecord();
                }
                catch { record = new TutorialPreferenceRecord(); }
                return record;
            }
        }

        public static bool HasSeenTip(string id) => Current.seenTips.Contains(id);
        public static void MarkTipSeen(string id)
        {
            if (string.IsNullOrEmpty(id) || Current.seenTips.Contains(id)) return;
            Current.seenTips.Add(id);
            Save();
        }
        public static void CompleteMain() { Current.mainCompleted = true; Current.skipped = false; Save(); }
        public static void SkipAll() { Current.skipped = true; Save(); }
        public static void RequestReplay() => replayRequested = true;
        public static bool ConsumeReplayRequest() { bool requested = replayRequested; replayRequested = false; return requested; }

        private static void Save()
        {
            try { (testStore ?? playerStore).Write(Key, JsonUtility.ToJson(Current)); LastSaveSucceeded = true; }
            catch { LastSaveSucceeded = false; }
        }

        // Test-only isolation; caller retains the memory store to verify reload behavior.
        public static void ConfigureForTests(ITutorialPreferenceStore store)
        { testStore = store; record = null; replayRequested = false; LastSaveSucceeded = true; }
        public static void ReloadForTests() => record = null;
    }
}

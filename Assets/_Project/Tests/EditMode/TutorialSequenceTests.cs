using System;
using MedievalDefense.Presentation;
using NUnit.Framework;

namespace MedievalDefense.Tests.EditMode
{
    public class TutorialSequenceTests
    {
        [Test]
        public void CompletedActionsAheadOfInstructionsDoNotNeedRepeating()
        {
            var sequence = new TutorialSequence();
            Assert.AreEqual("select_archer", sequence.Current.Id);
            sequence.Observe(TutorialSignal.TowerPurchased);
            sequence.Observe(TutorialSignal.FirstWaveStarted);
            sequence.Observe(TutorialSignal.EnemyDefeated);
            sequence.Observe(TutorialSignal.TowerUpgraded);
            Assert.AreEqual("select_archer", sequence.Current.Id);
            sequence.Observe(TutorialSignal.ArcherChosen);
            Assert.AreEqual("select_placed", sequence.Current.Id);
            sequence.Observe(TutorialSignal.TowerManaged);
            Assert.AreEqual("final_guidance", sequence.Current.Id);
            sequence.DismissFinal();
            Assert.IsTrue(sequence.IsFinished);
            sequence.Reset();
            Assert.AreEqual("select_archer", sequence.Current.Id);
        }

        [Test]
        public void PreferencesPersistIndependentlyAndRecoverFromUnsupportedRecords()
        {
            var store = new MemoryTutorialPreferenceStore();
            TutorialPreferences.ConfigureForTests(store);
            try
            {
                TutorialPreferences.MarkTipSeen("enemy:skeleton");
                TutorialPreferences.CompleteMain();
                TutorialPreferences.ReloadForTests();
                Assert.IsTrue(TutorialPreferences.MainCompleted);
                Assert.IsTrue(TutorialPreferences.HasSeenTip("enemy:skeleton"));
                Assert.IsFalse(TutorialPreferences.Skipped);
                store.Write(TutorialPreferences.Key, "{\"version\":99,\"mainCompleted\":true}");
                TutorialPreferences.ReloadForTests();
                Assert.IsFalse(TutorialPreferences.MainCompleted);
                Assert.IsFalse(TutorialPreferences.HasSeenTip("enemy:skeleton"));
                TutorialPreferences.RequestReplay();
                Assert.IsTrue(TutorialPreferences.ConsumeReplayRequest());
                Assert.IsFalse(TutorialPreferences.ConsumeReplayRequest());
            }
            finally { TutorialPreferences.ConfigureForTests(null); }
        }

        [Test]
        public void PreferenceWriteFailureDoesNotBlockTutorialState()
        {
            TutorialPreferences.ConfigureForTests(new ThrowingStore());
            try
            {
                TutorialPreferences.SkipAll();
                Assert.IsTrue(TutorialPreferences.Skipped);
                Assert.IsFalse(TutorialPreferences.LastSaveSucceeded);
            }
            finally { TutorialPreferences.ConfigureForTests(null); }
        }

        private sealed class ThrowingStore : ITutorialPreferenceStore
        {
            public string Read(string key) => "";
            public void Write(string key, string value) => throw new InvalidOperationException("unavailable");
        }
    }
}

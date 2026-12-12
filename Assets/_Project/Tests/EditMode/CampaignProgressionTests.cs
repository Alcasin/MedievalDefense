using System;
using System.IO;
using MedievalDefense.Application;
using MedievalDefense.Infrastructure;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace MedievalDefense.Tests.EditMode
{
    public class CampaignProgressionTests
    {
        private CampaignDefinition campaign;
        private string directory;

        [SetUp]
        public void SetUp()
        {
            campaign = AssetDatabase.LoadAssetAtPath<CampaignDefinition>("Assets/_Project/Data/M7_Campaign/M7_Campaign.asset");
            Assert.IsNotNull(campaign, "Run M7CampaignBuilder.Build first.");
            directory = Path.Combine(Path.GetTempPath(), "MedievalDefense-M7-" + Guid.NewGuid().ToString("N"));
        }

        [TearDown]
        public void TearDown()
        {
            if (directory != null && Directory.Exists(directory) &&
                Path.GetFileName(directory).StartsWith("MedievalDefense-M7-", StringComparison.Ordinal))
                Directory.Delete(directory, true);
        }

        private CampaignProgression Fresh() => new CampaignProgression(campaign);
        private static void Win(CampaignProgression progression, int level, int health = 20, int maximum = 20)
        {
            var id = progression.OrderedLevels[level - 1].LevelId;
            Assert.IsTrue(progression.TryRecordVictory(id, Guid.NewGuid().ToString("N"), health, maximum, out _), id);
        }

        [Test]
        public void ThreeRegionsTwelveOrderedLevelsAndAuthoredTowerRosters()
        {
            var levels = campaign.Validate();
            var expectedTowers = new[] { "archer", "cannon", "bomb", "frost", "tesla", "ballista", "inferno" };
            Assert.AreEqual(3, campaign.Regions.Length); Assert.AreEqual(12, levels.Length);
            var ids = new System.Collections.Generic.HashSet<string>();
            for (int i = 0; i < 12; i++)
            {
                Assert.IsTrue(ids.Add(levels[i].LevelId));
                Assert.AreEqual(i + 1, levels[i].Order);
                Assert.AreEqual(i == 0 ? "" : levels[i - 1].LevelId, levels[i].PrerequisiteLevelId);
                Assert.AreEqual(Math.Min(i + 1, 7), levels[i].AllowedTowers.Length);
                for (int tower = 0; tower < levels[i].AllowedTowers.Length; tower++)
                    Assert.AreEqual(expectedTowers[tower], levels[i].AllowedTowers[tower].TowerId);
                Assert.AreEqual(levels[i].LevelId, levels[i].Battle.LevelId);
                Assert.AreEqual(i < 4 ? new[] { 5, 8, 10, 12 }[i] :
                    i < 8 ? new[] { 12, 14, 15, 16 }[i - 4] :
                    new[] { 16, 18, 18, 20 }[i - 8], levels[i].Battle.Waves.Length);
            }
        }

        [Test]
        public void InvalidOrderingDuplicateAndCircularPrerequisiteAreRejected()
        {
            var clone = UnityEngine.Object.Instantiate(campaign);
            var regions = (RegionDefinition[])campaign.Regions.Clone();
            regions[0] = UnityEngine.Object.Instantiate(regions[0]);
            var levels = (CampaignLevelDefinition[])regions[0].Levels.Clone();
            levels[1] = UnityEngine.Object.Instantiate(levels[1]);
            Set(regions[0], "levels", levels); Set(clone, "regions", regions);
            Set(levels[1], "prerequisiteLevelId", levels[2].LevelId);
            Assert.Throws<ArgumentException>(() => clone.Validate());
            Set(levels[1], "prerequisiteLevelId", levels[0].LevelId);
            Set(levels[1], "levelId", levels[0].LevelId);
            Assert.Throws<ArgumentException>(() => clone.Validate());
            UnityEngine.Object.DestroyImmediate(levels[1]); UnityEngine.Object.DestroyImmediate(regions[0]);
            UnityEngine.Object.DestroyImmediate(clone);
        }

        private static void Set(UnityEngine.Object target, string field, string value)
        { var data = new SerializedObject(target); data.FindProperty(field).stringValue = value; data.ApplyModifiedPropertiesWithoutUndo(); }
        private static void Set<T>(UnityEngine.Object target, string field, T[] values) where T : UnityEngine.Object
        { var data = new SerializedObject(target); var property = data.FindProperty(field); property.arraySize = values.Length;
          for (int i = 0; i < values.Length; i++) property.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
          data.ApplyModifiedPropertiesWithoutUndo(); }

        [Test]
        public void FreshUnlocksOnlyFirstAndVictoryCrossesBothRegionBoundaries()
        {
            var progress = Fresh();
            Assert.IsTrue(progress.IsUnlocked(progress.OrderedLevels[0].LevelId));
            for (int i = 1; i < 12; i++) Assert.IsFalse(progress.IsUnlocked(progress.OrderedLevels[i].LevelId));
            Assert.IsFalse(progress.IsRegionUnlocked("frostlands"));
            Assert.IsFalse(progress.IsRegionUnlocked("ashlands"));
            for (int i = 1; i <= 12; i++)
            {
                Win(progress, i);
                if (i < 12) Assert.IsTrue(progress.IsUnlocked(progress.OrderedLevels[i].LevelId));
                if (i == 4) Assert.IsTrue(progress.IsRegionUnlocked("frostlands"));
                if (i == 8) Assert.IsTrue(progress.IsRegionUnlocked("ashlands"));
            }
            Assert.IsTrue(progress.IsComplete); Assert.AreEqual(36, progress.TotalStars);
        }

        [Test]
        public void StarsRespectBoundaryAndRejectInvalidResults()
        {
            Assert.IsTrue(CampaignStars.TryEvaluate(false, 20, 20, out var defeated)); Assert.AreEqual(0, defeated);
            Assert.IsTrue(CampaignStars.TryEvaluate(true, 9, 20, out var low)); Assert.AreEqual(1, low);
            Assert.IsTrue(CampaignStars.TryEvaluate(true, 10, 20, out var boundary)); Assert.AreEqual(2, boundary);
            Assert.IsTrue(CampaignStars.TryEvaluate(true, 11, 20, out var high)); Assert.AreEqual(2, high);
            Assert.IsTrue(CampaignStars.TryEvaluate(true, 20, 20, out var full)); Assert.AreEqual(3, full);
            Assert.IsFalse(CampaignStars.TryEvaluate(true, 0, 20, out _));
            Assert.IsFalse(CampaignStars.TryEvaluate(true, 21, 20, out _));
            Assert.IsFalse(CampaignStars.TryEvaluate(true, 1, 0, out _));
        }

        [Test]
        public void ReplayKeepsBestAndDuplicateAttemptDoesNotAddEffects()
        {
            var progress = Fresh(); string id = progress.OrderedLevels[0].LevelId;
            Assert.IsFalse(progress.IsUnlocked(progress.OrderedLevels[1].LevelId));
            Assert.IsFalse(progress.TryRecordVictory(progress.OrderedLevels[1].LevelId, "locked", 20, 20, out _));
            Assert.IsTrue(progress.TryRecordVictory(id, "first", 10, 20, out _));
            Assert.IsFalse(progress.TryRecordVictory(id, "first", 20, 20, out _));
            Assert.IsTrue(progress.TryRecordVictory(id, "worse", 8, 20, out _));
            Assert.AreEqual(2, progress.GetRecord(id).bestStars);
            Assert.IsTrue(progress.TryRecordVictory(id, "better", 18, 20, out _));
            Assert.AreEqual(18, progress.GetRecord(id).bestRemainingHealth);
            Assert.AreEqual(2, progress.TotalStars);
            Assert.IsTrue(progress.IsUnlocked(progress.OrderedLevels[1].LevelId));
        }

        [Test]
        public void SaveRoundTripAndIndependentReloadPreserveUnlocks()
        {
            var store = new CampaignSaveStore(directory);
            Assert.AreEqual(CampaignLoadStatus.Fresh, store.Load(campaign, out var progress));
            Win(progress, 1, 18); Win(progress, 2, 20);
            Assert.IsTrue(store.TrySave(progress));
            var second = new CampaignSaveStore(directory);
            Assert.AreEqual(CampaignLoadStatus.Loaded, second.Load(campaign, out var reloaded));
            Assert.AreEqual(5, reloaded.TotalStars);
            Assert.IsTrue(reloaded.IsUnlocked(reloaded.OrderedLevels[2].LevelId));
            Assert.IsTrue(reloaded.TryRecordVictory(reloaded.OrderedLevels[0].LevelId, "replay", 5, 20, out _));
            Assert.AreEqual(5, reloaded.TotalStars);
        }

        [Test]
        public void CorruptPrimaryRecoversBackupAndRetainsItDuringNextSave()
        {
            var store = new CampaignSaveStore(directory); store.Load(campaign, out var progress);
            Win(progress, 1); Assert.IsTrue(store.TrySave(progress));
            Win(progress, 2); Assert.IsTrue(store.TrySave(progress));
            File.WriteAllText(store.SavePath, "{broken");
            var recovered = new CampaignSaveStore(directory);
            Assert.AreEqual(CampaignLoadStatus.RecoveredBackup, recovered.Load(campaign, out var loaded));
            Assert.AreEqual(3, loaded.TotalStars); Assert.IsTrue(recovered.TrySave(loaded));
            Assert.IsTrue(File.Exists(store.SavePath + ".bak"));
            Assert.AreEqual(CampaignLoadStatus.Loaded, new CampaignSaveStore(directory).Load(campaign, out _));
        }

        [Test]
        public void UnsupportedAndUnrecoverableSavesAreNeverOverwritten()
        {
            Directory.CreateDirectory(directory);
            var store = new CampaignSaveStore(directory);
            string newer = "{\"schemaVersion\":99,\"campaignId\":\"" + campaign.CampaignId + "\",\"levels\":[]}";
            File.WriteAllText(store.SavePath, newer);
            Assert.AreEqual(CampaignLoadStatus.UnsupportedVersion, store.Load(campaign, out var progress));
            Assert.IsFalse(store.TrySave(progress)); Assert.AreEqual(newer, File.ReadAllText(store.SavePath));
            File.WriteAllText(store.SavePath, "{bad"); File.WriteAllText(store.SavePath + ".bak", "{bad");
            Assert.AreEqual(CampaignLoadStatus.Unrecoverable, store.Load(campaign, out progress));
            Assert.IsFalse(store.TrySave(progress)); Assert.AreEqual("{bad", File.ReadAllText(store.SavePath));
        }

        [Test]
        public void InvalidRecordsAndBrokenChainAreRejectedWithoutMutation()
        {
            var progress = Fresh(); Win(progress, 1);
            var snapshot = progress.Snapshot(); snapshot.levels[0].bestStars = 9;
            Assert.IsFalse(progress.TryRestore(snapshot, out _)); Assert.AreEqual(3, progress.TotalStars);
            snapshot = progress.Snapshot(); snapshot.levels.Add(snapshot.levels[0]);
            Assert.IsFalse(progress.TryRestore(snapshot, out _));
            snapshot = progress.Snapshot(); snapshot.levels.Clear();
            snapshot.levels.Add(new CampaignLevelRecord { levelId = progress.OrderedLevels[1].LevelId,
                completed = true, bestStars = 3, bestRemainingHealth = 20, bestMaximumHealth = 20 });
            Assert.IsFalse(progress.TryRestore(snapshot, out _)); Assert.AreEqual(3, progress.TotalStars);
        }

        [Test]
        public void UnknownRemovedLevelDoesNotUnlockKnownLevels()
        {
            var progress = Fresh(); Win(progress, 1);
            var snapshot = progress.Snapshot();
            snapshot.levels.Add(new CampaignLevelRecord { levelId = "removed_old_level", completed = true,
                bestStars = 3, bestRemainingHealth = 20, bestMaximumHealth = 20 });
            var loaded = Fresh();
            Assert.IsTrue(loaded.TryRestore(snapshot, out _));
            Assert.AreEqual(3, loaded.TotalStars);
            Assert.IsFalse(loaded.IsUnlocked(loaded.OrderedLevels[2].LevelId));
        }

        [Test]
        public void MissingPrimaryWithValidBackupRecoversAfterInterruptedReplacement()
        {
            var store = new CampaignSaveStore(directory); store.Load(campaign, out var progress);
            Win(progress, 1); Assert.IsTrue(store.TrySave(progress));
            Win(progress, 2); Assert.IsTrue(store.TrySave(progress));
            File.Delete(store.SavePath);
            File.WriteAllText(store.SavePath + ".tmp", "{partial");
            var recovered = new CampaignSaveStore(directory);
            Assert.AreEqual(CampaignLoadStatus.RecoveredBackup, recovered.Load(campaign, out var loaded));
            Assert.AreEqual(3, loaded.TotalStars);
            Assert.IsTrue(recovered.TrySave(loaded));
            Assert.IsTrue(File.Exists(store.SavePath));
        }

        [Test]
        public void SaveFailuresDoNotClaimSuccess()
        {
            Directory.CreateDirectory(directory);
            string blocked = Path.Combine(directory, "blocked"); File.WriteAllText(blocked, "file");
            var store = new CampaignSaveStore(blocked);
            Assert.IsFalse(store.TrySave(Fresh())); Assert.IsNotEmpty(store.LastError);
        }
    }
}

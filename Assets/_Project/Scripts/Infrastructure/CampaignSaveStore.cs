using System;
using System.IO;
using System.Text;
using MedievalDefense.Application;
using UnityEngine;

namespace MedievalDefense.Infrastructure
{
    public enum CampaignLoadStatus { Fresh, Loaded, RecoveredBackup, Unrecoverable, UnsupportedVersion }

    public sealed class CampaignSaveStore
    {
        public const string FileName = "medieval_defense_campaign.json";
        private readonly string primary;
        private readonly string backup;
        private readonly string temporary;
        private bool preserveExisting;
        private bool recoveredBackup;

        public CampaignSaveStore(string directory)
        {
            if (string.IsNullOrWhiteSpace(directory)) throw new ArgumentException("Save directory is required.");
            primary = Path.Combine(directory, FileName);
            backup = primary + ".bak";
            temporary = primary + ".tmp";
        }

        public string SavePath => primary;
        public string LastError { get; private set; }
        public bool CanWrite => !preserveExisting;

        public CampaignLoadStatus Load(CampaignDefinition definition, out CampaignProgression progression)
        {
            progression = new CampaignProgression(definition);
            LastError = null; preserveExisting = false; recoveredBackup = false;
            bool hasPrimary = File.Exists(primary), hasBackup = File.Exists(backup);
            if (!hasPrimary && !hasBackup) return CampaignLoadStatus.Fresh;
            var primaryStatus = Read(primary, definition, out var primaryProgression, out var primaryError);
            if (primaryStatus == ReadStatus.Valid)
            { progression = primaryProgression; return CampaignLoadStatus.Loaded; }
            if (primaryStatus == ReadStatus.Newer)
            {
                preserveExisting = true; LastError = "Save was created by a newer version.";
                return CampaignLoadStatus.UnsupportedVersion;
            }
            var backupStatus = Read(backup, definition, out var backupProgression, out var backupError);
            if (backupStatus == ReadStatus.Valid)
            {
                progression = backupProgression; recoveredBackup = true;
                LastError = "Primary save was unavailable; recovered the backup.";
                return CampaignLoadStatus.RecoveredBackup;
            }
            preserveExisting = true;
            LastError = primaryError ?? backupError ?? "Campaign save could not be read.";
            return primaryStatus == ReadStatus.Newer || backupStatus == ReadStatus.Newer ?
                CampaignLoadStatus.UnsupportedVersion : CampaignLoadStatus.Unrecoverable;
        }

        public bool TrySave(CampaignProgression progression)
        {
            if (progression == null) throw new ArgumentNullException(nameof(progression));
            if (preserveExisting)
            { LastError = "Existing save needs recovery; no file was overwritten."; return false; }
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(primary));
                string json = JsonUtility.ToJson(progression.Snapshot(), true);
                File.WriteAllText(temporary, json, new UTF8Encoding(false));
                // A recovered backup must not be replaced with the corrupt primary.
                if (recoveredBackup && File.Exists(primary)) File.Delete(primary);
                if (File.Exists(primary))
                {
                    try { File.Replace(temporary, primary, backup); }
                    catch (PlatformNotSupportedException) { ReplaceWithBackup(); }
                    catch (NotSupportedException) { ReplaceWithBackup(); }
                    catch (IOException) { ReplaceWithBackup(); }
                }
                else File.Move(temporary, primary);
                recoveredBackup = false; LastError = null; return true;
            }
            catch (Exception error) when (error is IOException || error is UnauthorizedAccessException ||
                error is ArgumentException || error is NotSupportedException)
            {
                LastError = "Campaign save failed: " + error.Message;
                return false;
            }
        }

        private void ReplaceWithBackup()
        {
            // Fallback keeps a complete old copy before the non-atomic delete/move gap.
            File.Copy(primary, backup, true);
            File.Delete(primary);
            try { File.Move(temporary, primary); }
            catch
            {
                if (!File.Exists(primary)) File.Copy(backup, primary);
                throw;
            }
        }

        private enum ReadStatus { Missing, Valid, Invalid, Newer }
        private static ReadStatus Read(string path, CampaignDefinition definition,
            out CampaignProgression progression, out string error)
        {
            progression = null; error = null;
            if (!File.Exists(path)) return ReadStatus.Missing;
            try
            {
                var data = JsonUtility.FromJson<CampaignSaveData>(File.ReadAllText(path, Encoding.UTF8));
                if (data == null) { error = "Empty or invalid JSON save."; return ReadStatus.Invalid; }
                if (data.schemaVersion > 1) { error = "Unsupported newer save schema."; return ReadStatus.Newer; }
                var candidate = new CampaignProgression(definition);
                if (!candidate.TryRestore(data, out error)) return ReadStatus.Invalid;
                progression = candidate; return ReadStatus.Valid;
            }
            catch (Exception exception) when (exception is IOException || exception is UnauthorizedAccessException ||
                exception is ArgumentException || exception is NotSupportedException)
            { error = exception.Message; return ReadStatus.Invalid; }
        }
    }
}

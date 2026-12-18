using UnityEditor;
using UnityEngine;

namespace MedievalDefense.Editor
{
    public sealed class ShortEffectImporter : AssetPostprocessor
    {
        private void OnPreprocessAudio()
        {
            if (!assetPath.StartsWith("Assets/_Project/Audio/Resources/Audio/Sfx/")) return;
            var importer = (AudioImporter)assetImporter;
            var settings = importer.defaultSampleSettings;
            settings.loadType = AudioClipLoadType.DecompressOnLoad;
            settings.compressionFormat = AudioCompressionFormat.PCM;
            settings.sampleRateSetting = AudioSampleRateSetting.PreserveSampleRate;
            settings.preloadAudioData = true;
            importer.defaultSampleSettings = settings;
        }
    }

    public static class M12AudioImporter
    {
        [MenuItem("MedievalDefense/M12/Configure Audio")]
        public static void Configure()
        {
            const string root = "Assets/_Project/Audio/Resources/Audio/Music/";
            foreach (var id in new[] { "menu", "greenlands", "frostlands", "ashlands", "boss" })
            {
                var path = root + id + ".wav";
                AssetDatabase.ImportAsset(path);
                var importer = AssetImporter.GetAtPath(path) as AudioImporter;
                if (importer == null) throw new System.InvalidOperationException("Missing music: " + path);
                importer.forceToMono = true;
                var settings = importer.defaultSampleSettings;
                settings.preloadAudioData = false;
                settings.loadType = AudioClipLoadType.CompressedInMemory;
                settings.compressionFormat = AudioCompressionFormat.Vorbis;
                settings.quality = .45f;
                settings.sampleRateSetting = AudioSampleRateSetting.PreserveSampleRate;
                importer.defaultSampleSettings = settings;
                importer.SaveAndReimport();
            }
            AssetDatabase.SaveAssets();
        }
    }
}

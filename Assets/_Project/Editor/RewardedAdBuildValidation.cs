using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using Mono.Cecil;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace MedievalDefense.Editor
{
    // Check the actual player DLL before stripping and IL2CPP. Editor symbols alone
    // cannot detect extra defines supplied by a build script or profile.
    public sealed class RewardedAdBuildValidation : IPostBuildPlayerScriptDLLs
#if UNITY_ANDROID
        , UnityEditor.Android.IPostGenerateGradleAndroidProject
#endif
    {
        private const string LiveDefine = "MEDIEVAL_DEFENSE_LIVE_ADS";
        private const string SamplePublisher = "ca-app-pub-3940256099942544";
        private const string BastionboundApp = "ca-app-pub-9252333231127265~1460185500";
        private const string SampleUnit = SamplePublisher + "/5224354917";
        private const string UnitResource = "AdMobProductionRewardedUnit";
        private const string Presentation = "MedievalDefense.Presentation";

        public int callbackOrder => 0;

#if UNITY_ANDROID
        public void OnPostGenerateGradleAndroidProject(string projectPath)
        {
            var manifestPath = Path.Combine(projectPath, "src", "main", "AndroidManifest.xml");
            if (!File.Exists(manifestPath))
                manifestPath = Path.Combine(projectPath, "unityLibrary", "src", "main", "AndroidManifest.xml");
            var manifest = XDocument.Load(manifestPath);
            var application = manifest.Root?.Element("application")
                ?? throw new BuildFailedException("Expected an Android manifest application for ad startup configuration.");
            XNamespace android = "http://schemas.android.com/apk/res/android";
            XNamespace tools = "http://schemas.android.com/tools";
            const string provider = "com.google.android.gms.ads.MobileAdsInitProvider";
            const string measurement = "com.google.android.gms.ads.DELAY_APP_MEASUREMENT_INIT";
            // Remove the SDK's eager provider while retaining app ID metadata and ad activities.
            application.Elements("provider").Where(element => (string)element.Attribute(android + "name") == provider).Remove();
            application.Elements("meta-data").Where(element => (string)element.Attribute(android + "name") == measurement).Remove();
            application.Add(new XElement("provider",
                new XAttribute(android + "name", provider),
                new XAttribute(tools + "node", "remove")));
            application.Add(new XElement("meta-data",
                new XAttribute(android + "name", measurement),
                new XAttribute(android + "value", "true")));
            manifest.Save(manifestPath);
        }
#endif

        public void OnPostBuildPlayerScriptDLLs(BuildReport report)
        {
            if (report.summary.platform != BuildTarget.Android) return;
            bool live = PlayerSettings.GetScriptingDefineSymbols(NamedBuildTarget.Android)
                .Split(';').Contains(LiveDefine);
            var path = report.GetFiles().Select(file => file.path)
                .FirstOrDefault(file => Path.GetFileName(file) == Presentation + ".dll");
            if (path == null) throw new BuildFailedException("Missing Android presentation assembly.");
            if (live) throw new BuildFailedException("Live rewarded ads are disabled pending regional and unknown-age eligibility review.");
            ValidatePlayer(path, live);
            ValidateSettings(live, report.summary.options.HasFlag(BuildOptions.Development));
            Debug.Log(live ? "Validated production rewarded ads. QA panel excluded." :
                "Validated Google sample rewarded ads and QA panel.");
        }

        public static void ValidatePlayer(string assemblyPath, bool live)
        {
            using var module = ModuleDefinition.ReadModule(assemblyPath);
            bool hasPanel = module.GetType(Presentation + ".RewardedAdDebugPanel") != null;
            if (hasPanel == live)
                throw new BuildFailedException("AD DEBUG panel inclusion conflicts with Android ad mode.");
            if (live && module.GetTypeReferences().Any(type => type.FullName == "GoogleMobileAds.Ump.Api.ConsentDebugSettings"))
                throw new BuildFailedException("Production player scripts reference UMP debug settings.");

            var configuration = module.GetType(Presentation + ".RewardedAdConfiguration");
            var selector = configuration?.Methods.SingleOrDefault(method => method.Name == "AndroidUnitId");
            if (selector == null || !selector.HasBody)
                throw new BuildFailedException("Missing Android rewarded unit selection.");
            var literals = selector.Body.Instructions.Select(instruction => instruction.Operand).OfType<string>();
            if (!literals.SequenceEqual(new[] { live ? UnitResource : SampleUnit }))
                throw new BuildFailedException("Compiled rewarded unit selection conflicts with Android ad mode.");
        }

        public static void ValidateSettings(bool live, bool development)
        {
            // This is the same Resources asset the Google manifest processor reads.
            var settings = Resources.Load<ScriptableObject>("GoogleMobileAdsSettings");
            if (settings == null) throw new BuildFailedException("Google Mobile Ads Settings are missing.");
            using var serialized = new SerializedObject(settings);
            var app = serialized.FindProperty("adMobAndroidAppId").stringValue.Trim();
            bool hasConsentOverrides = serialized.FindProperty("debugGeography").intValue != 0 ||
                serialized.FindProperty("testDeviceHashedIds").arraySize > 0;
            var productionUnit = Resources.Load<TextAsset>(UnitResource);
            if (!live && productionUnit != null)
                throw new BuildFailedException("Remove the production rewarded unit resource from QA builds.");
            ValidateIds(live, development, app, live ? productionUnit?.text.Trim() : SampleUnit, hasConsentOverrides);
        }

        public static void ValidateIds(bool live, bool development, string app, string unit, bool hasConsentOverrides)
        {
            if (!live)
            {
                if (app != BastionboundApp || unit != SampleUnit || hasConsentOverrides)
                    throw new BuildFailedException("QA requires the Bastionbound app ID, Google's sample rewarded unit and no global UMP override.");
                return;
            }

            if (development || hasConsentOverrides)
                throw new BuildFailedException("Production ads require a non-development build without UMP debug overrides.");
            var publisher = Regex.Match(app ?? "", @"\A(ca-app-pub-[0-9]{16})~[0-9]{10}\z").Groups[1].Value;
            if (publisher.Length == 0 || publisher == SamplePublisher ||
                !Regex.IsMatch(unit ?? "", @"\Aca-app-pub-[0-9]{16}/[0-9]{10}\z") ||
                !unit.StartsWith(publisher + "/", StringComparison.Ordinal))
                throw new BuildFailedException("Production requires non-sample AdMob app and rewarded unit IDs from the same publisher.");
        }
    }
}

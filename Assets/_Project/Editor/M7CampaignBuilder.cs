using System;
using System.IO;
using MedievalDefense.Application;
using MedievalDefense.Presentation;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace MedievalDefense.Editor
{
    public static class M7CampaignBuilder
    {
        private const string Data = "Assets/_Project/Data/M7_Campaign";
        private const string SelectionScene = "Assets/_Project/Scenes/M7_CampaignSelection.unity";
        private const string BattleScene = "Assets/_Project/Scenes/M7_CampaignBattle.unity";
        private const string SourceBattle = "Assets/_Project/Scenes/M6_TowerUpgrades.unity";
        private static readonly string[] Regions = { "greenlands", "frostlands", "ashlands" };
        private static readonly string[] Names = { "Greenlands", "Frostlands", "Ashlands" };
        private static readonly string[] Towers = { "archer", "cannon", "bomb", "frost", "tesla", "ballista", "inferno" };

        public static void Build()
        {
            EnsureFolder(Data); EnsureFolder(Data + "/Levels"); EnsureFolder(Data + "/Waves");
            var towerAssets = new TowerDefinition[Towers.Length];
            towerAssets[0] = Load<TowerDefinition>("Assets/_Project/Data/Archer.asset");
            towerAssets[1] = Load<TowerDefinition>("Assets/_Project/Data/Cannon.asset");
            for (int i = 2; i < Towers.Length; i++)
                towerAssets[i] = Load<TowerDefinition>("Assets/_Project/Data/M4_Towers/" +
                    char.ToUpperInvariant(Towers[i][0]) + Towers[i].Substring(1) + ".asset");
            var goblin = Load<EnemyDefinition>("Assets/_Project/Data/Goblin.asset");
            var all = new CampaignLevelDefinition[12];
            for (int index = 0; index < 12; index++)
            {
                int region = index / 4, local = index % 4;
                string id = Regions[region] + "_" + (local + 1).ToString("00");
                if (index < 8 && AssetDatabase.LoadAssetAtPath<MapDefinition>(Data + "/Maps/" + id + "_map.asset") != null)
                {
                    all[index] = Load<CampaignLevelDefinition>(Data + "/Levels/" + id + ".asset");
                    continue;
                }
                var waves = new WaveDefinition[2];
                for (int w = 0; w < 2; w++)
                {
                    var wave = GetOrCreate<WaveDefinition>(Data + "/Waves/" + id + "_wave_" + (w + 1) + ".asset");
                    var serialized = new SerializedObject(wave);
                    serialized.FindProperty("waveId").stringValue = id + "_wave_" + (w + 1);
                    serialized.FindProperty("completionReward").intValue = 150;
                    var groups = serialized.FindProperty("groups"); groups.arraySize = 1;
                    var group = groups.GetArrayElementAtIndex(0);
                    group.FindPropertyRelative("enemy").objectReferenceValue = goblin;
                    group.FindPropertyRelative("count").intValue = (w == 0 ? 12 : 14) + region * 2;
                    group.FindPropertyRelative("interval").floatValue = w == 0 ? .8f : .7f;
                    group.FindPropertyRelative("initialDelay").floatValue = 0;
                    group.FindPropertyRelative("routeId").stringValue = w == 0 ? "route_a" : "route_b";
                    serialized.ApplyModifiedPropertiesWithoutUndo(); waves[w] = wave;
                }
                var battle = GetOrCreate<LevelDefinition>(Data + "/Levels/" + id + "_battle.asset");
                var data = new SerializedObject(battle);
                Set(data, "levelId", id); Set(data, "displayName", Names[region] + " " + (local + 1));
                Set(data, "startingGold", 1000 + region * 200); Set(data, "startingCastleHealth", 20);
                Set(data, "routeAId", "route_a"); Set(data, "routeBId", "route_b");
                SetArray(data, "waves", waves);
                var allowed = new TowerDefinition[Math.Min(index + 1, towerAssets.Length)];
                Array.Copy(towerAssets, allowed, allowed.Length);
                SetArray(data, "availableTowers", allowed);
                var upgradeAssets = new System.Collections.Generic.List<TowerUpgradeDefinition>();
                foreach (var tower in allowed)
                    foreach (var path in AssetDatabase.FindAssets("t:TowerUpgradeDefinition", new[] { "Assets/_Project/Data/M6_Upgrades" }))
                    {
                        var upgrade = AssetDatabase.LoadAssetAtPath<TowerUpgradeDefinition>(AssetDatabase.GUIDToAssetPath(path));
                        if (upgrade != null && upgrade.TowerId == tower.TowerId && !upgradeAssets.Contains(upgrade))
                            upgradeAssets.Add(upgrade);
                    }
                SetArray(data, "availableUpgrades", upgradeAssets.ToArray());
                data.ApplyModifiedPropertiesWithoutUndo();
                var entry = GetOrCreate<CampaignLevelDefinition>(Data + "/Levels/" + id + ".asset");
                var entryData = new SerializedObject(entry);
                Set(entryData, "levelId", id); Set(entryData, "displayName", Names[region] + " " + (local + 1));
                Set(entryData, "order", index + 1);
                Set(entryData, "prerequisiteLevelId", index == 0 ? "" : all[index - 1].LevelId);
                entryData.FindProperty("battle").objectReferenceValue = battle;
                entryData.ApplyModifiedPropertiesWithoutUndo(); all[index] = entry;
            }
            var regions = new RegionDefinition[3];
            for (int region = 0; region < 3; region++)
            {
                var asset = GetOrCreate<RegionDefinition>(Data + "/" + Regions[region] + ".asset");
                var serialized = new SerializedObject(asset);
                Set(serialized, "regionId", Regions[region]); Set(serialized, "displayName", Names[region]);
                Set(serialized, "order", region + 1);
                var levels = new CampaignLevelDefinition[4]; Array.Copy(all, region * 4, levels, 0, 4);
                SetArray(serialized, "levels", levels); serialized.ApplyModifiedPropertiesWithoutUndo(); regions[region] = asset;
            }
            var campaign = GetOrCreate<CampaignDefinition>(Data + "/M7_Campaign.asset");
            var campaignData = new SerializedObject(campaign);
            Set(campaignData, "campaignId", "medieval_defense_campaign_v1");
            SetArray(campaignData, "regions", regions); campaignData.ApplyModifiedPropertiesWithoutUndo();
            campaign.Validate();
            AssetDatabase.SaveAssets();
            BuildSelection(campaign);
            BuildBattle(campaign);
            EnsureCampaignReference(SelectionScene);
            EnsureCampaignReference(BattleScene);
            RegisterScenes();
            AssetDatabase.SaveAssets(); AssetDatabase.Refresh();
            Debug.Log("M7 campaign assets and scenes generated.");
        }

        private static void BuildSelection(CampaignDefinition campaign)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var camera = new GameObject("Main Camera", typeof(Camera));
            camera.tag = "MainCamera"; camera.GetComponent<Camera>().clearFlags = CameraClearFlags.SolidColor;
            camera.GetComponent<Camera>().backgroundColor = new Color(.07f, .11f, .13f);
            var canvas = new GameObject("Campaign Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvasComponent = canvas.GetComponent<Canvas>(); canvasComponent.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvas.GetComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080, 1920); scaler.matchWidthOrHeight = .5f;
            var safe = new GameObject("Safe Area", typeof(RectTransform), typeof(SafeAreaFitter));
            safe.transform.SetParent(canvas.transform, false);
            var safeRect = safe.GetComponent<RectTransform>(); safeRect.anchorMin = Vector2.zero; safeRect.anchorMax = Vector2.one;
            safeRect.offsetMin = safeRect.offsetMax = Vector2.zero;
            new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var controller = new GameObject("Campaign Selection Controller").AddComponent<CampaignSelectionController>();
            var data = new SerializedObject(controller); data.FindProperty("campaign").objectReferenceValue = campaign;
            var heading = Label(safe.transform, "Campaign Title", font, 46, 0, -25, 1080, 80);
            heading.text = "MEDIEVAL DEFENSE  /  CAMPAIGN";
            var stars = Label(safe.transform, "Total Stars", font, 34, 0, -105, 1080, 65);
            var status = Label(safe.transform, "Campaign Status", font, 23, 0, -174, 1080, 65);
            data.FindProperty("starsLabel").objectReferenceValue = stars;
            data.FindProperty("statusLabel").objectReferenceValue = status;
            var buttons = new Button[12]; var labels = new Text[12];
            for (int region = 0; region < 3; region++)
            {
                int top = -265 - region * 500;
                var title = Label(safe.transform, Names[region] + " Title", font, 34, 0, top, 1000, 60);
                title.text = Names[region].ToUpperInvariant();
                for (int local = 0; local < 4; local++)
                {
                    int index = region * 4 + local;
                    buttons[index] = MakeButton(safe.transform, "Level " + (index + 1).ToString("00"), font,
                        0, top - 62 - local * 96, 900, 82, out labels[index]);
                }
            }
            SetArray(data, "levelButtons", buttons); SetArray(data, "levelLabels", labels);
            data.ApplyModifiedPropertiesWithoutUndo();
            if (!EditorSceneManager.SaveScene(scene, SelectionScene)) throw new InvalidOperationException("Campaign selection scene save failed.");
        }

        private static void BuildBattle(CampaignDefinition campaign)
        {
            var source = EditorSceneManager.OpenScene(SourceBattle, OpenSceneMode.Single);
            if (!EditorSceneManager.SaveScene(source, BattleScene, true)) throw new InvalidOperationException("Could not copy M6 battle scene.");
            var scene = EditorSceneManager.OpenScene(BattleScene, OpenSceneMode.Single);
            var gameplay = UnityEngine.Object.FindFirstObjectByType<M3GameController>();
            var canvas = UnityEngine.Object.FindFirstObjectByType<Canvas>();
            var safe = canvas.transform.Find("Safe Area");
            var result = safe.Find("Result Panel");
            var bootstrap = new GameObject("Campaign Battle Controller").AddComponent<CampaignBattleController>();
            var data = new SerializedObject(bootstrap);
            data.FindProperty("campaign").objectReferenceValue = campaign;
            data.FindProperty("gameplay").objectReferenceValue = gameplay;
            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var header = safe.Find("M3 Gameplay HUD");
            var title = header.GetChild(0).GetComponent<Text>();
            var titleRect = title.GetComponent<RectTransform>();
            titleRect.anchorMin = new Vector2(.19f, 1); titleRect.anchorMax = new Vector2(.81f, 1);
            titleRect.sizeDelta = new Vector2(0, 42); title.fontSize = 25;
            data.FindProperty("campaignTitle").objectReferenceValue = title;
            var returnTop = MakeButton(header, "Return to Campaign", font, -405, -8, 210, 54, out var returnTopLabel);
            returnTopLabel.text = "CAMPAIGN";
            UnityEventTools.AddPersistentListener(returnTop.onClick, bootstrap.ReturnToCampaign);
            data.FindProperty("returnButton").objectReferenceValue = returnTop;
            var resultRect = result.GetComponent<RectTransform>(); resultRect.sizeDelta = new Vector2(920, 690);
            var campaignResult = Label(result, "Campaign Result", font, 27, 0, -430, 850, 110);
            data.FindProperty("campaignResult").objectReferenceValue = campaignResult;
            var retry = result.Find("RETRY").GetComponent<Button>();
            UnityEventTools.RemovePersistentListener(retry.onClick, 0);
            UnityEventTools.AddPersistentListener(retry.onClick, bootstrap.Retry);
            var retryRect = retry.GetComponent<RectTransform>(); retryRect.sizeDelta = new Vector2(250, 85);
            retryRect.anchoredPosition = new Vector2(-290, 22);
            var returnResult = MakeButton(result, "RETURN", font, 0, 0, 250, 85, out _);
            BottomCenter(returnResult.GetComponent<RectTransform>(), 0);
            UnityEventTools.AddPersistentListener(returnResult.onClick, bootstrap.ReturnToCampaign);
            var next = MakeButton(result, "NEXT LEVEL", font, 0, 0, 250, 85, out _);
            BottomCenter(next.GetComponent<RectTransform>(), 290);
            UnityEventTools.AddPersistentListener(next.onClick, bootstrap.NextLevel);
            data.FindProperty("nextButton").objectReferenceValue = next;
            data.ApplyModifiedPropertiesWithoutUndo();
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene, BattleScene)) throw new InvalidOperationException("Campaign battle scene save failed.");
        }

        private static Text Label(Transform parent, string name, Font font, int size, float x, float y, float width, float height)
        {
            var obj = new GameObject(name, typeof(RectTransform), typeof(Text)); obj.transform.SetParent(parent, false);
            var rect = obj.GetComponent<RectTransform>(); rect.anchorMin = rect.anchorMax = new Vector2(.5f, 1);
            rect.pivot = new Vector2(.5f, 1); rect.sizeDelta = new Vector2(width, height);
            rect.anchoredPosition = new Vector2(x, y);
            var text = obj.GetComponent<Text>(); text.font = font; text.fontSize = size;
            text.alignment = TextAnchor.MiddleCenter; text.color = new Color(.95f, .92f, .78f);
            text.raycastTarget = false; return text;
        }

        private static Button MakeButton(Transform parent, string name, Font font, float x, float y,
            float width, float height, out Text label)
        {
            var obj = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            obj.transform.SetParent(parent, false);
            var rect = obj.GetComponent<RectTransform>(); rect.anchorMin = rect.anchorMax = new Vector2(.5f, 1);
            rect.pivot = new Vector2(.5f, 1); rect.sizeDelta = new Vector2(width, height);
            rect.anchoredPosition = new Vector2(x, y);
            obj.GetComponent<Image>().color = new Color(.27f, .38f, .43f);
            label = Label(obj.transform, "Label", font, 25, 0, 0, width, height);
            label.text = name;
            return obj.GetComponent<Button>();
        }

        private static void BottomCenter(RectTransform rect, float x)
        {
            rect.anchorMin = rect.anchorMax = new Vector2(.5f, 0);
            rect.pivot = new Vector2(.5f, 0);
            rect.anchoredPosition = new Vector2(x, 22);
        }

        private static void RegisterScenes()
        {
            var scenes = new System.Collections.Generic.List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            foreach (var path in new[] { SelectionScene, BattleScene })
                if (!scenes.Exists(scene => scene.path == path)) scenes.Add(new EditorBuildSettingsScene(path, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }

        private static void EnsureCampaignReference(string scenePath)
        {
            string yaml = File.ReadAllText(scenePath);
            string reference = "campaign: {fileID: 11400000, guid: " +
                AssetDatabase.AssetPathToGUID(Data + "/M7_Campaign.asset") + ", type: 2}";
            if (yaml.Contains("campaign: {fileID: 0}"))
                File.WriteAllText(scenePath, yaml.Replace("campaign: {fileID: 0}", reference));
            else if (!yaml.Contains(reference)) throw new InvalidOperationException("Campaign scene reference is missing: " + scenePath);
            AssetDatabase.ImportAsset(scenePath, ImportAssetOptions.ForceUpdate);
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            int index = path.LastIndexOf('/'); EnsureFolder(path.Substring(0, index));
            AssetDatabase.CreateFolder(path.Substring(0, index), path.Substring(index + 1));
        }
        private static T Load<T>(string path) where T : UnityEngine.Object =>
            AssetDatabase.LoadAssetAtPath<T>(path) ?? throw new InvalidOperationException("Missing asset: " + path);
        private static T GetOrCreate<T>(string path) where T : ScriptableObject
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null) return asset;
            asset = ScriptableObject.CreateInstance<T>(); AssetDatabase.CreateAsset(asset, path); return asset;
        }
        private static void Set(SerializedObject data, string field, string value) => data.FindProperty(field).stringValue = value;
        private static void Set(SerializedObject data, string field, int value) => data.FindProperty(field).intValue = value;
        private static void SetArray<T>(SerializedObject data, string field, T[] assets) where T : UnityEngine.Object
        {
            var property = data.FindProperty(field); property.arraySize = assets.Length;
            for (int i = 0; i < assets.Length; i++) property.GetArrayElementAtIndex(i).objectReferenceValue = assets[i];
        }
    }
}

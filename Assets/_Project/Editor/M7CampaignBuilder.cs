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
        private const string MenuArt = "Assets/_Project/Art/Campaign/Resources/CampaignMenu/";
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
                if (AssetDatabase.LoadAssetAtPath<MapDefinition>(Data + "/Maps/" + id + "_map.asset") != null)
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

        [MenuItem("Medieval Defense/Rebuild Campaign Selection Artwork")]
        public static void RebuildSelectionArtwork()
        {
            ImportMenuArt();
            var campaign = Load<CampaignDefinition>(Data + "/M7_Campaign.asset");
            BuildSelection(campaign);
            EnsureCampaignReference(SelectionScene);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
        }

        private static void ImportMenuArt()
        {
            foreach (string name in new[] { "Background", "Greenlands", "Frostlands", "Ashlands" })
            {
                string path = MenuArt + name + ".png";
                AssetDatabase.ImportAsset(path);
                var importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (importer == null) continue;
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.alphaSource = TextureImporterAlphaSource.None;
                importer.mipmapEnabled = false;
                importer.maxTextureSize = 2048;
                importer.textureCompression = TextureImporterCompression.Compressed;
                importer.SaveAndReimport();
            }
        }

        private static void BuildSelection(CampaignDefinition campaign)
        {
            ImportMenuArt();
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
            var background = new GameObject("Campaign Background", typeof(RectTransform), typeof(Image));
            background.transform.SetParent(safe.transform, false);
            var bgRect = background.GetComponent<RectTransform>(); bgRect.anchorMin = Vector2.zero; bgRect.anchorMax = Vector2.one;
            bgRect.offsetMin = bgRect.offsetMax = Vector2.zero;
            var bgImage = background.GetComponent<Image>(); bgImage.sprite = CampaignMenuArtCatalog.Background;
            bgImage.color = bgImage.sprite == null ? new Color(.13f, .16f, .18f) : Color.white;
            bgImage.raycastTarget = false;
            new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var controller = new GameObject("Campaign Selection Controller").AddComponent<CampaignSelectionController>();
            var data = new SerializedObject(controller); data.FindProperty("campaign").objectReferenceValue = campaign;
            var heading = Label(safe.transform, "Campaign Title", font, 51, 0, -24, 1000, 72);
            heading.text = "MEDIEVAL DEFENSE"; heading.fontStyle = FontStyle.Bold;
            heading.color = new Color(.95f, .79f, .46f);
            heading.gameObject.AddComponent<Shadow>().effectColor = new Color(.05f, .04f, .03f, .9f);
            var stars = Label(safe.transform, "Total Stars", font, 32, 0, -99, 1000, 54);
            stars.color = new Color(.98f, .87f, .62f);
            var status = Label(safe.transform, "Campaign Status", font, 22, 0, -157, 1000, 45);
            data.FindProperty("starsLabel").objectReferenceValue = stars;
            data.FindProperty("statusLabel").objectReferenceValue = status;
            var buttons = new Button[12]; var labels = new Text[12];
            for (int region = 0; region < 3; region++)
            {
                int top = -227 - region * 480;
                var card = new GameObject(Names[region] + " Card", typeof(RectTransform), typeof(Image));
                card.transform.SetParent(safe.transform, false);
                var cardRect = card.GetComponent<RectTransform>(); cardRect.anchorMin = cardRect.anchorMax = new Vector2(.5f, 1);
                cardRect.pivot = new Vector2(.5f, 1); cardRect.sizeDelta = new Vector2(1000, 462);
                cardRect.anchoredPosition = new Vector2(0, top);
                var cardImage = card.GetComponent<Image>(); cardImage.color = new Color(.17f, .19f, .20f);
                cardImage.raycastTarget = false;
                var art = new GameObject("Region Artwork", typeof(RectTransform), typeof(RawImage));
                art.transform.SetParent(card.transform, false);
                var artRect = art.GetComponent<RectTransform>(); artRect.anchorMin = Vector2.zero; artRect.anchorMax = Vector2.one;
                artRect.offsetMin = artRect.offsetMax = Vector2.zero;
                var artImage = art.GetComponent<RawImage>();
                var sprite = CampaignMenuArtCatalog.Region(Regions[region]);
                artImage.texture = sprite == null ? null : sprite.texture;
                artImage.uvRect = new Rect(0, .30f, 1, .70f);
                artImage.color = sprite == null ? new Color(.30f, .31f, .29f) : Color.white;
                artImage.raycastTarget = false;
                var titlePlate = new GameObject("Title Backplate", typeof(RectTransform), typeof(Image));
                titlePlate.transform.SetParent(card.transform, false);
                var titlePlateRect = titlePlate.GetComponent<RectTransform>();
                titlePlateRect.anchorMin = new Vector2(0, 1); titlePlateRect.anchorMax = Vector2.one;
                titlePlateRect.pivot = new Vector2(.5f, 1); titlePlateRect.sizeDelta = new Vector2(0, 63);
                titlePlateRect.anchoredPosition = Vector2.zero;
                var titlePlateImage = titlePlate.GetComponent<Image>();
                titlePlateImage.color = new Color(.07f, .09f, .11f, .62f);
                titlePlateImage.raycastTarget = false;
                var shade = new GameObject("Button Backplate", typeof(RectTransform), typeof(Image));
                shade.transform.SetParent(card.transform, false);
                var shadeRect = shade.GetComponent<RectTransform>(); shadeRect.anchorMin = new Vector2(0, 0);
                shadeRect.anchorMax = new Vector2(1, 0); shadeRect.pivot = new Vector2(.5f, 0);
                shadeRect.sizeDelta = new Vector2(0, 230); shadeRect.anchoredPosition = Vector2.zero;
                shade.GetComponent<Image>().color = new Color(.10f, .12f, .14f, .84f);
                shade.GetComponent<Image>().raycastTarget = false;
                var title = Label(safe.transform, Names[region] + " Title", font, 35, 0, top - 12, 940, 56);
                title.text = Names[region].ToUpperInvariant();
                title.fontStyle = FontStyle.Bold;
                title.gameObject.AddComponent<Shadow>().effectColor = new Color(0, 0, 0, .9f);
                for (int local = 0; local < 4; local++)
                {
                    int index = region * 4 + local;
                    buttons[index] = MakeButton(safe.transform, "Level " + (index + 1).ToString("00"), font,
                        local % 2 == 0 ? -234 : 234, top - 250 - local / 2 * 103,
                        440, 90, out labels[index]);
                    labels[index].fontSize = 27;
                    labels[index].alignment = TextAnchor.MiddleLeft;
                    var labelRect = labels[index].rectTransform; labelRect.sizeDelta = new Vector2(330, 90);
                    labelRect.anchoredPosition = new Vector2(-45, 0);
                    var border = buttons[index].gameObject.AddComponent<Outline>();
                    border.effectDistance = new Vector2(2, -2);
                    border.effectColor = new Color(.56f, .44f, .25f);
                    var starIcons = Label(buttons[index].transform, "Stars", font, 25, 157, -43, 110, 42);
                    starIcons.color = new Color(.95f, .78f, .38f);
                    var lockRoot = new GameObject("Lock Icon", typeof(RectTransform));
                    lockRoot.transform.SetParent(buttons[index].transform, false);
                    var lockRect = lockRoot.GetComponent<RectTransform>(); lockRect.anchorMin = lockRect.anchorMax = new Vector2(1, .5f);
                    lockRect.pivot = new Vector2(.5f, .5f); lockRect.sizeDelta = new Vector2(40, 46);
                    lockRect.anchoredPosition = new Vector2(-35, 0);
                    LockPart(lockRoot.transform, "Shackle Left", -11, 11, 5, 18);
                    LockPart(lockRoot.transform, "Shackle Right", 11, 11, 5, 18);
                    LockPart(lockRoot.transform, "Shackle Top", 0, 19, 27, 5);
                    LockPart(lockRoot.transform, "Lock Body", 0, -6, 34, 26);
                }
            }
            SetArray(data, "levelButtons", buttons); SetArray(data, "levelLabels", labels);
            data.ApplyModifiedPropertiesWithoutUndo();
            if (!EditorSceneManager.SaveScene(scene, SelectionScene)) throw new InvalidOperationException("Campaign selection scene save failed.");
        }

        private static void LockPart(Transform parent, string name, float x, float y, float width, float height)
        {
            var obj = new GameObject(name, typeof(RectTransform), typeof(Image));
            obj.transform.SetParent(parent, false);
            var rect = obj.GetComponent<RectTransform>(); rect.anchorMin = rect.anchorMax = new Vector2(.5f, .5f);
            rect.sizeDelta = new Vector2(width, height); rect.anchoredPosition = new Vector2(x, y);
            var image = obj.GetComponent<Image>(); image.color = new Color(.75f, .70f, .58f);
            image.raycastTarget = false;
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

        public static EditorBuildSettingsScene[] ProductionScenes() => new[]
        {
            new EditorBuildSettingsScene(SelectionScene, true),
            new EditorBuildSettingsScene(BattleScene, true),
            new EditorBuildSettingsScene("Assets/_Project/Scenes/M0_Foundation.unity", false),
            new EditorBuildSettingsScene("Assets/_Project/Scenes/M1_RouteAndEnemy.unity", false),
            new EditorBuildSettingsScene("Assets/_Project/Scenes/M2_TowerPlacementAndCombat.unity", false),
            new EditorBuildSettingsScene("Assets/_Project/Scenes/M3_WavesEconomyVerticalSlice.unity", false),
            new EditorBuildSettingsScene("Assets/_Project/Scenes/M4_AdvancedCombat.unity", false),
            new EditorBuildSettingsScene("Assets/_Project/Scenes/M5_EnemyRoster.unity", false),
            new EditorBuildSettingsScene("Assets/_Project/Scenes/M6_TowerUpgrades.unity", false),
        };

        private static void RegisterScenes() => EditorBuildSettings.scenes = ProductionScenes();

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

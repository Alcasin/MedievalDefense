using System;
using MedievalDefense.Application;
using UnityEditor;
using UnityEngine;

namespace MedievalDefense.Editor
{
    public static class M8GreenlandsBuilder
    {
        private const string Root = "Assets/_Project/Data/M7_Campaign";
        private const string MapRoot = Root + "/Maps";
        private const string WaveRoot = Root + "/Waves";

        private readonly struct Group
        {
            public readonly string Enemy;
            public readonly int Count;
            public readonly float Interval, Delay;
            public readonly string Route;
            public Group(string enemy, int count, float interval, float delay, string route = "route_a")
            { Enemy = enemy; Count = count; Interval = interval; Delay = delay; Route = route; }
        }
        private readonly struct Wave
        {
            public readonly int Reward;
            public readonly Group[] Groups;
            public Wave(int reward, params Group[] groups) { Reward = reward; Groups = groups; }
        }
        private static Group G(int n, float interval, float delay = 0, string route = "route_a") => new Group("goblin", n, interval, delay, route);
        private static Group S(int n, float interval, float delay = 0, string route = "route_a") => new Group("skeleton", n, interval, delay, route);
        private static Group O(int n, float interval, float delay = 0, string route = "route_a") => new Group("armored_orc", n, interval, delay, route);
        private static Group B(float delay = 0) => new Group("ogre_warlord", 1, 1, delay, "route_a");
        private static Wave W(int reward, params Group[] groups) => new Wave(reward, groups);

        private static readonly Wave[][] Waves =
        {
            new[] {
                W(75,G(6,1.15f)), W(80,G(8,1.0f)), W(90,G(10,.9f)),
                W(100,G(7,.7f),G(6,.8f,7)), W(120,G(15,.72f)) },
            new[] {
                W(95,G(8,1.0f),S(3,.9f,5)), W(105,G(6,.95f),S(6,.65f,3)),
                W(110,S(12,.55f)), W(120,G(10,.7f),S(5,.75f,9)),
                W(125,S(8,.48f),G(8,.62f,5)), W(135,G(5,.95f),S(14,.45f,3)),
                W(145,S(18,.43f)), W(165,G(10,.62f),S(18,.42f,4)) },
            new[] {
                W(120,G(8,.9f),S(6,.7f,5)), W(130,O(2,2.4f),G(8,.75f,3)),
                W(140,S(15,.48f),O(2,2.0f,6)), W(150,G(10,.64f),O(3,1.8f,4)),
                W(160,O(4,1.7f),S(12,.48f,3)), W(175,S(20,.42f),G(6,.65f,5)),
                W(185,O(5,1.6f),G(12,.58f,2)), W(200,G(8,.65f),S(15,.44f,4),O(4,1.6f,8)),
                W(215,O(6,1.45f),S(16,.42f,3)), W(240,O(7,1.35f),G(10,.52f,3),S(12,.42f,8)) },
            new[] {
                W(170,G(12,.78f),S(8,.65f,4,"route_b")), W(180,O(3,2.0f),G(10,.72f,3,"route_b")),
                W(190,S(20,.44f,0,"route_b"),G(8,.7f,5)), W(200,O(4,1.7f),S(12,.52f,3,"route_b")),
                W(210,G(14,.58f,0,"route_b"),O(4,1.65f,5)), W(220,S(24,.4f,0,"route_b"),O(3,1.6f,6)),
                W(230,O(5,1.5f),G(14,.58f,4,"route_b")), W(245,S(18,.42f,0,"route_b"),G(12,.57f,5),O(4,1.5f,8)),
                W(260,O(6,1.4f),S(20,.41f,3,"route_b")), W(275,G(16,.52f,0,"route_b"),O(6,1.35f,5)),
                W(290,S(24,.38f,0,"route_b"),O(7,1.3f,5),G(10,.55f,9)),
                W(350,G(12,.62f,0,"route_b"),S(14,.45f,4,"route_b"),O(4,1.6f,7),B(16)) }
        };

        private static readonly Vector2[][][] Paths =
        {
            new[] { new[] { new Vector2(-1.9f,-2.75f), new Vector2(-1.9f,.9f), new Vector2(1.3f,.9f), new Vector2(1.3f,2.1f), new Vector2(0,2.6f) } },
            new[] { new[] { new Vector2(-2,-2.75f), new Vector2(1.7f,-2.75f), new Vector2(1.7f,-1.25f), new Vector2(-1.55f,-1.25f), new Vector2(-1.55f,.5f), new Vector2(1.55f,.5f), new Vector2(1.55f,2), new Vector2(0,2.6f) } },
            new[] { new[] { new Vector2(-2,-2.75f), new Vector2(-2,-1.4f), new Vector2(.4f,-1.4f), new Vector2(.4f,-.1f), new Vector2(-1.4f,-.1f), new Vector2(-1.4f,1.35f), new Vector2(1.45f,1.35f), new Vector2(1.45f,2.25f), new Vector2(0,2.6f) } },
            new[] {
                new[] { new Vector2(-2,-2.75f), new Vector2(-2,-1.5f), new Vector2(1.4f,-1.5f), new Vector2(1.4f,-.25f), new Vector2(-1.5f,-.25f), new Vector2(-1.5f,1.2f), new Vector2(1.45f,1.2f), new Vector2(1.45f,2.2f), new Vector2(0,2.6f) },
                new[] { new Vector2(2,-2.75f), new Vector2(2,-1.5f), new Vector2(1.4f,-1.5f), new Vector2(1.4f,-.25f), new Vector2(-1.5f,-.25f), new Vector2(-1.5f,1.2f), new Vector2(1.45f,1.2f), new Vector2(1.45f,2.2f), new Vector2(0,2.6f) }
            }
        };

        public static void Build()
        {
            EnsureFolder(MapRoot);
            var enemies = new System.Collections.Generic.Dictionary<string, EnemyDefinition>
            {
                ["goblin"] = Load<EnemyDefinition>("Assets/_Project/Data/Goblin.asset"),
                ["skeleton"] = Load<EnemyDefinition>("Assets/_Project/Data/M5_Enemies/Skeleton.asset"),
                ["armored_orc"] = Load<EnemyDefinition>("Assets/_Project/Data/M5_Enemies/Armored_Orc.asset"),
                ["ogre_warlord"] = Load<EnemyDefinition>("Assets/_Project/Data/M5_Enemies/Ogre_Warlord.asset")
            };
            int[] gold = { 325, 500, 700, 1100 };
            int[] health = { 20, 20, 20, 20 };
            for (int levelIndex = 0; levelIndex < 4; levelIndex++)
            {
                string id = "greenlands_" + (levelIndex + 1).ToString("00");
                var map = GetOrCreate<MapDefinition>(MapRoot + "/" + id + "_map.asset");
                var mapData = new SerializedObject(map);
                mapData.FindProperty("mapId").stringValue = id + "_map";
                mapData.FindProperty("regionId").stringValue = "greenlands";
                mapData.FindProperty("battlefield").rectValue = new Rect(-2.55f,-3.35f,5.1f,7f);
                mapData.FindProperty("roadHalfWidth").floatValue = .25f;
                mapData.FindProperty("spawnRadius").floatValue = .4f;
                mapData.FindProperty("castlePosition").vector2Value = new Vector2(0,2.6f);
                mapData.FindProperty("castleRadius").floatValue = .55f;
                var routes = mapData.FindProperty("routes"); routes.arraySize = Paths[levelIndex].Length;
                for (int r = 0; r < routes.arraySize; r++)
                {
                    var route = routes.GetArrayElementAtIndex(r);
                    route.FindPropertyRelative("routeId").stringValue = r == 0 ? "route_a" : "route_b";
                    var waypoints = route.FindPropertyRelative("waypoints");
                    waypoints.arraySize = Paths[levelIndex][r].Length;
                    for (int p = 0; p < waypoints.arraySize; p++)
                        waypoints.GetArrayElementAtIndex(p).vector2Value = Paths[levelIndex][r][p];
                }
                mapData.FindProperty("obstacles").arraySize = 0;
                mapData.ApplyModifiedPropertiesWithoutUndo();

                var battle = Load<LevelDefinition>(Root + "/Levels/" + id + "_battle.asset");
                var authoredWaves = new WaveDefinition[Waves[levelIndex].Length];
                for (int w = 0; w < authoredWaves.Length; w++)
                {
                    string path = WaveRoot + "/" + id + "_wave_" + (w + 1).ToString("00") + ".asset";
                    var asset = GetOrCreate<WaveDefinition>(path);
                    var data = new SerializedObject(asset);
                    data.FindProperty("waveId").stringValue = id + "_wave_" + (w + 1).ToString("00");
                    data.FindProperty("completionReward").intValue = Waves[levelIndex][w].Reward;
                    var groups = data.FindProperty("groups"); groups.arraySize = Waves[levelIndex][w].Groups.Length;
                    for (int g = 0; g < groups.arraySize; g++)
                    {
                        var group = groups.GetArrayElementAtIndex(g);
                        var spec = Waves[levelIndex][w].Groups[g];
                        group.FindPropertyRelative("enemy").objectReferenceValue = enemies[spec.Enemy];
                        group.FindPropertyRelative("count").intValue = spec.Count;
                        group.FindPropertyRelative("interval").floatValue = spec.Interval;
                        group.FindPropertyRelative("initialDelay").floatValue = spec.Delay;
                        group.FindPropertyRelative("routeId").stringValue = spec.Route;
                    }
                    data.ApplyModifiedPropertiesWithoutUndo(); authoredWaves[w] = asset;
                }
                var battleData = new SerializedObject(battle);
                battleData.FindProperty("startingGold").intValue = gold[levelIndex];
                battleData.FindProperty("startingCastleHealth").intValue = health[levelIndex];
                var waveRefs = battleData.FindProperty("waves"); waveRefs.arraySize = authoredWaves.Length;
                for (int w = 0; w < authoredWaves.Length; w++)
                    waveRefs.GetArrayElementAtIndex(w).objectReferenceValue = authoredWaves[w];
                battleData.ApplyModifiedPropertiesWithoutUndo();
                var entry = Load<CampaignLevelDefinition>(Root + "/Levels/" + id + ".asset");
                var entryData = new SerializedObject(entry);
                entryData.FindProperty("map").objectReferenceValue = map;
                entryData.ApplyModifiedPropertiesWithoutUndo();
                map.Validate(battle);
            }
            Load<CampaignDefinition>(Root + "/M7_Campaign.asset").Validate();
            AssetDatabase.SaveAssets(); AssetDatabase.Refresh();
            Debug.Log("M8-A Greenlands maps and 35 waves authored.");
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            int slash = path.LastIndexOf('/'); EnsureFolder(path.Substring(0, slash));
            AssetDatabase.CreateFolder(path.Substring(0, slash), path.Substring(slash + 1));
        }
        private static T Load<T>(string path) where T : UnityEngine.Object =>
            AssetDatabase.LoadAssetAtPath<T>(path) ?? throw new InvalidOperationException("Missing asset: " + path);
        private static T GetOrCreate<T>(string path) where T : ScriptableObject
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null) return asset;
            asset = ScriptableObject.CreateInstance<T>(); AssetDatabase.CreateAsset(asset, path); return asset;
        }
    }
}

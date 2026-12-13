using System;
using System.Collections.Generic;
using MedievalDefense.Application;
using UnityEditor;
using UnityEngine;

namespace MedievalDefense.Editor
{
    public static class M8FrostlandsBuilder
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
            public Group(string enemy, int count, float interval, float delay, string route)
            { Enemy = enemy; Count = count; Interval = interval; Delay = delay; Route = route; }
        }
        private readonly struct Wave
        {
            public readonly int Reward;
            public readonly Group[] Groups;
            public Wave(int reward, params Group[] groups) { Reward = reward; Groups = groups; }
        }
        private static Group G(int n, float i, float d = 0, string r = "route_a") => new Group("goblin", n, i, d, r);
        private static Group S(int n, float i, float d = 0, string r = "route_a") => new Group("skeleton", n, i, d, r);
        private static Group O(int n, float i, float d = 0, string r = "route_a") => new Group("armored_orc", n, i, d, r);
        private static Group Z(int n, float i, float d = 0, string r = "route_a") => new Group("stone_golem", n, i, d, r);
        private static Group T(int n, float i, float d = 0, string r = "route_a") => new Group("troll", n, i, d, r);
        private static Group H(int n, float i, float d = 0, string r = "route_a") => new Group("dark_shaman", n, i, d, r);
        private static Group B(float d = 0) => new Group("ogre_warlord", 1, 1, d, "route_a");
        private static Wave W(int reward, params Group[] groups) => new Wave(reward, groups);

        private static readonly Wave[][] Waves =
        {
            new[] {
                W(135,G(10,.85f),S(5,.7f,3)), W(145,S(16,.55f),G(7,.8f,5)),
                W(155,O(3,1.6f),G(12,.65f,2)), W(165,Z(1,1),S(14,.5f,3)),
                W(175,G(18,.5f),O(4,1.35f,5)), W(185,Z(2,2.4f),G(16,.52f,3)),
                W(195,S(22,.42f),O(4,1.3f,6)), W(205,Z(3,2.1f),S(18,.45f,4)),
                W(220,O(7,1.15f),G(18,.49f,3)), W(235,Z(4,1.9f),O(5,1.25f,4)),
                W(250,S(28,.38f),G(15,.48f,5),Z(3,2.1f,9)),
                W(290,Z(5,1.65f),O(8,1.1f,4),S(26,.39f,8)) },
            new[] {
                W(175,G(12,.7f),O(4,1.4f,3)), W(185,T(1,1),S(18,.48f,2)),
                W(195,Z(2,2.1f),G(18,.52f,4)), W(205,T(2,2.2f),O(5,1.2f,3)),
                W(215,S(22,.42f),G(16,.52f,5)), W(225,T(3,1.9f),Z(2,2.2f,4)),
                W(235,O(7,1.1f),S(18,.45f,4)), W(250,T(4,1.65f),G(20,.48f,5)),
                W(265,Z(4,1.8f),O(6,1.15f,4)), W(280,S(28,.39f),T(3,1.7f,6)),
                W(295,T(5,1.5f),O(8,1.0f,4)), W(310,G(25,.43f),Z(4,1.8f,5)),
                W(330,T(6,1.35f),S(24,.4f,4),O(6,1.1f,8)),
                W(360,Z(5,1.65f),T(6,1.4f,3),G(22,.42f,9)) },
            new[] {
                W(210,G(12,.72f),S(12,.6f,0,"route_b")), W(220,H(1,1),O(5,1.4f,1)),
                W(230,Z(2,2.2f,0,"route_b"),G(18,.5f)), W(240,H(1,1,0,"route_b"),S(16,.48f,1,"route_b"),T(2,2.0f,4)),
                W(250,O(7,1.12f),G(20,.5f,1,"route_b")), W(265,H(2,2.0f),T(4,1.7f,1),S(16,.48f,3,"route_b")),
                W(280,Z(4,1.8f,0,"route_b"),O(7,1.12f,2)), W(295,S(27,.39f),H(2,1.8f,1),G(18,.5f,2,"route_b")),
                W(310,T(5,1.5f,0,"route_b"),H(2,2.0f,1,"route_b"),O(6,1.2f,3)),
                W(325,Z(4,1.8f),H(2,2.0f,1),S(22,.42f,0,"route_b")),
                W(340,G(24,.44f),S(24,.41f,0,"route_b"),H(2,1.9f,2,"route_b")),
                W(355,T(6,1.35f),H(3,1.8f,1),O(8,1.05f,0,"route_b")),
                W(370,Z(6,1.5f,0,"route_b"),H(2,1.8f,1,"route_b"),G(23,.45f)),
                W(385,O(10,1.0f),T(5,1.4f,2,"route_b"),H(3,1.7f,3,"route_b")),
                W(420,Z(6,1.5f),T(6,1.35f,0,"route_b"),H(3,1.7f,1),S(28,.38f,4,"route_b")) },
            new[] {
                W(235,G(14,.7f),S(12,.58f,0,"route_b")), W(245,O(6,1.3f),G(16,.53f,0,"route_b")),
                W(255,H(1,1),T(3,1.8f,1),S(18,.47f,0,"route_b")),
                W(265,Z(3,2.0f,0,"route_b"),O(7,1.2f)), W(275,G(22,.47f),S(22,.45f,0,"route_b")),
                W(290,T(4,1.6f),H(2,1.9f,1),Z(3,2.0f,0,"route_b")),
                W(305,O(8,1.1f,0,"route_b"),S(26,.4f),H(2,1.8f,2,"route_b")),
                W(320,Z(5,1.7f),T(5,1.5f,0,"route_b")),
                W(335,G(26,.43f),H(2,1.9f,1),O(8,1.08f,0,"route_b")),
                W(350,T(6,1.4f),Z(5,1.7f,0,"route_b"),S(20,.43f,4,"route_b")),
                W(365,H(3,1.7f,0,"route_b"),O(10,1.0f,1,"route_b"),G(24,.45f)),
                W(380,Z(6,1.55f),S(28,.38f,0,"route_b"),T(5,1.4f,4)),
                W(395,T(7,1.3f,0,"route_b"),H(3,1.7f,1,"route_b"),O(10,1.0f)),
                W(410,Z(7,1.5f),G(28,.4f,0,"route_b"),S(20,.42f,4)),
                W(430,O(12,.95f),T(7,1.3f,0,"route_b"),H(3,1.7f,1,"route_b")),
                W(500,B(5),Z(5,1.8f,0,"route_b"),T(5,1.55f,2,"route_b"),H(2,2.0f,3,"route_b"),S(24,.42f,7,"route_b")) }
        };

        private static readonly Vector2[][][] Paths =
        {
            new[] { new[] { new Vector2(-2,-2.75f), new Vector2(1.8f,-2.75f), new Vector2(1.8f,-.9f), new Vector2(-1.7f,-.9f), new Vector2(-1.7f,1.25f), new Vector2(1.3f,1.25f), new Vector2(1.3f,2.1f), new Vector2(0,2.6f) } },
            new[] { new[] { new Vector2(-2,-2.75f), new Vector2(1.9f,-2.75f), new Vector2(1.9f,-1.15f), new Vector2(-1.9f,-1.15f), new Vector2(-1.9f,.45f), new Vector2(1.4f,.45f), new Vector2(1.4f,1.55f), new Vector2(-.9f,1.55f), new Vector2(0,2.6f) } },
            new[] {
                new[] { new Vector2(-2,-2.7f), new Vector2(-2,-.65f), new Vector2(-1.35f,.2f), new Vector2(0,.8f), new Vector2(1.35f,1.55f), new Vector2(0,2.6f) },
                new[] { new Vector2(2,-2.7f), new Vector2(2,-.65f), new Vector2(1.35f,.2f), new Vector2(0,.8f), new Vector2(1.35f,1.55f), new Vector2(0,2.6f) } },
            new[] {
                new[] { new Vector2(-2,-2.7f), new Vector2(-2,-1.45f), new Vector2(-1.05f,-1.45f), new Vector2(-1.05f,.1f), new Vector2(-2,.1f), new Vector2(-2,1.65f), new Vector2(-.8f,1.65f), new Vector2(0,2.1f), new Vector2(0,2.6f) },
                new[] { new Vector2(2,-2.7f), new Vector2(2,-1.45f), new Vector2(1.05f,-1.45f), new Vector2(1.05f,.1f), new Vector2(2,.1f), new Vector2(2,1.65f), new Vector2(.8f,1.65f), new Vector2(0,2.1f), new Vector2(0,2.6f) } }
        };

        public static void Build()
        {
            EnsureFolder(MapRoot);
            var enemies = new Dictionary<string, EnemyDefinition>
            {
                ["goblin"] = Load<EnemyDefinition>("Assets/_Project/Data/Goblin.asset"),
                ["skeleton"] = Load<EnemyDefinition>("Assets/_Project/Data/M5_Enemies/Skeleton.asset"),
                ["armored_orc"] = Load<EnemyDefinition>("Assets/_Project/Data/M5_Enemies/Armored_Orc.asset"),
                ["stone_golem"] = Load<EnemyDefinition>("Assets/_Project/Data/M5_Enemies/Stone_Golem.asset"),
                ["troll"] = Load<EnemyDefinition>("Assets/_Project/Data/M5_Enemies/Troll.asset"),
                ["dark_shaman"] = Load<EnemyDefinition>("Assets/_Project/Data/M5_Enemies/Dark_Shaman.asset"),
                ["ogre_warlord"] = Load<EnemyDefinition>("Assets/_Project/Data/M5_Enemies/Ogre_Warlord.asset")
            };
            var regionalBoss = Load<EnemyDefinition>("Assets/_Project/Data/M5_Enemies/Ogre_Warlord_Frostlands.asset");
            int[] gold = { 1400, 1700, 2100, 2600 };
            for (int levelIndex = 0; levelIndex < 4; levelIndex++)
            {
                string id = "frostlands_" + (levelIndex + 1).ToString("00");
                var map = GetOrCreate<MapDefinition>(MapRoot + "/" + id + "_map.asset");
                var mapData = new SerializedObject(map);
                mapData.FindProperty("mapId").stringValue = id + "_map";
                mapData.FindProperty("regionId").stringValue = "frostlands";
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
                        group.FindPropertyRelative("enemy").objectReferenceValue =
                            levelIndex == 3 && spec.Enemy == "ogre_warlord" ? regionalBoss : enemies[spec.Enemy];
                        group.FindPropertyRelative("count").intValue = spec.Count;
                        group.FindPropertyRelative("interval").floatValue = spec.Interval;
                        group.FindPropertyRelative("initialDelay").floatValue = spec.Delay;
                        group.FindPropertyRelative("routeId").stringValue = spec.Route;
                    }
                    data.ApplyModifiedPropertiesWithoutUndo(); authoredWaves[w] = asset;
                }
                var battleData = new SerializedObject(battle);
                battleData.FindProperty("startingGold").intValue = gold[levelIndex];
                battleData.FindProperty("startingCastleHealth").intValue = 20;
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
            Debug.Log("M8-B Frostlands maps and 57 waves authored.");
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

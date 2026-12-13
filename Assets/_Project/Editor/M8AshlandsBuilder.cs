using System;
using System.Collections.Generic;
using MedievalDefense.Application;
using UnityEditor;
using UnityEngine;

namespace MedievalDefense.Editor
{
    public static class M8AshlandsBuilder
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
                W(260,G(16,.65f),O(5,1.25f,0,"route_b")),
                W(270,S(18,.48f,0,"route_b"),Z(2,2.1f)),
                W(280,T(3,1.75f),G(18,.5f,0,"route_b")),
                W(290,H(2,1.8f,0,"route_b"),O(7,1.1f,1,"route_b"),S(16,.48f)),
                W(305,Z(4,1.8f),T(4,1.6f,0,"route_b")),
                W(320,G(24,.44f),S(22,.42f,0,"route_b")),
                W(335,O(9,1.05f),H(2,1.8f,1),T(4,1.6f,0,"route_b")),
                W(350,Z(5,1.65f,0,"route_b"),S(25,.4f)),
                W(365,T(6,1.4f),G(26,.42f,0,"route_b"),H(2,1.9f,1)),
                W(380,O(11,1.0f,0,"route_b"),Z(5,1.65f),S(20,.43f,5)),
                W(395,H(3,1.7f),T(6,1.4f,1),G(28,.41f,0,"route_b")),
                W(410,S(30,.38f),O(11,.98f,0,"route_b"),H(2,1.8f,2,"route_b")),
                W(430,Z(7,1.5f),T(7,1.3f,0,"route_b")),
                W(450,G(30,.4f,0,"route_b"),S(30,.38f),H(3,1.7f,1,"route_b")),
                W(470,O(13,.92f),Z(7,1.5f,0,"route_b"),T(5,1.4f,5)),
                W(510,Z(8,1.45f),T(8,1.25f,0,"route_b"),H(3,1.7f,1),S(28,.39f,7,"route_b")) },
            new[] {
                W(290,O(6,1.2f),S(18,.48f,3)),
                W(300,Z(3,2.0f),G(20,.48f,1)),
                W(315,T(4,1.65f),H(1,1),O(7,1.15f,2)),
                W(330,S(26,.41f),G(22,.45f,4)),
                W(345,Z(5,1.7f),O(8,1.05f,3)),
                W(360,T(5,1.5f),S(24,.42f,1),H(2,2.0f,2)),
                W(375,O(10,1.0f),G(24,.44f,4)),
                W(390,Z(6,1.55f),T(5,1.5f,3)),
                W(405,H(2,1.8f),O(11,.98f,1),S(22,.42f,5)),
                W(420,G(30,.4f),S(30,.39f,3)),
                W(435,T(7,1.35f),Z(6,1.5f,4)),
                W(450,O(13,.93f),H(3,1.7f,2),G(26,.42f,6)),
                W(465,S(34,.37f),Z(7,1.45f,4)),
                W(480,T(8,1.25f),O(13,.92f,3)),
                W(495,H(3,1.7f),T(8,1.3f,1),S(26,.4f,5)),
                W(510,Z(8,1.4f),G(32,.39f,4)),
                W(530,O(15,.87f),S(32,.38f,2),H(3,1.7f,5)),
                W(560,Z(9,1.35f),T(9,1.2f,2),H(3,1.7f,3),G(30,.4f,7)) },
            new[] {
                W(320,S(18,.47f),O(6,1.18f,0,"route_b")),
                W(335,Z(3,1.9f),G(20,.48f,0,"route_b")),
                W(350,H(2,1.9f),T(4,1.6f,1),S(20,.44f,0,"route_b")),
                W(365,O(9,1.05f,0,"route_b"),G(24,.43f)),
                W(380,Z(5,1.65f,0,"route_b"),T(5,1.45f)),
                W(395,S(28,.4f),H(2,1.8f,1),O(8,1.08f,0,"route_b")),
                W(410,G(27,.41f,0,"route_b"),Z(6,1.55f)),
                W(425,T(7,1.35f,0,"route_b"),H(2,1.8f,1,"route_b"),S(24,.41f)),
                W(440,O(11,.98f),Z(6,1.5f,0,"route_b")),
                W(455,H(3,1.7f),T(7,1.35f,1),G(29,.4f,0,"route_b")),
                W(470,S(32,.38f,0,"route_b"),O(12,.95f),H(2,1.8f,2,"route_b")),
                W(485,Z(8,1.4f),T(7,1.3f,0,"route_b")),
                W(500,G(32,.39f),S(31,.39f,0,"route_b"),H(3,1.7f,2)),
                W(515,O(14,.88f,0,"route_b"),Z(8,1.4f),T(6,1.35f,5)),
                W(530,H(4,1.6f,0,"route_b"),T(9,1.2f,1,"route_b"),S(27,.4f)),
                W(545,Z(9,1.35f,0,"route_b"),O(14,.9f),G(28,.4f,5)),
                W(565,T(10,1.15f),H(4,1.6f,1),S(34,.37f,0,"route_b")),
                W(590,Z(10,1.3f),O(16,.85f,0,"route_b"),H(4,1.6f,1,"route_b"),S(30,.38f,6)) },
            new[] {
                W(350,G(18,.55f),O(7,1.12f,0,"route_b")),
                W(365,S(22,.44f,0,"route_b"),Z(3,1.9f)),
                W(380,T(4,1.55f),H(2,1.8f,1),G(22,.45f,0,"route_b")),
                W(395,O(10,1.0f,0,"route_b"),S(25,.42f)),
                W(410,Z(5,1.65f),T(5,1.4f,0,"route_b")),
                W(425,H(2,1.8f,0,"route_b"),O(10,1.0f,1,"route_b"),G(26,.42f)),
                W(440,S(30,.39f),G(28,.4f,0,"route_b")),
                W(455,T(7,1.3f),Z(6,1.5f,0,"route_b"),H(2,1.8f,2)),
                W(470,O(12,.94f),S(28,.4f,0,"route_b")),
                W(485,Z(7,1.45f),T(7,1.3f,0,"route_b"),H(3,1.7f,1,"route_b")),
                W(500,G(32,.39f,0,"route_b"),O(13,.92f)),
                W(515,S(34,.37f),H(3,1.7f,1),T(7,1.25f,0,"route_b")),
                W(530,Z(8,1.4f,0,"route_b"),O(14,.9f),G(30,.39f,6)),
                W(545,T(9,1.2f),H(3,1.7f,1),S(32,.38f,0,"route_b")),
                W(560,O(15,.87f,0,"route_b"),Z(9,1.35f),H(3,1.7f,2)),
                W(575,G(34,.38f),S(35,.37f,0,"route_b"),T(7,1.25f,6)),
                W(590,Z(10,1.3f),T(10,1.15f,0,"route_b"),H(4,1.6f,1,"route_b")),
                W(605,O(17,.82f),S(36,.36f,0,"route_b"),H(4,1.6f,2)),
                W(625,Z(11,1.25f,0,"route_b"),T(10,1.15f),G(34,.38f,6)),
                W(700,B(7),Z(8,1.5f,0,"route_b"),T(8,1.35f,2,"route_b"),H(4,1.8f,3,"route_b"),O(12,.98f,4),S(32,.4f,9,"route_b")) }
        };

        private static readonly Vector2[][][] Paths =
        {
            new[] {
                new[] { new Vector2(-2,-2.7f), new Vector2(-2,.1f), new Vector2(-1.2f,.1f), new Vector2(-1.2f,1.65f), new Vector2(0,2.6f) },
                new[] { new Vector2(2,-2.7f), new Vector2(2,-1.6f), new Vector2(.8f,-1.6f), new Vector2(.8f,.65f), new Vector2(1.8f,.65f), new Vector2(1.8f,1.75f), new Vector2(0,2.6f) } },
            new[] {
                new[] { new Vector2(-2,-2.7f), new Vector2(-2,-.5f), new Vector2(1.9f,-.5f), new Vector2(1.9f,1.8f), new Vector2(0,2.6f) } },
            new[] {
                new[] { new Vector2(-2,-2.7f), new Vector2(-2,-1.7f), new Vector2(-.6f,-1.7f), new Vector2(-.6f,-.3f), new Vector2(-1.7f,-.3f), new Vector2(-1.7f,1.35f), new Vector2(-.5f,1.35f), new Vector2(0,2.6f) },
                new[] { new Vector2(2,-2.7f), new Vector2(2,.9f), new Vector2(.8f,.9f), new Vector2(.8f,1.8f), new Vector2(0,2.6f) } },
            new[] {
                new[] { new Vector2(-2,-2.7f), new Vector2(-2,-1.4f), new Vector2(-.8f,-1.4f), new Vector2(-.8f,.2f), new Vector2(-2,.2f), new Vector2(-2,1.6f), new Vector2(-.7f,1.6f), new Vector2(0,2.6f) },
                new[] { new Vector2(2,-2.7f), new Vector2(2,-.4f), new Vector2(.9f,-.4f), new Vector2(.9f,1.0f), new Vector2(2,1.0f), new Vector2(2,1.9f), new Vector2(.8f,1.9f), new Vector2(0,2.6f) } }
        };

        private static readonly Rect[][] Obstacles =
        {
            Array.Empty<Rect>(),
            new[] { new Rect(-.9f,-2.25f,1.2f,1.0f), new Rect(-.8f,.25f,1.0f,.7f) },
            Array.Empty<Rect>(),
            new[] { new Rect(-.35f,-1.0f,.7f,1.6f) }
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
            var regionalBoss = Load<EnemyDefinition>("Assets/_Project/Data/M5_Enemies/Ogre_Warlord_Ashlands.asset");
            int[] gold = { 2900, 3300, 3700, 4300 };
            for (int levelIndex = 0; levelIndex < 4; levelIndex++)
            {
                string id = "ashlands_" + (levelIndex + 1).ToString("00");
                var map = GetOrCreate<MapDefinition>(MapRoot + "/" + id + "_map.asset");
                var mapData = new SerializedObject(map);
                mapData.FindProperty("mapId").stringValue = id + "_map";
                mapData.FindProperty("regionId").stringValue = "ashlands";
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
                var obstacles = mapData.FindProperty("obstacles");
                var blocks = Obstacles[levelIndex];
                obstacles.arraySize = blocks.Length;
                for (int o = 0; o < blocks.Length; o++)
                    obstacles.GetArrayElementAtIndex(o).rectValue = blocks[o];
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
            Debug.Log("M8-C Ashlands maps and 72 waves authored.");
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

using MedievalDefense.Application;
using UnityEngine;

namespace MedievalDefense.Presentation
{
    // Presentation references only; the authored map remains the source of all geometry.
    public static class RegionalEnvironmentCatalog
    {
        public sealed class Theme
        {
            public readonly string RegionId;
            public readonly Sprite Ground, Road, Castle, Entrance, Tree, Rock, Crystal, Brush;
            public readonly Sprite TreeAlt, RockAlt, ObstacleCompact, ObstacleWide, ObstacleTall;
            public readonly Color RoadEdge, EdgeTint, ObstacleTint;

            public Theme(string regionId, Sprite ground, Sprite road, Sprite castle, Sprite entrance,
                Sprite tree, Sprite rock, Sprite crystal, Sprite brush,
                Sprite treeAlt, Sprite rockAlt, Sprite obstacleCompact, Sprite obstacleWide,
                Sprite obstacleTall, Color roadEdge, Color edgeTint, Color obstacleTint)
            {
                RegionId = regionId; Ground = ground; Road = road; Castle = castle;
                Entrance = entrance; Tree = tree; Rock = rock; Crystal = crystal; Brush = brush;
                TreeAlt = treeAlt; RockAlt = rockAlt; ObstacleCompact = obstacleCompact;
                ObstacleWide = obstacleWide; ObstacleTall = obstacleTall;
                RoadEdge = roadEdge; EdgeTint = edgeTint; ObstacleTint = obstacleTint;
            }
        }

        private static Theme greenlands, frostlands, ashlands;

        public static Theme Resolve(MapDefinition map) => map == null ? null : Resolve(map.RegionId);

        public static Theme Resolve(string regionId)
        {
            switch (regionId)
            {
                case "greenlands": return greenlands ?? (greenlands = CreateGreenlands());
                case "frostlands": return frostlands ?? (frostlands = CreateRegional("frostlands",
                    new Color(.31f, .42f, .48f), new Color(.59f, .69f, .75f),
                    new Color(.54f, .62f, .68f)));
                case "ashlands": return ashlands ?? (ashlands = CreateRegional("ashlands",
                    new Color(.24f, .20f, .18f), new Color(.54f, .43f, .35f),
                    new Color(.88f, .84f, .80f)));
                default: return null;
            }
        }

        private static Theme CreateGreenlands()
        {
            return new Theme("greenlands", Load("greenlands", "Ground"), M11PrototypeArt.Sprite("Road"),
                M11PrototypeArt.Sprite("Castle"), M11PrototypeArt.Sprite("Entrance"),
                Load("greenlands", "Tree"), Load("greenlands", "Rock"),
                Load("greenlands", "Flowers"), Load("greenlands", "Bush"),
                Load("greenlands", "TreeAlt"), Load("greenlands", "RockBush"),
                null, null, null, new Color(.33f, .25f, .17f),
                new Color(.65f, .77f, .61f), new Color(.5f, .45f, .34f));
        }

        private static Theme CreateRegional(string id, Color roadEdge, Color edgeTint, Color obstacleTint)
        {
            return new Theme(id, Load(id, "Ground"), Load(id, "Road"), Load(id, "Castle"),
                Load(id, "Entrance"), Load(id, "Tree"), Load(id, "Rock"),
                Load(id, id == "ashlands" ? "RockScrub" : "Crystal"),
                Load(id, "Brush"), Load(id, "TreeAlt"),
                Load(id, id == "frostlands" ? "RockIce" : "RockAlt"),
                id == "ashlands" ? Load(id, "ObstacleCompact") : null,
                id == "ashlands" ? Load(id, "ObstacleWide") : null,
                id == "ashlands" ? Load(id, "ObstacleTall") : null,
                roadEdge, edgeTint, obstacleTint);
        }

        private static Sprite Load(string region, string name) =>
            Resources.Load<Sprite>("RegionalEnvironments/" + region + "/" + name);
    }
}

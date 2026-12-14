using MedievalDefense.Application;
using UnityEngine;

namespace MedievalDefense.Presentation
{
    public sealed class CampaignMapView : MonoBehaviour
    {
        private GameObject mapRoot;
        private GameObject originalRoutes;
        private GameObject originalCastle;
        private GameObject originalObstacle;
        private GameObject originalGrass;
        private GameObject originalCenter;
        private Material roadMaterial;
        private Material roadSurfaceMaterial;

        public void Show(MapDefinition map, Sprite square)
        {
            Clear();
            originalRoutes = GameObject.Find("Authored Routes");
            originalCastle = GameObject.Find("Shared Castle Destination");
            originalObstacle = GameObject.Find("Static Placement Obstacle");
            bool prototype = M11PrototypeArt.Applies(map) && M11PrototypeArt.Sprite("Grass") != null;
            if (prototype)
            {
                originalGrass = GameObject.Find("Grass Placeholder");
                originalCenter = GameObject.Find("Center Marker");
                if (originalGrass != null) originalGrass.SetActive(false);
                if (originalCenter != null) originalCenter.SetActive(false);
            }
            if (originalRoutes != null) originalRoutes.SetActive(false);
            if (originalCastle != null) originalCastle.SetActive(false);
            if (originalObstacle != null) originalObstacle.SetActive(false);
            mapRoot = new GameObject("Loaded Campaign Map " + map.MapId);
            mapRoot.transform.SetParent(transform, false);
            if (prototype) CreateTerrain(map);
            var road = new Color(.48f, .42f, .29f);
            roadMaterial = new Material(Shader.Find("Sprites/Default"));
            var roadSprite = prototype ? M11PrototypeArt.Sprite("Road") : null;
            if (roadSprite != null)
            {
                roadSurfaceMaterial = new Material(Shader.Find("Sprites/Default"));
                roadSurfaceMaterial.mainTexture = roadSprite.texture;
            }
            foreach (var route in map.Routes)
            {
                var points = route.Waypoints;
                if (roadSurfaceMaterial != null)
                    CreateRoadLine("Road Edge " + route.RouteId, points, map.RoadHalfWidth * 2,
                        roadMaterial, new Color(.34f, .24f, .15f), 2);
                var line = new GameObject("Road " + route.RouteId, typeof(LineRenderer));
                line.transform.SetParent(mapRoot.transform, false);
                var renderer = line.GetComponent<LineRenderer>();
                renderer.material = roadSurfaceMaterial != null ? roadSurfaceMaterial : roadMaterial;
                renderer.startColor = renderer.endColor = roadSurfaceMaterial != null ? Color.white : road;
                renderer.startWidth = renderer.endWidth = roadSurfaceMaterial != null ?
                    map.RoadHalfWidth * 2 - .025f : map.RoadHalfWidth * 2;
                if (roadSurfaceMaterial != null) renderer.textureMode = LineTextureMode.Tile;
                renderer.numCapVertices = renderer.numCornerVertices = 8;
                renderer.sortingOrder = roadSurfaceMaterial != null ? 3 : 2;
                renderer.positionCount = points.Length;
                for (int i = 0; i < points.Length; i++) renderer.SetPosition(i, points[i]);
                var entrance = prototype ? M11PrototypeArt.Sprite("Entrance") : null;
                if (entrance != null) Art("Spawn " + route.RouteId, entrance, points[0], map.SpawnRadius * 1.6f, 5);
                else Disc("Spawn " + route.RouteId, square, points[0], map.SpawnRadius * 1.4f,
                    new Color(.34f, .72f, .78f), 3);
            }
            foreach (var obstacle in map.Obstacles)
                Block("Placement Obstacle", square, obstacle.center, obstacle.size,
                    new Color(.32f, .36f, .31f), 3);
            var castle = prototype ? M11PrototypeArt.Sprite("Castle") : null;
            if (castle != null) Art("Shared Castle Destination", castle, map.CastlePosition,
                map.CastleRadius * 2f, 6);
            else Disc("Shared Castle Destination", square, map.CastlePosition,
                map.CastleRadius * 1.5f, new Color(.78f, .70f, .46f), 4);
            if (prototype) CreateEdgeDecorations(map);
        }

        private void CreateTerrain(MapDefinition map)
        {
            var obj = new GameObject("Greenlands Grass", typeof(SpriteRenderer));
            obj.transform.SetParent(mapRoot.transform, false);
            obj.transform.position = map.Battlefield.center;
            var renderer = obj.GetComponent<SpriteRenderer>();
            renderer.sprite = M11PrototypeArt.Sprite("Grass");
            renderer.drawMode = SpriteDrawMode.Tiled;
            renderer.size = map.Battlefield.size;
            renderer.sortingOrder = 1;
        }

        private void CreateRoadLine(string name, Vector2[] points, float width, Material material,
            Color color, int order)
        {
            var line = new GameObject(name, typeof(LineRenderer));
            line.transform.SetParent(mapRoot.transform, false);
            var renderer = line.GetComponent<LineRenderer>();
            renderer.material = material; renderer.startColor = renderer.endColor = color;
            renderer.startWidth = renderer.endWidth = width;
            renderer.numCapVertices = renderer.numCornerVertices = 8;
            renderer.sortingOrder = order; renderer.positionCount = points.Length;
            for (int i = 0; i < points.Length; i++) renderer.SetPosition(i, points[i]);
        }

        private void CreateEdgeDecorations(MapDefinition map)
        {
            float left = map.Battlefield.xMin - .27f, right = map.Battlefield.xMax + .27f;
            Art("Edge Tree", M11PrototypeArt.Sprite("Tree"), new Vector2(right, -1.85f), .42f, 4);
            Art("Edge Flowers", M11PrototypeArt.Sprite("Flowers"), new Vector2(left, .35f), .34f, 4);
            Art("Edge Rock", M11PrototypeArt.Sprite("Rock"), new Vector2(right, 1.5f), .34f, 4);
        }

        private void Art(string name, Sprite sprite, Vector2 position, float width, int order)
        {
            if (sprite == null) return;
            var obj = new GameObject(name, typeof(SpriteRenderer));
            obj.transform.SetParent(mapRoot.transform, false);
            obj.transform.position = position;
            M11PrototypeArt.FitWidth(obj.transform, sprite, width);
            var renderer = obj.GetComponent<SpriteRenderer>();
            renderer.sprite = sprite; renderer.sortingOrder = order;
        }

        private GameObject Block(string name, Sprite square, Vector2 position, Vector2 size, Color color, int order)
        {
            var obj = new GameObject(name, typeof(SpriteRenderer));
            obj.transform.SetParent(mapRoot.transform, false);
            obj.transform.position = position;
            obj.transform.localScale = size;
            var renderer = obj.GetComponent<SpriteRenderer>();
            renderer.sprite = square; renderer.color = color; renderer.sortingOrder = order;
            return obj;
        }

        private void Disc(string name, Sprite square, Vector2 position, float diameter, Color color, int order)
        {
            Block(name, square, position, new Vector2(diameter, diameter), color, order);
        }

        public void Clear()
        {
            if (mapRoot != null) { mapRoot.SetActive(false); Destroy(mapRoot); mapRoot = null; }
            if (roadMaterial != null) { Destroy(roadMaterial); roadMaterial = null; }
            if (roadSurfaceMaterial != null) { Destroy(roadSurfaceMaterial); roadSurfaceMaterial = null; }
            if (originalRoutes != null) originalRoutes.SetActive(true);
            if (originalCastle != null) originalCastle.SetActive(true);
            if (originalObstacle != null) originalObstacle.SetActive(true);
            if (originalGrass != null) originalGrass.SetActive(true);
            if (originalCenter != null) originalCenter.SetActive(true);
        }

        private void OnDestroy() => Clear();
    }
}

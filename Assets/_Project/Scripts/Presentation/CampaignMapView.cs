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
        private Material roadMaterial;

        public void Show(MapDefinition map, Sprite square)
        {
            Clear();
            originalRoutes = GameObject.Find("Authored Routes");
            originalCastle = GameObject.Find("Shared Castle Destination");
            originalObstacle = GameObject.Find("Static Placement Obstacle");
            if (originalRoutes != null) originalRoutes.SetActive(false);
            if (originalCastle != null) originalCastle.SetActive(false);
            if (originalObstacle != null) originalObstacle.SetActive(false);
            mapRoot = new GameObject("Loaded Campaign Map " + map.MapId);
            mapRoot.transform.SetParent(transform, false);
            var road = new Color(.48f, .42f, .29f);
            roadMaterial = new Material(Shader.Find("Sprites/Default"));
            foreach (var route in map.Routes)
            {
                var points = route.Waypoints;
                var line = new GameObject("Road " + route.RouteId, typeof(LineRenderer));
                line.transform.SetParent(mapRoot.transform, false);
                var renderer = line.GetComponent<LineRenderer>();
                renderer.material = roadMaterial; renderer.startColor = renderer.endColor = road;
                renderer.startWidth = renderer.endWidth = map.RoadHalfWidth * 2;
                renderer.numCapVertices = renderer.numCornerVertices = 8;
                renderer.sortingOrder = 2; renderer.positionCount = points.Length;
                for (int i = 0; i < points.Length; i++) renderer.SetPosition(i, points[i]);
                Disc("Spawn " + route.RouteId, square, points[0], map.SpawnRadius * 1.4f,
                    new Color(.34f, .72f, .78f), 3);
            }
            foreach (var obstacle in map.Obstacles)
                Block("Placement Obstacle", square, obstacle.center, obstacle.size,
                    new Color(.32f, .36f, .31f), 3);
            Disc("Shared Castle Destination", square, map.CastlePosition,
                map.CastleRadius * 1.5f, new Color(.78f, .70f, .46f), 4);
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
            if (originalRoutes != null) originalRoutes.SetActive(true);
            if (originalCastle != null) originalCastle.SetActive(true);
            if (originalObstacle != null) originalObstacle.SetActive(true);
        }

        private void OnDestroy() => Clear();
    }
}

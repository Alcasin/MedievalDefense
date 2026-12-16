using System;
using MedievalDefense.Application;
using MedievalDefense.Domain;
using UnityEngine;

namespace MedievalDefense.Presentation
{
    public sealed class CampaignMapView : MonoBehaviour
    {
        private GameObject root, routes, castle, obstacle, grass, center, border;
        private Material roadMaterial, surfaceMaterial;

        public void Show(MapDefinition map, Sprite square)
        {
            Clear();
            var theme = RegionalEnvironmentCatalog.Resolve(map);
            routes = GameObject.Find("Authored Routes");
            castle = GameObject.Find("Shared Castle Destination");
            obstacle = GameObject.Find("Static Placement Obstacle");
            grass = GameObject.Find("Grass Placeholder");
            center = GameObject.Find("Center Marker");
            border = GameObject.Find("Field Border");
            Hide(routes); Hide(castle); Hide(obstacle);
            if (theme != null && theme.Ground != null)
            {
                Hide(grass); Hide(center); Hide(border);
            }
            root = new GameObject("Loaded Campaign Map " + map.MapId);
            root.transform.SetParent(transform, false);
            if (theme != null && theme.Ground != null) CreateTerrain(map, theme);
            roadMaterial = new Material(Shader.Find("Sprites/Default"));
            if (theme != null && theme.Road != null)
            {
                surfaceMaterial = new Material(Shader.Find("Sprites/Default"));
                surfaceMaterial.mainTexture = theme.Road.texture;
            }
            foreach (var route in map.Routes)
            {
                var points = route.Waypoints;
                if (surfaceMaterial != null)
                    RoadLine("Road Edge " + route.RouteId, points, map.RoadHalfWidth * 2,
                        roadMaterial, theme.RoadEdge, 2, false);
                RoadLine("Road " + route.RouteId, points,
                    surfaceMaterial != null ? map.RoadHalfWidth * 2 - .025f : map.RoadHalfWidth * 2,
                    surfaceMaterial != null ? surfaceMaterial : roadMaterial,
                    surfaceMaterial != null ? Color.white : new Color(.48f, .42f, .29f),
                    surfaceMaterial != null ? 3 : 2, surfaceMaterial != null);
                var entrance = theme == null ? null : theme.Entrance;
                if (entrance != null)
                    Art("Spawn " + route.RouteId, entrance, points[0], map.SpawnRadius * 1.6f, 5);
                else
                    Disc("Spawn " + route.RouteId, square, points[0], map.SpawnRadius * 1.4f,
                        new Color(.34f, .72f, .78f), 3);
            }
            foreach (var bounds in map.Obstacles) CreateObstacle(bounds, square, theme);
            var castleArt = theme == null ? null : theme.Castle;
            if (castleArt != null)
                Art("Shared Castle Destination", castleArt, map.CastlePosition, map.CastleRadius * 2, 6);
            else
                Disc("Shared Castle Destination", square, map.CastlePosition, map.CastleRadius * 1.5f,
                    new Color(.78f, .70f, .46f), 4);
            if (theme != null) CreateCastleDecorations(map, theme);
        }

        private static void Hide(GameObject item) { if (item != null) item.SetActive(false); }
        private static void Restore(GameObject item) { if (item != null) item.SetActive(true); }

        private void CreateTerrain(MapDefinition map, RegionalEnvironmentCatalog.Theme theme)
        {
            var edge = Tiled("Regional Terrain Edge", theme.Ground, map.Battlefield.center,
                map.Battlefield.size + new Vector2(.36f, .36f), 0);
            edge.color = theme.EdgeTint;
            Tiled(theme.RegionId == "greenlands" ? "Greenlands Grass" :
                theme.RegionId == "frostlands" ? "Frostlands Ground" : "Ashlands Ground",
                theme.Ground, map.Battlefield.center, map.Battlefield.size, 1);
        }

        private SpriteRenderer Tiled(string name, Sprite sprite, Vector2 position, Vector2 size, int order)
        {
            var item = new GameObject(name, typeof(SpriteRenderer));
            item.transform.SetParent(root.transform, false);
            item.transform.position = position;
            var renderer = item.GetComponent<SpriteRenderer>();
            renderer.sprite = sprite; renderer.drawMode = SpriteDrawMode.Tiled;
            renderer.size = size; renderer.sortingOrder = order;
            return renderer;
        }

        private void RoadLine(string name, Vector2[] points, float width, Material material,
            Color color, int order, bool tiled)
        {
            var item = new GameObject(name, typeof(LineRenderer));
            item.transform.SetParent(root.transform, false);
            var renderer = item.GetComponent<LineRenderer>();
            renderer.sharedMaterial = material; renderer.startColor = renderer.endColor = color;
            renderer.startWidth = renderer.endWidth = width;
            renderer.numCapVertices = renderer.numCornerVertices = 8;
            renderer.sortingOrder = order; renderer.positionCount = points.Length;
            if (tiled) renderer.textureMode = LineTextureMode.Tile;
            for (int i = 0; i < points.Length; i++) renderer.SetPosition(i, points[i]);
        }

        private void CreateObstacle(Rect bounds, Sprite square, RegionalEnvironmentCatalog.Theme theme)
        {
            if (theme == null)
            {
                Block("Placement Obstacle", square, bounds.center, bounds.size,
                    new Color(.32f, .36f, .31f), 3);
                return;
            }
            var art = bounds.height > bounds.width * 1.3f ? theme.ObstacleTall :
                bounds.width > bounds.height * 1.25f ? theme.ObstacleWide : theme.ObstacleCompact;
            if (art != null)
            {
                ArtFitted("Placement Obstacle", art, bounds, 5);
                return;
            }
            if (theme.Road != null)
            {
                var surface = Tiled("Placement Obstacle", theme.Road, bounds.center, bounds.size, 4);
                surface.color = theme.ObstacleTint;
            }
            else
                Block("Placement Obstacle", square, bounds.center, bounds.size,
                    new Color(.32f, .36f, .31f), 3);
        }

        private void CreateCastleDecorations(MapDefinition map, RegionalEnvironmentCatalog.Theme theme)
        {
            const float gap = .1f;
            var trees = new[] { theme.Tree, theme.TreeAlt };
            var companions = new[] { theme.Brush, theme.Crystal, theme.Rock, theme.RockAlt };
            uint seed = 2166136261;
            foreach (char character in map.MapId) seed = (seed ^ character) * 16777619;
            seed = seed * 1664525 + 1013904223;
            var tree = trees[(int)(seed % (uint)trees.Length)] ?? theme.Tree;
            float side = (seed & 8) == 0 ? -1f : 1f;
            if (map.Routes.Length == 1)
            {
                var points = map.Routes[0].Waypoints;
                side = points[points.Length - 2].x > map.CastlePosition.x ? -1f : 1f;
            }
            var castleRenderer = root.transform.Find("Shared Castle Destination")
                .GetComponent<SpriteRenderer>();
            var castleBounds = castleRenderer.bounds;
            var placement = map.CreatePlacement();
            TryDecoration("Castle Decoration Tree", tree, .46f, 4, side, map,
                castleBounds, placement, gap, out var treeBounds);
            seed = seed * 1664525 + 1013904223;
            var companion = companions[(int)(seed % (uint)companions.Length)];
            TryDecoration("Castle Decoration Ground", companion, .32f, 4, -side, map,
                castleBounds, placement, gap, out _, treeBounds.width > 0 ? treeBounds : (Rect?)null);
        }

        private void TryDecoration(string name, Sprite sprite, float width, int order, float preferredSide,
            MapDefinition map, Bounds castleBounds, PlacementValidator placement, float gap,
            out Rect placedBounds, Rect? other = null)
        {
            placedBounds = default;
            if (sprite == null) return;
            float scale = width / sprite.bounds.size.x;
            foreach (float side in new[] { preferredSide, -preferredSide })
                foreach (float offset in new[] { -.25f, -.48f, -.7f, 0f, .22f })
                {
                    float x = side < 0 ? castleBounds.min.x - gap - sprite.bounds.max.x * scale :
                        castleBounds.max.x + gap - sprite.bounds.min.x * scale;
                    var position = new Vector2(x, map.CastlePosition.y + offset);
                    var bounds = Rect.MinMaxRect(position.x + sprite.bounds.min.x * scale,
                        position.y + sprite.bounds.min.y * scale,
                        position.x + sprite.bounds.max.x * scale,
                        position.y + sprite.bounds.max.y * scale);
                    if (!DecorationFits(bounds, map, castleBounds, placement, gap, other)) continue;
                    Art(name, sprite, position, width, order);
                    placedBounds = bounds;
                    return;
                }
        }

        private static bool DecorationFits(Rect bounds, MapDefinition map, Bounds castle,
            PlacementValidator placement, float gap, Rect? other)
        {
            if (bounds.xMin < map.Battlefield.xMin + .02f ||
                bounds.xMax > map.Battlefield.xMax - .02f ||
                bounds.yMin < map.Battlefield.yMin + .02f ||
                bounds.yMax > map.Battlefield.yMax - .02f)
                return false;
            var castleRect = Rect.MinMaxRect(castle.min.x, castle.min.y, castle.max.x, castle.max.y);
            if (RectGap(bounds, castleRect) < gap ||
                (other.HasValue && RectGap(bounds, other.Value) < gap)) return false;
            foreach (var route in map.Routes)
            {
                var points = route.Waypoints;
                var entrance = Rect.MinMaxRect(points[0].x - map.SpawnRadius,
                    points[0].y - map.SpawnRadius, points[0].x + map.SpawnRadius,
                    points[0].y + map.SpawnRadius);
                if (RectGap(bounds, entrance) < gap) return false;
                for (int i = 1; i < points.Length; i++)
                    if (SegmentIntersectsRect(points[i - 1], points[i],
                        Rect.MinMaxRect(bounds.xMin - map.RoadHalfWidth - gap,
                            bounds.yMin - map.RoadHalfWidth - gap,
                            bounds.xMax + map.RoadHalfWidth + gap,
                            bounds.yMax + map.RoadHalfWidth + gap))) return false;
            }
            foreach (var obstacle in map.Obstacles)
                if (RectGap(bounds, obstacle) < gap) return false;
            // Archer and Frost have the smallest current tower footprint (0.35).
            // Every part of a decoration must remain outside legal tower-center space.
            int columns = Mathf.CeilToInt(bounds.width / .05f);
            int rows = Mathf.CeilToInt(bounds.height / .05f);
            for (int y = 0; y <= rows; y++)
                for (int x = 0; x <= columns; x++)
                {
                    var point = new Vector2(Mathf.Lerp(bounds.xMin, bounds.xMax, x / (float)columns),
                        Mathf.Lerp(bounds.yMin, bounds.yMax, y / (float)rows));
                    if (placement.Check(point, .35f, Array.Empty<TowerRuntime>()) == PlacementFailure.None)
                        return false;
                }
            return true;
        }

        private static float RectGap(Rect a, Rect b)
        {
            float dx = Mathf.Max(0, Mathf.Max(a.xMin - b.xMax, b.xMin - a.xMax));
            float dy = Mathf.Max(0, Mathf.Max(a.yMin - b.yMax, b.yMin - a.yMax));
            return Mathf.Sqrt(dx * dx + dy * dy);
        }

        private static bool SegmentIntersectsRect(Vector2 a, Vector2 b, Rect rect)
        {
            float t0 = 0, t1 = 1;
            var delta = b - a;
            return Clip(-delta.x, a.x - rect.xMin, ref t0, ref t1) &&
                Clip(delta.x, rect.xMax - a.x, ref t0, ref t1) &&
                Clip(-delta.y, a.y - rect.yMin, ref t0, ref t1) &&
                Clip(delta.y, rect.yMax - a.y, ref t0, ref t1);
        }

        private static bool Clip(float p, float q, ref float t0, ref float t1)
        {
            if (Mathf.Abs(p) < .000001f) return q >= 0;
            float ratio = q / p;
            if (p < 0) { if (ratio > t1) return false; t0 = Mathf.Max(t0, ratio); }
            else { if (ratio < t0) return false; t1 = Mathf.Min(t1, ratio); }
            return true;
        }

        private void ArtFitted(string name, Sprite sprite, Rect bounds, int order)
        {
            var item = new GameObject(name, typeof(SpriteRenderer));
            item.transform.SetParent(root.transform, false);
            item.transform.position = bounds.center;
            item.transform.localScale = new Vector3(bounds.width / sprite.bounds.size.x,
                bounds.height / sprite.bounds.size.y, 1);
            var renderer = item.GetComponent<SpriteRenderer>();
            renderer.sprite = sprite; renderer.sortingOrder = order;
        }

        private void Art(string name, Sprite sprite, Vector2 position, float width, int order)
        {
            if (sprite == null) return;
            var item = new GameObject(name, typeof(SpriteRenderer));
            item.transform.SetParent(root.transform, false);
            item.transform.position = position;
            M11PrototypeArt.FitWidth(item.transform, sprite, width);
            var renderer = item.GetComponent<SpriteRenderer>();
            renderer.sprite = sprite; renderer.sortingOrder = order;
        }

        private void Disc(string name, Sprite square, Vector2 position, float diameter, Color color, int order) =>
            Block(name, square, position, new Vector2(diameter, diameter), color, order);

        private void Block(string name, Sprite square, Vector2 position, Vector2 size, Color color, int order)
        {
            var item = new GameObject(name, typeof(SpriteRenderer));
            item.transform.SetParent(root.transform, false);
            item.transform.position = position; item.transform.localScale = size;
            var renderer = item.GetComponent<SpriteRenderer>();
            renderer.sprite = square; renderer.color = color; renderer.sortingOrder = order;
        }

        public void Clear()
        {
            if (root != null) { root.SetActive(false); Destroy(root); root = null; }
            if (roadMaterial != null) { Destroy(roadMaterial); roadMaterial = null; }
            if (surfaceMaterial != null) { Destroy(surfaceMaterial); surfaceMaterial = null; }
            Restore(routes); Restore(castle); Restore(obstacle);
            Restore(grass); Restore(center); Restore(border);
        }

        private void OnDestroy() => Clear();
    }
}

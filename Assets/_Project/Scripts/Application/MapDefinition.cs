using System;
using System.Collections.Generic;
using MedievalDefense.Domain;
using UnityEngine;

namespace MedievalDefense.Application
{
    [Serializable]
    public sealed class MapRouteDefinition
    {
        [SerializeField] private string routeId;
        [SerializeField] private Vector2[] waypoints;
        public string RouteId => routeId;
        public Vector2[] Waypoints => waypoints;
        public Route Build() => new Route(routeId, waypoints);
    }

    [CreateAssetMenu(menuName = "MedievalDefense/Map Definition")]
    public sealed class MapDefinition : ScriptableObject
    {
        [SerializeField] private string mapId;
        [SerializeField] private string regionId;
        [SerializeField] private Rect battlefield = new Rect(-2.55f, -3.35f, 5.1f, 7f);
        [SerializeField] private MapRouteDefinition[] routes;
        [SerializeField] private float roadHalfWidth = .25f;
        [SerializeField] private float spawnRadius = .4f;
        [SerializeField] private Vector2 castlePosition = new Vector2(0, 2.5f);
        [SerializeField] private float castleRadius = .55f;
        [SerializeField] private Rect[] obstacles = Array.Empty<Rect>();

        public string MapId => mapId;
        public string RegionId => regionId;
        public Rect Battlefield => battlefield;
        public MapRouteDefinition[] Routes => routes;
        public float RoadHalfWidth => roadHalfWidth;
        public float SpawnRadius => spawnRadius;
        public Vector2 CastlePosition => castlePosition;
        public float CastleRadius => castleRadius;
        public Rect[] Obstacles => obstacles;

        public void Validate(LevelDefinition level = null)
        {
            if (string.IsNullOrWhiteSpace(mapId) || string.IsNullOrWhiteSpace(regionId) ||
                !Finite(battlefield.xMin) || !Finite(battlefield.yMin) ||
                !Finite(battlefield.width) || !Finite(battlefield.height) ||
                battlefield.width <= 0 || battlefield.height <= 0 ||
                routes == null || routes.Length < 1 || routes.Length > 2 ||
                !Finite(roadHalfWidth) || roadHalfWidth <= 0 ||
                !Finite(spawnRadius) || spawnRadius <= 0 ||
                !Finite(castleRadius) || castleRadius <= 0 ||
                !Finite(castlePosition.x) || !Finite(castlePosition.y) ||
                !battlefield.Contains(castlePosition) || obstacles == null)
                throw new ArgumentException("Invalid map geometry.");

            var ids = new HashSet<string>();
            var built = new Route[routes.Length];
            for (int i = 0; i < routes.Length; i++)
            {
                if (routes[i] == null || !ids.Add(routes[i].RouteId) ||
                    routes[i].RouteId != (i == 0 ? "route_a" : "route_b"))
                    throw new ArgumentException("Invalid or duplicate map route identifier.");
                built[i] = routes[i].Build();
                if (built[i].TotalLength < 3 || built[i].End != castlePosition ||
                    !battlefield.Contains(built[i].Start))
                    throw new ArgumentException("Route spawn or castle is invalid.");
                for (int p = 0; p < built[i].PointCount; p++)
                {
                    var point = built[i].GetPoint(p);
                    if (point.x - roadHalfWidth < battlefield.xMin ||
                        point.x + roadHalfWidth > battlefield.xMax ||
                        point.y - roadHalfWidth < battlefield.yMin ||
                        point.y + roadHalfWidth > battlefield.yMax)
                        throw new ArgumentException("Road corridor lies outside the battlefield.");
                }
            }
            if (!CircleInside(castlePosition, castleRadius))
                throw new ArgumentException("Castle exclusion lies outside the battlefield.");
            foreach (var route in built)
                if (!CircleInside(route.Start, spawnRadius))
                    throw new ArgumentException("Spawn exclusion lies outside the battlefield.");
            for (int obstacleIndex = 0; obstacleIndex < obstacles.Length; obstacleIndex++)
            {
                var obstacle = obstacles[obstacleIndex];
                if (!Finite(obstacle.xMin) || !Finite(obstacle.yMin) ||
                    !Finite(obstacle.width) || !Finite(obstacle.height) ||
                    obstacle.width <= 0 || obstacle.height <= 0 ||
                    obstacle.xMin < battlefield.xMin || obstacle.xMax > battlefield.xMax ||
                    obstacle.yMin < battlefield.yMin || obstacle.yMax > battlefield.yMax)
                    throw new ArgumentException("Invalid obstacle.");
                if (TouchesCircle(obstacle, castlePosition, castleRadius))
                    throw new ArgumentException("Obstacle intersects the castle exclusion.");
                for (int r = 0; r < built.Length; r++)
                {
                    if (TouchesCircle(obstacle, built[r].Start, spawnRadius))
                        throw new ArgumentException("Obstacle intersects a spawn exclusion.");
                    for (int s = 0; s < built[r].SegmentCount; s++)
                        if (SegmentIntersectsRect(built[r].GetPoint(s), built[r].GetPoint(s + 1),
                            Rect.MinMaxRect(obstacle.xMin - roadHalfWidth, obstacle.yMin - roadHalfWidth,
                                obstacle.xMax + roadHalfWidth, obstacle.yMax + roadHalfWidth)))
                            throw new ArgumentException("Obstacle intersects a road corridor.");
                }
                for (int previous = 0; previous < obstacleIndex; previous++)
                    if (obstacle.Overlaps(obstacles[previous]))
                        throw new ArgumentException("Obstacles overlap.");
            }

            var placement = CreatePlacement();
            int legal = 0;
            for (float x = battlefield.xMin + .45f; x < battlefield.xMax - .45f; x += .45f)
                for (float y = battlefield.yMin + .45f; y < battlefield.yMax - .45f; y += .45f)
                    if (placement.Check(new Vector2(x, y), .18f, Array.Empty<TowerRuntime>()) == PlacementFailure.None)
                        legal++;
            if (legal < 8) throw new ArgumentException("Map has insufficient buildable space.");
            if (level == null) return;
            foreach (var wave in level.Waves)
            {
                if (wave == null || wave.Groups == null) throw new ArgumentException("Missing map wave.");
                foreach (var group in wave.Groups)
                    if (group == null || !ids.Contains(group.RouteId))
                        throw new ArgumentException("Wave references a missing map route.");
            }
        }

        public void BuildRoutes(out Route routeA, out Route routeB)
        {
            routeA = routes[0].Build();
            if (routes.Length == 2) { routeB = routes[1].Build(); return; }
            var points = new Vector2[routeA.PointCount];
            for (int i = 0; i < points.Length; i++) points[i] = routeA.GetPoint(i);
            routeB = new Route("route_b", points);
        }

        public PlacementValidator CreatePlacement()
        {
            BuildRoutes(out var a, out var b);
            var spawns = new PlacementCircle[routes.Length];
            for (int i = 0; i < spawns.Length; i++)
                spawns[i] = new PlacementCircle(i == 0 ? a.Start : b.Start, spawnRadius);
            return new PlacementValidator(battlefield, new[] { a, b }, roadHalfWidth,
                spawns, new PlacementCircle(castlePosition, castleRadius), obstacles);
        }

        private static bool Finite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);
        private bool CircleInside(Vector2 center, float radius) =>
            center.x - radius >= battlefield.xMin && center.x + radius <= battlefield.xMax &&
            center.y - radius >= battlefield.yMin && center.y + radius <= battlefield.yMax;
        private static bool TouchesCircle(Rect rect, Vector2 center, float radius)
        {
            var closest = new Vector2(Mathf.Clamp(center.x, rect.xMin, rect.xMax),
                Mathf.Clamp(center.y, rect.yMin, rect.yMax));
            return (closest - center).sqrMagnitude <= radius * radius;
        }
        private static bool SegmentIntersectsRect(Vector2 a, Vector2 b, Rect rect)
        {
            float start = 0, end = 1;
            Vector2 delta = b - a;
            return Clip(-delta.x, a.x - rect.xMin, ref start, ref end) &&
                Clip(delta.x, rect.xMax - a.x, ref start, ref end) &&
                Clip(-delta.y, a.y - rect.yMin, ref start, ref end) &&
                Clip(delta.y, rect.yMax - a.y, ref start, ref end);
        }
        private static bool Clip(float p, float q, ref float start, ref float end)
        {
            if (p == 0) return q >= 0;
            float t = q / p;
            if (p < 0) { if (t > end) return false; if (t > start) start = t; }
            else { if (t < start) return false; if (t < end) end = t; }
            return true;
        }
    }
}

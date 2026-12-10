using System;
using System.Collections.Generic;
using UnityEngine;

namespace MedievalDefense.Domain
{
    public readonly struct PlacementCircle
    {
        public readonly Vector2 Center;
        public readonly float Radius;
        public PlacementCircle(Vector2 center, float radius) { Center = center; Radius = radius; }
    }

    public enum PlacementFailure { None, InvalidInput, OutsideBattlefield, Road, Spawn, Castle, Obstacle, Tower }

    public sealed class PlacementValidator
    {
        public const float ContactTolerance = 0.0001f;
        private readonly Rect battlefield;
        private readonly Route[] routes;
        private readonly float roadHalfWidth;
        private readonly PlacementCircle[] spawnAreas;
        private readonly PlacementCircle castleArea;
        private readonly Rect[] obstacles;

        public PlacementValidator(Rect battlefield, Route[] routes, float roadHalfWidth,
            PlacementCircle[] spawnAreas, PlacementCircle castleArea, Rect[] obstacles)
        {
            if (!Finite(battlefield.xMin) || !Finite(battlefield.yMin) || !Finite(battlefield.xMax) ||
                !Finite(battlefield.yMax) || !Finite(battlefield.width) || !Finite(battlefield.height) ||
                battlefield.width <= 0 || battlefield.height <= 0)
                throw new ArgumentException("Invalid battlefield.", nameof(battlefield));
            if (routes == null || routes.Length == 0) throw new ArgumentException("Routes are required.", nameof(routes));
            foreach (var route in routes) if (route == null) throw new ArgumentException("Null route.", nameof(routes));
            if (!Finite(roadHalfWidth) || roadHalfWidth < 0) throw new ArgumentOutOfRangeException(nameof(roadHalfWidth));
            if (spawnAreas == null || obstacles == null) throw new ArgumentNullException(nameof(spawnAreas));
            foreach (var area in spawnAreas) ValidateCircle(area);
            ValidateCircle(castleArea);
            foreach (var obstacle in obstacles)
                if (!Finite(obstacle.xMin) || !Finite(obstacle.yMin) || !Finite(obstacle.xMax) ||
                    !Finite(obstacle.yMax) || !Finite(obstacle.width) || !Finite(obstacle.height) ||
                    obstacle.width <= 0 || obstacle.height <= 0)
                    throw new ArgumentException("Invalid obstacle.", nameof(obstacles));
            this.battlefield = battlefield; this.routes = (Route[])routes.Clone(); this.roadHalfWidth = roadHalfWidth;
            this.spawnAreas = (PlacementCircle[])spawnAreas.Clone(); this.castleArea = castleArea;
            this.obstacles = (Rect[])obstacles.Clone();
        }

        // Contact, including a 0.0001-world-unit tolerance, is invalid for every exclusion.
        public PlacementFailure Check(Vector2 center, float radius, IReadOnlyList<TowerRuntime> towers)
        {
            if (!Finite(center.x) || !Finite(center.y) || !Finite(radius) || radius <= 0 || towers == null)
                return PlacementFailure.InvalidInput;
            if (center.x - radius <= battlefield.xMin + ContactTolerance ||
                center.x + radius >= battlefield.xMax - ContactTolerance ||
                center.y - radius <= battlefield.yMin + ContactTolerance ||
                center.y + radius >= battlefield.yMax - ContactTolerance)
                return PlacementFailure.OutsideBattlefield;
            foreach (var route in routes)
                for (int i = 0; i < route.SegmentCount; i++)
                    if (NearSegment(center, route.GetPoint(i), route.GetPoint(i + 1), radius + roadHalfWidth))
                        return PlacementFailure.Road;
            foreach (var area in spawnAreas) if (Overlaps(center, radius, area)) return PlacementFailure.Spawn;
            if (Overlaps(center, radius, castleArea)) return PlacementFailure.Castle;
            foreach (var obstacle in obstacles)
            {
                var nearest = new Vector2(Mathf.Clamp(center.x, obstacle.xMin, obstacle.xMax),
                    Mathf.Clamp(center.y, obstacle.yMin, obstacle.yMax));
                if (Within(Vector2.SqrMagnitude(center - nearest), radius)) return PlacementFailure.Obstacle;
            }
            foreach (var tower in towers)
                if (tower.IsActive && Within(Vector2.SqrMagnitude(center - tower.Position), radius + tower.Stats.FootprintRadius))
                    return PlacementFailure.Tower;
            return PlacementFailure.None;
        }

        private static bool NearSegment(Vector2 point, Vector2 a, Vector2 b, float radius)
        {
            Vector2 ab = b - a;
            float t = Mathf.Clamp01(Vector2.Dot(point - a, ab) / ab.sqrMagnitude);
            return Within((point - (a + t * ab)).sqrMagnitude, radius);
        }
        private static bool Overlaps(Vector2 point, float radius, PlacementCircle circle) =>
            Within((point - circle.Center).sqrMagnitude, radius + circle.Radius);
        private static bool Within(float squaredDistance, float radius)
        {
            float limit = radius + ContactTolerance;
            return squaredDistance <= limit * limit;
        }
        private static void ValidateCircle(PlacementCircle circle)
        {
            if (!Finite(circle.Center.x) || !Finite(circle.Center.y) || !Finite(circle.Radius) || circle.Radius < 0)
                throw new ArgumentException("Invalid exclusion circle.");
        }
        private static bool Finite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);
    }
}

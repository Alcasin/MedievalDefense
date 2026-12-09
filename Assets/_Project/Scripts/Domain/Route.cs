using System;
using System.Collections.Generic;
using UnityEngine;

namespace MedievalDefense.Domain
{
    public sealed class Route
    {
        private readonly Vector2[] points;
        private readonly float[] segments;
        private readonly float[] cumulative;

        public string Id { get; }
        public int PointCount => points.Length;
        public int SegmentCount => segments.Length;
        public float TotalLength { get; }
        public Vector2 Start => points[0];
        public Vector2 End => points[points.Length - 1];

        public Route(string id, IEnumerable<Vector2> waypoints)
        {
            if (string.IsNullOrWhiteSpace(id)) throw new ArgumentException("Route identifier is required.", nameof(id));
            if (waypoints == null) throw new ArgumentNullException(nameof(waypoints));
            Id = id;
            var valid = new List<Vector2>();
            foreach (var point in waypoints)
            {
                if (!Finite(point.x) || !Finite(point.y)) throw new ArgumentException("Waypoints must be finite.", nameof(waypoints));
                if (valid.Count == 0 || point != valid[valid.Count - 1]) valid.Add(point);
            }
            if (valid.Count < 2) throw new ArgumentException("A route needs at least two distinct consecutive positions.", nameof(waypoints));
            points = valid.ToArray();
            segments = new float[points.Length - 1];
            cumulative = new float[points.Length];
            for (int i = 0; i < segments.Length; i++)
            {
                segments[i] = Vector2.Distance(points[i], points[i + 1]);
                if (!Finite(segments[i]) || segments[i] <= 0) throw new ArgumentException("Route length is invalid.", nameof(waypoints));
                cumulative[i + 1] = cumulative[i] + segments[i];
                if (!Finite(cumulative[i + 1])) throw new ArgumentException("Route length overflow.", nameof(waypoints));
            }
            TotalLength = cumulative[cumulative.Length - 1];
        }

        public Vector2 GetPoint(int index) => points[index];
        public float GetSegmentLength(int index) => segments[index];
        public float GetCumulativeDistance(int pointIndex) => cumulative[pointIndex];
        public float ClampDistance(float distance) => float.IsNaN(distance) ? 0f : Mathf.Clamp(distance, 0f, TotalLength);
        public float Remaining(float distance) => TotalLength - ClampDistance(distance);
        public bool IsComplete(float distance) => ClampDistance(distance) >= TotalLength;

        public Vector2 EvaluatePosition(float distance)
        {
            float d = ClampDistance(distance);
            if (d >= TotalLength) return End;
            int segment = FindSegment(d);
            return Vector2.Lerp(points[segment], points[segment + 1], (d - cumulative[segment]) / segments[segment]);
        }

        public Vector2 EvaluateDirection(float distance)
        {
            int segment = ClampDistance(distance) >= TotalLength ? segments.Length - 1 : FindSegment(ClampDistance(distance));
            return (points[segment + 1] - points[segment]) / segments[segment];
        }

        private int FindSegment(float distance)
        {
            int low = 0, high = segments.Length - 1;
            while (low < high)
            {
                int mid = (low + high) / 2;
                if (distance < cumulative[mid + 1]) high = mid;
                else low = mid + 1;
            }
            return low;
        }

        private static bool Finite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);
    }
}

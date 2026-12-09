using System;
using MedievalDefense.Domain;
using UnityEngine;

namespace MedievalDefense.Presentation
{
    public sealed class RouteAuthoring : MonoBehaviour
    {
        [SerializeField] private string routeId;
        [SerializeField] private Transform[] waypoints;
        [SerializeField] private Color gizmoColor = Color.yellow;

        public string RouteId => routeId;
        public Route BuildRoute()
        {
            if (waypoints == null) throw new InvalidOperationException("Route has no waypoints.");
            var positions = new Vector2[waypoints.Length];
            for (int i = 0; i < positions.Length; i++)
            {
                if (waypoints[i] == null) throw new InvalidOperationException("Route has a missing waypoint.");
                positions[i] = waypoints[i].position;
            }
            return new Route(routeId, positions);
        }

        private void OnDrawGizmos()
        {
            if (waypoints == null) return;
            Gizmos.color = gizmoColor;
            for (int i = 0; i < waypoints.Length; i++)
            {
                if (waypoints[i] == null) continue;
                Gizmos.DrawSphere(waypoints[i].position, 0.1f);
                if (i > 0 && waypoints[i - 1] != null) Gizmos.DrawLine(waypoints[i - 1].position, waypoints[i].position);
            }
        }
    }
}

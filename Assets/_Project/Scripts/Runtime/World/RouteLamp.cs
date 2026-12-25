using System.Collections.Generic;
using UnityEngine;

namespace GraveRobbers.World
{
    // Only nearby fixtures contribute real-time lighting. Fixtures remain visible in the mesh.
    internal sealed class RouteLamp : MonoBehaviour
    {
        static readonly List<RouteLamp> active = new();
        internal static void Place(Transform parent, Vector3 position, float range, float intensity)
        {
            if (!Application.isPlaying) return;
            var go = new GameObject("Route lamp anchor");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            var lamp = go.AddComponent<RouteLamp>();
            lamp.range = range;
            lamp.intensity = intensity;
            if (!LampBudget.Instance)
            {
                var budget = new GameObject("Local route lighting");
                budget.AddComponent<LampBudget>();
            }
        }

        internal float range;
        internal float intensity;
        internal static List<RouteLamp> Active => active;
        void OnEnable() => active.Add(this);
        void OnDisable() => active.Remove(this);
    }

}

using UnityEngine;

namespace GraveRobbers.Interaction
{
    // Truck-local path to a stance behind the swept door, before entering the seat.
    internal readonly struct BoardingApproach
    {
        readonly Vector3 origin, first, second, stance;
        readonly float firstTime, secondTime;
        internal readonly float Duration;

        public BoardingApproach(VehicleSeat seat, VehicleDoor door, Vector3 feet, bool alreadyOpen)
        {
            Transform truck = seat.Truck;
            origin = truck.InverseTransformPoint(feet);
            Vector3 hinge = truck.InverseTransformPoint(door.transform.position);
            Vector3 edge = truck.InverseTransformPoint(door.FreeEdge);
            float side = door.Left ? -1f : 1f;
            float radius = Vector2.Distance(new Vector2(hinge.x, hinge.z), new Vector2(edge.x, edge.z));
            stance = new Vector3(hinge.x + side * .52f, origin.y, hinge.z - radius - .2f);
            first = second = stance;
            if (alreadyOpen && origin.z > edge.z - .24f)
            {
                // Pass around the trailing edge before turning back towards the sill.
                float outer = hinge.x + side * (radius + .38f);
                first = new Vector3(outer, origin.y, origin.z);
                second = new Vector3(outer, origin.y, stance.z);
            }
            firstTime = StepTime(origin, first);
            secondTime = firstTime + StepTime(first, second);
            Duration = secondTime + StepTime(second, stance);
        }

        static float StepTime(Vector3 from, Vector3 to)
        {
            float metres = Vector3.Distance(from, to);
            return metres < .01f ? 0f : Mathf.Max(.18f, metres / 2.65f);
        }

        internal Vector3 Position(float remaining, Vector3 fallback, int foot = 0)
        {
            if (Duration <= 0) return fallback;
            float t = Duration - remaining;
            if (t < firstTime) return Step(origin, first, t, firstTime, foot);
            if (t < secondTime) return Step(first, second, t - firstTime, secondTime - firstTime, foot);
            return Step(second, stance, t - secondTime, Duration - secondTime, foot);
        }

        static Vector3 Step(Vector3 from, Vector3 to, float elapsed, float length, int foot)
        {
            if (length <= 0) return to;
            float t = Mathf.Clamp01(elapsed / length);
            if (foot == 0 || t <= 0 || t >= 1)
                return Vector3.Lerp(from, to, Mathf.SmoothStep(0, 1, t));

            // Alternate planted feet. Both finish at the stance before the reach.
            float distance = Vector3.Distance(from, to);
            int steps = Mathf.Max(2, Mathf.CeilToInt(distance / .32f) + 1);
            float phase = t * steps;
            int index = Mathf.FloorToInt(phase);
            bool swinging = (index % 2 == 0) == (foot < 0);
            float progress = index / (steps - 1f);
            float lift = 0f;
            if (swinging)
            {
                float swing = phase - index;
                float start = Mathf.Max(0, index - 1) / (steps - 1f);
                float end = Mathf.Min(steps - 1, index + 1) / (steps - 1f);
                progress = Mathf.SmoothStep(start, end, swing);
                lift = Mathf.Min(.075f, distance * .2f) * Mathf.Sin(Mathf.PI * swing);
            }
            return Vector3.Lerp(from, to, Mathf.SmoothStep(0, 1, progress)) + Vector3.up * lift;
        }
    }
}

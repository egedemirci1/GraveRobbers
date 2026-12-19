using UnityEngine;

namespace GraveRobbers.Interaction
{
    /// <summary>
    /// Swings a door around the pivot already stored on its transform, local Y only.
    /// </summary>
    public class VehicleDoor : MonoBehaviour
    {
        [System.Serializable]
        sealed class Curves { public float[] reach, swing; }
        static Curves _curves;
        Vector3 _handle, _inside, _normal;
        float _duration, _elapsed;
        public bool Moving => _elapsed < _duration;
        public float Reach => Moving ? Sample(_curves.reach, SwingPhase) : 0f;
        internal float SwingPhase => Moving ? Mathf.Clamp01(_elapsed / _duration) : 1f;
        internal Vector3 FreeEdge
        {
            get
            {
                Vector3 handle = Contact(false) - Normal * .075f;
                Vector3 along = Vector3.ProjectOnPlane(handle - transform.position, transform.up).normalized;
                return handle + along * .15f + transform.up * .055f;
            }
        }
        public Vector3 Contact(bool inside) => transform.TransformPoint(inside ? _inside : _handle);
        public Vector3 Normal => transform.TransformDirection(_normal);
        public bool Left { get; private set; }

        public bool CanReach(Vector3 feet, Quaternion facing, bool inside)
        {
            // The player may face the door sideways, and remote body yaw can lag
            // the camera. Selection already requires a direct ray hit. Measure
            // proximity to the handle from the torso axis for both peers.
            Vector3 contact = Contact(inside);
            Vector3 up = Vector3.up;
            float height = Mathf.Clamp(Vector3.Dot(contact - feet, up),
                inside ? .65f : .95f, inside ? 1.35f : 1.65f);
            return Vector3.Distance(contact, feet + up * height) <= (inside ? .95f : 1.05f);
        }

        static float Sample(float[] values, float phase)
        {
            float f = Mathf.Clamp01(phase) * (values.Length - 1);
            int i = (int)f;
            return Mathf.Lerp(values[i], values[Mathf.Min(i + 1, values.Length - 1)], f - i);
        }

        Transform _hinge;
        Quaternion _closed = Quaternion.identity;
        float _openAngle;
        float _angle;
        float _from;
        float _to;
        bool _open;

        public int Index { get; set; }
        public bool IsOpen => _open;
        Vector3 _closedCenter;
        public Vector3 ClosedCenter => transform.parent.TransformPoint(_closedCenter);
        public Vector3 InteractionPoint { get; private set; }

        public void Configure(Transform hinge, float openAngle, Transform truck)
        {
            if (_curves == null)
                _curves = JsonUtility.FromJson<Curves>(Resources.Load<TextAsset>("PickupDoor").text);
            _hinge = hinge;
            _closed = hinge.localRotation;
            _openAngle = openAngle;
            _angle = 0f;
            _from = 0f;
            _to = 0f;
            _duration = _elapsed = 0;
            _open = false;
            var renderer = GetComponent<Renderer>();
            InteractionPoint = renderer != null ? renderer.bounds.center : transform.position;
            _closedCenter = transform.parent.InverseTransformPoint(InteractionPoint);
            // Measured in metres from the pickup hinges. The rear right mesh is mirrored.
            Left = Vector3.Dot(transform.position - truck.position, truck.right) < 0;
            bool front = Vector3.Dot(transform.position - InteractionPoint, truck.forward) > .48f;
            Vector3 outwards = Left ? -truck.right : truck.right;
            _normal = transform.InverseTransformDirection(outwards);
            float depth = front ? (Left ? .905f : .89f) : (Left ? .695f : .655f);
            float drop = front && !Left ? .125f : .08f;
            _handle = transform.InverseTransformPoint(transform.position + outwards * .075f
                - truck.forward * depth - truck.up * drop);
            _inside = transform.InverseTransformPoint(transform.position - outwards * .105f
                - truck.forward * (front ? .43f : .34f) - truck.up * (drop + .085f));
        }

        public void SetOpen(bool open, float duration, float elapsed)
        {
            _open = open;
            _from = _angle;
            _to = open ? _openAngle : 0f;
            _duration = duration;
            _elapsed = elapsed;
            ApplySwing();
        }

        void ApplySwing()
        {
            // The Blender swing occupies frames 7..23 of 30. Leave the hand
            // approach intact and stretch the moving part through the release.
            float t = Mathf.InverseLerp(.23f, .92f, SwingPhase);
            // Opening eases into the stop. Closing gathers speed later in the pull.
            t += (_open ? .22f : -.18f) * t * (1f - t);
            float frame = Mathf.Lerp(7f, 23f, t);
            _angle = Mathf.Lerp(_from, _to, Moving ? Sample(_curves.swing, frame / 30f) : 1f);
            _hinge.localRotation = _closed * Quaternion.Euler(0f, _angle, 0f);
        }

        void Update()
        {
            if (_hinge == null)
                return;

            if (Moving)
            {
                _elapsed += Time.deltaTime;
                ApplySwing();
            }

            var renderer = GetComponent<Renderer>();
            if (renderer != null)
                InteractionPoint = renderer.bounds.center;
        }
    }
}

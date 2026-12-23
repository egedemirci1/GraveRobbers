using UnityEngine;

namespace GraveRobbers.Interaction
{
    internal sealed class VehicleIgnition : MonoBehaviour
    {
        // In pickup space, just below the gauge to the right of the steering wheel.
        static readonly Vector3 Socket = new(-.38f, 1.235f, .855f);
        static readonly Bounds Target = new(new Vector3(0, -.04f, -.065f), new Vector3(.11f, .18f, .125f));
        internal const float Duration = 1.04f, SwitchTime = .52f;
        const float RunAngle = -28f;
        Transform key, ring;
        Mesh socketMesh, keyMesh, ringMesh;
        Material metal, rubber, keyTag;

        internal bool Targeted(Transform eye, float obstacle)
        {
            var ray = new Ray(transform.InverseTransformPoint(eye.position) - Socket,
                transform.InverseTransformDirection(eye.forward));
            return Target.IntersectRay(ray, out float distance) && distance < Mathf.Min(1.2f, obstacle);
        }

        void Awake()
        {
            var socket = new GameObject("Ignition socket").transform;
            socket.SetParent(transform, false);
            socket.localPosition = Socket;
            key = new GameObject("Ignition key").transform;
            key.SetParent(socket, false);
            ring = new GameObject("Key ring").transform;
            ring.SetParent(socket, false);
            ring.localPosition = Vector3.back * .083f;
            var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            metal = new Material(shader) { color = new Color(.78f, .77f, .7f) };
            rubber = new Material(shader) { color = new Color(.12f, .115f, .11f) };
            keyTag = new Material(shader) { color = new Color(1f, .54f, .035f) };
            var shape = new ChestMesh();
            shape.Rod(rubber, Vector3.forward * .1f, Vector3.back * .02f, .035f, 16);
            shape.Rod(metal, Vector3.back * .018f, Vector3.back * .027f, .027f, 16);
            socketMesh = shape.Apply(socket);
            shape = new ChestMesh();
            shape.Block(metal, new(0, 0, -.04f), new(.016f, .007f, .035f));
            shape.Block(rubber, new(0, 0, -.068f), new(.05f, .019f, .043f), .006f);
            keyMesh = shape.Apply(key);
            shape = new ChestMesh();
            var center = Vector3.down * .023f;
            Vector3 last = center + Vector3.up * .022f;
            for (int i = 1; i <= 16; i++)
            {
                float angle = i * Mathf.PI / 8;
                var next = center + new Vector3(Mathf.Sin(angle), Mathf.Cos(angle), 0) * .022f;
                shape.Rod(metal, last, next, .0025f);
                last = next;
            }
            shape.Block(keyTag, new(0, -.074f, 0), new(.041f, .067f, .013f), .005f);
            shape.Rod(metal, new(0, -.048f, .008f), new(0, -.048f, -.008f), .005f);
            ringMesh = shape.Apply(ring);
        }

        static float Ease(float from, float to, float time) =>
            Mathf.SmoothStep(0, 1, Mathf.InverseLerp(from, to, time));

        internal void PoseDriver(Transform hand, float t, bool starting, bool running)
        {
            if (t < 0 || t >= Duration)
            {
                key.localRotation = Quaternion.Euler(0, 0, running ? RunAngle : 0f);
                ring.localRotation = Quaternion.identity;
                return;
            }

            // Turn past RUN into START, then let the spring return the key.
            float turn = Ease(.34f, SwitchTime, t);
            float angle = starting
                ? Mathf.Lerp(-58f * turn, RunAngle, Ease(.59f, .71f, t))
                : RunAngle * (1f - turn);
            key.localRotation = Quaternion.Euler(0, 0, angle);
            float swing = Mathf.Max(0f, t - .37f);
            float sway = Mathf.Sin(19f * swing) * Mathf.Exp(-4.5f * swing) * (1f - Ease(.85f, Duration, t));
            ring.localRotation = Quaternion.Euler(0, 0, (starting ? -19f : 14f) * sway);

            float reach = Ease(0, .32f, t) * (1f - Ease(.71f, Duration, t));
            if (reach <= 0f || !hand || !hand.parent || !hand.parent.parent) return;
            Transform elbow = hand.parent, shoulder = elbow.parent;
            Quaternion wheelPose = hand.rotation;
            Vector3 fingers = key.forward;
            Vector3 palm = -key.right;
            Vector3 grip = key.position - fingers * .068f;
            Vector3 target = grip + WeaponGrip.WristOffset(hand, fingers, palm);
            // Lift clear of the rim before sliding the hand onto the key.
            Vector3 arc = transform.TransformDirection(.035f, .035f, -.065f);
            Vector3 wrist = Vector3.Lerp(hand.position, target, reach) + arc * Mathf.Sin(Mathf.PI * reach);
            Vector3 pole = shoulder.position + transform.TransformDirection(.28f, -.42f, 0f);
            WeaponGrip.SolveTwoBone(shoulder, elbow, hand, wrist, Vector3.Lerp(elbow.position, pole, reach));
            // Share the key twist with the forearm while keeping the wrist on its solved path.
            Quaternion solved = elbow.rotation;
            HeirloomGrip.AlignArm(hand, palm, 0f);
            elbow.rotation = Quaternion.Slerp(solved, elbow.rotation, reach);
            WeaponGrip.PoseHand(hand, fingers, palm);
            hand.rotation = Quaternion.Slerp(wheelPose, hand.rotation, reach);
        }

        void OnDestroy()
        {
            Destroy(socketMesh);
            Destroy(keyMesh);
            Destroy(ringMesh);
            Destroy(metal);
            Destroy(rubber);
            Destroy(keyTag);
        }
    }
}

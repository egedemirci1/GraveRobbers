using UnityEngine;

namespace GraveRobbers.Interaction
{
    // Evaluated after CarryGrip, using the current animated carry pose as both endpoints.
    internal sealed class FuelPourPose
    {
        readonly LootItem _can;
        readonly Transform _left, _right;
        readonly LineRenderer _spout, _stream, _firstDrop, _lastDrop;
        readonly Material _fuel;
        static readonly Vector3 Mouth = new(-.1555f, .5685f, 0);
        static readonly Vector3 NeckAxis = new(-.4f, .916f, 0);

        public static LineRenderer AttachSpout(LootItem can)
        {
            var parts = can.GetComponentsInChildren<MeshRenderer>(true);
            Material rubber = null;
            foreach (var part in parts)
                if (part.name == "Seal") rubber = part.sharedMaterial;
            if (!rubber) return null;
            foreach (var part in parts)
                if (part.name.StartsWith("Cap")) part.enabled = false;
            var line = Tube(can, "Pour spout", rubber, .036f);
            line.useWorldSpace = false;
            SetSpout(line, RestTip);
            line.enabled = true;
            return line;
        }

        static Vector3 RestTip => Mouth + new Vector3(-.16f, .16f, 0);

        static void SetSpout(LineRenderer line, Vector3 tip)
        {
            Vector3 control = Mouth + NeckAxis * .12f;
            for (int i = 0; i < line.positionCount; i++)
            {
                float u = (float)i / (line.positionCount - 1);
                line.SetPosition(i, Vector3.Lerp(Vector3.Lerp(Mouth, control, u), Vector3.Lerp(control, tip, u), u));
            }
        }

        public FuelPourPose(Transform player, LootItem can)
        {
            _can = can;
            Transform model = player.Find("Character");
            if (model)
                foreach (Transform bone in model.GetComponentsInChildren<Transform>(true))
                {
                    if (bone.name == "hand.L") _left = bone;
                    if (bone.name == "hand.R") _right = bone;
                }
            _spout = can.FuelSpout;
            Material brass = null;
            foreach (var part in can.GetComponentsInChildren<MeshRenderer>(true))
                if (part.name == "Cap") brass = part.sharedMaterial;
            if (!_spout || !brass) return;
            _fuel = new Material(brass) { color = new Color(1f, .65f, .18f) };
            _fuel.mainTexture = null;
            _fuel.EnableKeyword("_EMISSION");
            _fuel.SetColor("_EmissionColor", new Color(.52f, .24f, .035f));
            _stream = Tube(can, "Fuel stream", _fuel, .016f);
            _firstDrop = Tube(can, "Fuel drop", _fuel, .009f);
            _lastDrop = Tube(can, "Last fuel drop", _fuel, .007f);
            _firstDrop.positionCount = _lastDrop.positionCount = 2;
        }

        static LineRenderer Tube(LootItem can, string name, Material material, float diameter)
        {
            var line = new GameObject(name).AddComponent<LineRenderer>();
            line.transform.SetParent(can.transform, false);
            line.useWorldSpace = true;
            line.sharedMaterial = material;
            line.widthMultiplier = diameter;
            line.numCornerVertices = 4;
            line.numCapVertices = 3;
            line.positionCount = 12;
            line.enabled = false;
            return line;
        }

        public void Release()
        {
            if (_spout) SetSpout(_spout, RestTip);
            if (_stream) Object.Destroy(_stream.gameObject);
            if (_firstDrop) Object.Destroy(_firstDrop.gameObject);
            if (_lastDrop) Object.Destroy(_lastDrop.gameObject);
            if (_fuel) Object.Destroy(_fuel);
        }

        static float Ease(float t, float a, float b) =>
            Mathf.SmoothStep(0, 1, Mathf.InverseLerp(a, b, t));

        public void Apply(Transform socket, float t, float start, float end, float duration)
        {
            float raise = Ease(t, .06f, start) * (1 - Ease(t, end, duration));
            float tip = Ease(t, .27f, start) * (1 - Ease(t, end, duration - .22f));
            float brace = Ease(t, 0, .65f) * (1 - Ease(t, end + .35f, duration));
            float flow = FuelFlow.Rate(t);
            Transform can = _can.transform;
            Vector3 scale = can.lossyScale;
            Quaternion facing = Quaternion.LookRotation(Vector3.ProjectOnPlane(-socket.forward, Vector3.up));
            Vector3 side = facing * Vector3.right;
            float pitch = 101f + 9f * Ease(t, start, end) + flow * Mathf.Sin(t * 7f) * 1.2f;
            // Turn the base across the torso so the long tank clears the chest.
            Quaternion rotation = Quaternion.Slerp(can.rotation, facing * Quaternion.Euler(pitch, 55f, 0), tip);
            Vector3 neck = Vector3.Scale(Mouth, scale);
            Vector3 goal = socket.position + socket.forward * .31f + Vector3.up * .13f + side * .018f;
            Vector3 mouth = Vector3.Lerp(can.TransformPoint(Mouth), goal, raise)
                + Vector3.up * (.11f * Mathf.Sin(raise * Mathf.PI));
            Vector3 origin = mouth - rotation * neck;

            // Slide the supporting hand around the lower edge before taking the weight.
            float angle = brace * Mathf.PI * .5f;
            Vector3 support = new Vector3(-.195f + .094f * (1 - Mathf.Cos(angle)),
                Mathf.Lerp(_can.leftPalm.y, .255f, brace), .052f + .028f * Mathf.Sin(angle));
            Vector3 normal = rotation * new Vector3(Mathf.Cos(angle), 0, -Mathf.Sin(angle));
            Vector3 fingers = rotation * Vector3.Slerp(Vector3.forward, Vector3.up, brace);
            fingers = Vector3.ProjectOnPlane(fingers, normal).normalized;
            Vector3 grip = rotation * Vector3.Scale(_can.rightPalm, scale)
                + CarryGrip.CanWrist(_right, rotation * Vector3.forward, rotation * Vector3.up);
            Vector3 palm = rotation * Vector3.Scale(support, scale)
                + CarryGrip.CanWrist(_left, fingers, normal);
            for (int i = 0; i < 4; i++)
            {
                origin += WeaponGrip.ReachCorrection(_left, origin + palm);
                origin += WeaponGrip.ReachCorrection(_right, origin + grip);
            }
            _can.PlaceAt(origin, rotation);
            WeaponGrip.FixedWrist(_right, origin + grip, rotation * Vector3.forward, rotation * Vector3.up, side);
            WeaponGrip.FixedWrist(_left, origin + palm, fingers, normal, -side);
            DrawFlow(socket, t, start, end);
        }

        void DrawFlow(Transform socket, float t, float start, float end)
        {
            if (!_spout || !_stream) return;
            // Keep the hose clear of the filler in the player's line of sight.
            Vector3 outlet = socket.position + socket.forward * .072f
                + Vector3.up * .17f - socket.right * .095f;
            float align = Ease(t, .64f, start) * (1 - Ease(t, end, end + .5f));
            Vector3 localTip = Vector3.Lerp(RestTip, _can.transform.InverseTransformPoint(outlet), align);
            SetSpout(_spout, localTip);
            Vector3 tip = _can.transform.TransformPoint(localTip);

            Vector3 target = socket.position + socket.forward * .009f;
            DrawDrop(_firstDrop, tip, target, t - FuelFlow.DropOne);
            DrawDrop(_lastDrop, tip, target, t - FuelFlow.DropTwo);
            float head = Mathf.Clamp01((t - FuelFlow.Start) / FuelFlow.Flight);
            float tail = Mathf.Clamp01((t - FuelFlow.Stop) / FuelFlow.Flight);
            _stream.enabled = head > tail;
            if (!_stream.enabled) return;

            // Sample the emission time halfway along the visible column.
            float emitted = t - (head + tail) * .5f * FuelFlow.Flight;
            _stream.widthMultiplier = .017f * Mathf.Sqrt(FuelFlow.Rate(emitted))
                * (1 + .06f * Mathf.Sin(emitted * 21));
            for (int i = 0; i < _stream.positionCount; i++)
            {
                float u = Mathf.Lerp(tail, head, (float)i / (_stream.positionCount - 1));
                _stream.SetPosition(i, FlightPoint(tip, target, u));
            }
        }

        static Vector3 FlightPoint(Vector3 tip, Vector3 target, float u) =>
            Vector3.Lerp(tip, target, u) - Physics.gravity * (.5f * FuelFlow.Flight * FuelFlow.Flight * u * (1 - u));

        static void DrawDrop(LineRenderer drop, Vector3 tip, Vector3 target, float age)
        {
            drop.enabled = age >= 0 && age < FuelFlow.Flight;
            if (!drop.enabled) return;
            float u = age / FuelFlow.Flight;
            drop.SetPosition(0, FlightPoint(tip, target, Mathf.Max(0, u - .07f)));
            drop.SetPosition(1, FlightPoint(tip, target, u));
        }
    }
}

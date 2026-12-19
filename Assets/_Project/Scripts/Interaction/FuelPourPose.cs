using System.Collections.Generic;
using UnityEngine;

namespace GraveRobbers.Interaction
{
    // Evaluated after CarryGrip, using the current animated carry pose as both endpoints.
    internal sealed class FuelPourPose
    {
        readonly LootItem _can;
        readonly Transform _left, _right;
        readonly List<Renderer> _cap = new();
        readonly LineRenderer _spout, _stream;
        readonly Material _fuel;
        static readonly Vector3 Mouth = new(-.1555f, .5685f, 0);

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
            Material rubber = null, brass = null;
            foreach (var part in can.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (part.name == "Seal") rubber = part.sharedMaterial;
                if (part.name == "Cap") brass = part.sharedMaterial;
                if (part.name.StartsWith("Cap") && part.enabled) _cap.Add(part);
            }
            if (!rubber || !brass) return;
            _fuel = new Material(brass) { color = new Color(1f, .65f, .18f) };
            _fuel.mainTexture = null;
            _spout = Tube("Pour spout", rubber, .036f);
            _stream = Tube("Fuel stream", _fuel, .016f);
        }

        LineRenderer Tube(string name, Material material, float diameter)
        {
            var line = new GameObject(name).AddComponent<LineRenderer>();
            line.transform.SetParent(_can.transform, false);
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
            foreach (var part in _cap) if (part) part.enabled = true;
            if (_spout) Object.Destroy(_spout.gameObject);
            if (_stream) Object.Destroy(_stream.gameObject);
            if (_fuel) Object.Destroy(_fuel);
        }

        static float Ease(float t, float a, float b) =>
            Mathf.SmoothStep(0, 1, Mathf.InverseLerp(a, b, t));

        public void Apply(Transform socket, float t, float start, float end, float duration)
        {
            float raise = Ease(t, .06f, start) * (1 - Ease(t, end, duration));
            float tip = Ease(t, .27f, start) * (1 - Ease(t, end, duration - .22f));
            float brace = Ease(t, 0, .65f) * (1 - Ease(t, end + .35f, duration));
            float flow = Ease(t, start, start + .14f) * (1 - Ease(t, end - .13f, end));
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
            DrawFlow(socket, origin + rotation * neck, rotation, t, flow, duration);
        }

        void DrawFlow(Transform socket, Vector3 mouth, Quaternion rotation, float t, float flow, float duration)
        {
            if (!_spout || !_stream) return;
            float extend = Ease(t, .18f, .54f) * (1 - Ease(t, duration - .54f, duration - .18f));
            foreach (var part in _cap) if (part) part.enabled = extend <= 0;
            _spout.enabled = extend > 0;
            _stream.enabled = flow > 0;
            Vector3 outlet = socket.position + socket.forward * .072f + Vector3.up * .055f;
            Vector3 axis = rotation * new Vector3(-.4f, .916f, 0);
            float align = Ease(t, .64f, 1.15f) * (1 - Ease(t, duration - 1, duration - .5f));
            Vector3 tip = Vector3.Lerp(mouth, Vector3.Lerp(mouth + axis * .14f, outlet, align), extend);
            Vector3 control = mouth + axis * (.12f * extend);
            _stream.widthMultiplier = .017f * flow * (1 + .06f * Mathf.Sin(t * 21));
            for (int i = 0; i < _spout.positionCount; i++)
            {
                float u = (float)i / (_spout.positionCount - 1);
                _spout.SetPosition(i, Vector3.Lerp(Vector3.Lerp(mouth, control, u), Vector3.Lerp(control, tip, u), u));
                _stream.SetPosition(i, Vector3.Lerp(tip, socket.position + socket.forward * .009f, u)
                    + Vector3.up * (.019f * 4 * u * (1 - u)));
            }
        }
    }
}

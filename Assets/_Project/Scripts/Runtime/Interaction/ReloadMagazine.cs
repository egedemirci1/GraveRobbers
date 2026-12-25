using System;
using System.Collections.Generic;
using GraveRobbers.World;
using UnityEngine;

namespace GraveRobbers.Interaction
{
    [DefaultExecutionOrder(1100)]
    internal sealed class ReloadMagazine : MonoBehaviour
    {
        const float DetachStart = .21f, DetachEnd = .75f;
        GameObject _prop;
        Material _material;
        Mesh _mesh;
        Renderer[] _mounted = Array.Empty<Renderer>();
        bool[] _mountedMasks = Array.Empty<bool>();
        Vector3 _socket, _size;
        bool _shell, _detached;
        int _lastPoseFrame = -1;

        void Awake()
        {
            var gun = GetComponent<LootItem>();
            string model = gun.name;
            _shell = model.Contains("Bennelli", StringComparison.OrdinalIgnoreCase);
            bool pistol = model.Contains("M1911", StringComparison.OrdinalIgnoreCase);
            bool uzi = model.Contains("Uzi", StringComparison.OrdinalIgnoreCase);
            bool belt = model.Contains("M249", StringComparison.OrdinalIgnoreCase) ||
                        model.Contains("M2_50cal", StringComparison.OrdinalIgnoreCase);
            bool shortBox = CarryGrip.IsM107(gun);
            _size = _shell ? new Vector3(.019f, .064f, .019f)
                : pistol ? new Vector3(.021f, .105f, .035f)
                : uzi ? new Vector3(.026f, .18f, .038f)
                : belt ? new Vector3(.115f, .10f, .14f)
                : new Vector3(.026f, shortBox ? .073f : .145f, .064f);

            Vector3 grip = gun.rightPalm;
            float forward = pistol || uzi ? .002f : shortBox ? .12f : .17f;
            _socket = grip + new Vector3(belt ? -.048f : 0f, _shell ? .021f : -.015f, -forward);

            var parts = new List<Renderer>();
            if (!_shell)
                foreach (var candidate in gun.GetComponentsInChildren<Renderer>(true))
                    if (IsMagazinePart(candidate.name) && candidate.transform != transform)
                        parts.Add(candidate);
            _mounted = parts.ToArray();
            _mountedMasks = new bool[_mounted.Length];
            for (int i = 0; i < _mounted.Length; i++)
                _mountedMasks[i] = _mounted[i].forceRenderingOff;

            var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            if (!shader) return;
            _material = new Material(shader) { color = _shell ? new Color(.43f,.10f,.07f) : new Color(.075f,.082f,.086f) };
            var shape = new RouteMesh();
            shape.Box(Vector3.zero, _size, Surface.Turf);
            shape.Box(Vector3.down * (_size.y * .49f),
                new Vector3(_size.x * 1.08f, .006f, _size.z * 1.05f), Surface.Turf);
            shape.Create(transform, _shell ? "Shell in hand" : "Magazine in hand", new[] { _material }, false);
            _prop = transform.GetChild(transform.childCount - 1).gameObject;
            _mesh = _prop.GetComponent<MeshFilter>().sharedMesh;
            _prop.SetActive(false);
        }

        static bool IsMagazinePart(string name) =>
            name.Equals("Mag", StringComparison.OrdinalIgnoreCase) ||
            name.StartsWith("Magazine", StringComparison.OrdinalIgnoreCase) ||
            name.StartsWith("mag_", StringComparison.OrdinalIgnoreCase);

        internal Vector3 Pose(float phase, out float gripWeight)
        {
            _lastPoseFrame = Time.frameCount;
            gripWeight = Ease(.07f, .22f, phase) * (1f - Ease(.75f, .93f, phase));
            float travel = Ease(DetachStart, .40f, phase) * (1f - Ease(.48f, DetachEnd, phase));
            Vector3 center = _socket + new Vector3(-.055f * travel, -.065f - .14f * travel, .035f * travel);
            Quaternion rotation = Quaternion.Euler(14f * travel, 0f, -14f * travel);
            bool detached = phase >= DetachStart && phase < DetachEnd;
            SetDetached(detached);
            if (_prop) _prop.transform.SetLocalPositionAndRotation(center, rotation);
            Vector3 grip = center + rotation * (Vector3.right * (_size.x * .5f));
            return transform.TransformPoint(grip);
        }

        static float Ease(float start, float end, float phase) =>
            Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(start, end, phase));

        void SetDetached(bool detached)
        {
            if (_detached == detached) return;
            _detached = detached;
            if (_prop) _prop.SetActive(detached);
            for (int i = 0; i < _mounted.Length; i++)
                if (_mounted[i]) _mounted[i].forceRenderingOff = detached || _mountedMasks[i];
        }

        void LateUpdate()
        {
            if (_lastPoseFrame != Time.frameCount) SetDetached(false);
        }

        void OnDisable() => SetDetached(false);

        void OnDestroy()
        {
            if (_mesh) Destroy(_mesh);
            if (_material) Destroy(_material);
        }
    }
}

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace GraveRobbers.World
{
    // Materials are shared across the entire route, including roadside props.
    internal enum Surface { Turf, Gravel, Road, Paint, Gold, Bark, Pine, Fir, Stone, Roof, Red, Light }

    internal sealed class RouteMesh
    {
        readonly List<Vector3> _vertices = new();
        readonly List<int>[] _faces;
        public RouteMesh()
        {
            _faces = new List<int>[System.Enum.GetValues(typeof(Surface)).Length];
            for (int i = 0; i < _faces.Length; i++) _faces[i] = new List<int>();
        }

        public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Surface surface)
        {
            int i = _vertices.Count;
            _vertices.Add(a); _vertices.Add(b); _vertices.Add(c); _vertices.Add(d);
            var faces = _faces[(int)surface];
            if (a != d) { faces.Add(i); faces.Add(i + 2); faces.Add(i + 3); }
            if (b != c) { faces.Add(i); faces.Add(i + 1); faces.Add(i + 2); }
        }

        public void Box(Vector3 center, Vector3 size, Surface surface, float yaw = 0)
        {
            var rotation = Quaternion.Euler(0, yaw, 0);
            Vector3 x = rotation * Vector3.right * (size.x * .5f);
            Vector3 z = rotation * Vector3.forward * (size.z * .5f);
            Vector3 y = Vector3.up * (size.y * .5f);
            var a = center - x - y - z;
            var b = center - x - y + z;
            var c = center + x - y + z;
            var d = center + x - y - z;
            var h = 2 * y;
            Quad(a + h, b + h, c + h, d + h, surface);
            Quad(d, c, b, a, surface);
            Quad(a, b, b + h, a + h, surface);
            Quad(b, c, c + h, b + h, surface);
            Quad(c, d, d + h, c + h, surface);
            Quad(d, a, a + h, d + h, surface);
        }

        public void Pine(Vector3 foot, float height, float width, Surface color)
        {
            Box(foot + Vector3.up * (height * .2f - .4f), new Vector3(.38f, height * .4f + 1, .38f), Surface.Bark);
            for (int layer = 0; layer < 3; layer++)
            {
                Vector3 center = foot + Vector3.up * (height * (.19f + .18f * layer));
                Vector3 top = center + Vector3.up * (height * .45f);
                float r = width * (1f - layer * .19f);
                for (int i = 0; i < 7; i++)
                {
                    float angle = (i + layer * .5f) * (2 * Mathf.PI / 7);
                    Vector3 a = center + new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle)) * r;
                    angle += 2 * Mathf.PI / 7;
                    Vector3 b = center + new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle)) * r;
                    Quad(a, top, top, b, color);
                }
            }
        }

        public void Create(Transform parent, string name, Material[] palette, bool solid)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var mesh = new Mesh { name = name, indexFormat = IndexFormat.UInt32 };
            mesh.SetVertices(_vertices);
            var materials = new List<Material>();
            foreach (var face in _faces)
                if (face.Count > 0) materials.Add(palette[System.Array.IndexOf(_faces, face)]);
            mesh.subMeshCount = materials.Count;
            int index = 0;
            foreach (var face in _faces)
                if (face.Count > 0) mesh.SetTriangles(face, index++, false);
            mesh.RecalculateBounds();
            mesh.RecalculateNormals();
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterials = materials.ToArray();
            if (solid) go.AddComponent<MeshCollider>().sharedMesh = mesh;
        }
    }
}

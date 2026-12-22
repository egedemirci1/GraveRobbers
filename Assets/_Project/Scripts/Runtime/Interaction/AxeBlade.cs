#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEngine;

namespace GraveRobbers.Interaction
{
    // Each section runs from the beard to the toe. Local X is blade thickness.
    internal static class AxeBlade
    {
        public static void Create(Transform parent, Material steel, Material polished)
        {
            const int segments = 10;
            var cheek = new List<Vector3>();
            var bevel = new List<Vector3>();
            var poll = new Vector3[segments+1];
            var neck = new Vector3[segments+1];
            var flare = new Vector3[segments+1];
            var shoulder = new Vector3[segments+1];
            var tip = new Vector3[segments+1];
            for (int i=0; i<=segments; i++)
            {
                float t = i/(float)segments;
                float arc = 4*t*(1-t);
                poll[i] = new(.029f, .412f+.097f*t, .012f);
                neck[i] = new(.022f, .419f+.088f*t, .056f+.008f*arc);
                flare[i] = new(.015f, .391f+.122f*t+.018f*arc, .087f+.024f*arc);
                shoulder[i] = new(.009f, .306f+.215f*t+.038f*arc, .100f+.046f*arc);
                tip[i] = new(.0005f, .278f+.252f*t, .128f+.049f*arc);
            }

            for (int i=0; i<segments; i++)
            {
                Strip(cheek,poll[i],poll[i+1],neck[i+1],neck[i]);
                Strip(cheek,neck[i],neck[i+1],flare[i+1],flare[i]);
                Strip(cheek,flare[i],flare[i+1],shoulder[i+1],shoulder[i]);
                Strip(bevel,shoulder[i],shoulder[i+1],tip[i+1],tip[i]);
                Quad(bevel,tip[i],tip[i+1],Mirror(tip[i+1]),Mirror(tip[i]));
                Quad(cheek,poll[i+1],poll[i],Mirror(poll[i]),Mirror(poll[i+1]));
            }
            Cap(cheek,poll[0],neck[0]);
            Cap(cheek,neck[0],flare[0]);
            Cap(cheek,flare[0],shoulder[0]);
            Cap(bevel,shoulder[0],tip[0]);
            Cap(cheek,shoulder[segments],flare[segments]);
            Cap(cheek,flare[segments],neck[segments]);
            Cap(cheek,neck[segments],poll[segments]);
            Cap(bevel,tip[segments],shoulder[segments]);
            Attach(parent,"Forged cheek",cheek,steel);
            Attach(parent,"Honed edge",bevel,polished);
        }

        static Vector3 Mirror(Vector3 v) => new(-v.x,v.y,v.z);

        static void Strip(List<Vector3> faces,Vector3 a,Vector3 b,Vector3 c,Vector3 d)
        {
            Quad(faces,a,b,c,d);
            Quad(faces,Mirror(d),Mirror(c),Mirror(b),Mirror(a));
        }

        static void Cap(List<Vector3> faces,Vector3 a,Vector3 b)
            => Quad(faces,a,b,Mirror(b),Mirror(a));

        static void Quad(List<Vector3> faces,Vector3 a,Vector3 b,Vector3 c,Vector3 d)
        {
            faces.Add(a);
            faces.Add(b);
            faces.Add(c);
            faces.Add(d);
        }

        internal static void Attach(Transform parent,string label,List<Vector3> points,Material material)
        {
            var part = new GameObject(label);
            part.transform.SetParent(parent,false);
            var mesh = new Mesh { name = label };
            mesh.SetVertices(points);
            var indices = new int[points.Count];
            for (int i=0; i<indices.Length; i++) indices[i] = i;
            mesh.SetIndices(indices,MeshTopology.Quads,0);
            mesh.RecalculateNormals();
            part.AddComponent<MeshFilter>().sharedMesh = mesh;
            part.AddComponent<MeshRenderer>().sharedMaterial = material;
        }
    }
}
#endif

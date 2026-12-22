#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEngine;

namespace GraveRobbers.Interaction
{
    // One mesh per moving piece. Group faces by finish instead of making an object per rivet.
    internal sealed class ChestMesh
    {
        readonly List<Vector3> points = new();
        readonly List<Vector2> coords = new();
        readonly List<Material> finishes = new();
        readonly List<List<int>> triangles = new();

        internal void Block(Material mat,Vector3 at,Vector3 size,float bevel=.002f,float pitch=0,float yaw=0)
        {
            float x=size.x*.5f, z=size.z*.5f;
            float r=Mathf.Min(bevel,Mathf.Min(x,z)*.45f);
            var path = new Vector2[]{
                new(-x+r,-z),new(x-r,-z),new(x,-z+r),new(x,z-r),
                new(x-r,z),new(-x+r,z),new(-x,z-r),new(-x,-z+r)};
            Extrude(mat,at,Quaternion.Euler(pitch,yaw,0),path,size.y,r);
        }

        internal void Rod(Material mat,Vector3 a,Vector3 b,float radius,int sides=8)
        {
            Vector3 axis = b-a;
            if (axis.sqrMagnitude<.0000001f) return;
            var path = new Vector2[sides];
            for (int i=0;i<sides;i++)
            {
                float t = Mathf.PI*2*i/sides;
                path[i] = new Vector2(Mathf.Cos(t),Mathf.Sin(t))*radius;
            }
            Extrude(mat,(a+b)*.5f,Quaternion.FromToRotation(Vector3.up,axis),path,axis.magnitude,radius*.16f);
        }

        internal void Spike(Material mat,float y,float height,float radius)
        {
            int group = finishes.IndexOf(mat);
            if (group<0)
            {
                group = finishes.Count;
                finishes.Add(mat);
                triangles.Add(new List<int>());
            }
            Vector3 Edge(int i) => new(radius*Mathf.Cos(i*Mathf.PI/4),y,radius*Mathf.Sin(i*Mathf.PI/4));
            for (int i=0;i<8;i++)
                Face(triangles[group],Edge(i),Vector3.up*(y+height),Edge(i+1));
        }

        internal void Ring(Material mat,Vector3 center,float radius,float thickness,int count=16)
        {
            Vector3 last = center+Vector3.right*radius;
            for (int i=1;i<=count;i++)
            {
                float a = 2*Mathf.PI*i/count;
                var point = center+new Vector3(Mathf.Cos(a),0,Mathf.Sin(a))*radius;
                Rod(mat,last,point,thickness,6);
                last = point;
            }
        }

        void Extrude(Material mat,Vector3 at,Quaternion rot,Vector2[] path,float height,float bevel)
        {
            int group=finishes.IndexOf(mat);
            if (group<0)
            {
                group=finishes.Count;
                finishes.Add(mat);
                triangles.Add(new List<int>());
            }
            var indices = triangles[group];
            float h=height*.5f, r=Mathf.Min(h*.4f,bevel);
            Vector3 Point(Vector2 v,float y,float inset)
            {
                float x=v.x-Mathf.Clamp(v.x,-inset,inset);
                float z=v.y-Mathf.Clamp(v.y,-inset,inset);
                return at+rot*new Vector3(x,y,z);
            }
            var top=at+rot*Vector3.up*h;
            var bottom=at-rot*Vector3.up*h;
            for (int i=0;i<path.Length;i++)
            {
                var a=path[i];
                var b=path[(i+1)%path.Length];
                var al=Point(a,-h+r,0); var bl=Point(b,-h+r,0);
                var ah=Point(a,h-r,0); var bh=Point(b,h-r,0);
                var ta=Point(a,h,r); var tb=Point(b,h,r);
                var ba=Point(a,-h,r); var bb=Point(b,-h,r);
                Face(indices,al,ah,bh,bl);
                Face(indices,ah,ta,tb,bh);
                Face(indices,ba,al,bl,bb);
                Face(indices,top,tb,ta);
                Face(indices,bottom,ba,bb);
            }
        }

        void Face(List<int> indices,Vector3 a,Vector3 b,Vector3 c,Vector3? d=null)
        {
            int i=points.Count;
            Vector3 normal=Vector3.Cross(b-a,c-a).normalized;
            void Add(Vector3 p)
            {
                points.Add(p);
                coords.Add(new Vector2(Mathf.Abs(normal.x)>.65f?p.z:p.x,
                    Mathf.Abs(normal.y)>.65f?p.z:p.y)*1.8f);
            }
            Add(a); Add(b); Add(c);
            indices.Add(i); indices.Add(i+1); indices.Add(i+2);
            if (d.HasValue)
            {
                Add(d.Value);
                indices.Add(i); indices.Add(i+2); indices.Add(i+3);
            }
        }

        internal Mesh Apply(Transform target)
        {
            var mesh=new Mesh { name=target.name };
            if (points.Count>65535) mesh.indexFormat=UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.SetVertices(points);
            mesh.SetUVs(0,coords);
            mesh.subMeshCount=finishes.Count;
            for(int i=0;i<finishes.Count;i++) mesh.SetTriangles(triangles[i],i);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            target.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
            target.gameObject.AddComponent<MeshRenderer>().sharedMaterials=finishes.ToArray();
            return mesh;
        }
    }
}
#endif

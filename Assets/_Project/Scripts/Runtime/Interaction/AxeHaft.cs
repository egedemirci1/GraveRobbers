#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEngine;

namespace GraveRobbers.Interaction
{
    internal static class AxeHaft
    {
        // The grip stays at the origin. The belly sweeps back under the head.
        static readonly AnimationCurve Bend = new(
            new(-.12f,-.039f),new(-.075f,-.017f),new(0,0),
            new(.095f,.013f),new(.19f,-.004f),new(.325f,-.052f),
            new(.385f,-.044f),new(.455f,-.012f),new(.52f,-.008f));

        public static void Create(Transform parent, Material wood, Material leather,
            Material iron, Material brass)
        {
            var shaft = new List<Vector3>();
            var wraps = new List<Vector3>();
            var collars = new List<Vector3>();
            var metal = new List<Vector3>();
            for (int i=0;i<40;i++)
            {
                float y = -.12f+i*.016f;
                Band(shaft,y,y+.016f,Width(y),Width(y+.016f));
            }
            for (int i=0;i<10;i++)
            {
                float y = -.088f+i*.018f;
                Band(wraps,y,y+.003f,.021f,.023f);
                Band(wraps,y+.003f,y+.016f,.023f,.023f);
                Band(wraps,y+.016f,y+.018f,.023f,.021f);
            }
            foreach (float y in new[]{-.096f,.092f,.379f})
                Band(collars,y,y+.008f,Width(y)+.004f,Width(y+.008f)+.004f);
            Band(metal,-.12f,-.102f,.025f,.023f);
            Band(metal,.388f,.419f,.022f,.029f);
            // Chamfered steel socket with a flat hammer end.
            Band(metal,.408f,.418f,.028f,.034f,true);
            Band(metal,.418f,.503f,.034f,.034f,true);
            Band(metal,.503f,.512f,.034f,.028f,true);
            AxeBlade.Attach(parent,"Swept hickory",shaft,wood);
            AxeBlade.Attach(parent,"Leather binding",wraps,leather);
            AxeBlade.Attach(parent,"Ferrules",collars,brass);
            AxeBlade.Attach(parent,"Socket and heel",metal,iron);
        }

        static float Width(float y) => .017f + .006f*Mathf.Clamp01((-y-.06f)/.06f)
            + .005f*Mathf.SmoothStep(0,1,(y-.25f)/.16f);

        static Vector3 Ring(float y,float radius,int i,bool socket)
        {
            float angle = (i+.5f)*Mathf.PI/6;
            float x = Mathf.Cos(angle);
            float z = Mathf.Sin(angle);
            if (socket)
                return new(radius*Mathf.Clamp(x*1.38f,-1,1),y,
                    -.032f+.058f*Mathf.Clamp(z*1.22f,-1,1));
            return new(x*radius,y,Bend.Evaluate(y)+z*radius*1.25f);
        }

        static void Band(List<Vector3> mesh,float a,float b,float r,float s,bool socket=false)
        {
            for (int i=0;i<12;i++)
            {
                var lo = Ring(a,r,i,socket);
                var hi = Ring(b,s,i,socket);
                var nextLo = Ring(a,r,i+1,socket);
                var nextHi = Ring(b,s,i+1,socket);
                mesh.Add(lo); mesh.Add(hi); mesh.Add(nextHi); mesh.Add(nextLo);
                if (a<=-.12f || socket && a==.408f) Cap(mesh,lo,nextLo,socket);
                if (b>=.5199f || socket && b==.512f) Cap(mesh,nextHi,hi,socket);
            }
        }

        static void Cap(List<Vector3> mesh,Vector3 a,Vector3 b,bool socket)
        {
            var c = new Vector3(0,a.y,socket ? -.032f : Bend.Evaluate(a.y));
            mesh.Add(c); mesh.Add(a); mesh.Add(b); mesh.Add(c);
        }
    }
}
#endif

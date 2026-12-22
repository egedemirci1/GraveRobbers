#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEngine;

namespace GraveRobbers.Interaction
{
    // Local geometry only. Each peer reconstructs the same mound from the hit count.
    internal sealed class GraveSoil : MonoBehaviour
    {
        const int Columns = 96, Rows = 60;
        readonly List<Vector3> vertices = new();
        readonly List<Vector2> uv = new();
        readonly List<int> ground = new(), clods = new(), stones = new();
        Mesh mesh;
        int shown = -1;
        float seed;
        System.Random random;
        float Rand() => (float)random.NextDouble();
        float Noise(float x,float z,float frequency) =>
            Mathf.PerlinNoise(seed+frequency*x,31.7f+frequency*z)-.5f;

        internal void Init(int index,Material dirt,Material loam,Material rock)
        {
            seed = 41.3f + index*7.75f;
            mesh = new Mesh { name = "Grave soil" };
            gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            gameObject.AddComponent<MeshRenderer>().sharedMaterials = new[]{dirt,loam,rock};
        }

        // The lid spans 2 x .84 m. Keep enough earth over the corners until exposed.
        float Height(float x,float z)
        {
            float dx = Mathf.Abs(x)-1;
            float dz = Mathf.Abs(z)-.42f;
            float outside = new Vector2(Mathf.Max(0,dx),Mathf.Max(0,dz)).magnitude;
            float coarse = Noise(x,z,3.6f);
            float grit = Noise(x,z,13)*.053f + Noise(x,z,30)*.026f;
            float edge = outside/(.48f+.22f*Noise(x,z,2)+.11f*coarse);
            float mound = .556f+.093f*coarse+grit+.085f*Mathf.Max(0,1-x*x-z*z*4);
            mound *= 1-Mathf.SmoothStep(0,1,edge);
            float removal = Mathf.Clamp01((shown/8f-.5f-.36f*x-.18f*Noise(x,z,2.4f)) * 4 + .5f);
            if (shown==0) removal = 0;
            if (shown==8) removal = 1;
            float bank = Mathf.SmoothStep(0,1,(outside-.025f)/.16f);
            float spoil = (.22f+.19f*coarse+grit)*bank*(1-Mathf.SmoothStep(0,1,edge));
            return Mathf.Lerp(mound,spoil,removal)-.012f;
        }

        internal void Show(int hits)
        {
            if (shown==hits) return;
            shown=hits;
            random = new System.Random((int)(seed*100));
            vertices.Clear(); uv.Clear(); ground.Clear(); clods.Clear(); stones.Clear();
            for (int j=0;j<=Rows;j++)
            for (int i=0;i<=Columns;i++)
            {
                float x = (i-Columns*.5f+(Rand()-.5f)*.56f)*.035f;
                float z = (j-Rows*.5f+(Rand()-.5f)*.56f)*.035f;
                float y = Height(x,z);
                vertices.Add(new(x,y,z));
                uv.Add(new(x+.23f*y,z+.31f*y));
                if (i==0 || j==0) continue;
                int d = vertices.Count-1, a = d-Columns-2;
                if (Mathf.Max(y,vertices[a].y,vertices[a+1].y,vertices[d-1].y)<=0) continue;
                Tri(ground,a,d-1,d);
                Tri(ground,a,d,a+1);
            }

            for (int i=0;i<450;i++)
            {
                float x=(Rand()-.5f)*3.12f, z=(Rand()-.5f)*1.94f;
                float y=Height(x,z);
                float r=.009f+.047f*Mathf.Pow(Rand(),2);
                bool stone = Rand()<.14f;
                if (y<0 && (Mathf.Abs(x)<1.04f && Mathf.Abs(z)<.46f || r>.028f)) continue;
                Lump(new(x,Mathf.Max(.001f,y),z),r,stone?stones:clods);
            }
            mesh.Clear();
            mesh.SetVertices(vertices);
            mesh.SetUVs(0,uv);
            mesh.subMeshCount=3;
            mesh.SetTriangles(ground,0);
            mesh.SetTriangles(clods,1);
            mesh.SetTriangles(stones,2);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
        }

        static void Tri(List<int> faces,int a,int b,int c)
        {
            faces.Add(a); faces.Add(b); faces.Add(c);
        }

        void Lump(Vector3 p,float r,List<int> faces)
        {
            int first=vertices.Count;
            float angle=Rand()*6.28f;
            for (int i=0;i<6;i++)
            {
                float a=angle+i*Mathf.PI/3;
                var v = p+r*new Vector3(Mathf.Cos(a)*(.8f+Rand()*.65f),Rand()*.38f,Mathf.Sin(a)*.84f);
                vertices.Add(v);
                uv.Add(new(v.x,v.z));
            }
            vertices.Add(p+new Vector3(.18f,.45f+Rand()*.58f,.1f)*r);
            vertices.Add(p-Vector3.up*r);
            uv.Add(new(p.x,p.z+r)); uv.Add(new(p.x,p.z-r));
            for (int i=0;i<6;i++)
            {
                Tri(faces,first+6,first+(i+1)%6,first+i);
                Tri(faces,first+7,first+i,first+(i+1)%6);
            }
        }

        void OnDestroy()
        {
            if (mesh) Destroy(mesh);
        }

        internal static Texture2D Grain()
        {
            const int size=256;
            var texture = new Texture2D(size,size,TextureFormat.RGB24,true) {name="Earth grain"};
            var pixels=new Color32[size*size];
            var rng=new System.Random(98);
            for (int i=0;i<pixels.Length;i++)
            {
                float x=(i%size)/(float)size, y=(i/size)/(float)size;
                float value=.52f+.28f*(float)rng.NextDouble();
                for (int f=4;f<=128;f*=2)
                {
                    float a=Mathf.Lerp(Mathf.PerlinNoise(x*f,y*f),Mathf.PerlinNoise((x-1)*f,y*f),x);
                    float b=Mathf.Lerp(Mathf.PerlinNoise(x*f,(y-1)*f),Mathf.PerlinNoise((x-1)*f,(y-1)*f),x);
                    value+=.32f*(Mathf.Lerp(a,b,y)-.5f);
                }
                pixels[i]=new Color(value,value,value);
            }
            texture.SetPixels32(pixels);
            texture.Apply(true,true);
            return texture;
        }
    }
}
#endif

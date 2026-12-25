using UnityEngine;
using static GraveRobbers.World.Surface;

namespace GraveRobbers.World
{
    // Metres from the truck centreline, with the road seam at z=25.
    // The existing Gameplay ground supplies the level driveable collider.
    internal sealed partial class DepartureYard
    {
        readonly RouteMesh solid = new();
        readonly RouteMesh detail = new();
        readonly RouteMesh landscape = new();
        readonly System.Random variation = new(1957);

        float Range(float a, float b) => Mathf.Lerp(a, b, (float)variation.NextDouble());

        public void Build(Transform parent, Material[] palette)
        {
            Forecourt();
            Garage();
            Pumps();
            Salvage();
            Perimeter();
            PowerLine();
            Approach(parent);
            YardLighting(parent);
            RackLights(parent);
            Block(7.5f,.58f,4.8f,2.12f,.1f,.78f,Bark);
            Trim(7.5f,.58f,4.405f,2.12f,.026f,.012f,Gold);
            foreach (float x in new[]{6.65f,8.35f})
                Block(x,.265f,4.8f,.16f,.53f,.66f,Roof);

            // Direct children follow the same cleanup path as other streamed meshes.
            int first = parent.childCount;
            solid.Create(parent, "Son Durak - structures", palette, true);
            detail.Create(parent, "Son Durak - fittings", palette, false);
            landscape.Create(parent, "Son Durak - grounds", palette, false);
            for (int i = first; i < parent.childCount; i++)
                parent.GetChild(i).localPosition = Vector3.back * 25;
            Interaction.TraderTerminal.Build(parent, new(2.5f,.35f,-39.4f), palette[(int)Roof]);
        }

        void Block(float x, float y, float z, float w, float h, float d, Surface s) =>
            solid.Box(new(x, y, z), new(w, h, d), s);

        void Trim(float x, float y, float z, float w, float h, float d, Surface s, float yaw = 0) =>
            detail.Box(new(x, y, z), new(w, h, d), s, yaw);

        void Beam(Vector3 a, Vector3 b, float width, Surface s)
        {
            var axis = (b - a).normalized;
            var u = Vector3.Cross(axis, Mathf.Abs(axis.y) > .95f ? Vector3.right : Vector3.up).normalized;
            var v = Vector3.Cross(axis, u);
            u *= width * .5f;
            v *= width * .5f;
            for (int i = 0; i < 4; i++)
            {
                detail.Quad(a+u-v, a+u+v, b+u+v, b+u-v, s);
                (u, v) = (v, -u);
            }
        }

        void Patch(float x, float y, float z, float w, float d, Surface s, float yaw = 0)
        {
            var rotation = Quaternion.Euler(0, yaw, 0);
            var a = rotation * Vector3.right * (w * .5f);
            var b = rotation * Vector3.forward * (d * .5f);
            var c = new Vector3(x, y, z);
            landscape.Quad(c-a-b, c-a+b, c+a+b, c+a-b, s);
        }

        void Forecourt()
        {
            Patch(6,.004f,0,50,50,Turf);
            Patch(6,.008f,0,42,29,Gravel);
            Patch(0,.009f,17,10.5f,16,Gravel);
            Patch(0,.014f,8,8.4f,34,Road);
            Patch(10,.012f,10,19,9,Stone);
            for (int i = 0; i < 480; i++)
            {
                float x = Range(-14,26), z = Range(-14,14);
                if (Mathf.Abs(x) < 4.3f && z > -9) continue;
                Patch(x,.017f,z,Range(.04f,.28f),Range(.08f,.55f),
                    z > 5 && x > 4 ? Gravel : i % 5 == 0 ? Bark : Stone,Range(0,180));
            }
            for (int sign = -1; sign <= 1; sign += 2)
            {
                Patch(sign*3.9f,.023f,18,.14f,14,Paint);
                for (int j = 0; j < 20; j++)
                    Patch(sign*.94f,.02f,-5+j*.9f,.25f,Range(.5f,.88f),Roof);
                for (int j = 0; j < 46; j++)
                {
                    float z = Range(-14,14);
                    Patch(6+sign*20.8f,.011f,z,Range(1,4),Range(.45f,1.7f),Gravel,Range(-25,25));
                }
                Patch(sign*.46f,.024f,7,.35f,1.65f,Paint,-sign*40);
            }
            Patch(0,.024f,5.72f,.36f,3.1f,Paint);
            for (int i = 0; i < 3; i++) Patch(0,.024f,12+i*5,.14f,2.8f,Gold);
            for (int i = 0; i < 5; i++) Patch(6+i*3,.024f,2,.1f,5,Paint);
        }

        void Fence(float x, float z, int spans, bool side)
        {
            float length = spans * 2.5f;
            Block(x,.73f,z,side ? .15f : length,1.46f,side ? length : .15f,Bark);
            for (int i = 0; i <= spans*6; i++)
            {
                float offset = i * 2.5f / 6 - length*.5f;
                float h = i%6 == 0 ? 1.97f : Range(1.48f,1.8f);
                float d = i%6 == 0 ? .35f : .19f;
                Trim(side ? x : x+offset,h*.5f,side ? z+offset : z,
                    side ? d : .39f,h,side ? .39f : d,i%6 == 0 ? Roof : Bark);
            }
        }

        void Perimeter()
        {
            Fence(-14,1,18,true);
            Fence(26,1,18,true);
            Fence(-12.75f,-21.5f,1,false);
            Fence(10.75f,-21.5f,12,false);
            Fence(-9,23.5f,4,false);
            Fence(15.5f,23.5f,9,false);
            for (int i = 0; i < 160; i++)
            {
                float x = Range(-23,35), z = Range(-29,24);
                if (i < 85) x = i%2 == 0 ? Range(-23,-15) : Range(27,35);
                else if (i < 130) z = Range(-31,-22);
                else { z = Range(21.5f,24); if (x > -6 && x < 6) continue; }
                float h = Range(5,16);
                if (z < -20 && Mathf.Abs(x+8)<5) continue;
                landscape.Pine(new(x,0,z), h, h*.21f, i%3 == 0 ? Fir : Pine);
            }
            Bank(new(-14,0,25), Vector3.back, 13);
            Bank(new(26,0,-27), Vector3.forward, 13);
            Bank(new(-4,0,-22), Vector3.right, 9);
            for (int i = 0; i < 190; i++)
            {
                float x = Range(-13,25), z = Range(-20,22);
                if (Mathf.Abs(x) < 6 || (x > -10 && x < 22 && Mathf.Abs(z) < 13)) continue;
                for (int j = -1; j <= 1; j++)
                    Beam(new(x,0,z),new(x+j*.19f,Range(.18f,.55f),z+.1f),.08f,i%2 == 0 ? Fir : Turf);
            }
        }

        void Bank(Vector3 start, Vector3 along, int segments)
        {
            var outward = Vector3.Cross(Vector3.up,along);
            var crest = start + outward*6 + Vector3.up*4;
            for (int i = 0; i < segments; i++)
            {
                var end = start + along*4;
                var next = end + outward*Range(5,9) + Vector3.up*Range(3,6);
                landscape.Quad(start,end,next,crest,Turf);
                start = end;
                crest = next;
            }
        }

        void PowerLine()
        {
            for (int z = -16; z <= 20; z += 18)
            {
                Block(-10,4,z,.27f,8,.27f,Bark);
                Trim(-10,7.6f,z,3,.17f,.2f,Bark);
                for (int j = -1; j <= 1; j += 2)
                {
                    float x = -10+j*1.23f;
                    Trim(x,7.77f,z,.15f,.36f,.15f,Stone);
                    if (z == -16) continue;
                    Vector3 last = new(x,7.9f,z);
                    for (int i = 1; i <= 12; i++)
                    {
                        Vector3 next = new(x,7.9f-Mathf.Sin(i*Mathf.PI/12)*1.32f,z-i*1.5f);
                        Beam(last,next,.045f,Roof);
                        last = next;
                    }
                }
            }
        }
    }
}

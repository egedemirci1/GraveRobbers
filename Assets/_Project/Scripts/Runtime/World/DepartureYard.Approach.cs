using UnityEngine;
using static GraveRobbers.World.Surface;

namespace GraveRobbers.World
{
    internal sealed partial class DepartureYard
    {
        // Yard coordinates. The generated meshes sit 25 m behind the route seam.
        internal static float TrailX(float z)
        {
            float t = Mathf.Clamp01((-z-32)/108);
            return -8 + 16*Mathf.Sin(t*Mathf.PI*2)*Mathf.Sin(t*Mathf.PI);
        }

        internal static Vector3 EquipmentStart(int slot)
        {
            // Four separate places in the aisle between the gun racks and the truck.
            float x = Bay(slot & 1) + ((slot & 2) == 0 ? -.9f : .9f);
            return new(x, .15f, CounterZ - 25f + 3.5f);
        }

        void Approach(Transform parent)
        {
            var rng = new System.Random(7183);
            float Next(float low,float high) => Mathf.Lerp(low,high,(float)rng.NextDouble());
            for (int z=-158;z< -8;z+=2)
            {
                float a = TrailX(z), b = TrailX(z+2);
                void Strip(RouteMesh mesh,float x,float width,float y,Surface material)
                {
                    mesh.Quad(new(a+x-width,y,z),new(b+x-width,y,z+2),
                        new(b+x+width,y,z+2),new(a+x+width,y,z),material);
                }
                if (z < -24) Strip(solid,0,24,-.025f,Turf);
                Strip(landscape,0,2.85f,.021f,Gravel);
                Strip(solid,0,2.45f,.026f,Road);
                for (int side=-1;side<=1;side+=2)
                {
                    Strip(landscape,side*1.05f,.14f,.029f,Roof);
                    if (z>=-30) continue;
                    float x = a+side*Next(5,17);
                    float h = Next(6,16);
                    landscape.Pine(new(x,0,z),h,h*.21f,side<0 ? Pine : Fir);
                    float edge = side*19;
                    solid.Quad(new(a+edge,0,z),new(b+edge,0,z+2),
                        new(b+edge+side*4,5,z+2),new(a+edge+side*4,5,z),Turf);
                    Block(a+edge,1.5f,z,2,4,3,Turf);
                }
            }
            Block(-8,1.5f,-157,48,4,2,Turf);
            for (int j=0;j<16;j++)
                landscape.Pine(new(-30+j*3,0,-154),Next(8,14),2.8f,Pine);
            foreach (int z in new[]{-133,-96,-57,-24})
            {
                float x = TrailX(z)+3.25f;
                Block(x,1.15f,z,.14f,2.3f,.14f,Bark);
                Trim(x,1.81f,z,1.48f,.78f,.13f,Roof);
                Trim(x,1.81f,z-.075f,1.39f,.69f,.03f,Pine);
                // Painted fuel pump and forward arrow on the incoming face.
                Trim(x-.28f,1.8f,z-.1f,.29f,.46f,.03f,Paint);
                Trim(x-.28f,1.9f,z-.12f,.2f,.13f,.02f,Roof);
                Trim(x-.07f,1.78f,z-.1f,.055f,.29f,.03f,Paint);
                Trim(x+.3f,1.8f,z-.1f,.065f,.45f,.03f,Gold);
                for (int s=-1;s<=1;s+=2)
                    Beam(new(x+.3f,2,z-.11f),new(x+.3f+s*.17f,1.82f,z-.11f),.065f,Gold);
                if (z!= -24) continue;
                Trim(x,2.35f,z,.34f,.24f,.34f,Surface.Light);
                var lamp = new GameObject("Arrival lantern").AddComponent<UnityEngine.Light>();
                lamp.transform.SetParent(parent,false);
                lamp.transform.localPosition = new(x,2.4f,z-25);
                lamp.color = new(1,.64f,.3f);
                lamp.range = 12;
                lamp.intensity = 6;
            }
        }
    }
}

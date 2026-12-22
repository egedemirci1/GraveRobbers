using UnityEngine;
using static GraveRobbers.World.Surface;

namespace GraveRobbers.World
{
    internal sealed partial class DepartureYard
    {
        void Salvage()
        {
            // Keep the front of the loading shed open for players approaching the racks.
            for (int i = 0; i < 5; i++)
            {
                float x = -5+i*5;
                Block(x,1.85f,-12,.25f,3.7f,.25f,Bark);
                Block(x,2,-17,.25f,4,.25f,Bark);
                for (int j = -1; j <= 1; j+=2)
                    Beam(new(x,2.62f,-12),new(x+j*.93f,3.56f,-12),.16f,Bark);
            }
            Block(5,1.95f,-17,20,3.9f,.16f,Pine);
            Trim(5,3.58f,-12,21,.28f,.3f,Bark);
            Trim(5,3.86f,-14.5f,21.6f,.3f,6.6f,Roof);
            Trim(5,3.79f,-11.19f,21.6f,.18f,.1f,Red);
            for (int i = 0; i < 4; i++)
            {
                float x = -2.5f+i*5;
                Trim(x,3.47f,-12,1.68f,.1f,.34f,Surface.Light);
                Rack(i);
                Window(x,2.45f,-16.88f,3.2f,1.08f,1);
            }

            for (int i = 0; i < 6; i++)
            {
                float x = 17+i*1.24f;
                float h = Range(1.04f,1.68f);
                Block(x,h/2,-13,.84f,h,.34f,Stone);
                Trim(x,h,-13,.66f,.27f,.33f,Stone);
                Trim(x,.12f,-13,1.09f,.24f,.59f,Roof);
                for (int j = 0; j < 3; j++)
                    Trim(x,h-.27f-j*.13f,-12.82f,.5f-j*.09f,.043f,.04f,Roof);
            }
            for (int i = 0; i < 3; i++)
            {
                Crate(21+i*1.55f,0,10);
                Crate(-9-i*1.55f,0,9);
                Crate(-8-i*1.55f,0,-13);
            }
            Crate(22.55f,1.27f,10);
            Crate(-10.55f,1.27f,9);
            Coffin(-8.7f,1.27f,-13);
        }

        void Coffin(float x,float y,float z)
        {
            Vector3[] outline =
            {
                new(-1.13f,0,-.28f),new(-1.13f,0,.28f),new(-.57f,0,.55f),
                new(1.12f,0,.28f),new(1.12f,0,-.28f),new(-.57f,0,-.55f)
            };
            Vector3 center = new(x,y,z);
            Vector3 up = Vector3.up*.53f;
            for (int i = 0; i < outline.Length; i++)
            {
                var a = center+outline[i];
                var b = center+outline[(i+1)%outline.Length];
                detail.Quad(a,a+up,b+up,b,Bark);
                detail.Quad(center+up,a+up,b+up,center+up,Bark);
                Beam(a+up,b+up,.045f,Gold);
                Beam(a,b,.045f,Roof);
            }
            Trim(x-.54f,y+.53f,z,.11f,.04f,.68f,Gold);
            Trim(x+.61f,y+.53f,z,.11f,.04f,.53f,Gold);
            Trim(x,y+.54f,z,.44f,.04f,.28f,Paint);
        }

        void Crate(float x,float y,float z)
        {
            Block(x,y+.62f,z,1.38f,1.24f,1.32f,Bark);
            for (int side = -1; side <= 1; side+=2)
            {
                Trim(x+side*.56f,y+.64f,z,.11f,1.26f,1.37f,Roof);
                Beam(new(x-.56f,y+.1f,z+side*.68f),new(x+.56f,y+1.16f,z+side*.68f),.11f,Stone);
            }
        }
    }
}

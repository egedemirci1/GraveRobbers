using UnityEngine;
using static GraveRobbers.World.Surface;

namespace GraveRobbers.World
{
    internal sealed partial class DepartureYard
    {
        void Garage()
        {
            Block(13,2.2f,17.5f,15,4.4f,7,Fir);
            Trim(13,.46f,13.96f,15.15f,.92f,.22f,Stone);
            for (int i = 0; i <= 50; i++)
                Trim(5.5f+i*.3f,2.64f,13.98f,.045f,3.4f,.11f,Pine);
            foreach (float x in new[]{5.6f,12.4f,20.4f})
                Trim(x,2.2f,13.87f,.24f,4.4f,.28f,Paint);

            // Corrugated gable with a deep eave over the shop.
            Vector3 ridge = new(13,6.65f,12.55f);
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 edge = ridge + new Vector3(8.3f*side,-2.35f,0);
                var depth = Vector3.forward*9.2f;
                var a = side < 0 ? edge : ridge;
                var b = side < 0 ? ridge : edge;
                detail.Quad(a,a+depth,b+depth,b,Red);
                detail.Quad(b,b+depth,a+depth,a,Bark);
                for (int i = 0; i < 24; i++)
                    Beam(a+depth*i/24,b+depth*i/24,.075f,Red);
                Beam(a,b,.25f,Paint);
                Beam(edge,edge+depth,.24f,Roof);
                Beam(edge+Vector3.right*side*-2.7f,ridge+Vector3.down*2.28f,.17f,Bark);
            }
            detail.Quad(new(5,4.3f,13),new(13,6.65f,13),new(13,6.65f,13),new(21,4.3f,13),Pine);
            Trim(13,4.25f,12.55f,16.5f,.3f,.3f,Bark);
            Trim(13,4.94f,12.32f,10.3f,1.64f,.26f,Paint);
            Trim(13,4.94f,12.16f,10.04f,1.42f,.1f,Red);
            Lettering("SON DURAK",13,4.94f,12.09f,.166f,Paint);
            for (int i = 0; i < 3; i++)
            {
                float x = 9+i*4;
                Beam(new(x,5.6f,12.32f),new(x,5.88f,11.68f),.08f,Roof);
                Trim(x,5.86f,11.68f,.5f,.14f,.32f,Roof);
                Trim(x,5.77f,11.68f,.39f,.06f,.24f,Surface.Light);
            }

            // Shutter, inset office and service windows.
            Trim(9,1.94f,13.77f,5.98f,3.88f,.3f,Roof);
            for (int i = 0; i < 17; i++)
                Trim(9,.2f+i*.2f,13.58f,5.56f,.18f,.14f,Stone);
            Trim(9,.97f,13.49f,5.56f,.35f,.055f,Red);
            for (int i = 0; i < 4; i++) Window(7.05f+i*1.3f,2.42f,13.46f,1.05f,.54f);
            Trim(14,1.44f,13.74f,1.74f,2.88f,.32f,Paint);
            Trim(14,1.36f,13.55f,1.5f,2.72f,.1f,Red);
            Window(14,1.89f,13.45f,1.17f,1.17f);
            Trim(14.55f,1.15f,13.38f,.15f,.15f,.18f,Gold);
            Window(17.65f,2.05f,13.69f,4.21f,1.97f);
            Trim(17.65f,1.06f,13.48f,4.52f,.15f,.48f,Paint);
            Block(16.4f,.09f,13,7.9f,.18f,2,Stone);
            Trim(18,6,19,1.12f,3,1.04f,Bark);
            Trim(18,7.52f,19,1.34f,.26f,1.27f,Roof);
        }

        void Window(float x,float y,float z,float w,float h,int facing = -1)
        {
            Trim(x,y,z,w,h,.11f,Roof);
            Trim(x,y,z+facing*.06f,w-.14f,h-.14f,.06f,Surface.Light);
            Trim(x,y,z+facing*.1f,w,.06f,.07f,Bark);
            int count = Mathf.Max(2,Mathf.RoundToInt(w));
            for (int i = 1; i < count; i++)
                Trim(x-w*.5f+w*i/count,y,z+facing*.1f,.07f,h,.07f,Bark);
        }

        void Pumps()
        {
            Block(9,.11f,7.9f,6.3f,.22f,1.72f,Stone);
            for (int i = -1; i <= 1; i+=2)
            {
                float x = 9+i*1.62f;
                Block(x,.88f,7.9f,.91f,1.36f,.7f,Red);
                Block(x,1.83f,7.9f,1.03f,.87f,.79f,Paint);
                Trim(x,2.3f,7.9f,1.1f,.14f,.86f,Red);
                Trim(x,1.9f,7.48f,.87f,.43f,.07f,Roof);
                for (int j = -2; j <= 2; j++)
                    Trim(x+j*.14f,1.91f,7.43f,.084f,.21f,.04f,Surface.Light);
                Trim(x,1.03f,7.53f,.46f,.46f,.08f,Gold);
                Vector3 p = new(x+.45f,2,7.83f);
                foreach (var q in new[]{new Vector3(x+.85f,1.68f,7.83f),new(x+.9f,.67f,7.83f),
                    new(x+.72f,.49f,7.63f),new(x+.6f,.62f,7.49f),new(x+.56f,1.41f,7.49f)})
                {
                    Beam(p,q,.07f,Roof);
                    p = q;
                }
                Beam(p,p+new Vector3(-.17f,.24f,0),.13f,Pine);
                Block(9+2.87f*i,.61f,7.86f,.18f,1.22f,.18f,Gold);
            }
            // Low crash rail keeps the garage sign visible from the spawn points.
            for (int i = -1; i <= 1; i+=2)
                Block(9+2.55f*i,.64f,8.55f,.12f,.86f,.12f,Red);
            Block(9,1.07f,8.55f,5.2f,.12f,.12f,Red);

            Block(-6.6f,3,12,.34f,6,.34f,Red);
            Block(-6.6f,.61f,12,.64f,1.22f,.64f,Stone);
            Trim(-6.6f,5.58f,12,5.5f,1.68f,.49f,Paint);
            Trim(-6.6f,5.58f,11.74f,5.31f,1.51f,.14f,Red);
            Lettering("BENZİN",-6.6f,5.48f,11.65f,.134f,Paint);
            Trim(-6.6f,3.84f,12,3.6f,1.12f,.26f,Pine);
            Trim(-6.6f,3.84f,11.84f,2.5f,.16f,.11f,Gold);
            for (int i = -1; i <= 1; i+=2)
                Beam(new(-5.3f,3.84f,11.84f),new(-5.88f,3.84f+i*.38f,11.84f),.16f,Gold);
        }

        // Raised enamel lettering without a runtime font or canvas.
        void Lettering(string label,float x,float y,float z,float unit,Surface color)
        {
            x -= (label.Length*6-2)*unit*.5f;
            foreach (char c in label)
            {
                int[] glyph = c switch
                {
                    'S' => new[]{15,16,16,14,1,1,30},
                    'O' => new[]{14,17,17,17,17,17,14},
                    'N' => new[]{17,25,25,21,19,19,17},
                    'D' => new[]{30,17,17,17,17,17,30},
                    'U' => new[]{17,17,17,17,17,17,14},
                    'R' => new[]{30,17,17,30,20,18,17},
                    'A' => new[]{14,17,17,31,17,17,17},
                    'K' => new[]{17,18,20,24,20,18,17},
                    'B' => new[]{30,17,17,30,17,17,30},
                    'E' => new[]{31,16,16,30,16,16,31},
                    'Z' => new[]{31,1,2,4,8,16,31},
                    'İ' => new[]{4,0,14,4,4,4,14},
                    _ => System.Array.Empty<int>()
                };
                for (int row = 0; row < glyph.Length; row++)
                for (int j = 0; j < 5; j++)
                    if ((glyph[row] & (16 >> j)) != 0)
                        Trim(x+j*unit,y+(3-row)*unit,z,unit,unit,.06f,color);
                x += 6*unit;
            }
        }
    }
}

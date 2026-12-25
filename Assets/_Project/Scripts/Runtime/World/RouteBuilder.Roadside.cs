using UnityEngine;
using static GraveRobbers.World.Surface;

namespace GraveRobbers.World
{
    internal sealed partial class RouteBuilder
    {
        // Local X points away from the bypass. Keep the entire front bay open to the road.
        void BuildRoadside()
        {
            int side = _layout.SiteSide;
            Vector3 origin = Point(_layout.SiteX, RouteLayout.SiteZ);
            bool shop = _layout.Workshop;
            Vector3 P(float x,float y,float z) => origin+new Vector3(x*side,y,z);
            void Box(float x,float y,float z,float w,float h,float d,Surface color) =>
                _props.Box(P(x,y,z),new Vector3(w,h,d),color);
            void Trim(float x,float y,float z,float w,float h,float d,Surface color) =>
                _detail.Box(P(x,y,z),new Vector3(w,h,d),color);

            float length = shop ? 6 : 4;
            float height = shop ? 4.6f : 3.2f;
            Surface wall = shop ? Red : Fir;
            Box(.5f,-.07f,0,6.2f,.22f,length*2,Stone);
            Box(3.5f,height/2,0,.2f,height,length*2,wall);
            for (int s=-1;s<=1;s+=2)
            {
                Box(.5f,height/2,s*length,6,height,.18f,wall);
                Box(-2.45f,height/2,s*(length-.2f),.24f,height,.24f,Bark);
                Box(-2.45f,height/2,s*(length-1),.16f,height,1.8f,wall);
                Trim(.5f,1.75f,s*(length+.12f),3,1.3f,.08f,Roof);
                for (int i=-1;i<=1;i++)
                    Trim(.5f+i*.93f,1.75f,s*(length+.17f),.83f,1.12f,.04f,Surface.Light);
                Trim(-2.6f,1.55f,s*(length-1),.14f,.24f,.34f,Surface.Light);
            }
            Box(.3f,height,0,7.4f,.27f,length*2+1,Roof);
            Trim(-3.42f,height,0,.1f,.18f,length*2+1,Gold);
            Box(-2.45f,height-.34f,0,.2f,.6f,length*2,wall);
            if (shop)
            {
                Box(2.6f,.48f,0,1.45f,.96f,8,Roof);
                Trim(2.6f,1,0,1.6f,.1f,8.2f,Stone);
                for (int i=-2;i<=2;i++)
                {
                    Box(2.5f,1.31f,i*1.5f,.65f,.55f,.87f,i%2==0 ? Red : Gold);
                    Trim(2.13f,1.32f,i*1.5f,.08f,.09f,.42f,Roof);
                }
                for (int i=-1;i<=1;i++)
                    Trim(.25f,.046f,3*i,5,.01f,.1f,Paint);
                Box(2,height+1,4,.72f,2.4f,.72f,Stone);
                Box(2,height+2.2f,4,.92f,.22f,.92f,Roof);
            }
            else
            {
                // Ranger shelter with a raised roof, benches and a radio mast.
                for (int i=1;i<=3;i++)
                    Box(.3f,height+.28f*i,0,7.3f-i*1.8f,.3f,8.75f,Roof);
                Box(2.8f,.49f,0,1,.9f,5.7f,Bark);
                Box(2.8f,1.28f,0,.7f,.56f,1.1f,Roof);
                Trim(2.43f,1.3f,0,.05f,.22f,.65f,Gold);
                for (int s=-1;s<=1;s+=2)
                    Box(-.25f,.31f,2.85f*s,3,.5f,.78f,Bark);
                Box(2,4,3,.15f,8,.15f,Stone);
                for (int i=0;i<3;i++)
                    Trim(2,6+i*.65f,3,.12f,.08f,2.8f-i*.55f,Stone);
                Trim(2,8,3,.23f,.3f,.23f,Surface.Light);
            }
        }
    }
}

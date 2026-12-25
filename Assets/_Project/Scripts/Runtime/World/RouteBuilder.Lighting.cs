using UnityEngine;
using static GraveRobbers.World.Surface;

namespace GraveRobbers.World
{
    internal sealed partial class RouteBuilder
    {
        void RoadLighting(Transform parent)
        {
            if (_section.HasStation)
            {
                Vector3 station = Point(_layout.Spine(RouteLayout.Station) + 16, RouteLayout.Station);
                for (int side = -1; side <= 1; side += 2)
                for (int end = -1; end <= 1; end += 2)
                {
                    Vector3 foot = station + new Vector3(side*6.5f,0,end*8.8f);
                    _props.Box(foot+Vector3.up*2.3f,new(.18f,4.6f,.18f),Roof);
                    Vector3 head = foot+new Vector3(-side*.5f,4.55f,0);
                    _props.Box(head,new(1.2f,.18f,.5f),Roof);
                    _detail.Box(head+Vector3.down*.12f,new(.95f,.07f,.38f),Surface.Light);
                    RouteLamp.Place(parent,head+Vector3.down*.22f,13,5);
                }
            }
            for (int z = 24; z < RouteLayout.End - 8; z += 48)
            {
                if ((_section.Fork && Mathf.Abs(z - RouteLayout.SiteZ) < 22) ||
                    (_section.HasStation && z > 430)) continue;
                int side = (z / 48) % 2 == 0 ? 1 : -1;
                float x = _layout.Lane(z,side) + side * 6.7f;
                Vector3 p = Point(x,z);
                _props.Box(p+Vector3.up*.12f,new(.48f,.24f,.48f),Stone);
                _props.Box(p+Vector3.up*2.1f,new(.14f,4.2f,.14f),Roof);
                _props.Box(p+new Vector3(-side*.55f,4.13f,0),new(1.2f,.13f,.14f),Roof);
                Vector3 head = p+new Vector3(-side*1.05f,4.04f,0);
                _props.Box(head,new(.66f,.16f,.42f),Roof);
                _detail.Box(head+Vector3.down*.11f,new(.53f,.07f,.34f),Surface.Light);
                RouteLamp.Place(parent,head+Vector3.down*.2f,11,4);
            }
        }
    }

    internal sealed partial class DepartureYard
    {
        void YardLighting(Transform parent)
        {
            foreach (float x in new[]{-12f,24f})
            foreach (float z in new[]{-9f,3f,12f})
            {
                Block(x,.13f,z,.65f,.26f,.65f,Stone);
                Block(x,2.35f,z,.2f,4.7f,.2f,Roof);
                float arm = x < 0 ? .65f : -.65f;
                Block(x+arm*.5f,4.65f,z,.95f,.16f,.18f,Roof);
                Block(x+arm,4.58f,z,.68f,.19f,.46f,Roof);
                Trim(x+arm,4.46f,z,.54f,.07f,.35f,Surface.Light);
                RouteLamp.Place(parent,new(x+arm,4.34f,z-25),12,5);
            }
        }
    }
}

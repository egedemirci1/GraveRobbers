using UnityEngine;

namespace GraveRobbers.World
{
    // Both the collision mesh and the visible ground must leave the same opening.
    internal static class GravePit
    {
        internal const int Count = 6;
        internal const float Depth = .50f;
        const float HalfWidth = 1.055f, HalfLength = .49f;

        internal static Vector3 Center(int slot) =>
            new(-24-5*(slot%2),0,RouteLayout.Cemetery+6*(slot/2-1));

        // The cemetery pad is level and its grid rows are parallel between 355 and 385 m.
        internal static bool CutRow(RouteMesh mesh,Vector3 a,Vector3 b)
        {
            if (a.z<RouteLayout.Cemetery-7 || b.z>RouteLayout.Cemetery+7 || a.x>-22 || b.x<-31)
                return false;
            int row = Mathf.RoundToInt((a.z+.5f-RouteLayout.Cemetery)/6)+1;
            var center = Center(row*2);
            if (a.z>=center.z+HalfLength || b.z<=center.z-HalfLength) return false;
            // West to east, even when a hole straddles a grid seam.
            float left = a.x;
            for(int i=1;i>=0;i--)
            {
                float x = Center(row*2+i).x;
                if (x+HalfWidth<=left || x-HalfWidth>=b.x) continue;
                float start = Mathf.Max(left,x-HalfWidth);
                float end = Mathf.Min(b.x,x+HalfWidth);
                Panel(mesh,left,start,a.z,b.z);
                Panel(mesh,start,end,a.z,center.z-HalfLength);
                Panel(mesh,start,end,center.z+HalfLength,b.z);
                left = end;
            }
            Panel(mesh,left,b.x,a.z,b.z);
            return true;
        }

        static void Panel(RouteMesh mesh,float x,float end,float z,float back)
        {
            if (end<=x || back<=z) return;
            mesh.Quad(new(x,0,z),new(x,0,back),new(end,0,back),new(end,0,z),Surface.Turf);
        }

        internal static void Line(Transform plot,Material soil)
        {
            var rim = new RouteMesh();
            float w = HalfWidth, h = HalfLength;
            rim.Box(new(0,-.025f,0),new(2*w,.05f,2*h),Surface.Turf);
            foreach(int sign in new[]{-1,1})
            {
                rim.Box(new(sign*(w+.025f),Depth*.5f,0),new(.05f,Depth,2*h),Surface.Turf);
                rim.Box(new(0,Depth*.5f,sign*(h+.025f)),new(2*w,Depth,.05f),Surface.Turf);
            }
            rim.Create(plot,"Pit walls",new[]{soil},true);
        }

#if UNITY_EDITOR
        internal static Mesh TestFloor(Transform root,float[] positions)
        {
            var ground = GameObject.Find("Ground");
            var bounds = ground.GetComponent<Collider>().bounds;
            var mesh = new RouteMesh();
            float z = 1.65f;
            Panel(mesh,bounds.min.x,bounds.max.x,bounds.min.z,z-HalfLength);
            Panel(mesh,bounds.min.x,bounds.max.x,z+HalfLength,bounds.max.z);
            float x = bounds.min.x;
            var sorted = (float[])positions.Clone();
            System.Array.Sort(sorted);
            foreach(float center in sorted)
            {
                Panel(mesh,x,center-HalfWidth,z-HalfLength,z+HalfLength);
                x = center+HalfWidth;
            }
            Panel(mesh,x,bounds.max.x,z-HalfLength,z+HalfLength);
            ground.SetActive(false);
            mesh.Create(root,"Ground",new[]{ground.GetComponent<Renderer>().sharedMaterial},true);
            return root.Find("Ground").GetComponent<MeshFilter>().sharedMesh;
        }
#endif
    }
}

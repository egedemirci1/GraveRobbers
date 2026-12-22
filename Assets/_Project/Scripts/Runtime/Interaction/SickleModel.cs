#if UNITY_EDITOR
using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

namespace GraveRobbers.Interaction
{
    public sealed partial class MeleeRange
    {
        const uint SickleHash = 0x47525343;

        sealed class SickleHandler : INetworkPrefabInstanceHandler
        {
            readonly MeleeRange range;
            internal SickleHandler(MeleeRange range) => this.range = range;
            public NetworkObject Instantiate(ulong owner,Vector3 position,Quaternion rotation)
                => range.CreateSickle(position,rotation);
            public void Destroy(NetworkObject instance) => Object.Destroy(instance.gameObject);
        }

        NetworkObject CreateSickle(Vector3 position,Quaternion rotation)
        {
            var obj = new GameObject("Orak");
            obj.SetActive(false);
            obj.layer = LayerMask.NameToLayer("Loot");
            obj.transform.SetPositionAndRotation(position,rotation);
            var box = obj.AddComponent<BoxCollider>();
            box.center = new(0,.086f,.111f);
            box.size = new(.074f,.426f,.298f);
            var net = obj.AddComponent<NetworkObject>();
            var serialized = new UnityEditor.SerializedObject(net);
            serialized.FindProperty("GlobalObjectIdHash").longValue = SickleHash;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            obj.AddComponent<Unity.Netcode.Components.NetworkTransform>();
            obj.AddComponent<Unity.Netcode.Components.NetworkRigidbody>();
            obj.AddComponent<LootItem>().ConfigureAxe();
            var sickle = obj.AddComponent<MeleeSickle>();
            sickle.Range = this;
            ForgeSickle(obj.transform,sickle);
            obj.SetActive(true);
            return net;
        }

        void ForgeSickle(Transform root,MeleeSickle sickle)
        {
            var handle = new ChestMesh();
            var leather = Finish(0x48242a);
            var binding = Finish(0x814332);
            var bronze = Finish(0xd59b4a);
            var socket = Finish(0x26303b);
            var steel = Finish(0x788999);
            var edge = Finish(0xd2e1e8);
            foreach(var mat in new[]{steel,edge,bronze})
            {
                mat.SetFloat("_Metallic",.46f);
                mat.SetFloat("_Smoothness",.55f);
            }
            void Band(Material m,float y,float h,float radius) =>
                handle.Rod(m,Vector3.up*y,Vector3.up*(y+h),radius,12);
            Band(leather,-.12f,.257f,.024f);
            for(int i=0;i<12;i++) Band(binding,-.094f+i*.016f,.011f,.026f);
            Band(socket,-.125f,.028f,.031f);
            Band(socket,.095f,.063f,.032f);
            foreach(float y in new[]{-.118f,-.101f,.096f,.144f}) Band(bronze,y,.006f,.034f);
            handle.Rod(bronze,new(-.036f,.124f,0),new(.036f,.124f,0),.011f);
            handle.Apply(root);

            // Taper the spine, flat and inner bevel independently into one pointed hook.
            const int steps = 28;
            var spine = new List<Vector3>();
            var flats = new List<Vector3>();
            var bevel = new List<Vector3>();
            var path = new Vector3[steps+1];
            Vector3 Point(int i,int side,int band)
            {
                float t = i/(float)steps;
                float a = Mathf.Lerp(-16,158,t)*Mathf.Deg2Rad;
                float width = (.039f+.022f*Mathf.Sin(t*Mathf.PI))*Mathf.Pow(1-t,.56f);
                float radius = .145f-width*(band==0 ? 0 : band==1 ? .71f : 1);
                float x = side*(band==2 ? .0004f : .007f)*(1-t);
                return new Vector3(x,.15f+radius*Mathf.Sin(a),.12f-radius*Mathf.Cos(a));
            }
            for(int i=0;i<=steps;i++)
            {
                path[i] = Point(i,0,2);
                if (i==steps) break;
                spine.Add(Point(i,-1,0)); spine.Add(Point(i+1,-1,0));
                spine.Add(Point(i+1,1,0)); spine.Add(Point(i,1,0));
                foreach(int side in new[]{-1,1})
                for(int band=0;band<2;band++)
                {
                    int j = side==1 ? i : i+1, k = side==1 ? i+1 : i;
                    var strip = band==0 ? flats : bevel;
                    strip.Add(Point(j,side,band)); strip.Add(Point(k,side,band));
                    strip.Add(Point(k,side,band+1)); strip.Add(Point(j,side,band+1));
                }
            }
            AxeBlade.Attach(root,"Spine",spine,socket);
            AxeBlade.Attach(root,"Crescent",flats,steel);
            AxeBlade.Attach(root,"Honed edge",bevel,edge);
            sickle.Edge = path;
        }
    }
}
#endif

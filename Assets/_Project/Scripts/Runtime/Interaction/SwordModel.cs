#if UNITY_EDITOR
using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

namespace GraveRobbers.Interaction
{
    public sealed partial class MeleeRange
    {
        const uint SwordHash = 0x47525357;
        sealed class SwordHandler : INetworkPrefabInstanceHandler
        {
            readonly MeleeRange range;
            internal SwordHandler(MeleeRange owner) => range = owner;
            public NetworkObject Instantiate(ulong owner,Vector3 position,Quaternion rotation)
                => range.CreateSword(position,rotation);
            public void Destroy(NetworkObject instance) => Object.Destroy(instance.gameObject);
        }

        NetworkObject CreateSword(Vector3 position,Quaternion rotation)
        {
            var obj = new GameObject("Kılıç");
            obj.SetActive(false);
            obj.layer = LayerMask.NameToLayer("Loot");
            obj.transform.SetPositionAndRotation(position,rotation);
            var box = obj.AddComponent<BoxCollider>();
            box.center = new(0,.379f,0);
            box.size = new(.082f,1.06f,.29f);
            var network = obj.AddComponent<NetworkObject>();
            var serialized = new UnityEditor.SerializedObject(network);
            serialized.FindProperty("GlobalObjectIdHash").longValue = SwordHash;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            obj.AddComponent<Unity.Netcode.Components.NetworkTransform>();
            obj.AddComponent<Unity.Netcode.Components.NetworkRigidbody>();
            obj.AddComponent<LootItem>().ConfigureAxe();
            var sword = obj.AddComponent<MeleeSword>();
            sword.Range = this;
            ForgeSword(obj.transform);
            obj.SetActive(true);
            return network;
        }

        void ForgeSword(Transform root)
        {
            var steel = Finish(0x849bad);
            var bevel = Finish(0xe1edf3);
            var blue = Finish(0x224452);
            var brass = Finish(0xd69e52);
            var leather = Finish(0x34202a);
            var binding = Finish(0x68372a);
            var stone = Finish(0x27d5ce);
            foreach (var m in new[]{steel,bevel,brass,blue})
            {
                m.SetFloat("_Metallic",.45f);
                m.SetFloat("_Smoothness",.54f);
            }
            var hilt = new ChestMesh();
            void Band(Material m,float y,float height,float r) =>
                hilt.Rod(m,Vector3.up*y,Vector3.up*(y+height),r,12);
            Band(blue,-.147f,.039f,.039f);
            Band(brass,-.139f,.009f,.041f);
            Band(brass,-.111f,.016f,.03f);
            for (int i=0;i<13;i++) Band(i%2==0 ? leather : binding,-.096f+i*.015f,.015f,.024f);
            Band(brass,.098f,.016f,.03f);
            hilt.Block(blue,new(0,.134f,0),new(.068f,.059f,.103f),.014f);
            foreach (int s in new[]{-1,1})
            {
                hilt.Block(brass,new(0,.123f,.085f*s),new(.039f,.026f,.108f),.007f,-s*12);
                hilt.Block(blue,new(0,.134f,.131f*s),new(.044f,.042f,.027f),.007f);
                var centre = new Vector3(.031f*s,.135f,0);
                hilt.Rod(brass,centre,centre+Vector3.right*(s*.007f),.026f,8);
                hilt.Rod(stone,centre,centre+Vector3.right*(s*.01f),.016f,6);
            }
            var grip = new GameObject("Guard and binding").transform;
            grip.SetParent(root,false);
            hilt.Apply(grip);

            // Four longitudinal facets per face, tapering to a diamond point.
            var flats = new List<Vector3>();
            var edges = new List<Vector3>();
            var groove = new List<Vector3>();
            float[] height = {.15f,.21f,.31f,.77f,.904f};
            float[] widths = {.043f,.045f,.036f,.024f,.0004f};
            foreach (int sign in new[]{-1,1})
            for (int j=0;j<height.Length-1;j++)
            {
                Vector3 Point(int i,int k)
                {
                    float width = widths[i];
                    float x = Mathf.Abs(k)==2 ? .0005f : k==0 ? .23f*width : .19f*width;
                    return new Vector3(sign*x,height[i],sign*width*(k*.5f));
                }
                for (int k=-2;k<2;k++)
                {
                    var strip = k==-2 || k==1 ? edges : flats;
                    strip.Add(Point(j,k)); strip.Add(Point(j+1,k));
                    strip.Add(Point(j+1,k+1)); strip.Add(Point(j,k+1));
                }
                if (j>=3) continue;
                var from = Point(j,0);
                var to = Point(j+1,0);
                var lip = Vector3.forward*(.005f*sign);
                groove.Add(from-lip); groove.Add(to-lip*.6f);
                groove.Add(to+lip*.6f); groove.Add(from+lip);
            }
            AxeBlade.Attach(root,"Blade",flats,steel);
            AxeBlade.Attach(root,"Edges",edges,bevel);
            AxeBlade.Attach(root,"Fuller",groove,blue);
        }
    }
}
#endif

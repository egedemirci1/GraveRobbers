#if UNITY_EDITOR
using Unity.Netcode;
using UnityEngine;

namespace GraveRobbers.Interaction
{
    public sealed partial class MeleeRange
    {
        const uint StakeHash = 0x47525354;
        sealed class StakeHandler : INetworkPrefabInstanceHandler
        {
            readonly MeleeRange range;
            internal StakeHandler(MeleeRange range) => this.range = range;
            public NetworkObject Instantiate(ulong owner,Vector3 position,Quaternion rotation)
                => range.CreateStake(position,rotation);
            public void Destroy(NetworkObject instance) => Object.Destroy(instance.gameObject);
        }

        NetworkObject CreateStake(Vector3 position,Quaternion rotation)
        {
            var obj = new GameObject("Mezar kazığı");
            obj.SetActive(false);
            obj.layer = LayerMask.NameToLayer("Loot");
            obj.transform.SetPositionAndRotation(position,rotation);
            // Leave the last 8 cm of the spike free to penetrate the ground.
            var box = obj.AddComponent<BoxCollider>();
            box.center = new(0,.057f,0);
            box.size = new(.082f,.458f,.105f);
            var net = obj.AddComponent<NetworkObject>();
            var serialized = new UnityEditor.SerializedObject(net);
            serialized.FindProperty("GlobalObjectIdHash").longValue = StakeHash;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            obj.AddComponent<Unity.Netcode.Components.NetworkTransform>();
            obj.AddComponent<Unity.Netcode.Components.NetworkRigidbody>();
            obj.AddComponent<LootItem>().ConfigureAxe();
            var stake = obj.AddComponent<MeleeStake>();
            stake.Range = this;
            stake.Model = ForgeStake(obj.transform);
            obj.SetActive(true);
            return net;
        }

        Mesh ForgeStake(Transform root)
        {
            var oak = Finish(0x733a23);
            var iron = Finish(0x27343e);
            var silver = Finish(0xb7c9cf);
            var brass = Finish(0xdca755);
            var inlay = Finish(0x67f3d4);
            var hide = Finish(0x39242a);
            foreach (var mat in new[]{silver,brass,iron})
            {
                mat.SetFloat("_Metallic",.52f);
                mat.SetFloat("_Smoothness",.56f);
            }
            var mesh = new ChestMesh();
            void Band(Material mat,float y,float height,float radius) =>
                mesh.Rod(mat,Vector3.up*y,Vector3.up*(y+height),radius,12);
            Band(oak,-.108f,.394f,.026f);
            for(int i=0;i<12;i++) Band(i%2==0 ? hide : oak,-.09f+i*.015f,.015f,.028f);
            foreach(float y in new[]{-.104f,.09f,.24f})
            {
                Band(iron,y,.019f,.033f);
                Band(brass,y+.005f,.006f,.034f);
            }
            // Upright pull ring in the YZ plane.
            Vector3 Loop(float a) => new(0,-.136f+.034f*Mathf.Cos(a),.034f*Mathf.Sin(a));
            for(int i=0;i<20;i++)
                mesh.Rod(brass,Loop(i*Mathf.PI/10),Loop((i+1)*Mathf.PI/10),.007f);
            for(int i=0;i<4;i++)
            {
                var side = Quaternion.Euler(0,90*i,0);
                Vector3 Mark(float x,float y) => side*new Vector3(x,y,.026f);
                mesh.Rod(iron,Mark(0,.12f),Mark(0,.23f),.004f);
                foreach(int d in new[]{-1,1})
                {
                    mesh.Rod(brass,Mark(0,.138f),Mark(.014f*d,.17f),.003f);
                    mesh.Rod(brass,Mark(.014f*d,.17f),Mark(0,.202f),.003f);
                }
                mesh.Rod(inlay,Mark(0,.158f),Mark(0,.182f),.005f);
            }
            Band(iron,.257f,.048f,.029f);
            Band(brass,.297f,.008f,.031f);
            mesh.Spike(silver,.305f,.068f,.028f);
            return mesh.Apply(root);
        }

        void BuildWraith(Transform root)
        {
            var ghost = new GameObject("Hayalet").transform;
            ghost.SetParent(root,false);
            ghost.localPosition = new(-3,0,4.25f);
            var cloak = Finish(0x243449);
            var mask = Finish(0xb3d4cd);
            var glow = Finish(0x3edfc4);
            Part(ghost,"Cowl",new(0,1.53f,0),new(.4f,.46f,.35f),cloak);
            Part(ghost,"Mask",new(0,1.5f,-.166f),new(.26f,.28f,.055f),mask);
            Part(ghost,"Mantle",new(0,1.18f,0),new(.62f,.31f,.32f),cloak);
            for(int d=-1;d<=1;d++)
            {
                Part(ghost,"Shroud",new(d*.16f,.8f,0),new(.17f,.96f-Mathf.Abs(d)*.26f,.24f),cloak);
                if (d!=0) Part(ghost,"Eye",new(d*.062f,1.54f,-.2f),new(.064f,.045f,.025f),glow);
            }
            var box = ghost.gameObject.AddComponent<BoxCollider>();
            box.center = Vector3.up*1.04f;
            box.size = new(.56f,1.45f,.4f);
            Targets[3] = ghost.gameObject.AddComponent<MeleeDummy>();
            Targets[3].Living = true;
        }
    }
}
#endif

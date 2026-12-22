#if UNITY_EDITOR
using Unity.Netcode;
using UnityEngine;

namespace GraveRobbers.Interaction
{
    public sealed partial class MeleeRange
    {
        const uint HammerHash = 0x4752484D;
        internal LootItem Hammer { get; private set; }

        sealed class HammerHandler : INetworkPrefabInstanceHandler
        {
            readonly MeleeRange range;
            internal HammerHandler(MeleeRange owner) => range = owner;
            public NetworkObject Instantiate(ulong owner,Vector3 position,Quaternion rotation)
                => range.CreateHammer(position,rotation);
            public void Destroy(NetworkObject instance) => Object.Destroy(instance.gameObject);
        }

        NetworkObject CreateHammer(Vector3 position,Quaternion rotation)
        {
            var obj = new GameObject("Savaş Çekici");
            obj.SetActive(false);
            obj.layer = LayerMask.NameToLayer("Loot");
            obj.transform.SetPositionAndRotation(position,rotation);
            var box = obj.AddComponent<BoxCollider>();
            box.center = new(0,.233f,0);
            box.size = new(.168f,.746f,.364f);
            var network = obj.AddComponent<NetworkObject>();
            var serialized = new UnityEditor.SerializedObject(network);
            serialized.FindProperty("GlobalObjectIdHash").longValue = HammerHash;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            obj.AddComponent<Unity.Netcode.Components.NetworkTransform>();
            obj.AddComponent<Unity.Netcode.Components.NetworkRigidbody>();
            Hammer = obj.AddComponent<LootItem>();
            Hammer.ConfigureAxe();
            var hammer = obj.AddComponent<MeleeHammer>();
            hammer.Range = this;
            hammer.Model = Forge(obj.transform);
            obj.SetActive(true);
            return network;
        }

        Mesh Forge(Transform parent)
        {
            var iron = Finish(0x354053);
            var edge = Finish(0xa7bac4);
            var gold = Finish(0xd99740);
            var wrap = Finish(0x55251c);
            var leather = Finish(0x311d1e);
            var oak = Finish(0x895233);
            foreach (var mat in new[]{iron,edge,gold})
            {
                mat.SetFloat("_Metallic",.48f);
                mat.SetFloat("_Smoothness",.37f);
            }
            var mesh = new ChestMesh();
            void Band(Material mat,float y,float h,float radius) =>
                mesh.Rod(mat,Vector3.up*y,Vector3.up*(y+h),radius,12);
            Band(oak,-.13f,.705f,.022f);
            Band(iron,-.139f,.036f,.037f);
            Band(gold,-.112f,.012f,.038f);
            for (int i=0;i<16;i++) Band(i%2==0 ? leather : wrap,-.10f+i*.017f,.017f,.025f);
            Band(gold,.171f,.015f,.029f);
            Band(iron,.32f,.107f,.036f);
            Band(gold,.347f,.012f,.039f);
            Band(gold,.395f,.014f,.045f);
            mesh.Block(iron,new(0,.505f,0),new(.143f,.159f,.301f),.021f);
            mesh.Block(gold,new(0,.505f,0),new(.155f,.178f,.084f),.01f);
            Band(iron,.59f,.016f,.044f);
            foreach (int s in new[]{-1,1})
            {
                mesh.Block(edge,new(0,.505f,.158f*s),new(.164f,.181f,.047f),.012f);
                mesh.Block(gold,new(0,.505f,.119f*s),new(.148f,.166f,.012f),.004f);
                Vector3 eye = new(.078f*s,.505f,0);
                mesh.Rod(iron,eye,eye+Vector3.right*(s*.007f),.036f,8);
                mesh.Rod(edge,eye,eye+Vector3.right*(s*.011f),.018f,6);
                foreach (int j in new[]{-1,1})
                {
                    Vector3 p = new(.072f*s,.505f,.053f*j);
                    mesh.Rod(gold,p,p+new Vector3(0,.043f,.051f*j),.004f);
                    mesh.Rod(gold,p,p+new Vector3(0,-.043f,.051f*j),.004f);
                }
            }
            var node = new GameObject("Forged head and leather haft").transform;
            node.SetParent(parent,false);
            return mesh.Apply(node);
        }
    }
}
#endif

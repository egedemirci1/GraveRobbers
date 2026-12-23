using Unity.Netcode;
using UnityEngine;

namespace GraveRobbers.Interaction
{
    // Gameplay weapon factory. Only explicit regression checks add the practice targets.
    public sealed partial class MeleeRange : MonoBehaviour, INetworkPrefabInstanceHandler
    {
        public LootItem Axe { get; private set; }
        internal MeleeDummy[] Targets = System.Array.Empty<MeleeDummy>();
        readonly System.Collections.Generic.List<Material> materials = new();

        Transform rack;
        public MeleeSession Session { get; private set; }

        static GameObject Prefab(string id) => Resources.Load<GameObject>("Melee/"+id);

        static GameObject WeaponRoot(string id,string label)
        {
            var obj = Instantiate(Prefab(id));
            obj.name = label;
            return obj;
        }

        internal void Register(NetworkManager manager)
        {
            manager.PrefabHandler.AddHandler(Prefab("Axe"),this);
            manager.PrefabHandler.AddHandler(Prefab("Hammer"),new HammerHandler(this));
            manager.PrefabHandler.AddHandler(Prefab("Sword"),new SwordHandler(this));
            manager.PrefabHandler.AddHandler(Prefab("Stake"),new StakeHandler(this));
            manager.PrefabHandler.AddHandler(Prefab("Sickle"),new SickleHandler(this));
        }

        internal void Stock(Transform route)
        {
            if (Axe) return;
            void Place(NetworkObject net,float offset)
            {
                World.DepartureYard.StockMelee(route,net.GetComponent<LootItem>(),offset);
                net.Spawn(true);
            }
            Place(CreateAxe(route.position,route.rotation),-1.70f);
            Place(CreateHammer(route.position,route.rotation),-.94f);
            Place(CreateSword(route.position,route.rotation),.03f);
            Place(CreateSickle(route.position,route.rotation),.84f);
            Place(CreateStake(route.position,route.rotation),1.35f);
        }

#if UNITY_EDITOR
        public void Prepare(NetworkManager manager)
        {
            Register(manager);
            Targets = new MeleeDummy[4];
            Build();
        }

        System.Collections.IEnumerator Start()
        {
            if (Targets.Length==0) yield break;
            var manager = GetComponent<NetworkManager>();
            while (manager.IsHost && manager.LocalClient.PlayerObject == null)
                yield return null;
            if (!manager.IsHost) yield break;
            CreateAxe(new(-.205f,1.2f,1.16f), Quaternion.Euler(0,0,-90)).Spawn(true);
            CreateHammer(new(-1.28f,.13f,.84f),Quaternion.Euler(0,0,-90)).Spawn(true);
            CreateSword(new(.68f,.063f,1.42f),Quaternion.Euler(0,0,-90)).Spawn(true);
            CreateStake(new(.77f,.058f,.64f),Quaternion.Euler(0,0,-90)).Spawn(true);
            CreateSickle(new(-.74f,.06f,.55f),Quaternion.Euler(0,0,-90)).Spawn(true);
            var shovel = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/_Project/Art/Props/Shovel/Tool_Shovel.prefab");
            Instantiate(shovel,new Vector3(1.45f,.18f,.65f),Quaternion.identity)
                .GetComponent<NetworkObject>().Spawn(true);
        }

#endif
        NetworkObject INetworkPrefabInstanceHandler.Instantiate(ulong owner, Vector3 position, Quaternion rotation)
            => CreateAxe(position, rotation);

        void INetworkPrefabInstanceHandler.Destroy(NetworkObject obj) => Destroy(obj.gameObject);

        NetworkObject CreateAxe(Vector3 position, Quaternion rotation)
        {
            var oak = Finish(0x965632);
            var leather = Finish(0x41271e);
            var steel = Finish(0x536573);
            var edge = Finish(0x9caab0);
            steel.SetFloat("_Smoothness",.24f);
            edge.SetFloat("_Smoothness",.32f);
            var axe = WeaponRoot("Axe", "Balta");
            axe.layer = LayerMask.NameToLayer("Loot");
            axe.SetActive(false);
            var t = axe.transform;
            // Local Y follows the haft, +Z points towards the cutting edge.
            AxeHaft.Create(t,oak,leather,steel,Finish(0x996838));
            AxeBlade.Create(t, steel, edge);
            var box = axe.AddComponent<BoxCollider>();
            box.center = new(0,.205f,.041f);
            box.size = new(.068f,.65f,.282f);
            t.SetPositionAndRotation(position,rotation);
            var net = axe.GetComponent<NetworkObject>();
            axe.AddComponent<Unity.Netcode.Components.NetworkTransform>();
            axe.AddComponent<Unity.Netcode.Components.NetworkRigidbody>();
            Axe = axe.AddComponent<LootItem>();
            Axe.ConfigureAxe();
            axe.AddComponent<MeleeAxe>();
            Session = axe.AddComponent<MeleeSession>();
            Session.Range = this;
            axe.SetActive(true);
            return net;
        }

        void Update()
        {
            if (rack && Axe && (Axe.IsHeld.Value || Session.RackEmpty.Value))
            {
                if (Session.IsServer) Session.RackEmpty.Value = true;
                Destroy(rack.gameObject);
            }
        }

        void Build()
        {
            var root = new GameObject("Melee Range").transform;
            var oak = Finish(0x965632);
            var steel = Finish(0x536573);
            var bone = Finish(0xe6d6ad);
            var red = Finish(0xa33429);
            var leather = Finish(0x41271e);
            BuildGraves(root,steel,leather);
            BuildWraith(root);
            var amber = Finish(0xe5a743);

            // The rack folds away on first pickup, keeping the central lane clear.
            rack = new GameObject("Balta sehpası").transform;
            rack.SetParent(root,false);
            rack.localPosition = new(0,0,1.2f);
            Part(rack,"Foot",new(0,.04f,0),new(.72f,.08f,.38f),leather);
            Part(rack,"Post",new(0,.58f,0),new(.14f,1.08f,.14f),oak);
            Part(rack,"Shelf",new(0,1.12f,0),new(.84f,.08f,.34f),leather);
            Part(rack,"Trim",new(0,1.14f,-.17f),new(.84f,.018f,.01f),amber);
            var shelf = rack.gameObject.AddComponent<BoxCollider>();
            shelf.center = new(0,1.12f,0);
            shelf.size = new(.84f,.08f,.34f);
            for (int i = -1; i <= 1; i++)
            {
                var target = new GameObject(i < 0 ? "Ahşap" : i > 0 ? "Metal" : "Canlı");
                target.transform.SetParent(root,false);
                target.transform.localPosition = new(i*1.9f,0,3.3f);
                var p = target.transform;
                Part(p,"Base",new(0,.05f,0),new(.8f,.1f,.56f),leather);
                Part(p,"Post",new(0,.56f,0),new(.13f,1,.13f),oak);
                Part(p,"Plate",new(0,i==0 ? 1.27f : 1.05f,0),
                    new(.68f,i==0 ? .85f : 1.9f,.18f),i<0 ? oak : i>0 ? steel : red);
                if (i == 0) Part(p,"Head",new(0,1.82f,0),new(.32f,.28f,.17f),bone);
                for (int j=0;j<3;j++)
                {
                    float size = .46f-j*.16f;
                    Part(p,"Mark",new(0,1.35f,-.095f-j*.005f),new(size,size,.009f),j==1 ? red : bone);
                }
                var hit = target.AddComponent<BoxCollider>();
                hit.size = new(.68f,i==0 ? 1.96f : 2f,.22f);
                hit.center = Vector3.up * hit.size.y * .5f;
                Targets[i+1] = target.AddComponent<MeleeDummy>();
                Targets[i+1].Living = i==0;
            }
            foreach (int d in new[]{5,10,20})
            {
                Part(root,d+" m",new(0,.006f,d),new(6,.01f,.07f),amber);
                var label = new GameObject("Distance").AddComponent<TextMesh>();
                label.transform.SetParent(root,false);
                label.transform.localPosition = new(2.65f,.36f,d);
                label.text = d+" m";
                label.anchor = TextAnchor.MiddleCenter;
                label.fontSize = 64;
                label.characterSize = .05f;
            }
        }

        Material Finish(int color)
        {
            var mat = new Material(Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard"));
            mat.color = new Color32((byte)(color>>16),(byte)(color>>8),(byte)color,255);
            materials.Add(mat);
            return mat;
        }

        static Transform Part(Transform parent,string label,Vector3 at,Vector3 size,Material mat)
        {
            var obj = GameObject.CreatePrimitive(PrimitiveType.Cube);
            obj.name = label;
            obj.GetComponent<Collider>().enabled = false;
            obj.GetComponent<Renderer>().sharedMaterial = mat;
            obj.transform.SetParent(parent,false);
            obj.transform.localPosition = at;
            obj.transform.localScale = size;
            return obj.transform;
        }

        void OnDestroy()
        {
            if (grain) Destroy(grain);
            if (testFloor) Destroy(testFloor);
            if (boards) Destroy(boards);
            foreach (var mat in materials) Destroy(mat);
        }
    }

    public partial class LootItem
    {
        internal bool HasHilt => TryGetComponent<MeleeHammer>(out _) || TryGetComponent<MeleeSword>(out _)
            || TryGetComponent<MeleeStake>(out _) || TryGetComponent<MeleeSickle>(out _);
        internal bool IsMeleeTool => TryGetComponent<MeleeAxe>(out _) || HasHilt;
        internal void ConfigureAxe() => carryType = CarryType.OneHanded;
        internal bool InActiveHand => IsSpawned && IsHeld.Value && NetworkManager.LocalClient?.PlayerObject &&
            NetworkManager.LocalClient.PlayerObject.TryGetComponent<PickupSystem>(out var pickup) &&
            !pickup.ChoosingDrop && pickup.RightHeldItem == this;
    }
}

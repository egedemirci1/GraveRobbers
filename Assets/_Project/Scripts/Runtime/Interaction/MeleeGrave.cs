using UnityEngine;
using GraveRobbers.World;

namespace GraveRobbers.Interaction
{
    public sealed partial class MeleeRange
    {
        public readonly MeleeGrave[] Graves = new MeleeGrave[GravePit.Count];
        Texture2D grain;
        Texture2D boards;
        Mesh testFloor;
        Material earth,loam,stone,oak,aged,iron,dark;

        internal void BuildCemetery(Transform root,SeededRoute route,int section)
        {
            if (!iron) iron = Finish(0x536573);
            if (!dark) dark = Finish(0x41271e);
            BuildGraves(root,iron,dark,route,section);
        }

        void SoilMaterials()
        {
            earth = Finish(0x976946);
            loam = Finish(0x79543b);
            stone = Finish(0xa49480);
            grain = GraveSoil.Grain();
            boards = GraveChest.WoodGrain();
            oak = Finish(0x744433);
            aged = Finish(0x563426);
            oak.mainTexture=aged.mainTexture=boards;
            foreach (var mat in new[]{earth,loam,stone})
            {
                mat.mainTexture = grain;
                mat.SetFloat("_Smoothness",.04f);
            }
        }

        void BuildGraves(Transform root,Material iron,Material dark,SeededRoute route=null,int section=0)
        {
            if (!grain) SoilMaterials();
            var positions = new[]{-2.9f,2.9f,-6.25f,6.25f,-9.6f};
#if UNITY_EDITOR
            if (!route) testFloor = GravePit.TestFloor(root,positions);
#endif
            var names = new[]{"Ahşap · Mühürleme","Mühürlü","Demir · Kılıç kartı","Yaldızlı · Çekiç kartı",
                "Mühürlü · Orak kartı","Ahşap"};
            var tiers = new[]{ChestTier.Wood,ChestTier.Sealed,ChestTier.Iron,ChestTier.Gilded,ChestTier.Sealed,ChestTier.Wood};
            for (int i=0;i<(route ? Graves.Length : positions.Length);i++)
            {
                var obj = new GameObject(route ? $"Mezar {i+1}" : names[i]);
                var p = obj.transform;
                p.SetParent(root,false);
                var center = route ? GravePit.Center(i) : new Vector3(positions[i],0,1.65f);
                p.localPosition = center - Vector3.up*GravePit.Depth;
                GravePit.Line(p,earth);
                var grave = Graves[i] = obj.AddComponent<MeleeGrave>();
                grave.Range = this;
                grave.Index = i;
                grave.Surface = obj.AddComponent<BoxCollider>();
                grave.Site = obj.AddComponent<DigSite>();
                grave.Site.TestGrave = grave;
                if (route) grave.Site.Bind(route,section,i);
                grave.OnRoute = route;
                grave.Soil = new GameObject("Soil").AddComponent<GraveSoil>();
                grave.Soil.transform.SetParent(p,false);
                grave.Soil.transform.localPosition = Vector3.up*GravePit.Depth;
                grave.Soil.Init(i,earth,loam,stone);
                grave.Coffin = Hinge(p,.43f,.42f);
                grave.BuildCoffin(oak,aged,iron,dark);
                var mount = new GameObject("Grave chest").transform;
                mount.SetParent(p,false);
                grave.Chest=mount.gameObject.AddComponent<GraveChest>();
                grave.Chest.Build(tiers[i]);
                grave.PrepareWatch();
                grave.Refresh();
            }
        }

        static Transform Hinge(Transform parent,float y,float z)
        {
            var hinge = new GameObject("Hinge").transform;
            hinge.SetParent(parent,false);
            hinge.localPosition = new(0,y,z);
            return hinge;
        }
    }

    public sealed class MeleeGrave : MonoBehaviour
    {
        internal MeleeRange Range;
        internal bool OnRoute;
        internal int Index;
        internal BoxCollider Surface;
        internal Transform Coffin;
        internal GraveChest Chest;
        GameObject watchPrefab;
        Transform watchDisplay;

        // Only the mesh follows the shaking chest. No pickup collider or physics until payout.
        internal void PrepareWatch()
        {
            string model = Index switch { 0 or 5 => "TarnishedWatch", 2 => "SilverWatch", 3 => "GoldWatch", _ => null };
            if (model==null) return;
            foreach (var entry in Range.GetComponent<Unity.Netcode.NetworkManager>().NetworkConfig.Prefabs.Prefabs)
                if (entry.Prefab && entry.Prefab.name==model) { watchPrefab = entry.Prefab; break; }
            if (!watchPrefab) throw new System.InvalidOperationException("Missing network loot prefab: "+model);
            var box = watchPrefab.GetComponent<BoxCollider>();
            float bottom = box.center.y-box.size.y*.5f;
            var display = new GameObject("Watch on lining");
            watchDisplay = display.transform;
            watchDisplay.SetParent(Chest.transform,false);
            watchDisplay.localPosition = new(Index is 0 or 5 ? 0 : .093f,GraveChest.Bed-bottom,-box.center.z);
            display.AddComponent<MeshFilter>().sharedMesh = watchPrefab.GetComponent<MeshFilter>().sharedMesh;
            display.AddComponent<MeshRenderer>().sharedMaterials = watchPrefab.GetComponent<MeshRenderer>().sharedMaterials;
        }

        internal void SpawnWatch()
        {
            // Sample the final pose even if the session updates before the lid on this frame.
            Refresh();
            var watch = Instantiate(watchPrefab,watchDisplay.position,watchDisplay.rotation);
            watch.GetComponent<Unity.Netcode.NetworkObject>().Spawn(true);
            if (OnRoute && SeededRoute.Current)
                SeededRoute.Current.RegisterWatch(Index,watch.GetComponent<Unity.Netcode.NetworkObject>());
            watchDisplay.gameObject.SetActive(false);
        }
        internal GraveSoil Soil;
        Mesh boxMesh,coverMesh;

        internal void BuildCoffin(Material oak,Material aged,Material iron,Material dark)
        {
            var box = new ChestMesh();
            var cover = new ChestMesh();
            for (int j=0;j<5;j++)
            {
                float z=.336f-j*.168f;
                box.Block(j%2==0?dark:aged,new(0,.04f,z),new(2,.08f,.165f));
                cover.Block(j%2==0?oak:aged,new(0,.018f,z-.42f),new(2,.036f,.166f));
            }
            foreach (int side in new[]{-1,1})
            {
                for (int j=0;j<3;j++)
                {
                    float y=.135f+.117f*j;
                    box.Block(j==1?aged:oak,new(0,y,side*.4f),new(2,.116f,.04f));
                    box.Block(j==1?aged:oak,new(side*.98f,y,0),new(.04f,.116f,.76f));
                }
                box.Block(aged,new(0,.423f,side*.40f),new(2,.015f,.053f));
                float x=.65f*side;
                cover.Block(iron,new(x,.044f,-.42f),new(.06f,.02f,.84f));
                cover.Block(dark,new(x,-.009f,-.42f),new(.067f,.018f,.79f));
                foreach(int sign in new[]{-1,1})
                {
                    box.Block(dark,new(x,.248f,sign*.40f),new(.063f,.36f,.053f));
                    float z=-.42f+sign*.33f;
                    cover.Rod(iron,new(x,-.015f,z),new(x,-.023f,z),.011f);
                }
            }
            boxMesh=box.Apply(transform);
            coverMesh=cover.Apply(Coffin);
        }

        void OnDestroy()
        {
            var pit = transform.Find("Pit walls");
            if (pit) Destroy(pit.GetComponent<MeshFilter>().sharedMesh);
            if(boxMesh) Destroy(boxMesh);
            if(coverMesh) Destroy(coverMesh);
        }
        internal DigSite Site;
        internal int Hits => OnRoute ? Site.Hits : Range.Session ? Range.Session.TestHits(Index) : 0;
        internal double Opened => Range.Session ? Range.Session.Opened(Index) : 0;
        internal double Started => Range.Session ? Range.Session.Started(Index) : 0;
        internal float Duration => Chest.Duration;
        internal Vector3 Point => transform.position + Vector3.up*.4f;
        internal void Dig() => Range.Session.Dig(Index);
        void Update()
        {
            if (Soil && Range && Range.Session && Range.Session.IsSpawned) Refresh();
        }

        internal void Refresh()
        {
            double now = Range.Session && Range.Session.IsSpawned ? Range.Session.NetworkManager.ServerTime.Time : 0;
            float height = Mathf.Lerp(GravePit.Depth+.23f,.48f,Hits/8f);
            Soil.Show(Hits);
            float cover = Opened==0 ? 0 : Mathf.SmoothStep(0,1,(float)(now-Opened)/.7f);
            Coffin.localRotation = Quaternion.Euler(105*cover,0,0);
            float time = Started==0 ? 0 : (float)(now-Started);
            float angle = Chest.Sample(time);
            if (cover>=1) height = angle>1 ? Chest.transform.localPosition.y+GraveChest.Bed : .4f;
            if (watchDisplay && watchDisplay.gameObject.activeSelf && Range.Session && Range.Session.IsSpawned)
            {
                bool paid = Index switch
                {
                    0 => Range.Session.SealUnlocked,
                    5 => Range.Session.ExtraPaid,
                    2 => Range.Session.LungeUnlocked,
                    _ => Range.Session.QuakeUnlocked
                };
                if (paid) watchDisplay.gameObject.SetActive(false);
            }
            Surface.size = cover>=1 ? new(.60f,height,.4f) : new(2.2f,height,1);
            Surface.center = Vector3.up*(height*.5f);
        }

        void OnGUI()
        {
            if (OnRoute || !Camera.main || Started>0) return;
            var v=Camera.main.WorldToScreenPoint(Point+Vector3.up*(.48f+GravePit.Depth));
            if(v.z<=0 || v.z>6) return;
            string hint = Hits<8 ? $"Kürek  ·  {Hits}/8" : Opened==0 ? "E  Tabutu aç" : "E  Sandığı aç";
            GUI.Box(new Rect(v.x-90,Screen.height-v.y-24,180,42),name+"\n"+hint);
        }
    }
}

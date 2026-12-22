#if UNITY_EDITOR
using Unity.Netcode;
using UnityEngine;

namespace GraveRobbers.Interaction
{
    // One instance on the unique range axe. A new Play session starts locked.
    public sealed partial class MeleeSession : NetworkBehaviour
    {
        internal MeleeRange Range;
        internal readonly NetworkVariable<bool> RackEmpty = new();
        internal readonly NetworkVariable<int> Digs = new();
        readonly NetworkVariable<double> woodCover = new(), sealCover = new();
        readonly NetworkVariable<double> woodChest = new(), sealChest = new();
        readonly NetworkVariable<bool> unlocked = new();
        readonly NetworkVariable<double> ironCover = new(), goldCover = new();
        readonly NetworkVariable<double> ironChest = new(), goldChest = new();
        readonly bool[] paid = new bool[4];
        static readonly string[] Watches = {"TarnishedWatch",null,"SilverWatch","GoldWatch"};
        double noticeUntil;
        public bool Unlocked => unlocked.Value;
        NetworkVariable<double> Cover(int i) => i switch
        {
            0 => woodCover, 1 => sealCover, 2 => ironCover, _ => goldCover
        };
        NetworkVariable<double> Chest(int i) => i switch
        {
            0 => woodChest, 1 => sealChest, 2 => ironChest, _ => goldChest
        };
        internal double Opened(int index) => Cover(index).Value;
        internal double Started(int index) => Chest(index).Value;

        internal void Dig()
        {
            if (IsServer && Digs.Value<8) Digs.Value++;
        }

        internal void Use(PickupSystem player, int index, bool chest)
        {
            if (!IsServer || (uint)index>=Range.Graves.Length || !player || player.SeatedIndex>=0) return;
            var grave = Range.Graves[index];
            if (grave.Hits<8 || grave.Started>0 || !player.GraveVisible(grave)) return;
            double now = NetworkManager.ServerTime.Time;
            if (!chest)
            {
                if (grave.Opened==0) Cover(index).Value = now;
                return;
            }
            if (grave.Opened==0 || now<grave.Opened+.70) return;
            Chest(index).Value = now;
        }

        void Update()
        {
            if (!IsSpawned || !IsServer) return;
            double now = NetworkManager.ServerTime.Time;
            for (int i=0;i<Range.Graves.Length;i++)
            {
                if (paid[i] || Started(i)<=0 || now<Started(i)+Range.Graves[i].Duration) continue;
                if (i==1)
                {
                    unlocked.Value = true;
                    NotifyClientRpc();
                }
                else
                {
                    var prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(
                        $"Assets/_Project/Prefabs/Loot/{Watches[i]}.prefab");
                    var watch = Instantiate(prefab,Range.Graves[i].Point,Quaternion.identity);
                    watch.GetComponent<NetworkObject>().Spawn(true);
                }
                paid[i]=true;
            }
        }

        [ClientRpc]
        void NotifyClientRpc() => noticeUntil = Time.time+2;

        void OnGUI()
        {
            if (Time.time<noticeUntil)
                GUI.Box(new Rect(Screen.width/2-150,65,300,28),"Balta  ·  Fırlatma ekibe açıldı");
        }
    }

    public partial class PickupSystem
    {
        bool TryUseMeleeGrave()
        {
            if (!_lookGrave || !_lookGrave.TestGrave) return false;
            var grave = _lookGrave.TestGrave;
            if (grave.Started==0) OpenTestGraveServerRpc(grave.Index,grave.Opened>0);
            return true;
        }

        internal bool GraveVisible(MeleeGrave grave)
        {
            Vector3 eye = transform.position+Vector3.up*1.55f;
            Vector3 direction = grave.Point-eye;
            if (Vector3.Distance(transform.position,grave.transform.position)>2.1f ||
                Vector3.Dot(transform.forward,direction)<0) return false;
            foreach(var hit in Physics.RaycastAll(eye,direction,direction.magnitude,~0,QueryTriggerInteraction.Ignore))
                if(!hit.transform.IsChildOf(transform) && hit.collider!=grave.Surface) return false;
            return true;
        }

        [ServerRpc]
        void OpenTestGraveServerRpc(int index,bool chest)
        {
            if (InTransit || IsPouring || !NetworkManager.TryGetComponent(out MeleeRange range) ||
                !range.Session) return;
            range.Session.Use(this,index,chest);
        }
    }
}
#endif

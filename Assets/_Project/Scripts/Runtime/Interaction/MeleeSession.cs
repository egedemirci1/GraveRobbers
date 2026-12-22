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
        readonly NetworkVariable<NetworkObjectReference> cardReader = new();
        readonly NetworkVariable<NetworkObjectReference> hammerReader = new();
        readonly NetworkVariable<bool> quake = new();
        readonly NetworkVariable<NetworkObjectReference> swordReader = new();
        readonly NetworkVariable<bool> lunge = new();
        internal bool LungeUnlocked => lunge.Value;
        AxeSkillCard swordCard;
        double lungeNoticeUntil;
        internal bool QuakeUnlocked => quake.Value;
        AxeSkillCard hammerCard;
        double quakeNoticeUntil;
        AxeSkillCard card;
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
            if (index!=0)
            {
                if (Reading(player)) return;
                if (index==1) cardReader.Value = player.NetworkObject;
                else if (index==2) swordReader.Value = player.NetworkObject;
                else hammerReader.Value = player.NetworkObject;
            }
            Chest(index).Value = now;
        }

        internal bool Reading(PickupSystem player)
        {
            return (!Unlocked && Started(1)>0 && cardReader.Value.TryGet(out var a,NetworkManager) && a==player.NetworkObject)
                || (!LungeUnlocked && Started(2)>0 && swordReader.Value.TryGet(out var c,NetworkManager) && c==player.NetworkObject)
                || (!QuakeUnlocked && Started(3)>0 && hammerReader.Value.TryGet(out var b,NetworkManager) && b==player.NetworkObject);
        }

        void Update()
        {
            if (!IsSpawned || !NetworkManager || !NetworkManager.IsListening || !Range) return;
            double now = NetworkManager.ServerTime.Time;
            if (!Unlocked && sealChest.Value>0 && !card &&
                cardReader.Value.TryGet(out var reader,NetworkManager))
            {
                card = Range.Graves[1].gameObject.AddComponent<AxeSkillCard>();
                card.Init(this,reader.GetComponent<PickupSystem>(),sealChest.Value);
            }
            if (!QuakeUnlocked && goldChest.Value>0 && !hammerCard &&
                hammerReader.Value.TryGet(out var smith,NetworkManager))
            {
                hammerCard = Range.Graves[3].gameObject.AddComponent<AxeSkillCard>();
                hammerCard.Init(this,smith.GetComponent<PickupSystem>(),goldChest.Value);
            }
            if (!LungeUnlocked && ironChest.Value>0 && !swordCard &&
                swordReader.Value.TryGet(out var duelist,NetworkManager))
            {
                swordCard = Range.Graves[2].gameObject.AddComponent<AxeSkillCard>();
                swordCard.Init(this,duelist.GetComponent<PickupSystem>(),ironChest.Value);
            }
            if (!IsServer) return;
            for (int i=0;i<Range.Graves.Length;i++)
            {
                if (paid[i] || Started(i)<=0 || now<Started(i)+Range.Graves[i].Duration) continue;
                if (i==1)
                {
                    if (!cardReader.Value.TryGet(out _,NetworkManager))
                    {
                        sealChest.Value = 0;
                        if (card) Destroy(card);
                        cardReader.Value = default;
                        continue;
                    }
                    if (now < Started(i)+AxeSkillCard.UnlockTime) continue;
                    unlocked.Value = true;
                    NotifyClientRpc();
                }
                else
                {
                    if (i==2 || i==3)
                    {
                        var reading = i==2 ? swordReader : hammerReader;
                        if (!reading.Value.TryGet(out _,NetworkManager))
                        {
                            Chest(i).Value = 0;
                            var visual = i==2 ? swordCard : hammerCard;
                            if (visual) Destroy(visual);
                            reading.Value = default;
                            continue;
                        }
                        if (now < Started(i)+AxeSkillCard.UnlockTime) continue;
                        if (i==2)
                        {
                            lunge.Value = true;
                            LungeNoticeClientRpc();
                        }
                        else
                        {
                            quake.Value = true;
                            QuakeNoticeClientRpc();
                        }
                    }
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

        [ClientRpc]
        void QuakeNoticeClientRpc() => quakeNoticeUntil = Time.time+2;

        [ClientRpc]
        void LungeNoticeClientRpc() => lungeNoticeUntil = Time.time+2;

        void OnGUI()
        {
            if (Time.time<lungeNoticeUntil)
                GUI.Box(new Rect(Screen.width/2-200,127,400,28),"Atılma Kesisi ekibe açıldı  ·  Sol tuşu basılı tut");
            if (Time.time<quakeNoticeUntil)
                GUI.Box(new Rect(Screen.width/2-200,96,400,28),"Yer Sarsıntısı ekibe açıldı  ·  Sol tuşu basılı tut");
            if (Time.time<noticeUntil)
                GUI.Box(new Rect(Screen.width/2-150,65,300,28),"Balta Fırlatma becerisi ekibe açıldı");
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

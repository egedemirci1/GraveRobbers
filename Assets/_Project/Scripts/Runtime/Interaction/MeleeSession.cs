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
        readonly NetworkVariable<bool> seal = new();
        readonly NetworkVariable<float> ghostX = new(-3f);
        readonly NetworkVariable<double> sickleCover = new(), sickleChest = new();
        readonly NetworkVariable<NetworkObjectReference> sickleReader = new();
        readonly NetworkVariable<bool> harvest = new();
        readonly NetworkVariable<double> extraCover = new(), extraChest = new();
        readonly NetworkVariable<bool> extraPaid = new();
        readonly NetworkVariable<uint> testPlots = new();
        readonly NetworkVariable<double> yardAxe = new(), yardSword = new();
        readonly NetworkVariable<NetworkObjectReference> yardAxeReader = new(), yardSwordReader = new();
        internal bool ExtraPaid => extraPaid.Value;
        internal bool HarvestUnlocked => harvest.Value;
        AxeSkillCard sickleCard;
        float harvestNoticeUntil;
        float patrolDirection = 1;
        internal bool SealUnlocked => seal.Value;
        float sealNoticeUntil;
        internal bool LungeUnlocked => lunge.Value;
        AxeSkillCard swordCard;
        double lungeNoticeUntil;
        internal bool QuakeUnlocked => quake.Value;
        AxeSkillCard hammerCard;
        double quakeNoticeUntil;
        AxeSkillCard card;
        readonly bool[] paid = new bool[World.GravePit.Count];
        double noticeUntil;
        public bool Unlocked => unlocked.Value;
        NetworkVariable<double> Cover(int i) => i switch
        {
            0 => woodCover, 1 => sealCover, 2 => ironCover, 4 => sickleCover, 5 => extraCover, _ => goldCover
        };
        NetworkVariable<double> Chest(int i) => i switch
        {
            0 => woodChest, 1 => sealChest, 2 => ironChest, 4 => sickleChest, 5 => extraChest, _ => goldChest
        };
        internal double Opened(int index) => Cover(index).Value;
        internal double Started(int index) => Chest(index).Value;

        internal int TestHits(int index) => index==1 ? Digs.Value : (int)(testPlots.Value >> (index*4) & 15);

        internal void Dig(int index=1)
        {
            if (!IsServer || TestHits(index)>=World.DigSite.RequiredHits) return;
            if (index==1) Digs.Value++;
            else testPlots.Value += 1u << (index*4);
        }

        internal void Use(PickupSystem player, int index, bool chest)
        {
            if (!IsServer || (uint)index>=Range.Graves.Length || paid[index] || !player ||
                !player.IsSpawned || player.IsDead || player.SeatedIndex>=0) return;
            var grave = Range.Graves[index];
            if (!grave || !grave.isActiveAndEnabled || !grave.Site.Ready || grave.Started>0 || !player.GraveVisible(grave)) return;
            double now = NetworkManager.ServerTime.Time;
            if (!chest)
            {
                if (grave.Opened==0) Cover(index).Value = now;
                return;
            }
            if (grave.Opened==0 || now<grave.Opened+.70) return;
            if (index is >=1 and <=4)
            {
                if (Reading(player)) return;
                if (index==1) cardReader.Value = player.NetworkObject;
                else if (index==2) swordReader.Value = player.NetworkObject;
                else if (index==4) sickleReader.Value = player.NetworkObject;
                else hammerReader.Value = player.NetworkObject;
            }
            Chest(index).Value = now;
        }

        internal bool Reading(PickupSystem player)
        {
            return ReadingYard(player,1) || ReadingYard(player,2)
                || (!Unlocked && Started(1)>0 && cardReader.Value.TryGet(out var a,NetworkManager) && a==player.NetworkObject)
                || (!HarvestUnlocked && Started(4)>0 && sickleReader.Value.TryGet(out var d,NetworkManager) && d==player.NetworkObject)
                || (!LungeUnlocked && Started(2)>0 && swordReader.Value.TryGet(out var c,NetworkManager) && c==player.NetworkObject)
                || (!QuakeUnlocked && Started(3)>0 && hammerReader.Value.TryGet(out var b,NetworkManager) && b==player.NetworkObject);
        }

        void Update()
        {
            if (!IsSpawned || !NetworkManager || !NetworkManager.IsListening || !Range) return;
            double now = NetworkManager.ServerTime.Time;
            if (Range.Graves[1] && !Unlocked && sealChest.Value>0 && !card &&
                cardReader.Value.TryGet(out var reader,NetworkManager))
            {
                card = Range.Graves[1].gameObject.AddComponent<AxeSkillCard>();
                card.Init(this,reader.GetComponent<PickupSystem>(),sealChest.Value);
            }
            if (Range.Graves[3] && !QuakeUnlocked && goldChest.Value>0 && !hammerCard &&
                hammerReader.Value.TryGet(out var smith,NetworkManager))
            {
                hammerCard = Range.Graves[3].gameObject.AddComponent<AxeSkillCard>();
                hammerCard.Init(this,smith.GetComponent<PickupSystem>(),goldChest.Value);
            }
            if (Range.Graves[2] && !LungeUnlocked && ironChest.Value>0 && !swordCard &&
                swordReader.Value.TryGet(out var duelist,NetworkManager))
            {
                swordCard = Range.Graves[2].gameObject.AddComponent<AxeSkillCard>();
                swordCard.Init(this,duelist.GetComponent<PickupSystem>(),ironChest.Value);
            }
            if (Range.Graves[4] && !HarvestUnlocked && sickleChest.Value>0 && !sickleCard &&
                sickleReader.Value.TryGet(out var reaper,NetworkManager))
            {
                sickleCard = Range.Graves[4].gameObject.AddComponent<AxeSkillCard>();
                sickleCard.Init(this,reaper.GetComponent<PickupSystem>(),sickleChest.Value);
            }
            Patrol();
            if (!IsServer) return;
            FinishYard(1,now);
            FinishYard(2,now);
            for (int i=0;i<Range.Graves.Length;i++)
            {
                if (!Range.Graves[i] || paid[i] || Started(i)<=0 || now<Started(i)+Range.Graves[i].Duration) continue;
                if (i==1 || i==4)
                {
                    var reading = i==1 ? cardReader : sickleReader;
                    if (!reading.Value.TryGet(out _,NetworkManager))
                    {
                        Chest(i).Value = 0;
                        var visual = i==1 ? card : sickleCard;
                        if (visual) Destroy(visual);
                        reading.Value = default;
                        continue;
                    }
                    if (now < Started(i)+AxeSkillCard.UnlockTime) continue;
                    if (i==1)
                    {
                        unlocked.Value = true;
                        NotifyClientRpc();
                    }
                    else
                    {
                        harvest.Value = true;
                        HarvestNoticeClientRpc();
                    }
                }
                else
                {
                    if (i==0)
                    {
                        seal.Value = true;
                        SealNoticeClientRpc();
                    }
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
                    if (i==5) extraPaid.Value = true;
                    Range.Graves[i].SpawnWatch();
                }
                paid[i]=true;
            }
        }

        void Patrol()
        {
            if (Range.Targets.Length<4) return;
            var ghost = Range.Targets[3];
            if (!ghost) return;
            var position = ghost.transform.position;
            float speed = MeleeStake.SpeedAt(position);
            if (IsServer && ghost.Health>0)
            {
                float x = ghostX.Value + patrolDirection*1.6f*speed*Time.deltaTime;
                ghostX.Value = Mathf.Clamp(x,-5,5);
                if (Mathf.Abs(x)>=5) patrolDirection = -patrolDirection;
            }
            position.x = ghostX.Value;
            ghost.transform.position = position;
            ghost.Slowed = speed<1;
        }

        [ClientRpc]
        void NotifyClientRpc() => noticeUntil = Time.time+2;

        [ClientRpc]
        void QuakeNoticeClientRpc() => quakeNoticeUntil = Time.time+2;

        [ClientRpc]
        void LungeNoticeClientRpc() => lungeNoticeUntil = Time.time+2;

        [ClientRpc]
        void SealNoticeClientRpc() => sealNoticeUntil = Time.time+2;

        [ClientRpc]
        void HarvestNoticeClientRpc() => harvestNoticeUntil = Time.time+2;

        void OnGUI()
        {
            if (UnityEngine.SceneManagement.SceneManager.GetActiveScene().name == GameScenes.Gameplay) return;
            if (Time.time<harvestNoticeUntil)
                GUI.Box(new Rect(Screen.width/2-200,189,400,28),"Kan Hasadı ekibe açıldı  ·  Sağ tık");
            if (Time.time<sealNoticeUntil)
                GUI.Box(new Rect(Screen.width/2-200,158,400,28),"Mühürleme ekibe açıldı  ·  Sağ tuşu basılı tut");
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
            if (!_lookGrave || !_lookGrave.TestGrave || !_lookGrave.Ready) return false;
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

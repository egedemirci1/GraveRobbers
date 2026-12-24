using Unity.Netcode;
using UnityEngine;

namespace GraveRobbers.Interaction
{
    internal sealed class YardChest : MonoBehaviour
    {
        internal int Skill;
        internal GraveChest Model;
        internal MeleeRange Range;
        AxeSkillCard card;

        internal static void Build(Transform parent, MeleeRange range, int skill, float x)
        {
            var obj = new GameObject(skill == 1 ? "Mühürlü · Balta kartı" : "Demir · Kılıç kartı");
            obj.transform.SetParent(parent,false);
            obj.transform.localPosition = new(x,.55f,-20.2f);
            var chest = obj.AddComponent<YardChest>();
            chest.Range = range;
            chest.Skill = skill;
            var box = obj.AddComponent<BoxCollider>();
            box.size = new(.61f,.33f,.41f);
            box.center = new(0,.245f,0);
            var mount = new GameObject("Grave chest");
            mount.transform.SetParent(obj.transform,false);
            chest.Model = mount.AddComponent<GraveChest>();
            chest.Model.Build(skill == 1 ? ChestTier.Sealed : ChestTier.Iron);
            chest.Model.Sample(0);
            range.Yard[skill-1] = chest;
        }

        void Update()
        {
            var session = Range ? Range.Session : null;
            if (!session || !session.IsSpawned) return;
            double start = session.YardStart(Skill);
            float elapsed = start > 0 ? (float)(session.NetworkManager.ServerTime.Time-start) : 0;
            Model.Sample(elapsed);
            if (start > 0 && !card && elapsed < AxeSkillCard.UnlockTime &&
                session.YardReader(Skill).TryGet(out var player,session.NetworkManager))
            {
                card = gameObject.AddComponent<AxeSkillCard>();
                card.Init(session,player.GetComponent<PickupSystem>(),start,this);
            }
        }
    }

    public sealed partial class MeleeRange
    {
        internal readonly YardChest[] Yard = new YardChest[2];
    }

    public sealed partial class MeleeSession
    {
        const float YardReadTime = AxeSkillCard.UnlockTime + .36f;
        internal double YardStart(int skill) => (skill == 1 ? yardAxe : yardSword).Value;
        internal NetworkObjectReference YardReader(int skill) =>
            (skill == 1 ? yardAxeReader : yardSwordReader).Value;

        internal bool ReadingYard(PickupSystem player,int skill) =>
            YardStart(skill)>0 && NetworkManager.ServerTime.Time < YardStart(skill)+YardReadTime &&
            YardReader(skill).TryGet(out var obj,NetworkManager) && obj == player.NetworkObject;

        internal void OpenYard(PickupSystem player,int skill)
        {
            if (!IsServer || skill is <1 or >2 || YardStart(skill)>0 || Reading(player)) return;
            var chest = Range.Yard[skill-1];
            if (!chest || !chest.isActiveAndEnabled || !player.CanOpenYard(chest)) return;
            var reader = skill == 1 ? yardAxeReader : yardSwordReader;
            var stamp = skill == 1 ? yardAxe : yardSword;
            reader.Value = player.NetworkObject;
            stamp.Value = NetworkManager.ServerTime.Time;
        }

        void FinishYard(int skill,double now)
        {
            var reader = skill == 1 ? yardAxeReader : yardSwordReader;
            var stamp = skill == 1 ? yardAxe : yardSword;
            if (stamp.Value<=0 || reader.Value.Equals(default(NetworkObjectReference))) return;
            if (!reader.Value.TryGet(out _,NetworkManager))
            {
                stamp.Value = 0;
                reader.Value = default;
                return;
            }
            if (now < stamp.Value+YardReadTime) return;
            reader.Value = default;
            if (skill == 1 && !Unlocked)
            {
                unlocked.Value = true;
                NotifyClientRpc();
            }
            if (skill == 2 && !LungeUnlocked)
            {
                lunge.Value = true;
                LungeNoticeClientRpc();
            }
        }
    }

    public partial class PickupSystem
    {
        YardChest _yardChest;

        internal bool CanOpenYard(YardChest chest)
        {
            if (HandsBusy || !HasFreeHand) return false;
            Vector3 direction = chest.transform.position + Vector3.up*.22f - (transform.position+Vector3.up*1.55f);
            if (direction.magnitude>2.35f || Vector3.Dot(transform.forward,direction)<0) return false;
            foreach (var hit in Physics.RaycastAll(transform.position+Vector3.up*1.55f,direction,
                direction.magnitude,~0,QueryTriggerInteraction.Ignore))
                if (!hit.transform.IsChildOf(transform) && !hit.transform.IsChildOf(chest.transform)) return false;
            return true;
        }

        bool ShowYardChest()
        {
            if (!_yardChest || !_yardChest.Range || !_yardChest.Range.Session) return false;
            var session = _yardChest.Range.Session;
            if (!session.IsSpawned || session.YardStart(_yardChest.Skill)>0) return false;
            bool ready = CanOpenYard(_yardChest) && !session.Reading(this);
            _reticle.Set(ready ? AimCue.Use : AimCue.Blocked);
            _prompt.Show(_yardChest.name,ready ? "E" : null,ready ? "Sandığı aç" :
                !HasFreeHand ? "Bir elini boşalt" : session.Reading(this) ? "Kartı oku" : "Yaklaş");
            return true;
        }

        [ServerRpc]
        void OpenYardServerRpc(int skill)
        {
            if (NetworkManager.TryGetComponent<MeleeRange>(out var range) && range.Session && range.Session.IsSpawned)
                range.Session.OpenYard(this,skill);
        }
    }
}

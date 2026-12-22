#if UNITY_EDITOR
using Unity.Netcode;
using UnityEngine;

namespace GraveRobbers.Interaction
{
    public sealed partial class MeleeSession
    {
        internal readonly NetworkVariable<ulong> Caller = new(ulong.MaxValue);
        internal readonly NetworkVariable<double> ReturnStart = new();
        internal readonly NetworkVariable<double> Arrival = new();
        public bool Returning => ReturnStart.Value>0;
    }

    public sealed partial class MeleeAxe
    {
        PickupSystem receiver;
        Vector3 returnOrigin;
        Quaternion returnRotation;
        const float RaiseTime = .18f;
        const float SettleTime = .22f;

        static Vector3 Palm(Transform player)
        {
            var controller = player.GetComponent<CharacterController>();
            return player.position + player.right*.32f + player.forward*.52f +
                Vector3.up*(controller.height-.28f);
        }

        static Quaternion Upright(Transform player) => player.rotation*Quaternion.Euler(8,0,-8);

        internal double Recall(PickupSystem player)
        {
            receiver = player;
            flying = stuck = false;
            anchor = null;
            body.isKinematic = true;
            body.useGravity = false;
            item.CarryBox.enabled = false;
            returnOrigin = transform.position;
            returnRotation = transform.rotation;
            float distance = Vector3.Distance(returnOrigin,Palm(player.transform));
            session.ReturnStart.Value = item.NetworkManager.ServerTime.Time;
            session.Arrival.Value = session.ReturnStart.Value + RaiseTime + Mathf.Clamp(distance/24f,.32f,1.4f);
            session.FeedbackClientRpc(AxeCue.Return,returnOrigin,Vector3.zero,session.Caller.Value);
            return session.Arrival.Value + SettleTime;
        }

        void AdvanceRecall()
        {
            if (!receiver || !receiver.IsSpawned || receiver.SeatedIndex>=0 ||
                receiver.OwnerClientId!=session.Caller.Value)
            {
                AbortRecall();
                return;
            }

            double now = item.NetworkManager.ServerTime.Time;
            double lift = session.ReturnStart.Value + RaiseTime;
            float t = Mathf.Clamp01((float)((now-lift)/(session.Arrival.Value-lift)));
            if (t<=0) return;
            Transform player = receiver.transform;
            Vector3 grip = Palm(player);
            float arc = 4*t*(1-t);
            // Rotate around the axe's centre in flight. Align the handle before contact.
            Vector3 center = item.CarryBox.center;
            var end = Upright(player);
            float blend = Ease(t);
            var rotation = Quaternion.Slerp(returnRotation,end,blend) *
                Quaternion.Euler(-360*Ease(t/.86f),0,0);
            Vector3 path = Vector3.Lerp(returnOrigin+returnRotation*center,grip+end*center,blend)
                + arc*(Vector3.up*.42f+player.right*.24f);
            item.PlaceAt(path-rotation*center,rotation);
            if (t<1) return;

            item.CarryBox.enabled = true;
            if (!receiver.CatchAxe(item)) { AbortRecall(); return; }
            session.FeedbackClientRpc(AxeCue.Catch,grip,Vector3.zero,session.Caller.Value);
            session.ReturnStart.Value = 0;
            session.Caller.Value = ulong.MaxValue;
            receiver = null;
        }

        void AbortRecall()
        {
            session.FeedbackClientRpc(AxeCue.Stop,transform.position,Vector3.zero,session.Caller.Value);
            session.ReturnStart.Value = session.Arrival.Value = 0;
            session.Caller.Value = ulong.MaxValue;
            receiver = null;
            Release(lastGround+Vector3.up*.45f);
        }

        void BlendCatch(Transform player,ref Vector3 grip,ref Quaternion rotation)
        {
            if (!session || !session.IsSpawned || session.Arrival.Value<=0) return;
            float since = (float)(item.NetworkManager.ServerTime.Time-session.Arrival.Value);
            if (since>=SettleTime) return;
            float blend = Ease(since/SettleTime);
            float recoil = Mathf.Sin(Mathf.Clamp01(since/.16f)*Mathf.PI)*(1-blend);
            grip = Vector3.Lerp(Palm(player),grip,blend)
                - (player.forward*.107f+Vector3.up*.057f)*recoil;
            rotation = Quaternion.Slerp(Upright(player),rotation,blend)*Quaternion.Euler(-18*recoil,0,9*recoil);
        }

        internal static void RaiseHand(Transform player,Transform hand,float elapsed)
        {
            if (!hand) return;
            Vector3 point = Vector3.Lerp(hand.position,Palm(player),Ease(elapsed/RaiseTime));
            AxeGrip.Carry(hand,player,point,Upright(player));
        }
    }

    public partial class PickupSystem
    {
        bool TryRecallAxe()
        {
            if (!NetworkManager.TryGetComponent(out MeleeRange range) || !range.Session ||
                range.Session.Caller.Value!=OwnerClientId || (_lookTarget && _lookTarget!=range.Axe))
                return false;
            if (!range.Session.Returning) RecallAxeServerRpc();
            return true;
        }

        [ServerRpc]
        void RecallAxeServerRpc()
        {
            if (SeatedIndex>=0 || IsPlacing || InTransit || IsPouring ||
                !NetworkManager.TryGetComponent(out MeleeRange range) || !range.Session ||
                !range.Session.Unlocked || range.Session.Returning || range.Session.Caller.Value!=OwnerClientId)
                return;
            var plan = PlanPickup(range.Axe,_serverHeld,_serverLeftHeld,_serverHolsteredWeapon);
            if (plan==HandPlan.MoveRightToLeft)
            {
                _serverLeftHeld = _serverHeld;
                _leftHeldLootRef.Value = _serverHeld.NetworkObject;
                _serverHeld = null;
                _heldLootRef.Value = default;
            }
            else if (plan!=HandPlan.Right) return;
            _busyUntil = range.Axe.GetComponent<MeleeAxe>().Recall(this);
        }

        internal bool CatchAxe(LootItem axe)
        {
            if (!IsServer || _serverHeld || !holdPoint || !axe.ServerTryBeginHold(holdPoint,OwnerClientId))
                return false;
            _serverHeld = axe;
            _heldLootRef.Value = axe.NetworkObject;
            return true;
        }

        void PoseRecall()
        {
            if (!NetworkManager.TryGetComponent(out MeleeRange range) || !range.Session ||
                !range.Session.Returning || range.Session.Caller.Value!=OwnerClientId) return;
            var hand = CarryGrip.Find(transform.Find("Character"),"hand.R");
            MeleeAxe.RaiseHand(transform,hand,(float)(NetworkManager.ServerTime.Time-range.Session.ReturnStart.Value));
            if (_hands) _hands.SetBlendShapeWeight(_curlR,0);
        }
    }
}
#endif

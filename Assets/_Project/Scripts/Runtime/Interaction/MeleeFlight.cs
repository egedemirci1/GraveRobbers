#if UNITY_EDITOR
using UnityEngine;
using Unity.Netcode;
using GraveRobbers.Player;

namespace GraveRobbers.Interaction
{
    public sealed partial class MeleeAxe
    {
        MeleeSession session;
        Rigidbody body;
        Vector3 origin, direction, lastGround;
        Transform thrower, anchor;
        Vector3 localHit;
        Quaternion localRotation;
        float age;
        bool flying, stuck;
        public bool Flying => flying;
        public bool Unlocked => session && session.Unlocked;
        internal static Vector3 Travel(Vector3 dir,float time)
            => dir*(25f*time)+Vector3.down*(2.25f*time*time);

        internal void Launch(Transform source,Vector3 from,Vector3 aim)
        {
            thrower = source;
            session.Caller.Value = source.GetComponent<PickupSystem>().OwnerClientId;
            lastGround = source.position + source.forward*.6f;
            origin = from;
            direction = aim.normalized;
            age = 0;
            stuck = false;
            flying = true;
            body.isKinematic = true;
            body.useGravity = false;
            item.CarryBox.enabled = false;
            start = float.NegativeInfinity;
            Spin();
        }

        void Spin()
        {
            var center = origin + Travel(direction,age);
            var rot = Quaternion.LookRotation(direction) * Quaternion.Euler(age*1050,0,0);
            item.PlaceAt(center-rot*item.CarryBox.center,rot);
        }

        void FixedUpdate()
        {
            if (!item || !item.IsServer) return;
            if (session.Returning) { AdvanceRecall(); return; }
            if (item.IsHeld.Value)
            {
                if (session.Caller.Value!=ulong.MaxValue) session.Caller.Value = ulong.MaxValue;
                stuck = false;
                return;
            }
            if (stuck)
            {
                if (anchor) item.PlaceAt(anchor.TransformPoint(localHit),anchor.rotation*localRotation);
                else Release(lastGround+Vector3.up*.4f);
                return;
            }
            if (!flying) return;
            Vector3 prev = origin+Travel(direction,age);
            age += Time.fixedDeltaTime;
            Vector3 next = origin+Travel(direction,age);
            Vector3 delta = next-prev;
            float nearest = float.MaxValue;
            RaycastHit impact = default;
            foreach (var hit in Physics.SphereCastAll(prev,.055f,delta,delta.magnitude,~0,QueryTriggerInteraction.Ignore))
            {
                if (hit.transform.IsChildOf(thrower) || hit.distance>=nearest || hit.collider==item.CarryBox) continue;
                nearest = hit.distance;
                impact = hit;
            }
            if (impact.collider)
            {
                Impact(impact,delta.normalized);
                return;
            }
            if (Physics.Raycast(next,Vector3.down,out var floor,10) && floor.normal.y>.8f && !floor.rigidbody)
                lastGround = floor.point;
            if (age>3 || next.y<-.5f || Mathf.Abs(next.x)>24 || Mathf.Abs(next.z)>24)
                Release(lastGround+Vector3.up*.45f);
            else Spin();
        }

        void Impact(RaycastHit hit,Vector3 velocity)
        {
            flying = false;
            var dummy = hit.collider.GetComponent<MeleeDummy>();
            if (dummy && dummy.name=="Canlı")
                dummy.Hit(hit.point.y-dummy.transform.position.y>1.7f ? 150 : 85);
            if (hit.collider is CharacterController || (dummy && dummy.name=="Metal") ||
                (!dummy && hit.collider.name!="Ground"))
            {
                Release(hit.point+hit.normal*.36f);
                body.linearVelocity = Vector3.Reflect(velocity,hit.normal)*2;
                return;
            }
            stuck = true;
            anchor = hit.collider.transform;
            var forward = -hit.normal;
            var up = Mathf.Abs(forward.y)>.85f ? -Vector3.forward : Vector3.up;
            // Low strikes leave the handle above the dirt, clear of the target base.
            if (dummy && hit.point.y-anchor.position.y<.8f) up = Vector3.down;
            // Place the edge just below the surface; angle the haft out for retrieval.
            var rot = Quaternion.LookRotation(forward,up)*Quaternion.Euler(24,0,0);
            var pivot = hit.point+forward*.025f-rot*new Vector3(0,.438f,.168f);
            localHit = anchor.InverseTransformPoint(pivot);
            localRotation = Quaternion.Inverse(anchor.rotation)*rot;
            item.PlaceAt(pivot,rot);
            item.CarryBox.enabled = true;
        }

        void Release(Vector3 center)
        {
            flying = stuck = false;
            item.PlaceAt(center-transform.rotation*item.CarryBox.center,transform.rotation);
            item.CarryBox.enabled = true;
            body.isKinematic = false;
            body.useGravity = true;
        }
    }

    public partial class PickupSystem
    {
        internal void TryThrowAxe(MeleeAxe axe,Vector3 direction)
        {
            if (!axe.Unlocked || SeatedIndex>=0 || axe.Swinging || IsPlacing) return;
            if (!IsServer && !GetComponent<PlayerStamina>().CanSpendMelee(20)) return;
            RequestAxeServerRpc(axe.GetComponent<NetworkObject>(),direction);
        }

        [ServerRpc]
        void RequestAxeServerRpc(NetworkObjectReference expected,Vector3 direction)
        {
            if (InTransit || IsPlacing || IsPouring || SeatedIndex>=0 || !_serverHeld ||
                !expected.TryGet(out var net) || net!=_serverHeld.NetworkObject ||
                !_serverHeld.IsHeld.Value || _serverHeld.HeldByClientId.Value!=OwnerClientId ||
                !_serverHeld.TryGetComponent(out MeleeAxe axe) || !axe.Unlocked || axe.Swinging ||
                !(direction.sqrMagnitude is >.99f and <1.01f)) return;
            var ray = playerController.DigSight();
            if (Vector3.Dot(ray.direction,direction)<.9f) return;
            Vector3 from = ray.origin+direction*.43f;
            foreach (var hit in Physics.SphereCastAll(ray.origin,.065f,direction,.45f,~0,QueryTriggerInteraction.Ignore))
                if (!hit.transform.IsChildOf(transform)) return;
            if (IsOwner && !GetComponent<PlayerStamina>().TrySpendMelee(20)) return;
            if (!IsOwner) SpendAxeClientRpc();
            ServerReleaseHeld(_serverHeld);
            axe.Launch(transform,from,direction);
            _busyUntil = NetworkManager.ServerTime.Time+.32;
        }

        [ClientRpc]
        void SpendAxeClientRpc()
        {
            if (IsOwner && !IsServer) GetComponent<PlayerStamina>().TrySpendMelee(20);
        }
    }
}
#endif

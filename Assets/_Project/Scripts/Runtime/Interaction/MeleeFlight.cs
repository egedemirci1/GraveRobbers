using UnityEngine;
using Unity.Netcode;
using GraveRobbers.Player;

namespace GraveRobbers.Interaction
{
    public sealed partial class MeleeAxe
    {
        MeleeSession session;
        Rigidbody body;
        Vector3 origin, velocity, lastGround;
        Transform thrower, anchor;
        Vector3 localHit;
        Quaternion localRotation;
        float age;
        bool flying, stuck;
        float embeddedAt;
        static readonly Vector3 Edge = new(0,.438f,.168f);
        public bool Flying => flying;
        public bool Unlocked => session && session.Unlocked;
        const float ThrowSpeed = 19f;
        const float Gravity = 9.81f;
        const float FlightHitRadius = .14f;
        internal static Vector3 ReleaseCenter(Ray sight,Vector3 right)
            => sight.origin+sight.direction*.54f+right*.16f-Vector3.Cross(sight.direction,right)*.055f;

        // Choose a single launch velocity. Nothing steers the axe after release.
        internal static Vector3 ThrowVelocity(Vector3 from,Vector3 target)
        {
            Vector3 offset = target-from;
            float duration = Mathf.Max(.035f,offset.magnitude/ThrowSpeed);
            return offset/duration + Vector3.up*(Gravity*.5f*duration);
        }

        internal static Vector3 Travel(Vector3 initial,float time)
            => initial*time+Vector3.down*(Gravity*.5f*time*time);

        internal static Quaternion FlightRotation(Vector3 initial,float time)
        {
            Vector3 tangent = initial-Vector3.up*(Gravity*time);
            return Quaternion.LookRotation(tangent)*Quaternion.AngleAxis(-16f,Vector3.forward)
                *Quaternion.AngleAxis(28f+time*940f,Vector3.right);
        }

        internal void Launch(Transform source,Vector3 from,Vector3 initial)
        {
            thrower = source;
            session.Caller.Value = source.GetComponent<PickupSystem>().OwnerClientId;
            lastGround = source.position + source.forward*.6f;
            origin = from;
            velocity = initial;
            age = 0;
            stuck = false;
            flying = true;
            body.isKinematic = true;
            body.useGravity = false;
            item.CarryBox.enabled = false;
            start = float.NegativeInfinity;
            Spin();
            session.FeedbackClientRpc(AxeCue.Throw,origin,Vector3.zero,session.Caller.Value);
        }

        void Spin()
        {
            var center = origin + Travel(velocity,age);
            var rot = FlightRotation(velocity,age);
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
                if (anchor) SetEmbeddedPose();
                else Release(lastGround+Vector3.up*.4f);
                return;
            }
            if (!flying) return;
            Vector3 prev = origin+Travel(velocity,age);
            age += Time.fixedDeltaTime;
            Vector3 next = origin+Travel(velocity,age);
            Vector3 delta = next-prev;
            float nearest = float.MaxValue;
            RaycastHit impact = default;
            foreach (var hit in Physics.SphereCastAll(prev,FlightHitRadius,delta,delta.magnitude,~0,QueryTriggerInteraction.Ignore))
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
            // Route chunks extend far beyond the departure yard. World-space X/Z
            // limits here made every throw outside the yard stop immediately.
            if (age>3 || next.y<-.5f)
            {
                session.FeedbackClientRpc(AxeCue.Stop,next,Vector3.zero,session.Caller.Value);
                Release(lastGround+Vector3.up*.45f);
            }
            else Spin();
        }

        void SetEmbeddedPose()
        {
            // Damped oscillation about the buried edge keeps the contact point fixed.
            float t = Time.fixedTime-embeddedAt;
            float angle = t<.38f ? 8f*Mathf.Exp(-11*t)*Mathf.Sin(64*t) : 0;
            var rest = anchor.rotation*localRotation;
            var rotation = rest*Quaternion.AngleAxis(angle,Vector3.right);
            item.PlaceAt(anchor.TransformPoint(localHit)+rest*Edge-rotation*Edge,rotation);
        }

        void Impact(RaycastHit hit,Vector3 velocity)
        {
            flying = false;
            var dummy = hit.collider.GetComponentInParent<MeleeDummy>();
            var zombie = hit.collider.GetComponentInParent<World.CemeteryZombie>();
            if (zombie) zombie.TakeHit(origin,hit.point.y-zombie.transform.position.y>1.48f ? 150 : 85);
            var cue = zombie || hit.collider is CharacterController || (dummy && dummy.name=="Canlı") ? AxeCue.Target :
                dummy && dummy.name=="Metal" ? AxeCue.Metal :
                dummy && dummy.name=="Ahşap" ? AxeCue.Wood : AxeCue.Dirt;
            session.FeedbackClientRpc(cue,hit.point,hit.normal,session.Caller.Value);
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
            embeddedAt = Time.fixedTime;
            var pivot = hit.point+forward*.025f-rot*Edge;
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
        float axeReleasedAt = float.NegativeInfinity;
        Transform throwingHand;

        void PoseAxeRelease()
        {
            float elapsed = Time.time-axeReleasedAt;
            if (!throwingHand || elapsed>=.31f || RightHeldItem || SeatedIndex>=0) return;
            float push = Mathf.SmoothStep(0,1,elapsed/.115f);
            float recover = Mathf.SmoothStep(0,1,Mathf.InverseLerp(.09f,.31f,elapsed));
            Ray sight = playerController.DigSight();
            Vector3 up = Vector3.Cross(sight.direction,transform.right);
            Vector3 wrist = sight.origin+sight.direction*(.35f+.115f*push)
                +transform.right*(.143f-.095f*push)-up*(.225f+.115f*push);
            Transform lower = throwingHand.parent, upper = lower.parent;
            Quaternion a = upper.localRotation, b = lower.localRotation, c = throwingHand.localRotation;
            WeaponGrip.FixedWrist(throwingHand,wrist,sight.direction-up*(.35f*push),
                -transform.right-up*.38f,transform.right);
            upper.localRotation = Quaternion.Slerp(upper.localRotation,a,recover);
            lower.localRotation = Quaternion.Slerp(lower.localRotation,b,recover);
            throwingHand.localRotation = Quaternion.Slerp(throwingHand.localRotation,c,recover);
        }

        internal void TryThrowAxe(MeleeAxe axe,Vector3 direction)
        {
            if (!axe.Unlocked || SeatedIndex>=0 || axe.Swinging || IsPlacing) return;
            if (!IsServer && !GetComponent<PlayerStamina>().CanSpendMelee(20)) return;
            RequestAxeServerRpc(axe.GetComponent<NetworkObject>(),direction);
            if (!throwingHand) throwingHand = CarryGrip.Find(transform.Find("Character"),"hand.R");
            axeReleasedAt = Time.time;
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
            ray.direction = direction.normalized;
            Vector3 from = MeleeAxe.ReleaseCenter(ray,transform.right);
            Vector3 reach = from-ray.origin;
            foreach (var hit in Physics.SphereCastAll(ray.origin,.065f,reach,reach.magnitude+.02f,~0,QueryTriggerInteraction.Ignore))
                if (!hit.transform.IsChildOf(transform) && hit.collider!=_serverHeld.CarryBox) return;

            float distance = float.PositiveInfinity;
            foreach (var hit in Physics.RaycastAll(ray,16f,~0,QueryTriggerInteraction.Ignore))
                if (!hit.transform.IsChildOf(transform) && hit.collider!=_serverHeld.CarryBox)
                    distance = Mathf.Min(distance,hit.distance);
            // In open space the arc crosses the sight line at eleven metres.
            if (float.IsInfinity(distance)) distance = 11f;
            if (distance<.65f) return;
            Vector3 initial = MeleeAxe.ThrowVelocity(from,ray.GetPoint(distance));
            if (IsOwner && !GetComponent<PlayerStamina>().TrySpendMelee(20)) return;
            if (!IsOwner) SpendAxeClientRpc();
            ServerReleaseHeld(_serverHeld);
            axe.Launch(transform,from,initial);
            _busyUntil = NetworkManager.ServerTime.Time+.32;
        }

        [ClientRpc]
        void SpendAxeClientRpc()
        {
            if (IsOwner && !IsServer) GetComponent<PlayerStamina>().TrySpendMelee(20);
        }
    }
}

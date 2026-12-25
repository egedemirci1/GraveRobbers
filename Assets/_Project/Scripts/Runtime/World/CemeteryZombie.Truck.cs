using GraveRobbers.Interaction;
using UnityEngine;

namespace GraveRobbers.World
{
    internal sealed partial class CemeteryZombie
    {
        PickupVehicle ignoredTruck;
        double nextTruckHit;
        bool swingingAtTruck;

        bool CabinTarget(out Vector3 target)
        {
            target = default;
            var truck = PickupVehicle.Current;
            if (!truck || !VehicleSeatRig.Occupied) return false;
            var p = truck.transform.InverseTransformPoint(transform.position);
            if (Mathf.Abs(p.y) > 1.4f || p.sqrMagnitude > 49f) return false;
            target = truck.transform.TransformPoint(Mathf.Sign(p.x)*1.08f,0,Mathf.Clamp(p.z,-.9f,.55f));
            target.y = transform.position.y;
            return true;
        }

        bool ApproachCabin(double now, double age, float dt)
        {
            if (!CabinTarget(out var target)) return false;
            Vector3 delta = target-transform.position;
            if (delta.sqrMagnitude < .001f || (now >= alertUntil && delta.sqrMagnitude > 9f)) return false;
            Vector3 eye = transform.position + Vector3.up*1.2f;
            if (Physics.Linecast(eye,target+Vector3.up*1.2f,out var hit,~0,QueryTriggerInteraction.Ignore)
                && !hit.collider.GetComponentInParent<PickupVehicle>()) return false;
            Vector3 dir = delta.normalized;
            transform.rotation = Quaternion.RotateTowards(transform.rotation,Quaternion.LookRotation(dir),230f*dt);
            if (delta.sqrMagnitude > 1.2f*1.2f)
            {
                // Follow the outside of the hood or bed to reach the near door.
                var truck = PickupVehicle.Current.transform;
                var local = truck.InverseTransformPoint(transform.position);
                if (Mathf.Abs(local.x) < 1.8f && (local.z > 2.8f || local.z < -3.4f))
                    dir = truck.right * Mathf.Sign(local.x);
                Walk(dir,dt*1.55f);
            }
            else if (age >= Recovery && Vector3.Dot(transform.forward,dir) > .8f)
            {
                victim = null;
                swingingAtTruck = true;
                state.Swing = now;
            }
            return true;
        }

        void FilterTruckContacts()
        {
            if (!capsule.enabled) { ignoredTruck = null; return; }
            var truck = PickupVehicle.Current;
            if (!truck || truck == ignoredTruck) return;
            truck.IgnoreZombie(capsule);
            ignoredTruck = truck;
        }

        // Pickup chassis spans -3.49 to +2.87 along the local Z axis.
        static bool InFootprint(Vector3 p, float radius) =>
            Mathf.Abs(p.x) < 1.22f + radius && p.z > -3.49f-radius && p.z < 2.87f+radius &&
            p.y > -1.6f && p.y < 2f;

        bool InsideTruck(Vector3 feet)
        {
            var truck = PickupVehicle.Current;
            return truck && InFootprint(truck.transform.InverseTransformPoint(feet), capsule.radius + .06f);
        }

        int ImpactDamage(float speed) => speed < 5f ? 0 : speed >= 10f ? maxHealth : Mathf.RoundToInt(speed*9f);

        internal void TruckContact(Pose from, Pose to, Vector3 velocity, double now)
        {
            if (!route || !route.IsServer || route.Finished || !state.Spawned || Dead || (transform.position-to.position).sqrMagnitude > 400f) return;
            float radius = capsule.radius;
            Vector3 delta = to.position-from.position;
            // Substeps catch front and reverse contacts between network samples.
            int steps = Mathf.Max(1,Mathf.CeilToInt(delta.magnitude/.45f));
            for (int i=1;i<=steps;i++)
            {
                float t = i/(float)steps;
                Quaternion rot = Quaternion.Slerp(from.rotation,to.rotation,t);
                Vector3 p = Quaternion.Inverse(rot)*(transform.position-(from.position+delta*t));
                if (!InFootprint(p,radius)) continue;
                float side = 1.22f+radius-Mathf.Abs(p.x);
                float end = 3.18f+radius-Mathf.Abs(p.z+.31f);
                Vector3 normal = side < end ? Vector3.right*Mathf.Sign(p.x) : Vector3.forward*Mathf.Sign(p.z+.31f);
                float closing = Vector3.Dot(velocity,rot*normal);
                int damage = ImpactDamage(closing);
                if (damage > 0 && now >= nextTruckHit)
                {
                    nextTruckHit = now+.8;
                    if (state.Damage + damage >= maxHealth)
                    {
                        Vector3 direction = Vector3.ProjectOnPlane(velocity, Vector3.up).normalized;
                        state.TruckLaunch = direction * Mathf.Clamp(closing * .85f, 5f, 16f) + Vector3.up * 3.8f;
                    }
                    TakeHit(from.position, damage);
                    if (Dead) return;
                }
                var relative = Quaternion.Inverse(to.rotation)*(transform.position-to.position);
                if (!InFootprint(relative,radius)) return;
                // Keep living targets outside the truck without applying any force to it.
                Vector3 push = to.rotation*normal;
                float distance = Mathf.Min(3f,Mathf.Min(side,end)+.12f+Mathf.Max(0,Vector3.Dot(delta,push))*(1-t));
                Vector3 feet = transform.position;
                if (Physics.SphereCast(feet+Vector3.up*.85f,radius,push,out var obstacle,distance,
                    ~0,QueryTriggerInteraction.Ignore) && !obstacle.collider.GetComponentInParent<PickupVehicle>()) return;
                if (!Physics.Raycast(feet+push*distance+Vector3.up*.5f, Vector3.down,out var ground,
                    1.2f,~0,QueryTriggerInteraction.Ignore) || ground.rigidbody || ground.normal.y < .65f) return;
                transform.position = state.Position = ground.point;
                Publish();
                return;
            }
        }
    }
}

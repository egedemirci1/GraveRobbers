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

        static Vector3 TruckNormal(Vector3 point, float radius)
        {
            float side = 1.22f + radius - Mathf.Abs(point.x);
            float end = 3.18f + radius - Mathf.Abs(point.z + .31f);
            return side < end
                ? Vector3.right * (point.x >= 0 ? 1 : -1)
                : Vector3.forward * (point.z >= -.31f ? 1 : -1);
        }

        void BounceOutsideTruck(Pose truck, Vector3 preferred, float speed)
        {
            Vector3 feet = transform.position;
            Vector3 local = Quaternion.Inverse(truck.rotation)*(feet-truck.position);
            float radius = capsule.radius + .08f;
            if (!InFootprint(local,radius)) return;

            float bounce = Mathf.Clamp(.35f + speed*.09f,.35f,1.6f);
            // Try the impact face first. A curb or wall may require another face.
            for (int attempt=0; attempt<8; attempt++)
            {
                Vector3 normal = Quaternion.Euler(0,(attempt%4)*90f,0)*preferred;
                float gap = attempt < 4 ? bounce : .04f;
                Vector3 target = local;
                if (Mathf.Abs(normal.x) > .5f)
                    target.x = Mathf.Sign(normal.x)*(1.22f+radius+gap);
                else
                    target.z = normal.z > 0 ? 2.87f+radius+gap : -3.49f-radius-gap;

                Vector3 world = truck.position + truck.rotation*target;
                if (!Physics.Raycast(world+Vector3.up*.8f,Vector3.down,out var ground,
                    2.2f,~0,QueryTriggerInteraction.Ignore) || ground.rigidbody || ground.normal.y < .65f)
                    continue;

                Vector3 low = ground.point+Vector3.up*(capsule.radius+.05f);
                Vector3 high = ground.point+Vector3.up*(capsule.height-capsule.radius);
                if (Physics.CheckCapsule(low,high,capsule.radius,~0,QueryTriggerInteraction.Ignore))
                    continue;
                transform.position = state.Position = ground.point;
                nextStep = Now + .20f;
                return;
            }
        }

        bool ResolveTruckOverlap()
        {
            var truck = PickupVehicle.Current;
            if (!truck || !InsideTruck(transform.position)) return false;
            var pose = new Pose(truck.transform.position,truck.transform.rotation);
            Vector3 local = truck.transform.InverseTransformPoint(transform.position);
            BounceOutsideTruck(pose,TruckNormal(local,capsule.radius),0f);
            return InsideTruck(transform.position);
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
                Vector3 normal = TruckNormal(p,radius);
                float closing = Vector3.Dot(velocity,rot*normal);
                BounceOutsideTruck(to, normal, closing);
                int damage = ImpactDamage(closing);
                if (damage > 0 && now >= nextTruckHit)
                {
                    nextTruckHit = now+.8;
                    if (state.Damage + damage >= maxHealth)
                        state.TruckLaunch = to.rotation*normal * Mathf.Clamp(closing*.85f,5f,16f)
                            + Vector3.up*3.8f;
                    TakeHit(from.position, damage);
                }
                Publish();
                return;
            }
        }
    }
}

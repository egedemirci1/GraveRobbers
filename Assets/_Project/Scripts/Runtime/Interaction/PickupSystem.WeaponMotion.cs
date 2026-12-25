using UnityEngine;

namespace GraveRobbers.Interaction
{
    public partial class PickupSystem
    {
        float _pace, _swing, _lag, _footLift;
        bool _trackingWeapon;

        void UpdateWeaponMotion(bool armed,float step)
        {
            float dt = Time.deltaTime;
            bool active = armed && playerController && SeatedIndex<0 && !IsGroundPickingUp &&
                !IsPlacing && !IsReloading && !IsPouring;
            if (!active || dt<=0)
            {
                _trackingWeapon = false;
                _pace = _swing = _lag = _footLift = 0;
                return;
            }
            float follow = 1-Mathf.Exp(-17*dt);
            _trackingWeapon = true;
            _pace = Mathf.Lerp(_pace,playerController.WeaponPace,1-Mathf.Exp(-10*dt));
            _swing = Mathf.Lerp(_swing,step,follow);
            _lag = Mathf.Lerp(_lag,_swing,1-Mathf.Exp(-11*dt));
            float lift = _leftFoot && _rightFoot ?
                Mathf.Clamp((_leftFoot.position.y-_rightFoot.position.y)/.28f,-1,1) : 0;
            _footLift = Mathf.Lerp(_footLift,lift,follow);
        }

        internal Vector3 ReadyGrip(Vector3 original, Quaternion look, Vector3 offset, float free)
        {
            if (!playerController || SeatedIndex >= 0) return original;
            Vector3 eye = IsOwner ? ShotOrigin : playerController.DigSight().origin;
            Vector3 goal = eye + look * offset;
            // Keep the wrist ahead of the chest when looking straight down.
            Vector3 forward = transform.forward;
            goal += forward * Mathf.Max(0, .20f - Vector3.Dot(goal - transform.position, forward));
            return Vector3.Lerp(original, goal, free);
        }

        void FollowCarriedItem(LootItem item, bool useRight, bool useLeft)
        {
            if (!item || !item.IsHeld.Value || item.HeldByClientId.Value != OwnerClientId ||
                (item.IsWeapon && useRight && !item.IsMeleeTool) || !item.CarryBox || item.TryGetComponent<RouteMapProp>(out _)) return;
            Transform rig = transform.Find("Character");
            Transform r = useRight ? CarryGrip.Find(rig, "hand.R") : null;
            Transform l = useLeft ? CarryGrip.Find(rig, "hand.L") : null;
            if (!r && !l) return;
            Vector3 eye = IsOwner ? ShotOrigin : playerController.DigSight().origin;
            float pitch = playerController.LookPitch;
            float angle = Mathf.Clamp(pitch, -55f, 55f);
            Quaternion tilt = Quaternion.AngleAxis(angle, transform.right);
            Vector3 root = item.transform.position;
            if (Mathf.Abs(angle) < .001f) return;
            var box = item.CarryBox;
            Vector3 center = box.transform.TransformPoint(box.center);
            Vector3 half = Vector3.Scale(box.size, box.transform.lossyScale) * .5f;
            Quaternion basis = box.transform.rotation;
            float limit = Mathf.Min(.22f, Front(center, basis));
            Vector3 shift = Vector3.zero;
            // Reduce tilt if keeping the box clear would pull a wrist out of reach.
            for (int attempt = 0; ; attempt++)
            {
                shift = Vector3.zero;
                for (int i = 0; i < 3; i++)
                {
                    if (r) shift += WeaponGrip.ReachCorrection(r, Target(r.position));
                    if (l) shift += WeaponGrip.ReachCorrection(l, Target(l.position));
                    shift += transform.forward * Mathf.Max(0, limit - Front(Target(center), tilt * basis));
                }
                float error = Mathf.Max(Error(r), Error(l));
                if (error <= .012f) break;
                if (attempt >= 3) return;
                angle *= Mathf.Clamp(.012f / error, .25f, .8f);
                tilt = Quaternion.AngleAxis(angle, transform.right);
            }
            float Error(Transform hand) => hand ? WeaponGrip.ReachCorrection(hand, Target(hand.position)).magnitude : 0;
            float Front(Vector3 point, Quaternion rotation)
            {
                Vector3 n = Quaternion.Inverse(rotation) * transform.forward;
                return Vector3.Dot(point - transform.position, transform.forward)
                    - Vector3.Dot(half, new Vector3(Mathf.Abs(n.x), Mathf.Abs(n.y), Mathf.Abs(n.z)));
            }
            MoveHand(r);
            MoveHand(l);
            item.PlaceAt(Target(root), tilt * item.transform.rotation);

            Vector3 Target(Vector3 point) => eye + tilt * (point - eye) + shift;
            void MoveHand(Transform hand)
            {
                if (!hand || !hand.parent || !hand.parent.parent) return;
                Quaternion facing = tilt * hand.rotation;
                WeaponGrip.SolveTwoBone(hand.parent.parent, hand.parent, hand, Target(hand.position),
                    hand.parent.position + Vector3.down * .12f);
                hand.rotation = facing;
            }
        }

        // Apply before solving the wrists so the item and fingers stay together.
        internal static void SwingWeapon(Transform player,ref Vector3 grip,ref Quaternion rotation,
            float weight,float free,bool gun=false,bool left=false)
        {
            if (free<=0 || !player.TryGetComponent(out PickupSystem motion) || !motion._trackingWeapon) return;
            float side = left ? -1 : 1;
            float swing = side*Mathf.Lerp(motion._swing,motion._lag,weight);
            float lift = side*motion._footLift;
            float amount = .32f*motion._pace*Mathf.Clamp01(free);
            float arc = Mathf.Lerp(.145f,.078f,weight)*(gun ? .55f : 1);
            var offset = new Vector3(side*(.024f-.026f*swing),
                -.075f+.052f*swing*swing+.023f*lift,arc*swing-.022f);
            grip += player.rotation*offset*amount;
            if (!gun)
                rotation *= Quaternion.Euler((8-16*swing+5*lift)*amount,
                    side*5*amount,side*(6*swing-4)*amount);
        }
    }
}

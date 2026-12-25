using UnityEngine;

namespace GraveRobbers.Interaction
{
    public partial class PickupSystem
    {
        float _pace, _swing, _lag, _footLift, _turnLag, _previousYaw;
        bool _trackingWeapon;

        void UpdateWeaponMotion(bool armed,float step)
        {
            float dt = Time.deltaTime;
            float yaw = transform.eulerAngles.y;
            bool active = armed && playerController && SeatedIndex<0 && !IsGroundPickingUp &&
                !IsPlacing && !IsReloading && !IsPouring;
            if (!active || dt<=0)
            {
                _trackingWeapon = false;
                _pace = _swing = _lag = _footLift = _turnLag = 0;
                return;
            }
            float follow = 1-Mathf.Exp(-17*dt);
            float turn = _trackingWeapon ? Mathf.DeltaAngle(_previousYaw,yaw)/dt : 0;
            _trackingWeapon = true;
            _previousYaw = yaw;
            _turnLag = Mathf.Lerp(_turnLag,Mathf.Clamp(turn/220,-1,1),1-Mathf.Exp(-9*dt));
            _pace = Mathf.Lerp(_pace,playerController.WeaponPace,1-Mathf.Exp(-10*dt));
            _swing = Mathf.Lerp(_swing,step,follow);
            _lag = Mathf.Lerp(_lag,_swing,1-Mathf.Exp(-11*dt));
            float lift = _leftFoot && _rightFoot ?
                Mathf.Clamp((_leftFoot.position.y-_rightFoot.position.y)/.28f,-1,1) : 0;
            _footLift = Mathf.Lerp(_footLift,lift,follow);
        }

        // Apply before solving the wrists so the item and fingers stay together.
        internal static void SwingWeapon(Transform player,ref Vector3 grip,ref Quaternion rotation,
            float weight,float free,bool gun=false,bool left=false)
        {
            if (free<=0 || !player.TryGetComponent(out PickupSystem motion) || !motion._trackingWeapon) return;
            float side = left ? -1 : 1;
            float swing = side*Mathf.Lerp(motion._swing,motion._lag,weight);
            float lift = side*motion._footLift;
            float amount = motion._pace*Mathf.Clamp01(free);
            float arc = Mathf.Lerp(.145f,.078f,weight)*(gun ? .55f : 1);
            float drift = motion._turnLag;
            var offset = new Vector3(side*(.024f-.026f*swing)-.038f*drift,
                -.075f+.052f*swing*swing+.023f*lift,arc*swing-.022f);
            grip += player.rotation*offset*amount;
            if (!gun)
                rotation *= Quaternion.Euler((8-16*swing+5*lift)*amount,
                    (side*5-9*drift)*amount,side*(6*swing-4)*amount);
        }
    }
}

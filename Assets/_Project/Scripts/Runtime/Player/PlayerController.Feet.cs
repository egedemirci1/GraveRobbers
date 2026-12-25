using UnityEngine;

namespace GraveRobbers.Player
{
    public partial class PlayerController
    {
        Transform _leftAnkle, _rightAnkle;
        bool _secondAvatar;
        readonly RaycastHit[] _footHits = new RaycastHit[16];
        float _footCorrection;

        // Remote controllers are disabled. The blocker still follows the network root,
        // which can interpolate below a rising road between snapshots.
        void GroundRemoteBody()
        {
            Vector3 bottom = transform.TransformPoint(_controller.center-Vector3.up*_controller.height*.5f);
            float ground = FloorHeight(bottom);
            if (float.IsNegativeInfinity(ground)) return;
            float clearance = _secondAvatar ? _controller.skinWidth : .015f;
            float lift = Mathf.Clamp(ground+clearance-bottom.y,0,.4f);
            if (lift>0) transform.position += Vector3.up*lift;
        }

        float FloorHeight(Vector3 point)
        {
            float ground = float.NegativeInfinity;
            int count = Physics.RaycastNonAlloc(point+Vector3.up*.3f,Vector3.down,_footHits,
                .75f,~0,QueryTriggerInteraction.Ignore);
            for (int i=0;i<count;i++)
            {
                var hit = _footHits[i];
                if (hit.transform.IsChildOf(transform) || hit.rigidbody || hit.normal.y<.75f ||
                    hit.collider.GetComponentInParent<PlayerController>()) continue;
                ground = Mathf.Max(ground,hit.point.y);
            }
            return ground;
        }

        void RemoveFootCorrection()
        {
            _visual.position -= Vector3.up*_footCorrection;
            _footCorrection = 0;
        }

        void AlignVisualFeet()
        {
            if (!_visual || !_animGrounded.Value || IsSeated) return;
            if (!_leftAnkle || !_rightAnkle)
            {
                _leftAnkle = FindNamed(_visual,"foot.L");
                _rightAnkle = FindNamed(_visual,"foot.R");
            }
            if (!_leftAnkle || !_rightAnkle) return;
            Vector3 l = _leftAnkle.position, r = _rightAnkle.position;
            float ankleHeight = _secondAvatar ? .116f : .075f;
            float correction = Mathf.Max(FloorHeight(l)-l.y,FloorHeight(r)-r.y)+ankleHeight;
            if (float.IsNegativeInfinity(correction)) return;
            bool idle = _secondAvatar && _animSpeed.Value<.05f && CrouchAmount<.01f;
            _footCorrection = Mathf.Clamp(correction,idle ? -.06f : 0,.22f);
            _visual.position += Vector3.up*_footCorrection;
        }
    }
}

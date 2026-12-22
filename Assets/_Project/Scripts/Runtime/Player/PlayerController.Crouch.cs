using GraveRobbers.Interaction;
using UnityEngine;
using UnityEngine.InputSystem;

namespace GraveRobbers.Player
{
    public partial class PlayerController
    {
        const float CrouchDrop = .48f;
        const float CrouchTime = .23f;
        readonly Collider[] _headroom = new Collider[16];
        InputAction _crouchAction;
        Vector3 _standingCenter;
        float _standingHeight, _crouchPhase;
        Transform _pelvis, _back, _ankleL, _ankleR;

        public float CrouchAmount { get; private set; }
        public bool IsCrouching => CrouchAmount > 0f || _crouching.Value;
        internal float StanceDrop => _standingHeight - _controller.height;

        void UpdateCrouch(bool grounded)
        {
            bool requested = _crouchAction != null && _crouchAction.IsPressed();
            bool down = requested && (grounded || IsCrouching);
            if (!down && _crouchPhase > 0f && !HasStandingRoom())
                down = true;
            if (_crouching.Value != down) _crouching.Value = down;
            AdvanceCrouch(down);
        }

        void AdvanceCrouch(bool down)
        {
            float next = Mathf.MoveTowards(_crouchPhase, down ? 1f : 0f, Time.deltaTime / CrouchTime);
            if (_crouchPhase != next) SetCrouchAmount(next);
        }

        void SetCrouchAmount(float phase)
        {
            _crouchPhase = phase;
            CrouchAmount = Mathf.SmoothStep(0f, 1f, phase);
            float drop = Mathf.Min(CrouchDrop, Mathf.Max(0f, _standingHeight - 2f * _controller.radius)) * CrouchAmount;
            Vector3 center = _standingCenter - Vector3.up * (.5f * drop);
            _controller.height = _standingHeight - drop;
            _controller.center = center;
            if (_blocker)
            {
                _blocker.height = _controller.height;
                _blocker.center = center;
            }
        }

        // Only test the extra volume swept by the upper hemisphere when standing.
        bool HasStandingRoom()
        {
            float radius = _controller.radius;
            Vector3 top = transform.TransformPoint(_standingCenter + Vector3.up * (_standingHeight * .5f - radius));
            Vector3 start = top - transform.up * (_standingHeight - _controller.height);
            int count = Physics.OverlapCapsuleNonAlloc(start, top, radius, _headroom,
                Physics.AllLayers, QueryTriggerInteraction.Ignore);
            if (count == _headroom.Length) return false;
            for (int i = 0; i < count; i++)
            {
                Collider hit = _headroom[i];
                if (hit.transform.IsChildOf(transform) ||
                    Physics.GetIgnoreLayerCollision(gameObject.layer, hit.gameObject.layer) ||
                    Physics.GetIgnoreCollision(_controller, hit)) continue;
                var item = hit.GetComponentInParent<LootItem>();
                if (item && item.IsHeld.Value && item.HeldByClientId.Value == OwnerClientId) continue;
                return false;
            }
            return true;
        }

        void BindCrouch(Animator rig)
        {
            if (!rig || !rig.isHuman)
            {
                _pelvis = null;
                return;
            }
            _pelvis = rig.GetBoneTransform(HumanBodyBones.Hips);
            _back = rig.GetBoneTransform(HumanBodyBones.Spine);
            _ankleL = rig.GetBoneTransform(HumanBodyBones.LeftFoot);
            _ankleR = rig.GetBoneTransform(HumanBodyBones.RightFoot);
        }

        void ApplyCrouchPose()
        {
            if (!_pelvis || !_back || !_ankleL || !_ankleR || IsSeated || (_pickup && _pickup.SeatedIndex >= 0))
                return;
            Pose left = new(_ankleL.position, _ankleL.rotation);
            Pose right = new(_ankleR.position, _ankleR.rotation);
            // Preserve the stride or planted turn from the animator. Let the prop IK
            // run afterwards against the lowered shoulders.
            _pelvis.position -= (Vector3.up * .46f + transform.forward * .12f) * CrouchAmount;
            _back.rotation = Quaternion.AngleAxis(20f * CrouchAmount, transform.right) * _back.rotation;
            BendLeg(_ankleL, left, -1f);
            BendLeg(_ankleR, right, 1f);
        }

        void BendLeg(Transform ankle, Pose foot, float side)
        {
            Transform knee = ankle.parent;
            Transform hip = knee.parent;
            // A full standing stride puts the trailing knee on the ground at this height.
            if (_animSpeed.Value > .15f)
            {
                Vector3 local = transform.InverseTransformPoint(foot.position);
                local.z = Mathf.Clamp(local.z * .62f, -.23f, .27f);
                local.y = Mathf.Min(local.y, .195f);
                foot.position = Vector3.Lerp(foot.position, transform.TransformPoint(local), CrouchAmount);
            }
            Vector3 pole = hip.position + transform.forward + transform.right * (.28f * side);
            WeaponGrip.SolveTwoBone(hip, knee, ankle, foot.position, pole);
            ankle.rotation = foot.rotation;
        }
    }
}

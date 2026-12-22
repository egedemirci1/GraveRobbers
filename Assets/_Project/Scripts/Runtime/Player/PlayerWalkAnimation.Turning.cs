using GraveRobbers.Interaction;
using UnityEngine;

namespace GraveRobbers.Player
{
    public partial class PlayerWalkAnimation
    {
        StandingTurn _turn;

        // Evaluated after the animator and before the hands. Proxies use the same
        // replicated root heading as the owner, without sending individual steps.
        internal void ApplyStandingTurn(bool seated, float crouch)
        {
            if (!_ready || !_mixamo || !_animator || !_animator.enabled) return;
            _turn ??= new StandingTurn(_animator);
            if (seated || !_commandedGrounded || _inAir ||
                (_pickup && (_pickup.IsGroundPickingUp || _pickup.IsPlacing || _pickup.IsPouring ||
                    _pickup.DigPhase is >= 0f and < 1f)))
            {
                _turn.Reset();
                return;
            }
            _turn.Update(transform, _commandedSpeed > StopSpeed, Time.deltaTime, crouch);
        }

        sealed class StandingTurn
        {
            const float StartAngle = 28f;
            const float StepSpan = 60f;
            readonly Transform _hips, _spine, _chest;
            readonly Foot _left, _right;
            Foot _swing;
            Vector3 _origin;
            float _heading, _start, _phase, _duration, _settle, _release;
            bool _planted, _follow, _turning;

            internal StandingTurn(Animator animator)
            {
                _hips = animator.GetBoneTransform(HumanBodyBones.Hips);
                _spine = animator.GetBoneTransform(HumanBodyBones.Spine);
                _chest = animator.GetBoneTransform(HumanBodyBones.Chest);
                _left = new Foot(animator.GetBoneTransform(HumanBodyBones.LeftFoot), -1f);
                _right = new Foot(animator.GetBoneTransform(HumanBodyBones.RightFoot), 1f);
            }

            internal void Reset()
            {
                _planted = _follow = _turning = false;
                _swing = null;
                _settle = _release = 0f;
            }

            internal void Update(Transform root, bool moving, float dt, float crouch)
            {
                if (!_hips || !_spine || !_left.Ankle || !_right.Ankle || dt <= 0f) return;
                if (_planted && (root.position - _origin).sqrMagnitude > 1f)
                    Reset();
                if (moving)
                {
                    if (_turning) BlendOut(root, dt);
                    else
                    {
                        _planted = false;
                        _settle = .16f;
                    }
                    return;
                }
                if (_release > 0f)
                {
                    BlendOut(root, dt);
                    return;
                }
                if (_settle > 0f)
                {
                    _settle -= dt;
                    return;
                }
                float yaw = root.eulerAngles.y;
                if (!_planted || (root.position - _origin).sqrMagnitude > .0025f)
                {
                    Reset();
                    _origin = root.position;
                    _heading = yaw;
                    _left.Plant(root);
                    _right.Plant(root);
                    _planted = true;
                    return;
                }

                // Offsets are relative to the view. Subtracting the turn keeps
                // the supporting foot fixed in world space across the 0/360 seam.
                float delta = Mathf.DeltaAngle(_heading, yaw);
                if (!_turning && Mathf.Abs(delta) < .01f)
                {
                    _left.Plant(root);
                    _right.Plant(root);
                    return;
                }
                _turning = true;
                _heading = yaw;
                _left.Angle -= delta;
                _right.Angle -= delta;
                _start -= delta;
                float error = -(_left.Angle + _right.Angle) * .5f;
                // An extended spin can outrun the feet. Discard whole revolutions
                // instead of replaying them after the mouse has stopped.
                if (Mathf.Abs(error) > 180f)
                {
                    float wrap = Mathf.Sign(error) * 360f;
                    _left.Angle += wrap;
                    _right.Angle += wrap;
                    _start += wrap;
                    error -= wrap;
                }
                if (_swing == null)
                {
                    if (_follow)
                    {
                        _follow = false;
                        Foot trailing = Mathf.Abs(_left.Angle) > Mathf.Abs(_right.Angle) ? _left : _right;
                        if (Mathf.Abs(trailing.Angle) > 7f) Begin(trailing);
                    }
                    if (_swing == null && Mathf.Abs(error) >= StartAngle)
                        Begin(error > 0f ? _right : _left);
                }

                float lift = 0f;
                if (_swing != null)
                {
                    Foot support = _swing == _left ? _right : _left;
                    float fast = Mathf.InverseLerp(45f, 115f, Mathf.Abs(error));
                    _phase = Mathf.Min(1f, _phase + dt / Mathf.Lerp(_duration, .09f, fast));
                    float goal = Mathf.MoveTowards(support.Angle, 0f, Mathf.Lerp(StepSpan, 42f, crouch));
                    _swing.Angle = Mathf.SmoothStep(_start, goal, _phase);
                    lift = Mathf.Sin(_phase * Mathf.PI);
                    if (_phase >= 1f)
                    {
                        _follow = Mathf.Abs(support.Angle) > 7f;
                        _swing = null;
                    }
                }
                Pose(root, lift * Mathf.Lerp(1f, .62f, crouch), 1f);
            }

            void Begin(Foot foot)
            {
                _swing = foot;
                _start = foot.Angle;
                _phase = 0f;
                _duration = Mathf.Lerp(.19f, .105f, Mathf.InverseLerp(32f, 105f, Mathf.Abs(_start)));
            }

            void BlendOut(Transform root, float dt)
            {
                _release += dt;
                float weight = 1f - Mathf.SmoothStep(0f, 1f, _release / .10f);
                if (weight > 0f)
                    Pose(root, _swing == null ? 0f : Mathf.Sin(_phase * Mathf.PI), weight);
                else
                {
                    Reset();
                    _settle = .16f;
                }
            }

            void Pose(Transform root, float lift, float weight)
            {
                float lag = Mathf.Clamp((_left.Angle + _right.Angle) * .5f, -65f, 65f) * weight;
                Quaternion hips = Quaternion.AngleAxis(lag, Vector3.up);
                Transform top = _chest ? _chest : _spine;
                Quaternion aim = top.rotation;
                Vector3 left = _left.Ankle.position, right = _right.Ankle.position;
                Quaternion leftRot = _left.Ankle.rotation, rightRot = _right.Ankle.rotation;
                _hips.rotation = hips * _hips.rotation;
                if (_chest) _spine.rotation = Quaternion.AngleAxis(-lag * .5f, Vector3.up) * _spine.rotation;
                top.rotation = aim;

                float shift = _swing == _left ? 1f : -1f;
                _hips.position += (hips * root.right * (.022f * shift) - Vector3.up * .013f) * (lift * weight);
                _left.Target(root, _origin, _swing == _left ? lift : 0f, weight, left);
                _right.Target(root, _origin, _swing == _right ? lift : 0f, weight, right);
                // Lower the pelvis just enough to avoid stretching a planted leg.
                _hips.position -= Vector3.up * Mathf.Min(.09f, Mathf.Max(_left.Drop(), _right.Drop())) * weight;
                _left.Solve(weight, leftRot);
                _right.Solve(weight, rightRot);
            }

            sealed class Foot
            {
                internal readonly Transform Ankle;
                readonly float _side;
                Vector3 _offset;
                Quaternion _rotation, _facing;
                Vector3 _target;
                internal float Angle;

                internal Foot(Transform ankle, float side)
                {
                    Ankle = ankle;
                    _side = side;
                }

                internal void Plant(Transform root)
                {
                    Angle = 0f;
                    Quaternion inverse = Quaternion.Inverse(root.rotation);
                    _offset = inverse * (Ankle.position - root.position);
                    _rotation = inverse * Ankle.rotation;
                }

                internal void Target(Transform root, Vector3 origin, float lift, float weight, Vector3 animated)
                {
                    _facing = Quaternion.AngleAxis(Angle, Vector3.up) * root.rotation;
                    Vector3 arc = new Vector3(_side * .025f, .072f, .015f) * lift;
                    _target = Vector3.Lerp(animated, origin + _facing * (_offset + arc), weight);
                }

                internal float Drop()
                {
                    Transform knee = Ankle.parent, thigh = knee.parent;
                    float reach = Vector3.Distance(Ankle.position, knee.position)
                        + Vector3.Distance(knee.position, thigh.position) - .002f;
                    Vector3 d = thigh.position - _target;
                    float height = Mathf.Sqrt(Mathf.Max(0f, reach * reach - d.x * d.x - d.z * d.z));
                    return Mathf.Max(0f, d.y - height);
                }

                internal void Solve(float weight, Quaternion rotation)
                {
                    Transform knee = Ankle.parent, thigh = knee.parent;
                    Vector3 pole = thigh.position + _facing * new Vector3(_side * .14f, 0f, 1f);
                    WeaponGrip.SolveTwoBone(thigh, knee, Ankle, _target, pole);
                    Ankle.rotation = Quaternion.Slerp(rotation, _facing * _rotation, weight);
                }
            }
        }
    }
}

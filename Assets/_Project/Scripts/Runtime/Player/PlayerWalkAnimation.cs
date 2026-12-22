using System.Collections.Generic;
using System.Reflection;
using GraveRobbers.Interaction;
using UnityEngine;

namespace GraveRobbers.Player
{
    /// <summary>
    /// Plays Idle, Walk, and Run on the character's own humanoid avatar.
    /// The old single walk clip is only a fallback when the locomotion controller is missing.
    /// </summary>
    public partial class PlayerWalkAnimation : MonoBehaviour
    {
        const float StartSpeed = 0.4f;
        const float StopSpeed = 0.15f;
        const float NaturalWalkSpeed = 2.2f;
        const float MaxPlayback = 2.4f;
        const float TeleportDistance = 3f;
        const float SprintSpeedThreshold = 6f;
        const string SpeedParam = "Speed";
        const string SprintParam = "Sprint";
        const string GroundedParam = "Grounded";
        const string CarryParam = "Carry";
        const string ArmedParam = "Armed";

        [SerializeField] RuntimeAnimatorController controller;
        [SerializeField] RuntimeAnimatorController locomotionController;
        [SerializeField] Avatar[] avatars;
        [SerializeField] GameObject poseSource;

        Animator _animator;
        PickupSystem _pickup;
        Transform[] _bones;
        Vector3[] _localPositions;
        Quaternion[] _localRotations;
        Vector3[] _localScales;
        Vector3 _lastPosition;
        float _commandedSpeed = -1f;
        bool _commandedSprint;
        bool _commandedGrounded = true;
        bool _ready;
        bool _primed;
        bool _walking;
        bool _mixamo;
        bool _inAir;
        float _airTime;

        public bool Bind(GameObject visual, int avatarIndex)
        {
            _turn = null;
            _bones = visual.GetComponentsInChildren<Transform>(true);
            _localPositions = new Vector3[_bones.Length];
            _localRotations = new Quaternion[_bones.Length];
            _localScales = new Vector3[_bones.Length];
            for (int i = 0; i < _bones.Length; i++)
            {
                _localPositions[i] = _bones[i].localPosition;
                _localRotations[i] = _bones[i].localRotation;
                _localScales[i] = _bones[i].localScale;
            }

            _animator = visual.GetComponent<Animator>();
            if (_animator == null || _animator.avatar == null)
            {
                Animator nested = visual.GetComponentInChildren<Animator>();
                if (nested != null)
                    _animator = nested;
            }

            if (_animator == null)
                _animator = visual.AddComponent<Animator>();

            if (locomotionController == null)
                locomotionController = Resources.Load<RuntimeAnimatorController>("PlayerLocomotion");

            if (locomotionController != null)
                return BindLocomotion(visual);

            _animator.enabled = false;
            if (controller == null)
                controller = Resources.Load<RuntimeAnimatorController>("PlayerWalk");

            Avatar built = BuildAvatar(visual);
            if (built != null && built.isValid)
                _animator.avatar = built;
            else if (avatars != null && avatarIndex >= 0 && avatarIndex < avatars.Length)
                _animator.avatar = avatars[avatarIndex];

            if (controller != null)
                _animator.runtimeAnimatorController = controller;

            _animator.applyRootMotion = false;
            _animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            _animator.updateMode = AnimatorUpdateMode.Normal;
            _animator.enabled = true;
            _animator.Rebind();
            _animator.Update(0f);

            SkinnedMeshRenderer[] meshes = visual.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            for (int i = 0; i < meshes.Length; i++)
                meshes[i].updateWhenOffscreen = true;

            bool hips = _animator.GetBoneTransform(HumanBodyBones.Hips) != null;
            _animator.enabled = false;
            RestorePose();

            _mixamo = false;
            _walking = false;
            _primed = false;
            _commandedSpeed = -1f;
            _commandedSprint = false;
            _ready = hips && _animator.runtimeAnimatorController != null;
            if (!_ready)
            {
                Debug.LogWarning(
                    "Walk clip could not bind to this character rig. avatar=" +
                    (_animator.avatar != null) + " valid=" + (_animator.avatar != null && _animator.avatar.isValid) +
                    " hips=" + hips,
                    visual);
            }

            return _ready;
        }

        public void SetPlanarSpeed(float metersPerSecond)
        {
            SetLocomotion(metersPerSecond, false, true);
        }

        public void SetLocomotion(float metersPerSecond, bool sprint)
        {
            SetLocomotion(metersPerSecond, sprint, true);
        }

        public void SetLocomotion(float metersPerSecond, bool sprint, bool grounded)
        {
            // Sticky until the next command. Network proxies only get updates when
            // a NetworkVariable changes, so one-shot consume would drop to idle.
            _commandedSpeed = Mathf.Max(0f, metersPerSecond);
            _commandedSprint = sprint;
            _commandedGrounded = grounded;
        }

        bool BindLocomotion(GameObject visual)
        {
            // The locomotion clips were baked against the Mixamo model's avatar.
            // A Floreswa humanoid avatar is valid but its muscle zero is a T-pose,
            // so the idle clip (near zero) leaves that character stuck in a T-pose.
            Avatar sourceAvatar = PoseSourceAvatar();
            Avatar avatar = _animator.avatar;
            bool clipAvatar = sourceAvatar != null && avatar == sourceAvatar && avatar.isValid && avatar.isHuman;
            if (!clipAvatar)
                avatar = BuildMatchedAvatar(visual);

            if (avatar != null)
                _animator.avatar = avatar;

            _animator.runtimeAnimatorController = locomotionController;
            _animator.applyRootMotion = false;
            _animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            _animator.updateMode = AnimatorUpdateMode.Normal;
            _animator.SetBool(GroundedParam, true);
            _animator.enabled = true;
            _animator.Rebind();
            _animator.Update(0f);

            SkinnedMeshRenderer[] meshes = visual.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            for (int i = 0; i < meshes.Length; i++)
                meshes[i].updateWhenOffscreen = true;

            _mixamo = true;
            _walking = false;
            _primed = false;
            _commandedSpeed = -1f;
            _commandedSprint = false;
            _commandedGrounded = true;
            if (_animator != null)
                _animator.SetBool(GroundedParam, true);
            _ready = avatar != null && avatar.isValid && avatar.isHuman;
            if (!_ready)
            {
                Debug.LogWarning("Locomotion could not bind to this character avatar.", visual);
            }

            return _ready;
        }

        void Update()
        {
            if (!_ready)
                return;

            if (!_primed)
            {
                _lastPosition = transform.position;
                _primed = true;
                return;
            }

            float speed;
            bool sprint;
            bool grounded = _commandedGrounded;
            if (_commandedSpeed >= 0f)
            {
                speed = _commandedSpeed;
                sprint = _commandedSprint;
                grounded = _commandedGrounded;
                _lastPosition = transform.position;
            }
            else
            {
                Vector3 delta = transform.position - _lastPosition;
                _lastPosition = transform.position;
                delta.y = 0f;
                if (delta.sqrMagnitude > TeleportDistance * TeleportDistance)
                    return;

                speed = delta.magnitude / Mathf.Max(Time.deltaTime, 0.0001f);
                sprint = speed > SprintSpeedThreshold;
            }

            if (_mixamo)
            {
                PlayMixamo(speed, sprint, grounded);
                return;
            }

            bool walk = _walking ? speed > StopSpeed : speed > StartSpeed;
            if (!walk)
            {
                if (_walking)
                    StopWalk();
                return;
            }

            if (!_walking)
            {
                _animator.enabled = true;
                _animator.Rebind();
                _animator.Play("Walk", 0, 0f);
                _animator.Update(0f);
                _walking = true;
            }

            _animator.speed = Mathf.Clamp(speed / NaturalWalkSpeed, 0.8f, MaxPlayback);
        }

        void PlayMixamo(float speed, bool sprint, bool grounded)
        {
            if (_pickup == null)
                _pickup = GetComponent<PickupSystem>();

            bool running = sprint && speed > StopSpeed;
            bool armed = _pickup != null && _pickup.IsHoldingWeapon;
            _animator.SetFloat(SpeedParam, speed);
            _animator.SetBool(SprintParam, running);
            _animator.SetBool(GroundedParam, grounded);
            _animator.SetBool(CarryParam, _pickup != null && _pickup.HasSharedLoad);
            _animator.SetBool(ArmedParam, armed);

            if (!grounded)
            {
                // The clip also contains the crouch and the landing. Playing all of
                // that during the short hop, sped up, is what made the jump look wrong.
                // Start in the airborne pose and hold it until the capsule lands.
                if (!_inAir)
                {
                    _animator.Play("Jump", 0, 0.34f);
                    _inAir = true;
                    _airTime = 0f;
                }

                _airTime += Time.deltaTime;
                AnimatorStateInfo info = _animator.GetCurrentAnimatorStateInfo(0);
                _animator.speed = info.IsName("Jump") && (info.normalizedTime >= 0.46f || _airTime > 0.22f) ? 0f : 1f;
                return;
            }

            _inAir = false;
            _airTime = 0f;
            if (!running && speed <= StopSpeed)
                _animator.speed = 1f;
            else if (running)
                _animator.speed = Mathf.Clamp(speed / 4.5f, 0.85f, 1.4f);
            else
                _animator.speed = Mathf.Clamp(speed / NaturalWalkSpeed, 0.85f, 1.7f);
        }

        void StopWalk()
        {
            _walking = false;
            if (_animator != null)
            {
                _animator.speed = 1f;
                _animator.enabled = false;
            }

            RestorePose();
        }

    }
}

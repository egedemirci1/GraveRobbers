using GraveRobbers.Networking;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

namespace GraveRobbers.Player
{
    public partial class PlayerController
    {
        void SetLocalGearActive(bool active)
        {
            if (_camera != null)
            {
                _camera.enabled = active;
                if (active)
                    _camera.tag = "MainCamera";
                else if (_camera.CompareTag("MainCamera"))
                    _camera.tag = "Untagged";
            }

            if (_audioListener != null)
                _audioListener.enabled = active;
        }

        // The three unanimated character prefabs share the same rest skeleton.
        internal GameObject UndeadModel(int variant) => characterPrefabs[1 + variant % (characterPrefabs.Length-1)];

        void AttachCharacterVisual()
        {
            Transform capsule = transform.Find("Body");
            if (characterPrefabs == null || characterPrefabs.Length == 0)
            {
                if (capsule != null)
                    capsule.gameObject.SetActive(true);
                ApplyBodyTint();
                return;
            }

            if (capsule != null)
                capsule.gameObject.SetActive(false);

            int index = (int)(OwnerClientId % (ulong)characterPrefabs.Length);
            // The second avatar uses the same capsule dimensions on the owner and peers.
            _secondAvatar = index == 1;
            if (_secondAvatar)
            {
                _controller.skinWidth = .035f;
                Physics.IgnoreCollision(_controller,_blocker,true);
            }
            GameObject prefab = characterPrefabs[index];
            if (prefab == null)
                return;

            Transform existing = transform.Find("Character");
            if (existing != null)
                Destroy(existing.gameObject);

            GameObject visual = Instantiate(prefab, transform);
            visual.name = "Character";
            visual.transform.localPosition = Vector3.zero;
            visual.transform.localRotation = Quaternion.identity;
            // The imported rig stands about 2.47m. The capsule is 1.8m, so the
            // mesh is scaled to match. Root scale scales the clips with it.
            visual.transform.localScale = Vector3.one * (1.8f / 2.47f);

            if (_walkAnimation == null)
                _walkAnimation = GetComponent<PlayerWalkAnimation>();
            _walkAnimation?.Bind(visual, index);

            CacheVisual(visual.transform);
            if (IsOwner)
            {
                _firstPerson = visual.AddComponent<FirstPersonView>();
                _firstPerson.Bind(_camera);
                FollowEyes();
            }
        }

        void CacheVisual(Transform visual)
        {
            _visual = visual;
            _headBone = FindNamed(visual, "spine.006");
            _digNeck = FindNamed(visual, "spine.005");
            if (_headBone == null)
                _headBone = FindHead(visual);
            var animator = visual.GetComponentInChildren<Animator>(true);
            BindCrouch(animator);
            if (!_digNeck && animator && animator.isHuman)
                _digNeck = animator.GetBoneTransform(HumanBodyBones.Neck);
            _pickupHead = animator && animator.isHuman
                ? animator.GetBoneTransform(HumanBodyBones.Head) : _headBone;
            _pickupChest = FindNamed(visual, "spine.003");
            if (!_pickupChest && animator && animator.isHuman)
                _pickupChest = animator.GetBoneTransform(HumanBodyBones.Chest);

            if (_headBone != null)
            {
                Vector3 head = _headBone.position - visual.position;
                _restHeadForward = Vector3.Dot(head, FlatForward());
                _restHeadUp = Vector3.Dot(head, transform.up);
            }
        }


        void EnsureBodyBlocker()
        {
            // CharacterControllers do not collide with each other. A kinematic
            // capsule on each body is what the other players' controllers hit.
            Transform existing = transform.Find("PlayerBlocker");
            GameObject blocker = existing != null ? existing.gameObject : new GameObject("PlayerBlocker");
            if (existing == null)
                blocker.transform.SetParent(transform, false);

            _blocker = blocker.GetComponent<CapsuleCollider>();
            if (_blocker == null)
                _blocker = blocker.AddComponent<CapsuleCollider>();

            _blocker.height = _controller.height;
            _blocker.radius = _controller.radius;
            _blocker.center = _controller.center;
            _blocker.isTrigger = false;

            Rigidbody body = blocker.GetComponent<Rigidbody>();
            if (body == null)
                body = blocker.AddComponent<Rigidbody>();
            body.isKinematic = true;
            body.useGravity = false;
            body.interpolation = RigidbodyInterpolation.None;

            Physics.IgnoreCollision(_controller, _blocker, true);
        }

        void KeepHeadBehindCamera()
        {
            // Mixamo's run leans the chest forward of the root. Pull the visual
            // back on every client so remotes see the same corrected pose.
            if (_visual == null || _headBone == null)
                return;

            RemoveFootCorrection();
            Vector3 forward = FlatForward();
            Vector3 head = _headBone.position - _visual.position;
            float excess = Vector3.Dot(head, forward) - _restHeadForward;
            float rise = Vector3.Dot(head, transform.up) - _restHeadUp;
            Vector3 local = _visual.localPosition;
            bool airborne = !_animGrounded.Value;
            // The jump pose drops and pushes the head. The camera stays at the idle
            // eyes, so looking down then looks straight at that head.
            bool hold = _animSprint.Value || _sprinting || airborne || local.z < -0.001f;
            float pull = 0f;
            if (hold && excess > 0.02f)
                pull = excess + 0.06f * Mathf.Clamp01(excess / 0.1f);

            bool holdHeight = airborne;
            local.x = 0f;
            local.y = holdHeight ? -rise : 0f;
            local.z = -pull;
            _visual.localPosition = local;
            AlignVisualFeet();
        }

        Vector3 FlatForward()
        {
            Vector3 forward = Vector3.ProjectOnPlane(transform.forward, transform.up);
            if (forward.sqrMagnitude < 0.0001f)
                forward = transform.forward;
            return forward.normalized;
        }

        static Transform FindNamed(Transform root, string name)
        {
            if (root.name == name)
                return root;

            for (int i = 0; i < root.childCount; i++)
            {
                Transform found = FindNamed(root.GetChild(i), name);
                if (found != null)
                    return found;
            }

            return null;
        }

        static Transform FindHead(Transform root)
        {
            if (root.name == "Head" || root.name.EndsWith(":Head"))
                return root;

            for (int i = 0; i < root.childCount; i++)
            {
                Transform found = FindHead(root.GetChild(i));
                if (found != null)
                    return found;
            }

            return null;
        }

        void ApplyBodyTint()
        {
            if (bodyRenderer == null)
                return;

            int colorIndex = (int)(OwnerClientId % (ulong)ClientColors.Length);
            Color color = ClientColors[colorIndex];

            var mat = bodyRenderer.material;
            if (mat.HasProperty("_BaseColor"))
                mat.SetColor("_BaseColor", color);
            else
                mat.color = color;
        }


    }
}

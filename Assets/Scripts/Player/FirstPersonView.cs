using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace GraveRobbers.Player
{
    // The owner uses the same animated body and props as everyone else.
    // All sections use the original skeleton, including the animated hands.
    public sealed class FirstPersonView : MonoBehaviour
    {
        Mesh _arms;
        Mesh _body;
        Mesh _head;
        SkinnedMeshRenderer _torso;
        bool _lookingDown;

        public void Bind()
        {
            var skin = GetComponentInChildren<SkinnedMeshRenderer>();
            if (!skin || !skin.sharedMesh || !skin.sharedMesh.isReadable || _body)
                return;

            Mesh original = skin.sharedMesh;
            var bones = skin.bones;
            var weights = original.boneWeights;
            var headBone = new bool[bones.Length];
            var armBone = new bool[bones.Length];
            for (int i = 0; i < bones.Length; i++)
            {
                if (!bones[i]) continue;
                string bone = bones[i].name;
                headBone[i] = bone is "spine.005" or "spine.006" or "spine.006_end" or "Head";
                armBone[i] = bone.StartsWith("upper_arm.") || bone.StartsWith("forearm.") || bone.StartsWith("hand.");
            }

            _arms = Instantiate(original);
            _arms.name = "First person arms";
            _body = Instantiate(original);
            _head = Instantiate(original);
            _body.name = "First person body";
            _head.name = "Head shadow";
            for (int sub = 0; sub < original.subMeshCount; sub++)
            {
                var indices = original.GetTriangles(sub);
                var arms = new List<int>();
                var body = new List<int>(indices.Length);
                var head = new List<int>();
                for (int i = 0; i < indices.Length; i += 3)
                {
                    bool hidden = headBone[weights[indices[i]].boneIndex0] ||
                                  headBone[weights[indices[i + 1]].boneIndex0] ||
                                  headBone[weights[indices[i + 2]].boneIndex0];
                    bool arm = armBone[weights[indices[i]].boneIndex0] &&
                               armBone[weights[indices[i + 1]].boneIndex0] &&
                               armBone[weights[indices[i + 2]].boneIndex0];
                    var part = hidden ? head : arm ? arms : body;
                    part.Add(indices[i]);
                    part.Add(indices[i + 1]);
                    part.Add(indices[i + 2]);
                }
                _arms.SetTriangles(arms, sub, false);
                _body.SetTriangles(body, sub, false);
                _head.SetTriangles(head, sub, false);
            }

            CreateSection(skin, _head);
            _torso = CreateSection(skin, _body);
            skin.sharedMesh = _arms;
        }

        static SkinnedMeshRenderer CreateSection(SkinnedMeshRenderer skin, Mesh mesh)
        {
            var section = new GameObject(mesh.name).AddComponent<SkinnedMeshRenderer>();
            section.transform.SetParent(skin.transform, false);
            section.sharedMesh = mesh;
            section.bones = skin.bones;
            section.rootBone = skin.rootBone;
            section.sharedMaterials = skin.sharedMaterials;
            section.localBounds = skin.localBounds;
            section.updateWhenOffscreen = true;
            section.shadowCastingMode = ShadowCastingMode.ShadowsOnly;
            return section;
        }

        public void SetLookPitch(float pitch)
        {
            if (!_torso) return;
            // Switch before the waist enters the frame. Hysteresis avoids flicker near the threshold.
            bool show = pitch > (_lookingDown ? 28f : 34f);
            if (_lookingDown == show) return;
            _lookingDown = show;
            _torso.shadowCastingMode = show ? ShadowCastingMode.On : ShadowCastingMode.ShadowsOnly;
        }

        void OnDestroy()
        {
            if (_arms) Destroy(_arms);
            if (_body) Destroy(_body);
            if (_head) Destroy(_head);
        }
    }
}

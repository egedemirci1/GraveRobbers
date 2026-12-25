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
        Mesh _legs;
        SkinnedMeshRenderer _torso;
        bool _lookingDown;

        public void Bind(Camera ownerCamera)
        {
            var skin = GetComponentInChildren<SkinnedMeshRenderer>();
            if (!skin || !skin.sharedMesh || !skin.sharedMesh.isReadable || _body)
                return;

            Mesh original = skin.sharedMesh;
            var bones = skin.bones;
            var weights = original.boneWeights;
            var headBone = new bool[bones.Length];
            var armBone = new bool[bones.Length];
            var shoulderBone = new bool[bones.Length];
            var legBone = new bool[bones.Length];
            for (int i = 0; i < bones.Length; i++)
            {
                if (!bones[i]) continue;
                string bone = bones[i].name;
                headBone[i] = bone is "spine.005" or "spine.006" or "spine.006_end" or "Head";
                armBone[i] = bone.StartsWith("upper_arm.") || bone.StartsWith("forearm.") || bone.StartsWith("hand.");
                shoulderBone[i] = bone.StartsWith("shoulder.");
                legBone[i] = bone.StartsWith("thigh.") || bone.StartsWith("shin.") ||
                             bone.StartsWith("foot.") || bone.StartsWith("toe.") ||
                             bone is "LeftUpperLeg" or "RightUpperLeg" or "LeftLowerLeg" or "RightLowerLeg"
                                 or "LeftFoot" or "RightFoot" or "LeftToes" or "RightToes";
            }

            _arms = Instantiate(original);
            _arms.name = "First person arms";
            _body = Instantiate(original);
            _head = Instantiate(original);
            _legs = Instantiate(original);
            _legs.name = "Local legs shadow";
            _body.name = "First person body";
            _head.name = "Head shadow";
            for (int sub = 0; sub < original.subMeshCount; sub++)
            {
                var indices = original.GetTriangles(sub);
                var arms = new List<int>();
                var body = new List<int>(indices.Length);
                var head = new List<int>();
                var legs = new List<int>();
                for (int i = 0; i < indices.Length; i += 3)
                {
                    bool hidden = headBone[weights[indices[i]].boneIndex0] ||
                                  headBone[weights[indices[i + 1]].boneIndex0] ||
                                  headBone[weights[indices[i + 2]].boneIndex0];
                    // Sleeve triangles often span the chest, shoulder and upper arm.
                    // Use all skin weights so these faces stay with the visible arms.
                    float wa = Influence(weights[indices[i]], armBone, shoulderBone);
                    float wb = Influence(weights[indices[i + 1]], armBone, shoulderBone);
                    float wc = Influence(weights[indices[i + 2]], armBone, shoulderBone);
                    bool arm = Mathf.Max(wa, Mathf.Max(wb, wc)) >= .55f && wa + wb + wc >= 1.35f;
                    int legVertices = 0;
                    for (int corner = 0; corner < 3; corner++)
                    {
                        BoneWeight weight = weights[indices[i + corner]];
                        if (Influence(weight, legBone, legBone) >= .5f) legVertices++;
                    }
                    var part = hidden ? head : arm ? arms : legVertices >= 2 ? legs : body;
                    part.Add(indices[i]);
                    part.Add(indices[i + 1]);
                    part.Add(indices[i + 2]);
                }
                _arms.SetTriangles(arms, sub, false);
                _body.SetTriangles(body, sub, false);
                _head.SetTriangles(head, sub, false);
                _legs.SetTriangles(legs, sub, false);
            }

            CloseNeck(original.vertices);
            var headSection = CreateSection(skin, _head);
            int headLayer = LayerMask.NameToLayer("LocalPlayerHead");
            if (ownerCamera && headLayer >= 0)
            {
                headSection.gameObject.layer = headLayer;
                ownerCamera.cullingMask &= ~(1 << headLayer);
                // The owner's camera also culls this layer from its shadow pass.
                // Keep one shadow caster on the same visible layer as the body.
                headSection.shadowCastingMode = ShadowCastingMode.Off;
                var caster = CreateSection(skin, _head);
                caster.name = "Local head shadow caster";
                caster.gameObject.layer = skin.gameObject.layer;
            }
            _torso = CreateSection(skin, _body);
            // Bind runs on the owning client. Other clients keep the original mesh.
            CreateSection(skin, _legs);
            skin.sharedMesh = _arms;
            skin.updateWhenOffscreen = true;
        }

        void CloseNeck(Vector3[] vertices)
        {
            // The imported rigs split vertices at UV seams. Match by bind position and
            // reuse the collar's own vertices so the closure follows the skeleton.
            var hidden = new HashSet<Vector3>();
            foreach (int index in _head.triangles) hidden.Add(vertices[index]);
            var rim = new Dictionary<Vector3, int>();
            int material = -1, first = -1;
            foreach (var section in new[] { _arms, _body })
            for (int sub = 0; sub < section.subMeshCount; sub++)
            {
                var triangles = section.GetTriangles(sub);
                for (int i = 0; i < triangles.Length; i++)
                {
                    int a = triangles[i], b = triangles[i % 3 == 2 ? i - 2 : i + 1];
                    if (!hidden.Contains(vertices[a]) || !hidden.Contains(vertices[b])) continue;
                    // Reverse the shared edge to keep the cap facing out.
                    rim[vertices[b]] = a;
                    first = b;
                    material = sub;
                }
            }
            if (rim.Count < 3) return;
            var faces = new List<int>(_body.GetTriangles(material));
            int current = first;
            for (int i = 0; i < rim.Count; i++)
            {
                if (!rim.TryGetValue(vertices[current], out int next)) return;
                if (vertices[next].Equals(vertices[first]))
                {
                    if (i == rim.Count - 1) _body.SetTriangles(faces, material, false);
                    return;
                }
                if (i > 0)
                {
                    faces.Add(first);
                    faces.Add(current);
                    faces.Add(next);
                }
                current = next;
            }
        }

        static float Influence(BoneWeight w, bool[] arms, bool[] shoulders)
        {
            float Value(int index) => arms[index] ? 1f : shoulders[index] ? .65f : 0f;
            return w.weight0 * Value(w.boneIndex0) + w.weight1 * Value(w.boneIndex1)
                + w.weight2 * Value(w.boneIndex2) + w.weight3 * Value(w.boneIndex3);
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
            _lookingDown = pitch > (_lookingDown ? 28f : 34f);
            var mode = _lookingDown ? ShadowCastingMode.On : ShadowCastingMode.ShadowsOnly;
            if (_torso.shadowCastingMode != mode)
                _torso.shadowCastingMode = mode;
        }

        void OnDestroy()
        {
            if (_arms) Destroy(_arms);
            if (_body) Destroy(_body);
            if (_head) Destroy(_head);
            if (_legs) Destroy(_legs);
        }
    }
}

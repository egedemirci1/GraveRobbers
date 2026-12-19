using Unity.Netcode;
using UnityEngine;

namespace GraveRobbers.Interaction
{
    public partial class PickupSystem
    {
        const float ReleaseAt = .29f;
        const float DropDuration = .61f;
        LootItem _dropShovel;
        double _dropStart;
        readonly Transform[] _releaseBones = new Transform[6];
        readonly Quaternion[] _releasePose = new Quaternion[6];

        float ShovelDropPhase => IsSpawned && _dropShovel
            ? Mathf.Max(0f, (float)(NetworkManager.ServerTime.Time - _dropStart)) : -1f;

        void StartShovelDrop(LootItem shovel)
        {
            double start = NetworkManager.ServerTime.Time;
            SetShovelDrop(shovel, start);
            BeginShovelDropClientRpc(shovel.NetworkObject, start);
        }

        [ClientRpc]
        void BeginShovelDropClientRpc(NetworkObjectReference item, double start)
        {
            if (!IsServer && item.TryGet(out NetworkObject net) && net.TryGetComponent(out LootItem shovel))
                SetShovelDrop(shovel, start);
        }

        void SetShovelDrop(LootItem shovel, double start)
        {
            _dropShovel = shovel;
            _dropStart = start;
            _busyUntil = start + DropDuration;
            System.Array.Clear(_releaseBones, 0, _releaseBones.Length);
            var model = transform.Find("Character");
            if (!model) return;
            foreach (Transform bone in model.GetComponentsInChildren<Transform>(true))
            {
                if (bone.name == "hand.L") BindReleaseArm(bone, 0);
                if (bone.name == "hand.R") BindReleaseArm(bone, 3);
            }
        }

        void BindReleaseArm(Transform hand, int index)
        {
            for (int i = index; i < index + 3 && hand; i++, hand = hand.parent)
            {
                _releaseBones[i] = hand;
                _releasePose[i] = hand.localRotation;
            }
        }

        void PoseShovelDrop(float elapsed, bool held)
        {
            if (held)
            {
                float reach = Mathf.SmoothStep(0, 1, elapsed / ReleaseAt);
                CarryGrip.Apply(transform, _dropShovel, release: reach);
                for (int i = 0; i < _releaseBones.Length; i++)
                    if (_releaseBones[i]) _releasePose[i] = _releaseBones[i].localRotation;
            }

            // Release from the final hand pose, then let gravity own the shovel.
            if (IsServer && elapsed >= ReleaseAt && _serverHeld == _dropShovel)
                ServerReleaseHeld();

            if (!held)
            {
                float recover = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(ReleaseAt, DropDuration, elapsed));
                for (int i = 0; i < _releaseBones.Length; i++)
                {
                    Transform bone = _releaseBones[i];
                    if (bone) bone.localRotation = Quaternion.Slerp(_releasePose[i], bone.localRotation, recover);
                }
            }
            if (elapsed >= DropDuration) _dropShovel = null;
        }
    }
}

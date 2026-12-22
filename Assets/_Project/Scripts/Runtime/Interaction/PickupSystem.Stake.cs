#if UNITY_EDITOR
using GraveRobbers.Player;
using Unity.Netcode;
using UnityEngine;

namespace GraveRobbers.Interaction
{
    public partial class PickupSystem
    {
        MeleeStake _planting;

        internal void UseStake(bool plant) => StakeServerRpc(plant);

        [ServerRpc]
        void StakeServerRpc(bool plant)
        {
            if (InTransit || IsPlacing || IsPouring || SeatedIndex>=0 || !_serverHeld ||
                !_serverHeld.TryGetComponent(out MeleeStake stake) || !_serverHeld.IsHeld.Value ||
                _serverHeld.HeldByClientId.Value!=OwnerClientId || stake.Thrusting ||
                !stake.Range.Session || stake.Range.Session.Reading(this)) return;
            if (IsOwner && !GetComponent<PlayerStamina>().CanSpendMelee(plant ? 25 : 10)) return;
            double now = NetworkManager.ServerTime.Time;
            if (!plant)
            {
                _busyUntil = now+.55;
                stake.Begin(this);
                return;
            }
            if (!stake.Ready) return;
            var point = transform.TransformPoint(.16f,0,.67f);
            if (!FindFloor(_serverHeld,point,out var floor))
            {
                NoRoomClientRpc();
                return;
            }
            var rotation = Quaternion.LookRotation(Vector3.ProjectOnPlane(transform.forward,floor.normal),-floor.normal);
            var target = new Pose(floor.point+floor.normal*MeleeStake.Depth,rotation);
            if (!RoomToBend(_serverHeld) || !ClearForPlacement(_serverHeld,target) ||
                !CanPlantAt(_serverHeld,target))
            {
                NoRoomClientRpc();
                return;
            }
            SetPlacement(_serverHeld,now,target);
            _planting = stake;
            BeginPlacementClientRpc(_serverHeld.NetworkObject,now,target.position,target.rotation);
        }

        bool CanPlantAt(LootItem item,Pose target)
        {
            var point = target.position+target.rotation*Vector3.up*MeleeStake.Depth;
            if (Vector3.Distance(transform.position,point)>1.1f ||
                !FindFloor(item,point,out var floor) || Vector3.Distance(point,floor.point)>.025f ||
                floor.collider.GetComponentInParent<PickupVehicle>() ||
                floor.collider.GetComponentInParent<MeleeGrave>() ||
                floor.collider.GetComponentInParent<MeleeDummy>() ||
                floor.collider.GetComponentInParent<PlayerController>()) return false;
            int water = LayerMask.GetMask("Water");
            return !Physics.CheckCapsule(point-Vector3.up*.1f,point+Vector3.up*.5f,.08f,
                water,QueryTriggerInteraction.Collide);
        }
    }
}
#endif

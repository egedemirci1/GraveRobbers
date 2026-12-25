using System.Collections;
using GraveRobbers.World;
using Unity.Netcode;
using UnityEngine;

namespace GraveRobbers.Player
{
    public partial class PlayerController
    {
        bool _arrivalPlaced;
        bool _arrivalRequested;

        IEnumerator RequestArrival()
        {
            // The joining client must have spawned its own player before the reply is sent.
            yield return null;
            while (IsSpawned && (_spawnIndex.Value<0 || !SeededRoute.Current || SeededRoute.Current.Seed==0))
                yield return null;
            if (IsSpawned && IsOwner) RequestArrivalServerRpc();
        }

        [ServerRpc]
        void RequestArrivalServerRpc()
        {
            if (_arrivalRequested || _spawnIndex.Value<0 ||
                UnityEngine.SceneManagement.SceneManager.GetActiveScene().name != GameScenes.Gameplay) return;
            _arrivalRequested = true;
            StartCoroutine(PlaceArrival(_spawnIndex.Value));
        }

        IEnumerator PlaceArrival(int slot)
        {
            // Let the route read the host's save choice before choosing a starting point.
            yield return null;
            while (IsSpawned && (!SeededRoute.Current || SeededRoute.Current.Seed==0))
                yield return null;
            if (!IsSpawned || !IsServer) yield break;
            var route = SeededRoute.Current;
            Physics.SyncTransforms();
            Vector3 start = route.StartsOnFoot ? route.transform.TransformPoint(DepartureYard.EquipmentStart(slot)) :
                transform.position;
            Quaternion facing = route.StartsOnFoot ? route.transform.rotation * Quaternion.Euler(0, 180, 0) : transform.rotation;
            foreach (var obj in NetworkManager.SpawnManager.SpawnedObjectsList)
            {
                if (!obj.IsPlayerObject || !obj.TryGetComponent(out PlayerController member) ||
                    member==this || !member._arrivalPlaced || (member._pickup && member._pickup.IsDead))
                    continue;
                if ((member.transform.position-start).sqrMagnitude < 64) continue;
                if (!NearbyGround(member.transform.position,out Vector3 nearby)) continue;
                start = nearby;
                facing = Quaternion.Euler(0,member.transform.eulerAngles.y,0);
                break;
            }
            if (FreeGround(start,out var grounded) || NearbyGround(start,out grounded))
                start = grounded;
            PlaceAtArrival(start,facing);
            ArrivalClientRpc(start,facing);
        }

        bool GroundAt(Vector3 point,out Vector3 position)
        {
            position = point;
            float nearest = float.PositiveInfinity;
            foreach (var hit in Physics.RaycastAll(point+Vector3.up*1.5f,Vector3.down,4f,~0,
                QueryTriggerInteraction.Ignore))
            {
                if (hit.normal.y<.85f || hit.rigidbody || hit.distance>=nearest ||
                    hit.collider.GetComponentInParent<PlayerController>()) continue;
                nearest = hit.distance;
                float bottom = (_controller.center.y-_controller.height*.5f)*transform.lossyScale.y;
                position = hit.point+Vector3.up*(.04f-bottom);
            }
            return !float.IsPositiveInfinity(nearest);
        }

        bool FreeGround(Vector3 candidate,out Vector3 position)
        {
            if (!GroundAt(candidate,out position)) return false;
            Vector3 center = position+Vector3.up*_controller.center.y;
            float radius = _controller.radius;
            Vector3 half = Vector3.up*(_controller.height*.5f-radius);
            foreach (var obstacle in Physics.OverlapCapsule(center-half,center+half,radius,~0,
                QueryTriggerInteraction.Ignore))
                if (!obstacle.transform.IsChildOf(transform)) return false;
            return true;
        }

        bool NearbyGround(Vector3 origin,out Vector3 position)
        {
            for (int i=0;i<16;i++)
            {
                var offset = Quaternion.Euler(0,i*45,0)*Vector3.back*(i<8 ? 2f : 4f);
                if (FreeGround(origin+offset,out position)) return true;
            }
            position = default;
            return false;
        }

        [ClientRpc]
        void ArrivalClientRpc(Vector3 position,Quaternion rotation)
        {
            if (!IsServer) PlaceAtArrival(position,rotation);
        }

        void PlaceAtArrival(Vector3 position,Quaternion rotation)
        {
            _arrivalPlaced = true;
            bool enabledBefore = _controller.enabled;
            _controller.enabled = false;
            transform.SetPositionAndRotation(position,rotation);
            _controller.enabled = enabledBefore;
            Physics.SyncTransforms();
            if (IsOwner) StartCoroutine(FinishArrival(position,rotation));
        }

        IEnumerator FinishArrival(Vector3 position,Quaternion rotation)
        {
            // Moving the player first lets the route stream the correct section for a late join.
            Vector3 foot;
            while (!GroundAt(position,out foot))
            {
                if (!IsSpawned || !IsOwner) yield break;
                yield return null;
            }
            _controller.enabled = false;
            transform.SetPositionAndRotation(foot,rotation);
            _velocity = Vector3.zero;
            _jumpQueued = false;
            _controller.enabled = true;
            if (_blocker) Physics.IgnoreCollision(_controller,_blocker,true);
            if (TryGetComponent<Unity.Netcode.Components.NetworkTransform>(out var sync) &&
                sync.CanCommitToTransform)
                sync.Teleport(foot,rotation,transform.localScale);
            _localReady = true;
        }
    }
}

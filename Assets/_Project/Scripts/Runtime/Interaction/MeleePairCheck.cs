#if UNITY_EDITOR
using System.Collections;
using UnityEngine;
using Unity.Netcode;

namespace GraveRobbers.Interaction
{
    public sealed partial class MeleeSession
    {
        [UnityEditor.MenuItem("Tools/Grave Robbers/MeleeTest/Check connected pair")]
        public static void CheckPair()
        {
            var range = FindAnyObjectByType<MeleeRange>();
            if (!range || !range.Session || !range.Session.IsHost ||
                range.Session.NetworkManager.ConnectedClients.Count!=2)
            {
                Debug.LogWarning("Start MeleeTest with two connected players first.");
                return;
            }
            range.Session.StartCoroutine(range.Session.Pair());
        }

        IEnumerator Pair()
        {
            if (Unlocked || Started(0)>0 || Started(1)>0 || Range.Axe.IsHeld.Value)
            {
                Debug.LogError("Pair check requires a fresh session.");
                yield break;
            }
            var wood = Range.Graves[0].transform.position;
            var seal = Range.Graves[1].transform.position;
            wood.y = seal.y = 0;
            for (int i=0;i<8;i++) Dig(0);
            PairStepClientRpc(0,wood);
            yield return new WaitForSeconds(1);
            PairStepClientRpc(1,wood);
            yield return new WaitForSeconds(1);
            PairStepClientRpc(2,wood);
            yield return new WaitForSeconds(1.5f);
            int count = 0;
            foreach (var loot in FindObjectsByType<LootItem>())
                if (loot.name.StartsWith("TarnishedWatch")) count++;
            Debug.Log("PAIR watches "+count);
            if (count!=1 || Unlocked) yield break;

            for (int i=0;i<8;i++) Dig();
            PairStepClientRpc(3,seal);
            yield return new WaitForSeconds(1);
            PairStepClientRpc(4,seal);
            yield return new WaitForSeconds(1);
            PairStepClientRpc(5,seal);
            yield return new WaitForSeconds(2.4f);
            if (Unlocked) { Debug.LogError("PAIR unlocked before card burned"); yield break; }
            yield return new WaitForSeconds(AxeSkillCard.UnlockTime-2.4f+.6f);
            Debug.Log("PAIR unlocked "+Unlocked);
            if (!Unlocked) yield break;
            PairStepClientRpc(6,Vector3.zero);
            yield return new WaitForSeconds(1);
            PairStepClientRpc(7,Vector3.zero);
            yield return new WaitForSeconds(2);
            bool remote = Range.Axe.IsHeld.Value && Range.Axe.HeldByClientId.Value!=NetworkManager.LocalClientId;
            Debug.Log("PAIR remote hold "+remote);
            if (!remote) yield break;
            PairStepClientRpc(8,Vector3.zero);
            yield return new WaitForSeconds(.75f);
            if (!Range.Axe.IsHeld.Value && NetworkManager.ConnectedClients.Count==2)
                Debug.Log("MELEE PAIR PASS");
            else Debug.LogError("PAIR throw failed");
        }

        [ClientRpc]
        void PairStepClientRpc(int action, Vector3 destination)
        {
            var player = NetworkManager.LocalClient.PlayerObject.GetComponent<PickupSystem>();
            if (action==0 || action==3 || action==6)
            {
                var point = destination+new Vector3(IsHost ? -.72f : .72f,.1f,-1.3f);
                if (action==3) point = IsHost ? destination+new Vector3(0,.1f,-1.18f) : new(-4,.1f,-2);
                if (action==6) point = IsHost ? new(-2,.1f,-1) : new(0,.1f,0);
                player.transform.SetPositionAndRotation(point,Quaternion.identity);
                var sync = player.GetComponent<Unity.Netcode.Components.NetworkTransform>();
                if (sync.CanCommitToTransform) sync.Teleport(point,Quaternion.identity,player.transform.localScale);
                Physics.SyncTransforms();
                return;
            }
            if (action==4 || action==5)
            {
                if (IsHost) player.PairOpen(1,action==5);
            }
            else if (action==1 || action==2) player.PairOpen(0,action==2);
            else if (!IsHost && Unlocked) player.PairAxe(Range.Axe,action==8);
        }
    }

    public partial class PickupSystem
    {
        internal void PairOpen(int index,bool chest) => OpenTestGraveServerRpc(index,chest);
        internal void PairAxe(LootItem axe,bool launch)
        {
            if (launch) TryThrowAxe(axe.GetComponent<MeleeAxe>(),playerController.DigSight().direction);
            else RequestPickupServerRpc(axe.NetworkObject);
        }
    }
}
#endif

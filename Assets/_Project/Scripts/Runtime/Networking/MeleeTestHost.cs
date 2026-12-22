using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using UnityEngine;

namespace GraveRobbers.Networking
{
    // The regular player prefab enables input and its camera on network spawn.
    [RequireComponent(typeof(NetworkManager), typeof(UnityTransport))]
    public sealed class MeleeTestHost : MonoBehaviour
    {
        void Start()
        {
            var manager = GetComponent<NetworkManager>();
            if (manager.IsListening) return;

            const string loopback = "127.0.0.1";
            GetComponent<UnityTransport>().SetConnectionData(loopback, 17957, loopback);
#if UNITY_EDITOR
            gameObject.AddComponent<GraveRobbers.Interaction.MeleeRange>().Prepare(manager);
            if (!Unity.Multiplayer.Playmode.CurrentPlayer.IsMainEditor)
            {
                if (!manager.StartClient()) Debug.LogError("MeleeTest client failed to start.");
                return;
            }
#endif
            if (!manager.StartHost())
                Debug.LogError("MeleeTest could not start the local player session.", this);

        }
    }
}

using System.IO;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using UnityEngine;

namespace GraveRobbers.Networking
{
    // The regular player prefab enables input and its camera on network spawn.
    [RequireComponent(typeof(NetworkManager), typeof(UnityTransport))]
    public sealed class MeleeTestHost : MonoBehaviour
    {
        const string Loopback = "127.0.0.1";
        const ushort DefaultPort = 17957;

        void Start()
        {
            var manager = GetComponent<NetworkManager>();
            if (manager.IsListening) return;

            ushort port = DefaultPort;
#if UNITY_EDITOR
            // A domain reload loses the live transport and NetworkVariable bindings.
            // Apply pending script changes once this test session has ended.
            UnityEditor.EditorApplication.LockReloadAssemblies();
            reloadLocked = true;
            AddSecondSpawn();
            if (!Unity.Multiplayer.Playmode.CurrentPlayer.IsMainEditor)
            {
                StartCoroutine(JoinHost(manager));
                return;
            }
            // Normal Play starts an empty sandbox. Only explicit regression checks need the old range.
            bool runChecks = UnityEditor.SessionState.GetBool("Melee.PhaseOneCheck",false);
            if (runChecks) gameObject.AddComponent<Interaction.MeleeRange>().Prepare(manager);
            port = FindPort();
            if (port == 0)
            {
                Debug.LogError("MeleeTest could not find a free local UDP port.", this);
                return;
            }
#endif
            GetComponent<UnityTransport>().SetConnectionData(Loopback, port, Loopback);
            if (!manager.StartHost())
            {
                Debug.LogError("MeleeTest could not start the local player session.", this);
                return;
            }
#if UNITY_EDITOR
            announcement = new FileStream(PortFile, FileMode.Create, FileAccess.Write, FileShare.Read,
                4096, FileOptions.DeleteOnClose);
            announcement.WriteByte((byte)port);
            announcement.WriteByte((byte)(port >> 8));
            announcement.WriteByte((byte)(runChecks ? 1 : 0));
            announcement.Flush();
            if (port != DefaultPort) Debug.Log($"MeleeTest listening on {Loopback}:{port}", this);
#endif
        }

#if UNITY_EDITOR
        static void AddSecondSpawn()
        {
            var spawn = new GameObject("Second player");
            spawn.SetActive(false);
            spawn.transform.position = new(-1.25f,.15f,0);
            spawn.AddComponent<SpawnPoint>().EditorSetIndex(1);
            spawn.SetActive(true);
        }

        // MPPM clones live under Library/VP/<id> and cache their own EditorPrefs.
        static string PortFile
        {
            get
            {
                var root = Directory.GetParent(Application.dataPath);
                var library = root.Parent?.Name == "VP" && root.Parent.Parent?.Name == "Library"
                    ? root.Parent.Parent.FullName : Path.Combine(root.FullName, "Library");
                return Path.Combine(library, "MeleeTest.port");
            }
        }

        FileStream announcement;
        const int PortCount = 32;
        bool reloadLocked;

        static int ReadPort(out bool runChecks)
        {
            runChecks = false;
            try
            {
                using var stream = new FileStream(PortFile, FileMode.Open, FileAccess.Read,
                    FileShare.ReadWrite | FileShare.Delete);
                int port = stream.ReadByte() | (stream.ReadByte() << 8);
                int mode = stream.ReadByte();
                runChecks = mode==1;
                return mode<0 ? 0 : port;
            }
            catch (IOException) { return 0; } // Host hasn't published yet.
        }

        static ushort FindPort()
        {
            var listeners = System.Net.NetworkInformation.IPGlobalProperties
                .GetIPGlobalProperties().GetActiveUdpListeners();
            for (ushort port = DefaultPort; port < DefaultPort + PortCount; port++)
            {
                if (!System.Array.Exists(listeners, endpoint => endpoint.Port == port))
                    return port;
            }
            return 0;
        }

        System.Collections.IEnumerator JoinHost(NetworkManager manager)
        {
            float deadline = Time.realtimeSinceStartup + 20f;
            while (Time.realtimeSinceStartup < deadline)
            {
                int port = ReadPort(out bool runChecks);
                if (port >= DefaultPort && port < DefaultPort + PortCount)
                {
                    if (runChecks) gameObject.AddComponent<Interaction.MeleeRange>().Prepare(manager);
                    GetComponent<UnityTransport>().SetConnectionData(Loopback, (ushort)port, Loopback);
                    if (!manager.StartClient()) Debug.LogError("MeleeTest client failed to start.", this);
                    yield break;
                }
                yield return new WaitForSecondsRealtime(.1f);
            }
            Debug.LogError("MeleeTest timed out waiting for the main editor host.", this);
        }

        void OnDestroy()
        {
            if (reloadLocked)
            {
                reloadLocked = false;
                UnityEditor.EditorApplication.UnlockReloadAssemblies();
            }
            announcement?.Dispose();
        }
#endif
    }
}

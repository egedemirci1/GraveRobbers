using System;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections;

namespace GraveRobbers.MainMenu
{
    // Load the same game scene on each peer before starting its existing NetworkManager.
    public sealed class SessionLaunch : MonoBehaviour
    {
        public static string Message;
        const string MenuScene = "MainMenu";
        static SessionLaunch active;
        static bool returning;
        internal enum ReturnPage { Main, Station, Restart, Guest }
        static ReturnPage page;
        internal static ReturnPage TakeReturnPage()
        {
            var result = page;
            page = ReturnPage.Main;
            return result;
        }
        bool resume;
        internal static bool? ResumeChoice => active ? active.resume : null;
        NetworkManager manager;
        bool connected;
        CrewRoom waitingRoom;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetSession()
        {
            active = null;
            returning = false;
            page = ReturnPage.Main;
            Message = null;
        }

        // The route object may despawn during shutdown, before the menu loads.
        internal static void ReturnAfterTrip(NetworkManager network, bool failed, bool checkpoint)
        {
            if (returning) return;
            returning = true;
            var go = new GameObject("Trip return");
            DontDestroyOnLoad(go);
            var exit = go.AddComponent<SessionLaunch>();
            bool server = network.IsServer;
            if (failed)
                page = !server ? ReturnPage.Guest : checkpoint ? ReturnPage.Station : ReturnPage.Restart;
            float delay = failed ? (server ? 9f : 6f) : (server ? 10f : 8f);
            exit.StartCoroutine(exit.CloseTrip(network, delay));
        }

        internal static void ReturnAfterDisconnect(NetworkManager network)
        {
            if (active != null || returning) return;
            returning = true;
            page = ReturnPage.Guest;
            Message = string.IsNullOrEmpty(network.DisconnectReason)
                ? "The host closed the session." : network.DisconnectReason;
            var go = new GameObject("Disconnected session return");
            DontDestroyOnLoad(go);
            var exit = go.AddComponent<SessionLaunch>();
            exit.StartCoroutine(exit.CloseDisconnected(network));
        }

        IEnumerator CloseDisconnected(NetworkManager network)
        {
            CrewRoom.CloseHostedRoom();
            if (network && network.IsListening && !network.ShutdownInProgress)
                network.Shutdown();
            yield return null;
            while (network && network.ShutdownInProgress) yield return null;
            if (network)
            {
                Destroy(network.gameObject);
                yield return null;
            }
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            SceneManager.LoadScene(MenuScene);
            Destroy(gameObject);
        }

        IEnumerator CloseTrip(NetworkManager network, float delay)
        {
            yield return new WaitForSecondsRealtime(delay);
            yield return CloseDisconnected(network);
        }

        public static void Begin(bool host, string address, ushort port, bool resume = false)
            => Begin(host,address,port,resume,null);

        internal static void Begin(bool host,string address,ushort port,bool resume,CrewRoom room)
        {
            if (active != null) return;
            returning = false;
            var go = new GameObject("Session Launch");
            DontDestroyOnLoad(go);
            active = go.AddComponent<SessionLaunch>();
            active.resume = resume;
            active.waitingRoom = room;
            active.StartCoroutine(active.Launch(host, address, port));
        }

        IEnumerator Launch(bool host, string address, ushort port)
        {
            var load = SceneManager.LoadSceneAsync(GameScenes.Gameplay);
            if (load == null) { Fail("Game scene could not be loaded."); yield break; }
            yield return load;
            manager = NetworkManager.Singleton;
            if (manager == null || !(manager.NetworkConfig.NetworkTransport is UnityTransport transport))
            {
                Fail("Network manager unavailable.");
                yield break;
            }

            // The debug buttons are useful for direct scene testing only.
            var debug = FindAnyObjectByType<GraveRobbers.Networking.NetworkTestUI>();
            if (debug != null) debug.enabled = false;
            var data = transport.ConnectionData;
            data.Address = host ? "127.0.0.1" : address;
            data.Port = port;
            if (host) data.ServerListenAddress = "0.0.0.0";
            transport.ConnectionData = data;
            manager.OnClientConnectedCallback += OnConnected;
            manager.OnClientDisconnectCallback += OnDisconnected;
            manager.OnTransportFailure += OnFailure;
            bool started = host ? manager.StartHost() : manager.StartClient();
            if (!started) { Fail("Could not start the session."); yield break; }
            float deadline = Time.realtimeSinceStartup + 20;
            while (!connected && !failed && Time.realtimeSinceStartup < deadline)
                yield return null;
            if (!connected || failed)
            {
                Fail(string.IsNullOrEmpty(failureReason) ? "Connection timed out." : failureReason);
                yield break;
            }
            if (waitingRoom) waitingRoom.Release(true);
            waitingRoom = null;
            Unsubscribe();
            Destroy(gameObject);
        }

        bool failed;
        string failureReason;

        void OnConnected(ulong id)
        {
            if (manager != null && id == manager.LocalClientId) connected = true;
        }

        void OnDisconnected(ulong id)
        {
            if (manager == null || id != manager.LocalClientId) return;
            failed = true;
            failureReason = string.IsNullOrEmpty(manager.DisconnectReason)
                ? "Connection closed." : manager.DisconnectReason;
        }

        void OnFailure() { failed = true; failureReason = "Transport failed."; }

        void Fail(string reason)
        {
            if (waitingRoom) waitingRoom.Release(false);
            waitingRoom = null;
            Unsubscribe();
            Message = reason;
            returning = true;
            StartCoroutine(CloseDisconnected(manager));
        }

        void Unsubscribe()
        {
            if (manager == null) return;
            manager.OnClientConnectedCallback -= OnConnected;
            manager.OnClientDisconnectCallback -= OnDisconnected;
            manager.OnTransportFailure -= OnFailure;
        }

        void OnDestroy()
        {
            if (waitingRoom) waitingRoom.Release(false);
            Unsubscribe();
            if (active == this) active = null;
        }
    }
}


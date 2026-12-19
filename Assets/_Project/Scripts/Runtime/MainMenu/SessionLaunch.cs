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
        const string GameScene = "Prototype";
        const string MenuScene = "MainMenu";
        static SessionLaunch active;
        NetworkManager manager;
        bool connected;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetSession()
        {
            active = null;
            Message = null;
        }

        public static void Begin(bool host, string address, ushort port)
        {
            if (active != null) return;
            var go = new GameObject("Session Launch");
            DontDestroyOnLoad(go);
            active = go.AddComponent<SessionLaunch>();
            active.StartCoroutine(active.Launch(host, address, port));
        }

        IEnumerator Launch(bool host, string address, ushort port)
        {
            var load = SceneManager.LoadSceneAsync(GameScene);
            if (load == null) { Fail("Game scene could not be loaded."); yield break; }
            yield return load;
            manager = NetworkManager.Singleton;
            if (manager == null || !(manager.NetworkConfig.NetworkTransport is UnityTransport transport))
            {
                Fail("Network manager unavailable.");
                yield break;
            }

            // The prototype's debug buttons are useful for direct scene testing only.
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
            if (!connected)
            {
                Fail(string.IsNullOrEmpty(failureReason) ? "Connection timed out." : failureReason);
                yield break;
            }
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
            Unsubscribe();
            if (manager != null && manager.IsListening) manager.Shutdown();
            Message = reason;
            SceneManager.LoadScene(MenuScene);
            Destroy(gameObject);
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
            Unsubscribe();
            if (active == this) active = null;
        }
    }
}


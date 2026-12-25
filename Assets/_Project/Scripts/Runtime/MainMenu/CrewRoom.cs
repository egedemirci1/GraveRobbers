using System;
using System.Net;
using System.Net.Sockets;
using System.Threading.Tasks;
using UnityEngine;

namespace GraveRobbers.MainMenu
{
    // The menu uses TCP on the game port. Unity Transport starts UDP only after launch.
    internal sealed class CrewRoom : MonoBehaviour
    {
        const byte Ready = 0x80, Full = 0x81, Hello = 0x47;
        readonly TcpClient[] guests = new TcpClient[Networking.SessionLimits.MaxPlayers];
        readonly bool[] joined = new bool[Networking.SessionLimits.MaxPlayers];
        readonly float[] seen = new float[Networking.SessionLimits.MaxPlayers];
        // A UTF-16 code unit accepted by CrewProfile needs at most three UTF-8 bytes.
        const int NameBytes = CrewProfile.Limit*3;
        const int FrameSize = 1+NameBytes*Networking.SessionLimits.MaxPlayers;
        readonly byte[] packet = new byte[FrameSize];
        readonly byte[] outgoing = new byte[FrameSize];
        readonly string[] names = new string[Networking.SessionLimits.MaxPlayers];
        public string NameAt(int slot) => names[slot];
        public int Revision { get; private set; }
        TcpListener listener;
        static CrewRoom hosting;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetHostedSocket()
        {
            // With domain reload disabled, a destroyed Unity object can still hold a managed socket.
            hosting?.listener?.Stop();
            hosting=null;
        }
        Unity.Netcode.NetworkManager game;
        TcpClient server;
        Task connecting;
        float deadline, heartbeat;
        bool helloSent, launching;
        bool playing;
        public bool Launching => launching;
        string address;
        ushort port;
        public ushort Port => port;
        public bool Host => listener!=null;
        public int Slots { get; private set; }
        public int LocalSlot { get; private set; }
        public string Error { get; private set; }

        public void Open(string ip,ushort number)
        {
            port = number;
            address = ip;
            names[0] = CrewProfile.Name;
            try
            {
                if (ip==null)
                {
                    CloseHostedRoom();
                    if (!BindAvailablePort(number))
                    {
                        StopRoom("NO FREE PORT 7777 - 7792");
                        return;
                    }
                    hosting = this;
                    Slots = 1;
                }
                else
                {
                    server = new TcpClient();
                    connecting = server.ConnectAsync(ip,number);
                    deadline = Time.realtimeSinceStartup+10;
                }
            }
            catch (SocketException ex) { StopRoom("NETWORK ERROR "+ex.ErrorCode); }
        }

        bool BindAvailablePort(ushort preferred)
        {
            for (int candidate=preferred;candidate<preferred+16 && candidate<=ushort.MaxValue;candidate++)
            {
                var tcp = new TcpListener(IPAddress.Any,candidate);
                try
                {
                    tcp.Start(8);
                    // Use the same number for the lobby and the subsequent Unity Transport session.
                    using (var udp = new Socket(AddressFamily.InterNetwork,SocketType.Dgram,ProtocolType.Udp))
                    {
                        udp.ExclusiveAddressUse=true;
                        udp.Bind(new IPEndPoint(IPAddress.Any,candidate));
                    }
                    listener=tcp;
                    port=(ushort)candidate;
                    return true;
                }
                catch (SocketException ex)
                {
                    tcp.Stop();
                    if (ex.SocketErrorCode!=SocketError.AddressAlreadyInUse &&
                        ex.SocketErrorCode!=SocketError.AccessDenied) throw;
                    Debug.LogWarning($"Crew room: port {candidate} unavailable ({ex.SocketErrorCode}). Trying next port.");
                }
            }
            return false;
        }

        bool Send(TcpClient peer,byte value)
        {
            Array.Clear(outgoing,0,FrameSize);
            outgoing[0]=value;
            if (value==Hello) EncodeName(CrewProfile.Name,0);
            else if (value<64)
                for (int i=0;i<names.Length;i++) EncodeName(names[i],i);
            try { peer.GetStream().Write(outgoing,0,FrameSize); return true; }
            catch (Exception e) when (e is System.IO.IOException or SocketException or InvalidOperationException)
            { return false; }
        }

        void EncodeName(string name,int slot)
        {
            if (!string.IsNullOrEmpty(name))
                System.Text.Encoding.UTF8.GetBytes(name,0,name.Length,outgoing,1+slot*NameBytes);
        }

        string DecodeName(int slot)
        {
            int offset=1+slot*NameBytes;
            int count=0;
            while (count<NameBytes && packet[offset+count]!=0) count++;
            return CrewProfile.Valid(System.Text.Encoding.UTF8.GetString(packet,offset,count));
        }

        int Read(TcpClient peer)
        {
            var socket = peer.Client;
            if (!socket.Poll(0,SelectMode.SelectRead)) return -1;
            if (socket.Available==0) return -2;
            if (socket.Available<FrameSize) return -1;
            int read=0;
            while (read<FrameSize)
            {
                int n=socket.Receive(packet,read,FrameSize-read,SocketFlags.None);
                if (n==0) return -2;
                read+=n;
            }
            return packet[0];
        }

        void Update()
        {
            if (Error!=null || (launching && !playing)) return;
            if (playing && (!game || !game.IsHost || game.ShutdownInProgress))
            {
                StopRoom(null);
                Destroy(gameObject);
                return;
            }
            float now = Time.realtimeSinceStartup;
            try
            {
                if (Host) PollHost(now);
                else PollGuest(now);
            }
            catch (Exception e) when (e is SocketException or System.IO.IOException or InvalidOperationException)
            { StopRoom("CONNECTION CLOSED"); }
        }

        void PollHost(float now)
        {
            for (int n=0;n<4 && listener.Pending();n++)
            {
                var guest = listener.AcceptTcpClient();
                guest.SendTimeout = 100;
                int slot = Array.IndexOf(guests,null,1);
                if (slot<0) { Send(guest,Full); guest.Close(); continue; }
                guests[slot] = guest;
                seen[slot] = now;
            }
            int mask = 1;
            for (int i=1;i<guests.Length;i++)
            {
                if (guests[i]==null) continue;
                int msg;
                try { msg = Read(guests[i]); }
                catch (SocketException) { msg = -2; }
                if (msg==Hello && !joined[i])
                {
                    names[i]=DecodeName(0);
                    if (names[i].Length==0) { Remove(i); continue; }
                    Revision++;
                }
                if (msg==Hello && playing && !joined[i])
                {
                    var network = Unity.Netcode.NetworkManager.Singleton;
                    Send(guests[i],network.ConnectedClientsIds.Count>=guests.Length ? Full : Ready);
                    Remove(i);
                    continue;
                }
                if (msg==Hello) { joined[i]=true; seen[i]=now; }
                else if (msg!=-1 || now-seen[i]>8) { Remove(i); continue; }
                if (joined[i]) mask |= 1<<i;
            }
            if (playing || (mask==Slots && now<heartbeat)) return;
            Slots = mask;
            heartbeat = now+1;
            for (int i=1;i<guests.Length;i++)
                if (joined[i] && !Send(guests[i],(byte)(mask | i<<4))) Remove(i);
        }

        void PollGuest(float now)
        {
            if (now>deadline) { StopRoom("ROOM TIMED OUT"); return; }
            if (!connecting.IsCompleted) return;
            if (connecting.IsFaulted)
            {
                _ = connecting.Exception;
                StopRoom("CANNOT REACH HOST");
                return;
            }
            if (!helloSent) { server.SendTimeout=100; helloSent=true; }
            int msg = Read(server);
            if (msg==Ready) { EnterGame(); return; }
            if (msg==Full) { StopRoom("ROOM FULL"); return; }
            if (now>=heartbeat)
            {
                heartbeat=now+1;
                if (!Send(server,Hello)) { StopRoom("HOST DISCONNECTED"); return; }
            }
            if (msg==-1) return;
            if (msg<0 || msg>63 || (msg&1)==0) { StopRoom("ROOM CLOSED"); return; }
            LocalSlot = msg>>4;
            Slots = msg&15;
            for (int i=0;i<names.Length;i++)
            {
                string next = DecodeName(i);
                if (names[i]!=next) Revision++;
                names[i]=next;
            }
            deadline=now+45;
        }

        void EnterGame()
        {
            launching=true;
            server.Close();
            SessionLaunch.Begin(false,address,port);
        }

        public void StartTrip(bool resume)
        {
            if (!Host || launching || Error!=null) return;
            launching=true;
            DontDestroyOnLoad(gameObject);
            SessionLaunch.Begin(true,"",port,resume,this);
        }

        public void Release(bool started)
        {
            if (started)
            {
                game = Unity.Netcode.NetworkManager.Singleton;
                game.OnServerStopped += ServerStopped;
                playing=true;
                for (int i=1;i<guests.Length;i++)
                    if (joined[i]) Send(guests[i],Ready);
                return;
            }
            StopRoom(null);
            Destroy(gameObject);
        }

        void Remove(int i)
        {
            guests[i]?.Close();
            guests[i]=null;
            names[i]=null;
            joined[i]=false;
        }

        public void StopRoom(string reason)
        {
            if (hosting==this) hosting=null;
            if (game) game.OnServerStopped -= ServerStopped;
            game=null;
            Error=reason;
            if (listener!=null) listener.Stop();
            listener=null;
            server?.Close();
            server=null;
            for (int i=1;i<guests.Length;i++) Remove(i);
            enabled=false;
        }

        void ServerStopped(bool _) => CloseHostedRoom();

        internal static void CloseHostedRoom()
        {
            if (!hosting) return;
            var room = hosting;
            room.StopRoom(null);
            Destroy(room.gameObject);
        }

        void OnApplicationQuit() => StopRoom(null);

        void OnDisable()
        {
            if (listener!=null || server!=null) StopRoom(Error);
        }
    }
}

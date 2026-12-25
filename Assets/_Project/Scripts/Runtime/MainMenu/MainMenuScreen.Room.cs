using System.Net;
using System.Net.Sockets;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace GraveRobbers.MainMenu
{
    public sealed partial class MainMenuScreen
    {
        CrewRoom room;
        Text roster, roomStatus;
        InputField addressField, portField;
        int lastMask;
        int lastRevision;
        bool starting;
        bool creatingRoom;

        void ShowJoin() => JoinPage("ENTER HOST IPv4 ADDRESS");

        void JoinPage(string hint)
        {
            ResetPage();
            TextAt("JOIN GAME",page.transform,0,.82f,1,1,28);
            FieldLabel("HOST IP",.61f,.79f);
            FieldLabel("PORT",.4f,.58f);
            addressField = Input(PlayerPrefs.GetString("LastHost","127.0.0.1"),.61f,.79f);
            portField = Input(PlayerPrefs.GetString("LastPort","7777"),.4f,.58f);
            addressField.characterLimit = 15;
            portField.characterLimit = 5;
            portField.characterValidation = InputField.CharacterValidation.Integer;
            var status = TextAt(hint,page.transform,.03f,.21f,.97f,.38f,21);
            addressField.Select();
            addressField.ActivateInputField();
            Label("CONNECT",.01f,.2f,() =>
            {
                string ip = addressField.text.Trim();
                if (ip.Split('.').Length!=4 || !IPAddress.TryParse(ip,out var host) ||
                    host.AddressFamily!=AddressFamily.InterNetwork || host.Equals(IPAddress.Any))
                {
                    status.text = "INVALID IPv4 ADDRESS";
                    addressField.Select();
                    return;
                }
                if (!ushort.TryParse(portField.text,out ushort port) || port==0)
                {
                    status.text = "PORT MUST BE 1 - 65535";
                    portField.Select();
                    return;
                }
                PlayerPrefs.SetString("LastHost",host.ToString());
                PlayerPrefs.SetString("LastPort",port.ToString());
                PlayerPrefs.Save();
                RoomPage(host.ToString(),port,false);
            },.06f,.56f);
            Label("BACK",.01f,.2f,ShowMain,.64f,.95f);
        }

        void OpenRoom(bool resume) => RoomPage(null,7777,resume);

        void RoomPage(string ip,ushort port,bool resume)
        {
            if (room || starting) return;
            ResetPage();
            bool host = ip==null;
            creatingRoom = host;
            room = new GameObject("Crew waiting room").AddComponent<CrewRoom>();
            room.Open(ip,port);
            port = room.Port;
            lastMask = -1;
            roomStatus = TextAt("",page.transform,.02f,.82f,.98f,1,26);
            var line = TextAt((host ? "LAN" : ip)+"   /   PORT "+port,page.transform,0,.68f,1,.82f,20);
            if (host) ResolveAddress(line,port);
            line.color = new Color(.46f,.76f,.56f);
            roster = TextAt("",page.transform,.13f,.2f,.94f,.68f,23);
            roster.alignment = TextAnchor.MiddleLeft;
            if (host)
                Label("START GAME",0,.19f,() =>
                {
                    if (!room || room.Error!=null || starting) return;
                    starting = true;
                    roomStatus.text = "STARTING GAME...";
                    room.StartTrip(resume);
                },.04f,.58f);
            Label(host ? "CLOSE ROOM" : "LEAVE",0,.19f,LeaveRoom,.58f,.98f);
        }

        static async void ResolveAddress(Text line,ushort port)
        {
            try
            {
                var addresses = await Dns.GetHostAddressesAsync(Dns.GetHostName());
                if (!line) return;
                foreach (var ip in addresses)
                    if (ip.AddressFamily==AddressFamily.InterNetwork && !IPAddress.IsLoopback(ip))
                    {
                        line.text = "LAN  "+ip+"   /   PORT "+port;
                        return;
                    }
            }
            catch (SocketException) { }
            if (line) line.text = "LOCAL  127.0.0.1   /   PORT "+port;
        }

        void LeaveRoom()
        {
            if (starting || !room || room.Launching) return;
            room.StopRoom(null);
            Destroy(room.gameObject);
            room = null;
            ShowMain();
        }

        bool UpdateRoomPage()
        {
            if (starting || (room && room.Launching)) return true;
            var keys = Keyboard.current;
            if (!room)
            {
                if (addressField && addressField.isActiveAndEnabled && keys?.tabKey.wasPressedThisFrame==true)
                {
                    var field = addressField.isFocused ? portField : addressField;
                    field.Select();
                    field.ActivateInputField();
                    return true;
                }
                return false;
            }
            if (room.Error!=null)
            {
                string cause = room.Error;
                Destroy(room.gameObject);
                room = null;
                if (creatingRoom) { SessionLaunch.Message=cause; ShowMain(); }
                else JoinPage(cause+"  /  TRY AGAIN");
                return true;
            }
            if (keys?.escapeKey.wasPressedThisFrame==true) { LeaveRoom(); return true; }
            if (lastMask==room.Slots && lastRevision==room.Revision) return true;
            lastRevision=room.Revision;
            lastMask = room.Slots;
            if (lastMask==0) { roomStatus.text="CONNECTING..."; return true; }
            string list = "";
            int count = 0;
            for (int i=0;i<Networking.SessionLimits.MaxPlayers;i++)
            {
                bool present = (lastMask & (1<<i))!=0;
                if (present) count++;
                string name = !present ? "- OPEN -" : room.NameAt(i)+(i==0 ? "   [HOST]" : "");
                list += (i==0 ? "" : "\n")+"0"+(i+1)+"     "+name+(i==room.LocalSlot ? "   [YOU]" : "");
            }
            roster.text = list;
            roomStatus.text = (room.Host ? "CREW ROOM" : "WAITING FOR HOST")+"   "+count+"/4";
            return true;
        }
    }
}

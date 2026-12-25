using GraveRobbers.MainMenu;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;

namespace GraveRobbers.Interaction
{
    public partial class PickupSystem
    {
        PickupSystem _observedMember;
        float _observedUntil, _newsUntil;
        string _news, _summary;

        internal string CrewName => _crewName.Value.Length>0 ? _crewName.Value.ToString() :
            IsOwner && CrewProfile.Name.Length>0 ? CrewProfile.Name : $"Oyuncu {OwnerClientId+1}";

        void BeginIdentity()
        {
            _summary = null;
            _observedMember = null;
            _newsUntil = 0;
            if (IsServer) _crewName.Value = default;
            if (IsOwner && CrewProfile.Name.Length>0)
                RegisterNameServerRpc(new FixedString64Bytes(CrewProfile.Name));
        }

        [ServerRpc]
        void RegisterNameServerRpc(FixedString64Bytes requested)
        {
            if (_crewName.Value.Length!=0) return;
            string valid = CrewProfile.Valid(requested.ToString());
            if (valid.Length>0) _crewName.Value = new FixedString64Bytes(valid);
        }

        void ObserveMember(PickupSystem member)
        {
            if (_observedMember==member) return;
            _observedMember = member;
            _observedUntil = Time.unscaledTime+1.65f;
        }

        void AnnounceLife(bool dead)
        {
            if (IsOwner || !IsSpawned || !NetworkManager.IsClient) return;
            var local = NetworkManager.LocalClient?.PlayerObject;
            if (!local || !local.TryGetComponent(out PickupSystem receiver)) return;
            receiver._news = CrewName+(dead ? " hayatını kaybetti." : " ekibe geri döndü.");
            receiver._newsUntil = Time.unscaledTime+3;
        }

        internal string CrewNotice(bool finished)
        {
            if (finished)
            {
                if (_summary!=null) return _summary;
                var members = new System.Collections.Generic.SortedDictionary<ulong,string>();
                foreach (var obj in NetworkManager.SpawnManager.SpawnedObjectsList)
                    if (obj.IsPlayerObject && obj.TryGetComponent(out PickupSystem member))
                        members[obj.OwnerClientId] = member.CrewName;
                return _summary = "EKİP   /   "+string.Join("   •   ",members.Values);
            }
            if (SightRaised || InspectingMap) return null;
            if (Time.unscaledTime<_newsUntil) return _news;
            if (_observedMember && _observedMember.IsSpawned && Time.unscaledTime<_observedUntil)
                return _observedMember.CrewName;
            return null;
        }
    }
}

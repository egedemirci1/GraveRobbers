using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

namespace GraveRobbers.Interaction
{
    public partial class PickupSystem
    {
        struct CargoObservation
        {
            internal double InsideSince;
            internal double OutsideSince;
            internal bool Loaded;
        }

        readonly Dictionary<LootItem, CargoObservation> _observedCargo = new();
        readonly List<LootItem> _cargoToRemove = new();
        double _nextCargoCheck, _nextCargoRattle;
        AudioSource _cargoRattleSource;
        AudioClip _cargoRattleClip;

        void TrackCargoLoss(Vector3 position, Quaternion rotation)
        {
            var seats = VehicleSeatRig.Seats;
            int seat = SeatedIndex;
            if (seats == null || seat < 0 || seat >= seats.Length || !seats[seat].IsDriverSeat ||
                VehicleSeatRig.IndexOf(OwnerClientId) != seat || _leaving >= 0)
            {
                _observedCargo.Clear();
                return;
            }

            double now = NetworkManager.ServerTime.Time;
            if (now < _nextCargoCheck) return;
            if (now > _nextCargoCheck + .5) _observedCargo.Clear();
            _nextCargoCheck = now + .15;
            Quaternion inverse = Quaternion.Inverse(rotation);

            foreach (var item in _observedCargo.Keys)
                if (!item || !item.IsSpawned || item.IsHeld.Value)
                    _cargoToRemove.Add(item);
            foreach (var item in _cargoToRemove) _observedCargo.Remove(item);
            _cargoToRemove.Clear();

            bool lostLoad = false;
            float severity = 0f;
            foreach (var net in NetworkManager.SpawnManager.SpawnedObjectsList)
            {
                if (!net.TryGetComponent(out LootItem item) || item.IsHeld.Value || item.Armed) continue;
                Vector3 center = item.CarryBox ? item.CarryBox.bounds.center : item.transform.position;
                bool tracked = _observedCargo.TryGetValue(item, out var observation);
                if (!tracked && (center - position).sqrMagnitude > 35f) continue;
                Vector3 local = inverse * (center - position);
                if (InsideCargoVolume(local))
                {
                    if (!tracked || observation.OutsideSince > 0d)
                        observation.InsideSince = now;
                    observation.OutsideSince = 0d;
                    observation.Loaded |= now - observation.InsideSince >= .30d;
                    _observedCargo[item] = observation;
                }
                else if (tracked && observation.Loaded)
                {
                    if (observation.OutsideSince == 0d)
                        observation.OutsideSince = now;
                    if (now - observation.OutsideSince < .45d)
                    {
                        _observedCargo[item] = observation;
                        continue;
                    }

                    _observedCargo.Remove(item);
                    lostLoad = true;
                    severity = Mathf.Max(severity, Mathf.Clamp01(item.Weight / 10f));
                }
                else if (tracked)
                    _observedCargo.Remove(item);
            }

            if (!lostLoad || now < _nextCargoRattle) return;
            _nextCargoRattle = now + .5;
            CargoRattleClientRpc(severity, new ClientRpcParams
            {
                Send = new ClientRpcSendParams { TargetClientIds = new[] { OwnerClientId } }
            });
        }

        static bool InsideCargoVolume(Vector3 local)
        {
            float height = local.y - CargoBed.Height(local.z);
            return Mathf.Abs(local.x) <= 1.14f && local.z >= -3.48f && local.z <= -1.03f &&
                height >= -.12f && height <= 1.25f;
        }

        [ClientRpc]
        void CargoRattleClientRpc(float severity, ClientRpcParams target = default)
        {
            if (!IsOwner || !_driving) return;
            if (!_cargoRattleSource)
            {
                _cargoRattleSource = gameObject.AddComponent<AudioSource>();
                _cargoRattleSource.playOnAwake = false;
                _cargoRattleSource.spatialBlend = 0f;
                _cargoRattleClip = CreateCargoRattle();
            }
            _cargoRattleSource.pitch = Mathf.Lerp(1.12f, .9f, severity);
            _cargoRattleSource.PlayOneShot(_cargoRattleClip, Mathf.Lerp(.38f, .63f, severity));
        }

        static AudioClip CreateCargoRattle()
        {
            const int rate = 24000;
            var samples = new float[rate / 2];
            var noise = new System.Random(547);
            AddStrike(samples, rate, noise, 0f, .70f, 720f, 46f);
            AddStrike(samples, rate, noise, .033f, .34f, 980f, 53f);
            AddStrike(samples, rate, noise, .082f, .25f, 580f, 47f);
            AddStrike(samples, rate, noise, .16f, .73f, 92f, 32f);
            AddStrike(samples, rate, noise, .208f, .22f, 310f, 58f);
            var clip = AudioClip.Create("Truck bed cargo loss", samples.Length, 1, rate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        static void AddStrike(float[] samples, int rate, System.Random noise, float start,
            float strength, float tone, float decay)
        {
            int first = Mathf.RoundToInt(start * rate);
            for (int i = first; i < samples.Length; i++)
            {
                float t = (i - first) / (float)rate;
                float ring = Mathf.Sin(2f * Mathf.PI * tone * t)
                    + .28f * Mathf.Sin(2f * Mathf.PI * tone * 2.73f * t);
                float tick = ((float)noise.NextDouble() * 2f - 1f) * Mathf.Exp(-140f * t);
                samples[i] = Mathf.Clamp(samples[i] + strength *
                    (.64f * ring * Mathf.Exp(-decay * t) + .33f * tick), -.95f, .95f);
            }
        }

        void ClearCargoLossTracking()
        {
            _observedCargo.Clear();
            _cargoToRemove.Clear();
            if (_cargoRattleSource) Destroy(_cargoRattleSource);
            if (_cargoRattleClip) Destroy(_cargoRattleClip);
            _nextCargoCheck = _nextCargoRattle = 0d;
        }
    }
}

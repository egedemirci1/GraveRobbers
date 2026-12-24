using GraveRobbers.Interaction;
using Unity.Netcode;
using UnityEngine;

namespace GraveRobbers.World
{
    public sealed partial class SeededRoute
    {
        int Last => _loop.Value * RouteSection.PerLoop - 1;
        readonly NetworkVariable<bool> _finished = new(false);
        readonly NetworkVariable<ulong> _planStamp = new(0);
        readonly NetworkVariable<byte> _firstGraveHits = new(0);
        // Four bits per additional plot. Keep the original network field for plot zero.
        readonly NetworkVariable<uint> _otherGraveHits = new();
        internal readonly NetworkVariable<ZombieState> Sentry = new();
        internal NetworkList<ZombieState> RoadZombies;
        readonly NetworkVariable<byte> completedJobs = new();
        readonly NetworkVariable<NetworkObjectReference> oldWatch = new();
        readonly NetworkVariable<NetworkObjectReference> silverWatch = new();
        readonly NetworkVariable<int> _teamFunds = new();
        readonly NetworkVariable<byte> _engineUpgrade = new();
        readonly NetworkVariable<byte> _tankUpgrade = new();
        readonly NetworkVariable<bool> _failed = new();
        readonly NetworkVariable<byte> _ending = new();
        internal bool Failed => _failed.Value;
        internal const int EngineUpgradeCost = 400;
        internal const int TankUpgradeCost = 250;
        internal int TeamFunds => _teamFunds.Value;
        internal byte EngineUpgrade => _engineUpgrade.Value;
        internal byte TankUpgrade => _tankUpgrade.Value;

        internal bool SpendFunds(int amount)
        {
            if (!IsServer || amount <= 0 || _teamFunds.Value < amount) return false;
            _teamFunds.Value -= amount;
            return true;
        }

        internal bool BuyVehicleUpgrade(byte type)
        {
            if (!IsServer) return false;
            var upgrade = type == 4 ? _engineUpgrade : type == 5 ? _tankUpgrade : null;
            int price = type == 4 ? EngineUpgradeCost : type == 5 ? TankUpgradeCost : 0;
            if (upgrade == null || upgrade.Value >= 2 || !SpendFunds(price)) return false;
            upgrade.Value++;
            return true;
        }
        internal int FirstGraveSection => _origin.Value + 1;
        internal int GraveHits(int slot) => slot==0 ? _firstGraveHits.Value :
            (int)(_otherGraveHits.Value >> ((slot-1)*4) & 15);

        internal void DigFirstGrave(int seed, int section, int slot)
        {
            if (!IsServer || !IsSpawned || seed != Seed || section != FirstGraveSection ||
                (uint)slot >= GravePit.Count || GraveHits(slot) >= DigSite.RequiredHits) return;
            if (slot==0) _firstGraveHits.Value++;
            else _otherGraveHits.Value += 1u << ((slot-1)*4);
        }
        public bool Finished => _finished.Value;
        public int Loop => _loop.Value;
        bool _returning;
        const string SavedSeed = "GraveRobbers.Route.v1.Seed";
        const string SavedRegion = "GraveRobbers.Route.v1.Region";
        const string SavedFunds = "GraveRobbers.Route.v1.Funds";
        const string SavedEngineUpgrade = "GraveRobbers.Route.v1.EngineUpgrade";
        const string SavedTankUpgrade = "GraveRobbers.Route.v1.TankUpgrade";

        int savedSection = -1;
        internal static bool HasStationSave => PlayerPrefs.GetInt(SavedSeed, 0) > 0 &&
            PlayerPrefs.GetInt(SavedRegion, 0) is > 0 and <= 100000;

        void BeginTrip()
        {
            savedSection = -1;
            _failed.Value = false;
            _ending.Value = 0;
            _firstGraveHits.Value = 0;
            _otherGraveHits.Value = 0;
            Sentry.Value = default;
            RoadZombies.Clear();
            int saved = PlayerPrefs.GetInt(SavedSeed, 0);
            bool resume = HasStationSave && (MainMenu.SessionLaunch.ResumeChoice ??
                (resumeFromLastStation && (fixedSeed == 0 || saved == fixedSeed)));
            ResetJobs(resume);
            int region = resume ? Mathf.Clamp(PlayerPrefs.GetInt(SavedRegion, 0), 0, 100000) : 0;
            _teamFunds.Value = resume ? Mathf.Max(0, PlayerPrefs.GetInt(SavedFunds, 0)) : 0;
            _engineUpgrade.Value = resume ? (byte)Mathf.Clamp(PlayerPrefs.GetInt(SavedEngineUpgrade, 0), 0, 2) : (byte)0;
            _tankUpgrade.Value = resume ? (byte)Mathf.Clamp(PlayerPrefs.GetInt(SavedTankUpgrade, 0), 0, 2) : (byte)0;
            _origin.Value = region * RouteSection.PerBiome;
            _loop.Value = _origin.Value / RouteSection.PerLoop + 1;
            ReadStationItems(resume, saved, region);
            _seed.Value = resume ? saved : fixedSeed > 0 ? fixedSeed : new System.Random().Next(1, int.MaxValue);
        }

        internal void SaveStation()
        {
            if (!IsServer || !AtStation(out _)) return;
            int section = SectionAt(PickupVehicle.Current.transform.position);
            int region = section / RouteSection.PerBiome + 1;
            if (!freshTrip && PlayerPrefs.GetInt(SavedSeed) == Seed)
                region = Mathf.Max(region,PlayerPrefs.GetInt(SavedRegion));
            try
            {
                WriteStation(region);
                freshTrip = false;
                savedSection = section;
                StationResultClientRpc(true);
            }
            catch (PlayerPrefsException error)
            {
                Debug.LogException(error);
                StationResultClientRpc(false);
            }
        }

        internal void UpdateStationAfterTrade(TraderTerminal trader)
        {
            if (IsServer && trader && savedSection >= 0 && SectionAt(trader.transform.position) == savedSection &&
                AtStation(out _) && SectionAt(PickupVehicle.Current.transform.position) == savedSection)
                SaveStation();
        }

        internal string StationNotice { get; private set; }
        internal float StationNoticeUntil { get; private set; }

        [ClientRpc]
        void StationResultClientRpc(bool success)
        {
            StationNotice = success ? "İstasyon kaydedildi" : "Kayıt başarısız. Tekrar dene.";
            StationNoticeUntil = Time.unscaledTime + (success ? 2f : 5f);
        }

        void WriteStation(int region)
        {
            SaveStationItems(region);
            PlayerPrefs.SetInt(SavedJobs,completedJobs.Value);
            PlayerPrefs.SetInt(SavedSeed, Seed);
            PlayerPrefs.SetInt(SavedRegion, region);
            PlayerPrefs.SetInt(SavedFunds, _teamFunds.Value);
            PlayerPrefs.SetInt(SavedEngineUpgrade, _engineUpgrade.Value);
            PlayerPrefs.SetInt(SavedTankUpgrade, _tankUpgrade.Value);
            PlayerPrefs.Save();
        }

        internal bool CanRetryStation => IsServer && !freshTrip && HasStationSave &&
            PlayerPrefs.GetInt(SavedSeed) == Seed;

        void ReturnToMenu()
        {
            _returning = true;
            MainMenu.SessionLaunch.ReturnAfterTrip(NetworkManager, Failed, CanRetryStation);
        }

        internal bool EvaluateTeamSurvival()
        {
            if (!IsServer || Failed || Finished || NetworkManager.ConnectedClientsList.Count == 0) return false;
            bool foundPlayer = false;
            foreach (var client in NetworkManager.ConnectedClientsList)
            {
                if (!client.PlayerObject || !client.PlayerObject.TryGetComponent(out PickupSystem player) ||
                    !player.IsSpawned) continue;
                foundPlayer = true;
                if (!player.IsDead) return true;
            }
            if (foundPlayer) _failed.Value = true;
            return false;
        }

        void UpdateGate()
        {
            if (!_gate)
            {
                _gate = GameObject.CreatePrimitive(PrimitiveType.Cube);
                _gate.name = "Loop boundary";
                _gate.transform.SetParent(transform, false);
                _gate.transform.localScale = new Vector3(252, 2, .75f);
                _gate.GetComponent<Renderer>().sharedMaterial = Palette(biomes[0])[(int)Surface.Red];
            }
            _gate.transform.localPosition = new Vector3(0, .8f, (Last + 1 - _origin.Value) * RouteLayout.End - 3);
        }

        public int SectionAt(Vector3 position) =>
            Mathf.Clamp(_origin.Value + Mathf.FloorToInt(transform.InverseTransformPoint(position).z / RouteLayout.End),
                _origin.Value, Last);

        public string Title(int index) => new RouteSection(Seed, index, biomes).Biome.title;

        public bool AtStation(out bool final)
        {
            final = false;
            var truck = PickupVehicle.Current;
            if (!truck || Finished) return false;
            int index = SectionAt(truck.transform.position);
            if (index % RouteSection.PerBiome != RouteSection.PerBiome - 1) return false;
            Vector3 p = transform.InverseTransformPoint(truck.transform.position);
            float z = p.z - (index - _origin.Value) * RouteLayout.End;
            final = index == Last;
            return p.x >= -5 && p.x <= 23 && z >= 464 && z <= (final ? 536 : 506);
        }

        public void Decide(bool continueTrip)
        {
            if (!IsServer || !AtStation(out bool final) || !final) return;
            if (continueTrip)
            {
                if (Prepare(Seed, Loop + 1)) _loop.Value++;
            }
            else if (Done(false))
            {
                _ending.Value = ResolveEnding();
                _finished.Value = true;
            }
        }
    }
}

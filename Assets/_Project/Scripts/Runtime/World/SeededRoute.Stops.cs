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

        void BeginTrip()
        {
            _firstGraveHits.Value = 0;
            _otherGraveHits.Value = 0;
            Sentry.Value = default;
            RoadZombies.Clear();
            int saved = PlayerPrefs.GetInt(SavedSeed, 0);
            bool resume = resumeFromLastStation && saved > 0 && (fixedSeed == 0 || saved == fixedSeed);
            ResetJobs(resume);
            int region = resume ? Mathf.Clamp(PlayerPrefs.GetInt(SavedRegion, 0), 0, 100000) : 0;
            _origin.Value = region * RouteSection.PerBiome;
            _loop.Value = _origin.Value / RouteSection.PerLoop + 1;
            _seed.Value = resume ? saved : fixedSeed > 0 ? fixedSeed : new System.Random().Next(1, int.MaxValue);
        }

        internal void SaveStation()
        {
            if (!IsServer || !AtStation(out _)) return;
            int region = SectionAt(PickupVehicle.Current.transform.position) / RouteSection.PerBiome + 1;
            if (!freshTrip && PlayerPrefs.GetInt(SavedSeed) == Seed)
                region = Mathf.Max(region,PlayerPrefs.GetInt(SavedRegion));
            freshTrip = false;
            PlayerPrefs.SetInt(SavedJobs,completedJobs.Value);
            PlayerPrefs.SetInt(SavedSeed, Seed);
            PlayerPrefs.SetInt(SavedRegion, region);
            PlayerPrefs.Save();
        }

        System.Collections.IEnumerator ReturnToMenu()
        {
            _returning = true;
            var manager = NetworkManager;
            yield return new WaitForSecondsRealtime(IsServer ? 5f : 4f);
            if (manager && manager.IsListening) manager.Shutdown();
            yield return null;
            UnityEngine.Cursor.lockState = CursorLockMode.None;
            UnityEngine.Cursor.visible = true;
            UnityEngine.SceneManagement.SceneManager.LoadScene("MainMenu");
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
            else _finished.Value = true;
        }
    }
}

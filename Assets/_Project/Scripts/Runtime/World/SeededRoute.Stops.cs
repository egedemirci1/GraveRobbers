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
        // Phase A has one playable plot, slot zero of the first cemetery on this trip.
        readonly NetworkVariable<byte> _firstGraveHits = new(0);
        internal int FirstGraveSection => _origin.Value + 1;
        internal int GraveHits => _firstGraveHits.Value;

        internal void DigFirstGrave(int seed, int section, int slot)
        {
            if (!IsServer || !IsSpawned || seed != Seed || section != FirstGraveSection ||
                slot != 0 || GraveHits >= DigSite.RequiredHits) return;
            _firstGraveHits.Value++;
        }
        public bool Finished => _finished.Value;
        public int Loop => _loop.Value;
        bool _returning;
        const string SavedSeed = "GraveRobbers.Route.v1.Seed";
        const string SavedRegion = "GraveRobbers.Route.v1.Region";

        void BeginTrip()
        {
            _firstGraveHits.Value = 0;
            int saved = PlayerPrefs.GetInt(SavedSeed, 0);
            bool resume = resumeFromLastStation && saved > 0 && (fixedSeed == 0 || saved == fixedSeed);
            int region = resume ? Mathf.Clamp(PlayerPrefs.GetInt(SavedRegion, 0), 0, 100000) : 0;
            _origin.Value = region * RouteSection.PerBiome;
            _loop.Value = _origin.Value / RouteSection.PerLoop + 1;
            _seed.Value = resume ? saved : fixedSeed > 0 ? fixedSeed : new System.Random().Next(1, int.MaxValue);
        }

        internal void SaveStation()
        {
            if (!IsServer || !AtStation(out _)) return;
            int region = SectionAt(PickupVehicle.Current.transform.position) / RouteSection.PerBiome + 1;
            if (PlayerPrefs.GetInt(SavedSeed) == Seed && PlayerPrefs.GetInt(SavedRegion) >= region) return;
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

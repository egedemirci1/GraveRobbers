using Unity.Netcode;
using UnityEngine;
using System.Collections.Generic;
using GraveRobbers.Interaction;

namespace GraveRobbers.World
{
    [RequireComponent(typeof(NetworkObject))]
    public sealed partial class SeededRoute : NetworkBehaviour
    {
        [Tooltip("Zero rolls a new seed on the server. Set a positive number to repeat a route.")]
        [SerializeField, Min(0)] int fixedSeed;
        [SerializeField, Min(1)] float dayMinutes = 20;
        [SerializeField, Range(0,24)] float startingHour = 15;
        [SerializeField, Min(30)] float weatherSeconds = 150;
        RouteAtmosphere atmosphere;
        internal float Wetness => atmosphere?.Rain ?? 0;
        internal float NightStrength => atmosphere?.NightStrength ?? 0;
        internal float DifficultyAt(int section) => Mathf.Min(1.6f, 1f + Mathf.Max(0, section / RouteSection.PerBiome) * .08f);
        [SerializeField] Material surfaceTemplate;
        [Tooltip("Static scenery only. Local +Z points towards the road.")]
        [SerializeField] GameObject cemeteryPrefab;
        [SerializeField] GameObject stationPrefab;
        [SerializeField] BiomeData[] biomes;
        [SerializeField, Min(0)] int previewRegion;
        [Tooltip("Host: resume the route at the region after the last station. Inventory starts fresh.")]
        [SerializeField] bool resumeFromLastStation;
        readonly NetworkVariable<int> _seed = new(0);
        readonly NetworkVariable<int> _loop = new(1);
        readonly NetworkVariable<int> _origin = new(0);
        readonly Dictionary<int, GameObject> _chunks = new();
        readonly Dictionary<BiomeData, Material[]> _palettes = new();
        readonly HashSet<int> _needed = new();
        readonly List<int> _remove = new();
        GameObject _gate;
        Material _yardLamp;
        float _refresh;
        public static SeededRoute Current { get; private set; }
        public int Seed => _seed.Value;

        // Surface enum order. Use a serialized URP material so the shader survives build stripping.
        static readonly Color32[] Colors =
        {
            new(86, 107, 75, 255), new(132, 119, 94, 255), new(59, 64, 66, 255),
            new(224, 217, 181, 255), new(243, 178, 64, 255), new(85, 62, 48, 255),
            new(35, 77, 66, 255), new(48, 91, 72, 255), new(133, 131, 119, 255),
            new(52, 53, 56, 255), new(163, 54, 40, 255), new(238, 221, 170, 255)
        };

        public override void OnNetworkSpawn()
        {
            if (!Configured()) return;
            Current = this;
            atmosphere = new RouteAtmosphere(gameObject.scene);
            if (IsServer)
            {
                _returning = false;
                _finished.Value = false;
                BeginTrip();
            }
            _seed.OnValueChanged += SeedChanged;
            if (Seed != 0) Generate(Seed);
        }

        void SeedChanged(int previous, int current)
        {
            if (current != 0) Generate(current);
        }

        public override void OnNetworkDespawn()
        {
            atmosphere?.Release();
            atmosphere = null;
            if (Current == this) Current = null;
            _seed.OnValueChanged -= SeedChanged;
            ClearGenerated();
        }

        public override void OnDestroy()
        {
            atmosphere?.Release();
            atmosphere = null;
#if UNITY_EDITOR
            ClearPreview();
#endif
            ClearGenerated();
            base.OnDestroy();
        }

        void Generate(int seed)
        {
            ClearGenerated();
            ResetPlan();
            if (!Application.isPlaying)
            {
                if (!Prepare(seed, 1)) return;
                int start = previewRegion * RouteSection.PerBiome;
                for (int i = start; i < start + RouteSection.PerBiome; i++) Build(i);
            }
            else Refresh();
            Debug.Log($"[Route] Seed {seed}", this);
        }

        Material[] Palette(BiomeData biome)
        {
            if (_palettes.TryGetValue(biome, out var existing)) return existing;
            var palette = new Material[Colors.Length];
            for (int i = 0; i < Colors.Length; i++)
            {
                var mat = new Material(surfaceTemplate) { name = ((Surface)i).ToString(), color = Colors[i] };
                palette[i] = mat;
            }
            palette[(int)Surface.Turf].color = biome.ground;
            palette[(int)Surface.Road].color = biome.road;
            palette[(int)Surface.Gravel].color = biome.shoulder;
            palette[(int)Surface.Pine].color = biome.foliage;
            palette[(int)Surface.Fir].color = biome.secondary;
            _palettes.Add(biome, palette);
            return palette;
        }

        void Build(int index)
        {
            var layout = _regions[index / RouteSection.PerBiome][index % RouteSection.PerBiome];
            var biome = layout.Section.Biome;
            var root = new GameObject($"{index:00} - {biome.title}");
            if (!Application.isPlaying) root.hideFlags = HideFlags.DontSave;
            root.transform.SetParent(transform, false);
            root.transform.localPosition = Vector3.forward * ((index - _origin.Value) * RouteLayout.End);
            _chunks.Add(index, root);
            if (index == _origin.Value)
            {
                var yard = (Material[])Palette(biomes[0]).Clone();
                if (!_yardLamp)
                {
                    _yardLamp = new Material(yard[(int)Surface.Light]) { name = "Son Durak - amber glass" };
                    _yardLamp.EnableKeyword("_EMISSION");
                    _yardLamp.SetColor("_EmissionColor", new Color(.68f, .32f, .09f));
                }
                yard[(int)Surface.Light] = _yardLamp;
                new DepartureYard().Build(root.transform, yard);
                if (Application.isPlaying && NetworkManager.TryGetComponent<Interaction.MeleeRange>(out var range))
                {
                    Interaction.YardChest.Build(root.transform,range,1,7f);
                    Interaction.YardChest.Build(root.transform,range,2,8f);
                }
            }
            byte storyStage = Application.isPlaying
                ? (byte)((Done(false) ? 1 : 0) | (Done(true) ? 2 : 0)) : (byte)0;
            var builder = new RouteBuilder(layout,storyStage);
            builder.Build(root.transform, Palette(biome),
                biome.cemetery ? biome.cemetery : cemeteryPrefab, biome.station ? biome.station : stationPrefab,
                Application.isPlaying && index == FirstGraveSection ? this : null);
            if (Application.isPlaying)
                PopulateRoad(builder,root.transform,index);
        }

        void Update()
        {
            if (!IsSpawned || Seed == 0) return;
            if (IsServer) EvaluateTeamSurvival();
            atmosphere?.Tick(NetworkManager.ServerTime.Time, Seed, dayMinutes, startingHour, weatherSeconds);
            TickStoryWorld();
            if (Time.unscaledTime < _refresh) return;
            if (Finished || Failed)
            {
                if (!_returning) ReturnToMenu();
                return;
            }
            _refresh = Time.unscaledTime + .25f;
            Refresh();
        }

        bool Configured()
        {
            if (surfaceTemplate && biomes != null && biomes.Length == 3 && biomes[0] && biomes[1] && biomes[2])
                return true;
            Debug.LogError("Assign three route biomes and a surface material.", this);
            return false;
        }

        void Include(Vector3 position, bool preload)
        {
            float z = transform.InverseTransformPoint(position).z;
            int i = SectionAt(position);
            _needed.Add(i);
            float local = z - (i - _origin.Value) * RouteLayout.End;
            float margin = preload ? 200 : 12;
            // Release farther away than we preload to avoid rebuilding at the threshold.
            float retain = preload ? 240 : 18;
            if (i > _origin.Value && local <= (_chunks.ContainsKey(i-1) ? retain : margin))
                _needed.Add(i-1);
            if (i < Last && RouteLayout.End-local <= (_chunks.ContainsKey(i+1) ? retain : margin))
                _needed.Add(i+1);
        }

        void Refresh()
        {
            if (!Prepare(Seed, Loop)) return;
            _needed.Clear();
            if (PickupVehicle.Current) Include(PickupVehicle.Current.transform.position, true);
            foreach (var obj in NetworkManager.SpawnManager.SpawnedObjectsList)
            {
                if (obj.IsPlayerObject) Include(obj.transform.position, true);
                else if (IsServer && obj.TryGetComponent(out LootItem item) && !item.IsHeld.Value)
                {
                    Vector3 center = item.CarryBox ? obj.transform.TransformPoint(item.CarryBox.center) : obj.transform.position;
                    Include(center, false);
                    // Keep ground ahead of loose cargo until the next quarter-second refresh.
                    if (obj.TryGetComponent<Rigidbody>(out var body) && !body.isKinematic && !body.IsSleeping())
                        Include(center + body.linearVelocity * .35f, false);
                }
            }
            if (_needed.Count == 0) _needed.Add(_origin.Value);
            foreach (int i in _needed)
                if (!_chunks.ContainsKey(i)) Build(i);
            _remove.Clear();
            foreach (int i in _chunks.Keys)
                if (!_needed.Contains(i)) _remove.Add(i);
            foreach (int i in _remove)
            {
                ReleaseChunk(_chunks[i]);
                _chunks.Remove(i);
            }
            UpdateGate();
        }

        void ClearGenerated()
        {
            foreach (var obj in _chunks.Values) ReleaseChunk(obj);
            _chunks.Clear();
            foreach (var palette in _palettes.Values)
                foreach (var mat in palette) Release(mat);
            _palettes.Clear();
            Release(_yardLamp);
            _yardLamp = null;
            Release(_gate);
            _gate = null;
        }

        static void ReleaseChunk(GameObject root)
        {
            if (!root) return;
            root.SetActive(false);
            foreach (var filter in root.GetComponentsInChildren<MeshFilter>(true))
                if (filter.transform.parent == root.transform) Release(filter.sharedMesh);
            Release(root);
        }

        static void Release(Object obj)
        {
            if (!obj) return;
            if (Application.isPlaying) Destroy(obj);
            else DestroyImmediate(obj);
        }

#if UNITY_EDITOR
        [ContextMenu("Preview route")]
        public void Preview()
        {
            if (Application.isPlaying || !gameObject.scene.IsValid() || !Configured()) return;
            ClearPreview();
            UnityEditor.EditorApplication.playModeStateChanged += BeforePlay;
            UnityEditor.AssemblyReloadEvents.beforeAssemblyReload += ClearPreview;
            UnityEditor.SceneManagement.EditorSceneManager.sceneSaving += BeforeSave;
            Generate(fixedSeed > 0 ? fixedSeed : 7319);
        }

        void BeforeSave(UnityEngine.SceneManagement.Scene scene, string path)
        {
            if (scene == gameObject.scene) ClearPreview();
        }

        void BeforePlay(UnityEditor.PlayModeStateChange state)
        {
            if (state == UnityEditor.PlayModeStateChange.ExitingEditMode) ClearPreview();
        }

        [ContextMenu("Clear route preview")]
        public void ClearPreview()
        {
            UnityEditor.EditorApplication.playModeStateChanged -= BeforePlay;
            UnityEditor.AssemblyReloadEvents.beforeAssemblyReload -= ClearPreview;
            UnityEditor.SceneManagement.EditorSceneManager.sceneSaving -= BeforeSave;
            if (!Application.isPlaying) ClearGenerated();
        }
#endif
    }
}

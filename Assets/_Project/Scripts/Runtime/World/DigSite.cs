using UnityEngine;

namespace GraveRobbers.World
{
    // The route owns progress. This view may disappear and return as chunks stream.
    [RequireComponent(typeof(BoxCollider))]
    public sealed class DigSite : MonoBehaviour
    {
        internal const int RequiredHits = 8;
        const float LidHeight = .12f;
        const float SoilHeight = .31f;
        internal GraveRobbers.Interaction.MeleeGrave TestGrave;
        internal int Hits => _route ? _route.GraveHits(_slot) : TestGrave.Hits;
        internal bool Ready => Hits >= RequiredHits;

        SeededRoute _route;
        int _seed, _section, _shown = -1;
        int _slot;
        internal void Bind(SeededRoute route,int section,int slot)
        {
            _route = route;
            _seed = route.Seed;
            _section = section;
            _slot = slot;
        }
        Transform _soil;
        BoxCollider _surface;

        internal static void Create(Transform parent, Vector3 position, SeededRoute route,
            int section, Material[] palette)
        {
            var obj = new GameObject("Grave 0");
            obj.transform.SetParent(parent, false);
            obj.transform.localPosition = position;
            var site = obj.AddComponent<DigSite>();
            site._route = route;
            site._seed = route.Seed;
            site._section = section;
            site._surface = obj.GetComponent<BoxCollider>();
            site.Build(palette);
            site.Refresh();
        }

        internal void Strike()
        {
            if (!_route && TestGrave) { TestGrave.Dig(); return; }
            if (!isActiveAndEnabled || !_route || Ready) return;
            _route.DigFirstGrave(_seed, _section, _slot);
            if (_route.IsServer) _route.AlertZombies(transform.position, 18f);
            if (TestGrave) TestGrave.Refresh();
            else Refresh();
        }

        void Update()
        {
            if (_route && !TestGrave && _shown != Hits) Refresh();
        }

        void Refresh()
        {
            _shown = Hits;
            float height = Mathf.Lerp(SoilHeight, LidHeight, _shown / (float)RequiredHits);
            _soil.gameObject.SetActive(!Ready);
            _soil.localScale = new Vector3(1, height, 1);
            _surface.size = Ready ? new Vector3(1.99f, height, .84f) : new Vector3(2.26f, height, 1.1f);
            _surface.center = new Vector3(.06f, height * .5f, 0);
        }

        void Build(Material[] palette)
        {
            var dirt = new RouteMesh();
            // Chamfered sides, flat enough at the crown for the shovel's ground probe.
            Vector3[] edge =
            {
                new(-1.18f, 0, -.42f), new(-1.18f, 0, .42f),
                new(-1.01f, 0, .63f), new(1.01f, 0, .63f),
                new(1.18f, 0, .42f), new(1.18f, 0, -.42f),
                new(1.01f, 0, -.63f), new(-1.01f, 0, -.63f)
            };
            for (int i = 0; i < edge.Length; i++)
            {
                Vector3 a = edge[i], b = edge[(i + 1) % edge.Length];
                Vector3 c = b * .9f + Vector3.up, d = a * .9f + Vector3.up;
                dirt.Quad(a, b, c, d, Surface.Gravel);
                dirt.Quad(Vector3.up, d, c, Vector3.up, Surface.Gravel);
            }
            dirt.Create(transform, "Soil", palette, false);
            _soil = transform.Find("Soil");
            _soil.localPosition = Vector3.right * .06f;

            var box = new RouteMesh();
            box.Box(new Vector3(.06f, .032f, 0), new Vector3(1.96f, .085f, .8f), Surface.Bark);
            box.Create(transform, "Coffin", palette, false);
            var hinge = new GameObject("Lid hinge").transform;
            hinge.SetParent(transform, false);
            hinge.localPosition = new Vector3(.06f, .075f, .42f);
            var lid = new RouteMesh();
            for (int i = 0; i < 5; i++)
                lid.Box(new Vector3(0, .015f, -.084f - .168f * i),
                    new Vector3(1.99f, .03f, .164f), Surface.Bark);
            for (int sign = -1; sign <= 1; sign += 2)
            {
                lid.Box(new Vector3(sign * .65f, .037f, -.42f), new Vector3(.065f, .014f, .84f), Surface.Roof);
                for (int j = 0; j < 3; j++)
                    lid.Box(new Vector3(sign * .65f, .045f, -.12f - .3f * j),
                        new Vector3(.024f, .005f, .024f), Surface.Gold);
            }
            lid.Create(hinge, "Lid", palette, false);
            var loot = new GameObject("Loot point").transform;
            loot.SetParent(transform, false);
            loot.localPosition = new Vector3(.06f, .08f, 0);
        }

        void OnDestroy()
        {
            if (TestGrave is not null) return;
            foreach (var filter in GetComponentsInChildren<MeshFilter>(true))
                if (filter.sharedMesh) Destroy(filter.sharedMesh);
        }
    }
}

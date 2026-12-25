using UnityEngine;

namespace GraveRobbers.World
{
    internal sealed partial class RouteBuilder
    {
        const float Width = RouteLayout.HalfWidth;
        readonly RouteLayout _layout;
        readonly RouteSection _section;
        readonly byte _storyStage;
        readonly Vector3[][] _rows = new Vector3[RouteLayout.End + 1][];
        readonly RouteMesh _land = new(), _detail = new(), _props = new();
        RouteLayout.Stream _trees;

        public RouteBuilder(RouteLayout layout,byte storyStage=0)
        {
            _section = layout.Section;
            _layout = layout;
            _storyStage = storyStage;
            _trees = new RouteLayout.Stream(_section.Seed ^ 0x53A917);
        }

        public void Build(Transform parent, Material[] palette, GameObject cemetery, GameObject station,
            SeededRoute digRoute)
        {
            var previous = _rows[0] = Row(0);
            for (int z = 1; z <= RouteLayout.End; z++)
            {
                var next = _rows[z] = Row(z);
                for (int i = 0; i < next.Length - 1; i++)
                {
                    if (digRoute && !cemetery && GravePit.CutRow(_land,previous[i],next[i+1])) continue;
                    Surface surface = i == 13 || i == 16 ? Surface.Road :
                        i == 12 || i == 17 ? Surface.Gravel : Surface.Turf;
                    _land.Quad(previous[i], next[i], next[i + 1], previous[i + 1], surface);
                }
                Markings(z);
                previous = next;
            }
            if (_section.Fork) BuildRoadside();
            RoadLighting(parent);
            Forest();
            if (_section.Biome.kind == BiomeKind.Farmland) Farms();
            if (_section.Biome.kind == BiomeKind.Highlands) Highlands();
            Landmarks(parent, cemetery, station, palette, digRoute);
            _land.Create(parent, "Driveable terrain", palette, true);
            _detail.Create(parent, "Road markings", palette, false);
            _props.Create(parent, "Forest and blockout", palette, true);
        }

        Vector3 Point(float x, float z, float up = 0) => new(x, _layout.Ground(x, z) + up, z);

        Vector3[] Row(int z)
        {
            float l = _layout.Lane(z, -1), r = _layout.Lane(z, 1), mid = (l + r) / 2;
            float outerL = l - Width - _layout.Apron(z, -1);
            float outerR = r + Width + _layout.Apron(z, 1);
            var row = new Vector3[31];
            for (int i = 0; i <= 12; i++)
            {
                row[i] = Point(Mathf.Lerp(-126, outerL - 1, i / 12f), z);
                row[30 - i] = Point(Mathf.Lerp(126, outerR + 1, i / 12f), z);
            }
            row[13] = Point(outerL, z);
            row[14] = Point(Mathf.Min(mid, l + Width), z);
            row[15] = Point(mid, z);
            row[16] = Point(Mathf.Max(mid, r - Width), z);
            row[17] = Point(outerR, z);
            return row;
        }

        void Markings(int z)
        {
            float gap = _layout.Lane(z, 1) - _layout.Lane(z, -1);
            for (int side = -1; side <= 1; side += 2)
            {
                float a = _layout.Lane(z - 1, side), b = _layout.Lane(z, side);
                if (_layout.Apron(z, side) == 0) Stripe(a, b, z, side * 3.9f, Surface.Paint);
                if (gap > 10) Stripe(a, b, z, -side * 3.9f, Surface.Paint);
                if (z % 9 < 4 && (gap > 9 || (gap < .01f && side < 0)))
                    Stripe(a, b, z, 0, Surface.Gold);
                if (z % 16 == 0 && _layout.Apron(z, side) == 0)
                {
                    Vector3 p = Point(b + side * 5, z);
                    _props.Box(p + Vector3.up * .4f, new Vector3(.13f, .9f, .13f), Surface.Paint);
                    _props.Box(p + Vector3.up * .73f, new Vector3(.14f, .12f, .14f), Surface.Gold);
                }
            }
        }

        void Stripe(float a, float b, int z, float offset, Surface color)
        {
            a += offset; b += offset;
            _detail.Quad(Point(a - .07f, z - 1, .018f), Point(b - .07f, z, .018f),
                Point(b + .07f, z, .018f), Point(a + .07f, z - 1, .018f), color);
        }

        internal readonly System.Collections.Generic.List<Vector3> TreeBases = new();

        void Forest()
        {
            for (int i = 0; i < _section.Biome.trees; i++)
            {
                float z = _trees.Range(3, RouteLayout.End);
                float x = _trees.Range(-105, 105);
                float distance = Mathf.Min(Mathf.Abs(x - _layout.Lane(z, -1)), Mathf.Abs(x - _layout.Lane(z, 1)));
                if (distance < 11 || _layout.InYard(x,z) || (_section.HasCemetery && x < 0 && Mathf.Abs(z - RouteLayout.Cemetery) < 24 && x > -48) ||
                    (_section.HasStation && z > 442 && x > 0 && x < 41)) continue;
                if (_section.Biome.kind == BiomeKind.Farmland && Mathf.Abs(x) > 30) continue;
                Vector3 foot = SurfaceAt(x,z);
                TreeBases.Add(foot);
                _props.Pine(foot - Vector3.up * .55f, _trees.Range(7, 17), _trees.Range(1.7f, 3.5f),
                    _trees.Range(0, 1) > .5f ? Surface.Pine : Surface.Fir);
            }
        }

        internal Vector3 SurfaceAt(float x, float z)
        {
            var row = _rows[Mathf.RoundToInt(z)];
            int index = 1;
            while (row[index].x < x) index++;
            Vector3 a = row[index - 1], b = row[index];
            return Vector3.Lerp(a, b, Mathf.InverseLerp(a.x, b.x, x));
        }

        void Landmarks(Transform parent, GameObject cemetery, GameObject station, Material[] palette, SeededRoute digRoute)
        {
            var grave = Point(-24, RouteLayout.Cemetery);
            var pump = Point(_layout.Spine(RouteLayout.Station) + 16, RouteLayout.Station);
            if (_section.HasCemetery)
            {
                Transform site = Site(parent, "Cemetery", cemetery, grave, 90);
                if (digRoute && cemetery)
                {
                    // A custom cemetery supplies an empty anchor in place of its first mound.
                    Transform marker = site.GetChild(0).Find("Grave_0");
                    if (marker) DigSite.Create(marker, Vector3.zero, digRoute, _section.Index, palette);
                    else Debug.LogWarning("Cemetery needs a Grave_0 anchor for digging.", site);
                }
                if (digRoute)
                    Interaction.GraveLetter.Place(parent, palette[(int)Surface.Light],
                        palette[(int)Surface.Roof]);
                else if (_storyStage>0)
                    StoryLandmarks(parent,grave,palette);
            }
            if (_section.HasStation)
            {
                Site(parent, "Station", station, pump, -90);
                Interaction.TraderTerminal.Build(parent, pump + new Vector3(5.3f,.35f,7.8f),
                    palette[(int)Surface.Roof]);
            }
            if (_section.HasCemetery && !cemetery)
            {
                if (digRoute)
                    digRoute.NetworkManager.GetComponent<Interaction.MeleeRange>().BuildCemetery(parent,digRoute,_section.Index);
                for (int i = 0; i < GravePit.Count; i++)
                {
                    Vector3 p = GravePit.Center(i);
                    if (!digRoute)
                        _props.Box(p, new Vector3(2.6f, .3f, 1.3f), Surface.Gravel);
                    _props.Box(p - Vector3.right * 1.2f + Vector3.up * .6f,
                        new Vector3(.3f, 1.5f, 1), Surface.Stone);
                }
                for (int s = -1; s <= 1; s += 2)
                {
                    Vector3 post = grave + new Vector3(7, 0, s * 3);
                    _props.Box(post + Vector3.up * 2, new Vector3(.85f, 4, .85f), Surface.Stone);
                    _props.Box(post + Vector3.up * 4, new Vector3(1.15f, .24f, 1.15f), Surface.Roof);
                    _props.Box(post + new Vector3(0, .85f, s * 6), new Vector3(.5f, 1.7f, 12), Surface.Stone);
                }
            }
            if (_section.HasStation && !station)
            {
                _props.Box(pump + Vector3.up * 4.55f, new Vector3(11, .6f, 16), Surface.Red);
                _props.Box(pump + Vector3.up * 4.2f, new Vector3(10.8f, .12f, 15.8f), Surface.Light);
                foreach (int s in new[] { -1, 1 })
                {
                    Vector3 p = pump + Vector3.forward * (4 * s);
                    _props.Box(p + Vector3.up * 2, new Vector3(.48f, 4.5f, .48f), Surface.Roof);
                    _props.Box(p + new Vector3(-1, .85f, 0), new Vector3(.8f, 1.7f, .85f), Surface.Red);
                    _props.Box(p + new Vector3(-1, 1.4f, 0), new Vector3(.84f, .46f, .87f), Surface.Light);
                }
            }
        }

        void StoryLandmarks(Transform parent,Vector3 grave,Material[] palette)
        {
            bool twin = (_storyStage & 2)!=0;
            int count = twin ? 2 : 1;
            Color tint = twin ? new Color(.18f,.68f,.86f) : new Color(1f,.46f,.13f);
            for (int i=0;i<count;i++)
            {
                float side = twin ? (i==0 ? -1 : 1) : 0;
                var source = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                source.name = twin ? "İki saatin yankısı" : "Kararmış saatin izi";
                source.transform.SetParent(parent,false);
                source.transform.localPosition = grave+new Vector3(-3.2f,.88f,side*2.1f);
                source.transform.localScale = Vector3.one*.22f;
                var collider = source.GetComponent<Collider>();
                if (collider) Object.Destroy(collider);
                var renderer = source.GetComponent<Renderer>();
                renderer.sharedMaterial = palette[(int)Surface.Light];
                var lamp = new GameObject("Çan ışığı");
                lamp.transform.SetParent(source.transform,false);
                var light = lamp.AddComponent<Light>();
                light.type = LightType.Point;
                light.color = tint;
                light.range = twin ? 6.5f : 5f;
                var signal = source.AddComponent<CemeterySignal>();
                signal.Bind(light,renderer,tint,twin ? .55f : .32f,twin ? 3.8f : 1.7f,i*Mathf.PI);
            }
        }

        void Farms()
        {
            for (int side = -1; side <= 1; side += 2)
            {
                for (int z = 40; z <= 440; z += 80)
                {
                    float x = side * 76;
                    for (int i = 0; i < 19; i++)
                    {
                        float lane = x + side * (i - 9) * 3;
                        for (int j = z - 30; j < z + 30; j += 5)
                        {
                            if (Mathf.Abs(lane - _layout.Lane(j, side)) < 13 || _layout.InYard(lane,j)) continue;
                            var a = SurfaceAt(lane, j) + Vector3.up * .5f;
                            var b = SurfaceAt(lane, j + 5) + Vector3.up * .5f;
                            _detail.Quad(a, b, b + Vector3.right * 1.9f, a + Vector3.right * 1.9f,
                                z % 160 == 40 ? Surface.Pine : Surface.Fir);
                        }
                    }
                }
                float offset = 43;
                int center = side < 0 ? 76 : 416;
                for (int z = center - 9; z <= center + 20; z++)
                    offset = Mathf.Max(offset, side * _layout.Lane(z, side) + 20);
                var p = SurfaceAt(side * offset, center);
                _props.Box(p + Vector3.up * 2, new Vector3(12, 6, 16), Surface.Red);
                _props.Box(p + Vector3.up * 5, new Vector3(13, .65f, 17), Surface.Roof);
                _props.Box(p + Vector3.up * 5.7f, new Vector3(8, .85f, 17), Surface.Roof);
                _props.Box(p + new Vector3(-side * 6, 1.8f, 0), new Vector3(.3f, 4, 5), Surface.Bark);
                for (int i = 0; i < 7; i++)
                    _props.Box(SurfaceAt(side * (offset - 9), p.z + i * 3) + Vector3.up * .55f,
                        new Vector3(2, 1.35f, 1.5f), Surface.Gold, i * 11);
            }
        }

        void Highlands()
        {
            for (int side = -1; side <= 1; side += 2)
            for (int z = 32; z < 510; z += 4)
            {
                if (_layout.Apron(z, side) > 0 || _layout.Apron(z + 4, side) > 0) continue;
                float a = _layout.Lane(z, side) + side * 5.6f;
                float b = _layout.Lane(z + 4, side) + side * 5.6f;
                var p = Point(a, z);
                var q = Point(b, z + 4);
                _props.Box(p + Vector3.up * .45f, new Vector3(.18f, 1, .18f), Surface.Stone);
                _props.Box((p + q) / 2 + Vector3.up * .73f, new Vector3(.16f, .32f, Vector3.Distance(p, q)),
                    Surface.Stone, Mathf.Atan2(b - a, 4) * Mathf.Rad2Deg);
            }
        }

        static Transform Site(Transform parent, string name, GameObject prefab, Vector3 position, float yaw)
        {
            var anchor = new GameObject(name).transform;
            anchor.SetParent(parent, false);
            anchor.localPosition = position;
            anchor.localRotation = Quaternion.Euler(0, yaw, 0);
            if (prefab) Object.Instantiate(prefab, anchor, false);
            return anchor;
        }
    }
}

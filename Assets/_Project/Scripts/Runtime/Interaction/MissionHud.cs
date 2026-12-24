using GraveRobbers.World;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using Step = GraveRobbers.World.SeededRoute.Step;

namespace GraveRobbers.Interaction
{
    // Text only. The route sketch appears while M is held.
    internal sealed class MissionHud : MonoBehaviour
    {
        static Font font;
        internal static Font GameFont => font ? font :
            font = Resources.Load<Font>("Radio/VT323") ?? Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        static readonly Color Gold = new(1,.77f,.39f);
        static readonly Color Paper = new(1,.96f,.85f);
        PickupSystem player;
        RectTransform root;
        Text title, action, secondary, marker, destination, here;
        MissionMap map;
        Step last = (Step)(-1);
        int lastHits = -1, lastDistance = -1;
        bool trackingSide, sideDone;
        float until, next;

        internal void Bind(PickupSystem owner)
        {
            player = owner;
            root = Rect(transform,"Görevler",Vector2.zero,Vector2.zero);
            root.anchorMin = Vector2.zero;
            root.anchorMax = Vector2.one;
            title = Label(root,"Başlık",30,Gold);
            action = Label(root,"Hedef",35,Paper);
            secondary = Label(root,"Yan görev",26,Paper);
            Corner(title,48);
            Corner(action,86);
            Corner(secondary,128);
            marker = Label(root,"Mezar işareti",30,Gold);
            marker.alignment = TextAnchor.MiddleCenter;
            var drawing = Rect(root,"Rota",new(260,480),new(198,-416));
            drawing.anchorMin = drawing.anchorMax = new(0,1);
            map = drawing.gameObject.AddComponent<MissionMap>();
            map.raycastTarget = false;
            destination = Label(drawing,"Varış",28,Gold);
            here = Label(drawing,"Konum",26,Paper);
            map.gameObject.SetActive(false);
        }

        static RectTransform Rect(Transform parent,string label,Vector2 size,Vector2 at)
        {
            var r = new GameObject(label,typeof(RectTransform)).GetComponent<RectTransform>();
            r.SetParent(parent,false);
            r.sizeDelta = size;
            r.anchoredPosition = at;
            return r;
        }

        static void Corner(Text text,float y)
        {
            var r = text.rectTransform;
            r.anchorMin = r.anchorMax = new(0,1);
            r.pivot = new(0,.5f);
            r.anchoredPosition = new(48,-y);
        }

        static Text Label(Transform parent,string name,int size,Color color)
        {
            var r = Rect(parent,name,new(740,46),Vector2.zero);
            var label = r.gameObject.AddComponent<Text>();
            label.font = GameFont;
            label.fontSize = size;
            label.color = color;
            label.alignment = TextAnchor.MiddleLeft;
            label.raycastTarget = false;
            label.horizontalOverflow = HorizontalWrapMode.Overflow;
            var outline = r.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(.055f,.035f,.02f,.93f);
            outline.effectDistance = new(1.5f,-1.5f);
            return label;
        }

        void LateUpdate()
        {
            var route = SeededRoute.Current;
            bool visible = player && !player.IsDead && !player.ChoosingDrop && route && route.IsSpawned &&
                route.Seed!=0 && !route.Finished;
            if (root.gameObject.activeSelf!=visible) root.gameObject.SetActive(visible);
            if (!visible) return;
            bool held = Keyboard.current?.mKey.isPressed == true;
            var pos = player.transform.position;
            bool side = route.Done(false);
            var step = route.Objective(side,pos,out var goal,out int hits);
            int distance = Mathf.RoundToInt(Vector3.Distance(pos,goal));
            bool changed = step!=last || side!=trackingSide || sideDone!=route.Done(true);
            if (changed || hits!=lastHits || (Time.unscaledTime>=next && distance!=lastDistance))
            {
                if (changed) until = Time.unscaledTime+7;
                last = step;
                lastHits = hits;
                lastDistance = distance;
                trackingSide = side;
                sideDone = route.Done(true);
                next = Time.unscaledTime+.25f;
                title.text = sideDone && side ? "GÖREVLER TAMAMLANDI" :
                    side ? "YAN GÖREV   /   GÜMÜŞ İZ" : "KAYIP SAAT     [M] Rota";
                string watch = side ? "Gümüş saati" : "Kararmış saati";
                action.text = step switch
                {
                    Step.Travel => $"İlk mezarlığa git   {distance} m",
                    Step.Dig => $"İşaretli mezarı kaz   {hits}/{DigSite.RequiredHits}",
                    Step.Coffin => "Tabutu aç",
                    Step.Chest => side ? "Demir sandığı aç" : "Ahşap sandığı aç",
                    Step.Opening => "Sandık açılıyor…",
                    Step.Collect => watch+" al",
                    _ => "İki saati de buldunuz."
                };
                secondary.text = side ? "Kayıp Saat tamamlandı" :
                    sideDone ? "Gümüş İz tamamlandı" : "İsteğe bağlı   /   Gümüş saati bul";
                if (step==Step.Travel && !side && route.transform.InverseTransformPoint(pos).z<0 && hits==0)
                    action.text = $"İlk mezarlığa kürekle git   {distance} m";
            }
            bool show = held || Time.unscaledTime<until || (step!=Step.Done && distance<36);
            title.enabled = action.enabled = secondary.enabled = show;
            bool draw = held && step!=Step.Done;
            if (map.gameObject.activeSelf!=draw) map.gameObject.SetActive(draw);
            if (draw)
            {
                map.Bind(route);
                MapLabel(destination,route.transform.InverseTransformPoint(goal),side ? "Gümüş İz" : "Kayıp Saat",18);
                MapLabel(here,route.transform.InverseTransformPoint(pos),"Sen",-16);
            }
            marker.enabled = false;
            if (step==Step.Done || distance>50 || distance<2 || held) return;
            var camera = Camera.main;
            if (!camera) return;
            var v = camera.WorldToViewportPoint(goal+Vector3.up*.85f);
            if (v.z<=0 || v.x<.04f || v.x>.96f || v.y<.05f || v.y>.94f) return;
            marker.rectTransform.anchoredPosition = new((v.x-.5f)*root.rect.width,(v.y-.5f)*root.rect.height);
            marker.text = "v";
            marker.enabled = true;
        }

        static void MapLabel(Text label,Vector3 p,string name,float offset)
        {
            label.rectTransform.pivot = new(0,.5f);
            label.rectTransform.anchoredPosition = MissionMap.Project(p.x,p.z)+new Vector2(-6,offset);
            label.text = "+ "+name;
        }
    }

    [RequireComponent(typeof(CanvasRenderer))]
    internal sealed class MissionMap : MaskableGraphic
    {
        RouteLayout first, second;

        internal void Bind(SeededRoute route)
        {
            var a = route.MapSection(0);
            var b = route.MapSection(1);
            if (a==first && b==second) return;
            first = a;
            second = b;
            SetVerticesDirty();
        }

        internal static Vector2 Project(float x,float z) =>
            new(Mathf.Clamp(x*1.5f,-125,125),Mathf.Clamp(z*.42f-208,-225,225));

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            if (first==null || second==null) return;
            for (int pass=0;pass<2;pass++)
            for (int section=0;section<2;section++)
            {
                var layout = section==0 ? first : second;
                for (int lane=-1;lane<=1;lane+=2)
                {
                    if (lane==1 && !layout.Section.Fork) continue;
                    Vector2 prev = Project(0,section*RouteLayout.End);
                    for (int z=10;z<=RouteLayout.End;z+=10)
                    {
                        Vector2 point = Project(layout.Lane(z,lane),section*RouteLayout.End+z);
                        var edge = Vector2.Perpendicular((point-prev).normalized)*(pass==0 ? 3 : 1.5f);
                        Color32 ink = pass==0 ? new Color32(22,16,12,220) : new Color32(250,224,170,255);
                        int k = mesh.currentVertCount;
                        mesh.AddVert(prev-edge,ink,Vector2.zero);
                        mesh.AddVert(prev+edge,ink,Vector2.zero);
                        mesh.AddVert(point+edge,ink,Vector2.zero);
                        mesh.AddVert(point-edge,ink,Vector2.zero);
                        mesh.AddTriangle(k,k+1,k+2);
                        mesh.AddTriangle(k,k+2,k+3);
                        prev = point;
                    }
                }
            }
        }
    }
}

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
        MissionRadio radio;
        Text stationNotice;
        GameObject letterPanel;
        Text letterTitle, letterBody;
        Step last = (Step)(-1);
        int lastHits = -1, lastDistance = -1;
        bool trackingSide, sideDone;
        bool returning;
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
            radio = gameObject.AddComponent<MissionRadio>();
            radio.Bind(root);
            stationNotice = Label(root,"İstasyon kaydı",28,Gold);
            stationNotice.alignment = TextAnchor.MiddleCenter;
            stationNotice.rectTransform.anchorMin = stationNotice.rectTransform.anchorMax = new Vector2(.5f,1);
            stationNotice.rectTransform.anchoredPosition = new Vector2(0,-52);
            BuildLetterPanel();
        }

        void BuildLetterPanel()
        {
            var panel = Rect(root,"Bulunan not",new(760,286),new(0,190));
            letterPanel = panel.gameObject;
            var shade = letterPanel.AddComponent<Image>();
            shade.color = new Color(.075f,.058f,.043f,.96f);
            shade.raycastTarget = false;
            var edge = letterPanel.AddComponent<Outline>();
            edge.effectColor = new Color(.54f,.36f,.17f,.95f);
            edge.effectDistance = new Vector2(2,-2);
            letterTitle = Label(panel,"Not başlığı",30,Gold);
            letterTitle.rectTransform.anchorMin = new Vector2(0,1);
            letterTitle.rectTransform.anchorMax = new Vector2(1,1);
            letterTitle.rectTransform.pivot = new Vector2(0,1);
            letterTitle.rectTransform.anchoredPosition = new Vector2(28,-20);
            letterTitle.rectTransform.sizeDelta = new Vector2(-56,44);
            letterBody = Label(panel,"Not metni",24,Paper);
            letterBody.alignment = TextAnchor.UpperLeft;
            letterBody.horizontalOverflow = HorizontalWrapMode.Wrap;
            letterBody.verticalOverflow = VerticalWrapMode.Overflow;
            letterBody.rectTransform.anchorMin = new Vector2(0,1);
            letterBody.rectTransform.anchorMax = new Vector2(1,1);
            letterBody.rectTransform.pivot = new Vector2(0,1);
            letterBody.rectTransform.anchoredPosition = new Vector2(28,-78);
            letterBody.rectTransform.sizeDelta = new Vector2(-56,-92);
            letterPanel.SetActive(false);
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
                route.Seed!=0 && !route.Failed;
            if (root.gameObject.activeSelf!=visible) root.gameObject.SetActive(visible);
            if (!visible) return;
            stationNotice.enabled = !route.Finished && Time.unscaledTime < route.StationNoticeUntil;
            if (stationNotice.enabled) stationNotice.text = route.StationNotice;
            if (route.Finished)
            {
                title.text = route.EndingTitle;
                action.text = route.EndingText;
                secondary.text = route.EndingDetails;
                title.enabled = action.enabled = secondary.enabled = true;
                marker.enabled = false;
                map.gameObject.SetActive(false);
                letterPanel.SetActive(false);
                return;
            }
            bool held = Keyboard.current?.mKey.isPressed == true;
            var pos = player.transform.position;
            UpdateLetterView();
            bool side = route.Done(false);
            var step = route.Objective(side,pos,out var goal,out int hits);
            int distance = Mathf.RoundToInt(Vector3.Distance(pos,goal));
            var localPlayer = route.transform.InverseTransformPoint(pos);
            var localGoal = route.transform.InverseTransformPoint(goal);
            bool backtrack = (step == Step.Travel || step == Step.Collect) && localPlayer.z > localGoal.z + 36f;
            bool changed = step!=last || side!=trackingSide || sideDone!=route.Done(true);
            if (changed || backtrack!=returning || hits!=lastHits || (Time.unscaledTime>=next && distance!=lastDistance))
            {
                if (changed || backtrack!=returning) until = Time.unscaledTime+7;
                returning = backtrack;
                if (changed || hits!=lastHits)
                    radio.Observe(side,route.Done(true),step,hits,route.FirstGraveSection==1 && route.GraveHits(2)==0);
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
                if (backtrack)
                    action.text = (step == Step.Collect ? "Saate" : "İlk mezarlığa") + $" geri dön   {distance} m   [M]";
                else if (step==Step.Travel && !side && localPlayer.z<0 && hits==0)
                    action.text = $"İlk mezarlığa kürekle git   {distance} m";
            }
            bool atEnd = route.AtStation(out bool final) && final && player.SeatedIndex >= 0;
            bool show = held || atEnd || Time.unscaledTime<until || (step!=Step.Done && distance<36);
            if (side && atEnd && !held)
                secondary.text = "İki saati kasaya koyun veya araca 6 m yakınken elinizde tutun.";
            else if (side)
                secondary.text = "Kayıp Saat tamamlandı";
            title.enabled = action.enabled = secondary.enabled = show;
            bool draw = held && step!=Step.Done;
            if (map.gameObject.activeSelf!=draw) map.gameObject.SetActive(draw);
            if (draw)
            {
                float start = map.Bind(route,pos,goal);
                localPlayer.z -= start;
                localGoal.z -= start;
                string targetName = side ? "Gümüş İz" : "Kayıp Saat";
                if (localGoal.z < 0 || localGoal.z > 2*RouteLayout.End)
                {
                    bool behind = localGoal.z < 0;
                    localGoal.x = 0;
                    targetName = (behind ? "v  Geri   " : "^  İleri   ") + targetName;
                }
                MapLabel(destination,localGoal,targetName,18);
                MapLabel(here,localPlayer,"Sen",-16);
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

        void UpdateLetterView()
        {
            if (Keyboard.current?.mKey.isPressed == true || !Camera.main)
            {
                letterPanel.SetActive(false);
                return;
            }
            Ray ray = Camera.main.ViewportPointToRay(new Vector3(.5f,.5f));
            bool found = Physics.Raycast(ray,out var hit,3.5f,~0,QueryTriggerInteraction.Ignore);
            var letter = found ? hit.collider.GetComponent<GraveLetter>() : null;
            found = letter;
            letterPanel.SetActive(found);
            if (!found) return;
            letterTitle.text = letter.Title;
            letterBody.text = letter.Body;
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

        internal float Bind(SeededRoute route,Vector3 player,Vector3 goal)
        {
            int current = route.SectionAt(player);
            int origin = route.FirstGraveSection - 1;
            int offset = Mathf.Max(0,current-origin-(route.SectionAt(goal)<current ? 1 : 0));
            if (origin+offset+1 >= route.Loop*RouteSection.PerLoop) offset--;
            var a = route.MapSection(offset);
            var b = route.MapSection(offset+1);
            if (a!=first || b!=second)
            {
                first = a;
                second = b;
                SetVerticesDirty();
            }
            return offset*RouteLayout.End;
        }

        internal static Vector2 Project(float x,float z) =>
            new(Mathf.Clamp(x*1.5f,-125,125),Mathf.Clamp(z*.38f-205,-205,205));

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

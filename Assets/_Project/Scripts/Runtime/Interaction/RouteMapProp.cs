using GraveRobbers.World;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.UI;

namespace GraveRobbers.Interaction
{
    /// <summary>Physical route map carried in both hands and inspected in world space.</summary>
    public sealed class RouteMapProp : MonoBehaviour
    {
        LootItem item;
        MissionMap drawing;
        Text heading, destination, here;
        RectTransform playerPin, goalPin;
        readonly RectTransform[] landmarks = new RectTransform[6];
        readonly RouteLayout[] printed = new RouteLayout[2];
        PickupSystem inspector;
        bool inspecting;
        float nextUpdate;

        internal bool Inspecting => inspecting;

        void Awake()
        {
            item = GetComponent<LootItem>();
            BuildPrintedMap();
        }

        void BuildPrintedMap()
        {
            var root = new GameObject("Printed route", typeof(RectTransform), typeof(Canvas));
            root.transform.SetParent(transform, false);
            root.transform.localPosition = new Vector3(0, 0, .025f);
            root.transform.localRotation = Quaternion.Euler(0, 180, 0);
            var canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.sortingOrder = 2;
            var canvasRect = (RectTransform)root.transform;
            canvasRect.sizeDelta = new Vector2(260, 480);
            root.transform.localScale = Vector3.one * .00147f;

            var paper = Rect(root.transform, "Map paper", new(324, 486), Vector2.zero);
            paper.gameObject.AddComponent<Image>().color = new Color(.77f, .68f, .48f);
            var frame = paper.gameObject.AddComponent<Outline>();
            frame.effectColor = new Color(.18f, .12f, .075f);
            frame.effectDistance = new Vector2(2, -2);

            Color ink = new(.28f,.19f,.11f,.16f);
            for (int i=-4;i<=4;i++)
                Mark(root.transform, "Meridian", new(1,380), new(i*32,0), ink);
            for (int i=-6;i<=6;i++)
                Mark(root.transform, "Parallel", new(288,1), new(0,i*31), ink);
            var routeRect = Rect(root.transform, "Route ink", new(260, 480), Vector2.zero);
            drawing = routeRect.gameObject.AddComponent<MissionMap>();
            drawing.raycastTarget = false;
            for (int i=0;i<landmarks.Length;i++)
            {
                bool grave = i%3==0, roadside = i%3==2;
                Color tint = roadside ? new Color(.32f,.13f,.24f) :
                    grave ? new Color(.27f,.16f,.11f) : new Color(.12f,.21f,.32f);
                var pin = landmarks[i] = Mark(root.transform,roadside ? "Roadside" : grave ? "Graveyard" : "Station",
                    new(9,9),Vector2.zero,tint);
                var label = Label(root.transform,"Landmark",grave ? "MEZARLIK" : "İSTASYON",17,tint);
                label.rectTransform.SetParent(pin,false);
                label.rectTransform.sizeDelta = new(88,24);
                label.rectTransform.anchoredPosition = new(grave ? -56 : 56,0);
                pin.gameObject.SetActive(false);
            }
            heading = Label(root.transform, "Route title", "YOL DEFTERİ", 23, new Color(.19f,.12f,.07f));
            heading.rectTransform.anchoredPosition = new Vector2(0, 216);
            Color red = new(.56f,.12f,.06f), teal = new(.03f,.24f,.23f);
            goalPin = Mark(root.transform,"Goal",new(20,20),Vector2.zero,red);
            goalPin.localRotation = Quaternion.Euler(0,0,45);
            Mark(goalPin,"Inset",new(13,13),Vector2.zero,new Color(.95f,.84f,.62f));
            playerPin = Mark(root.transform,"Position",new(10,10),Vector2.zero,teal);
            goalPin.gameObject.SetActive(false);
            playerPin.gameObject.SetActive(false);
            Mark(root.transform,"Position key",new(10,10),new(-141,-215),teal);
            Mark(root.transform,"Goal key",new(12,12),new(-67,-215),red).localRotation = Quaternion.Euler(0,0,45);
            destination = Label(root.transform, "Destination", "", 18, red);
            destination.rectTransform.anchoredPosition = new(50,-215);
            destination.rectTransform.sizeDelta = new(202,32);
            here = Label(root.transform, "Player marker", "SEN", 18, teal);
            here.rectTransform.anchoredPosition = new(-113,-215);
        }

        internal void ToggleInspection(PickupSystem player)
        {
            if (!item || !item.IsHeld.Value || item.HeldByClientId.Value != player.OwnerClientId ||
                !player.IsOwner) return;
            inspecting = !inspecting;
            inspector = inspecting ? player : null;
            player.SetMapInspection(inspecting);
        }

        internal void Carry(Transform player, Transform leftHand, Transform rightHand,
            CharacterController body, float shoulders)
        {
            if (!item || !item.CarryBox) return;
            item.SetCarrier(body);
            Vector3 forward = Vector3.ProjectOnPlane(player.forward, Vector3.up).normalized;
            Vector3 center = player.position + Vector3.up * (shoulders - player.position.y - .24f) + forward * .56f;
            Quaternion rotation = Quaternion.LookRotation(-forward, Vector3.up) * Quaternion.Euler(-32,0,0);
            if (inspecting && inspector && inspector.MapView)
            {
                Transform view = inspector.MapView;
                float distance = .68f;
                if (view.TryGetComponent(out Camera cam))
                    distance = Mathf.Max(.5f, .43f / Mathf.Tan(cam.fieldOfView * Mathf.Deg2Rad * .5f));
                center = view.position + view.forward * distance;
                rotation = Quaternion.LookRotation(-view.forward, view.up);
            }
            Vector3 pivot = center - rotation * Vector3.Scale(item.CarryBox.center, item.transform.lossyScale);
            item.PlaceAt(pivot, rotation);
            if (rightHand)
            {
                Vector3 contact = item.transform.TransformPoint(item.rightPalm);
                WeaponGrip.FixedWrist(rightHand, contact, forward, Vector3.up, player.right);
            }
            if (leftHand)
            {
                Vector3 contact = item.transform.TransformPoint(item.leftPalm);
                WeaponGrip.FixedWrist(leftHand, contact, forward, -player.right, Vector3.up);
            }
        }

        void LateUpdate()
        {
            if (!item || !item.IsSpawned) return;
            if (inspecting && (!item.IsHeld.Value || inspector == null ||
                item.HeldByClientId.Value != inspector.OwnerClientId))
                StopInspecting();
            if (Time.unscaledTime < nextUpdate) return;
            nextUpdate = Time.unscaledTime + .12f;

            var route = SeededRoute.Current;
            if (!route || !route.IsSpawned || route.Seed == 0) return;
            Vector3 position = transform.position;
            if (item.IsHeld.Value && FindPlayer(item.HeldByClientId.Value, out Transform carrier))
                position = carrier.position;
            else if (NetworkManager.Singleton && NetworkManager.Singleton.LocalClient.PlayerObject)
                position = NetworkManager.Singleton.LocalClient.PlayerObject.transform.position;

            bool side = route.Done(false);
            route.Objective(side, position, out Vector3 goal, out _);
            float start = drawing.Bind(route, position, goal);
            for (int i=0;i<2;i++) UpdateLandmarks(i,drawing.Section(i));
            Vector3 localPlayer = route.transform.InverseTransformPoint(position);
            Vector3 localGoal = route.transform.InverseTransformPoint(goal);
            localPlayer.z -= start;
            localGoal.z -= start;
            bool behind = localGoal.z < 0;
            bool ahead = localGoal.z > 2 * RouteLayout.End;
            if (behind || ahead) localGoal.x = 0;
            playerPin.gameObject.SetActive(true);
            playerPin.anchoredPosition = MissionMap.Project(localPlayer.x,localPlayer.z);
            goalPin.anchoredPosition = MissionMap.Project(localGoal.x,localGoal.z);
            bool done = side && route.Done(true);
            goalPin.gameObject.SetActive(!done);
            int meters = Mathf.RoundToInt(Vector3.ProjectOnPlane(position-goal,Vector3.up).magnitude);
            string target = behind ? "GERİ" : ahead ? "İLERİ" : side ? "GÜMÜŞ İZ" : "KAYIP SAAT";
            destination.text = done ? "TAMAMLANDI" : $"{target}  {meters} m";
            heading.text = $"YOL DEFTERİ  /  DÖNGÜ {route.Loop}";
        }

        void UpdateLandmarks(int index, RouteLayout layout)
        {
            if (printed[index]==layout) return;
            printed[index] = layout;
            var grave = landmarks[index*3];
            var station = landmarks[index*3+1];
            var roadside = landmarks[index*3+2];
            roadside.gameObject.SetActive(layout!=null && layout.Section.Fork);
            grave.gameObject.SetActive(layout!=null && layout.Section.HasCemetery);
            station.gameObject.SetActive(layout!=null && layout.Section.HasStation);
            if (layout==null) return;
            float start = index*RouteLayout.End;
            if (layout.Section.Fork)
            {
                roadside.anchoredPosition = MissionMap.Project(layout.SiteX,start+RouteLayout.SiteZ);
                var label = roadside.GetComponentInChildren<Text>(true);
                label.text = layout.Workshop ? "ATÖLYE" : "KULÜBE";
                float dx = Mathf.Clamp(roadside.anchoredPosition.x,-112,112)-roadside.anchoredPosition.x;
                label.rectTransform.anchoredPosition = new(dx,17);
            }
            grave.anchoredPosition = MissionMap.Project(-24,start+RouteLayout.Cemetery);
            station.anchoredPosition = MissionMap.Project(layout.Spine(RouteLayout.Station)+16,
                start+RouteLayout.Station);
        }

        static bool FindPlayer(ulong id, out Transform player)
        {
            player = null;
            var manager = NetworkManager.Singleton;
            if (!manager || manager.SpawnManager == null) return false;
            foreach (var networkObject in manager.SpawnManager.SpawnedObjectsList)
                if (networkObject.IsPlayerObject && networkObject.OwnerClientId == id &&
                    networkObject.TryGetComponent(out PickupSystem pickup))
                {
                    player = pickup.transform;
                    return true;
                }
            return false;
        }

        static RectTransform Mark(Transform parent,string name,Vector2 size,Vector2 position,Color color)
        {
            var rect = Rect(parent,name,size,position);
            var image = rect.gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return rect;
        }

        static Text Label(Transform parent, string name, string value, int size, Color color)
        {
            var rect = Rect(parent, name, new(250, 36), Vector2.zero);
            var text = rect.gameObject.AddComponent<Text>();
            text.font = MissionHud.GameFont;
            text.fontSize = size;
            text.color = color;
            text.alignment = TextAnchor.MiddleCenter;
            text.raycastTarget = false;
            text.text = value;
            return text;
        }

        static RectTransform Rect(Transform parent, string name, Vector2 size, Vector2 position)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = new Vector2(.5f, .5f);
            rect.pivot = new Vector2(.5f, .5f);
            rect.sizeDelta = size;
            rect.anchoredPosition = position;
            return rect;
        }

        void StopInspecting()
        {
            inspecting = false;
            if (inspector) inspector.SetMapInspection(false);
            inspector = null;
        }

        void OnDisable() => StopInspecting();
    }
}

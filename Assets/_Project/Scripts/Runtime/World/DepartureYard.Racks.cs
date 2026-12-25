using GraveRobbers.Interaction;
using UnityEngine;
using static GraveRobbers.World.Surface;

namespace GraveRobbers.World
{
    internal sealed partial class DepartureYard
    {
        const float CounterHeight = .86f;
        const float ShelfHeight = 1.32f;
        const float CounterZ = -14.92f;
        // Both rows must be reachable without the automatic pickup step hitting the cabinet.
        const float ShelfZ = -15.29f;
        static float Bay(int index) => -2.5f + index * 5;

        void Rack(int index)
        {
            float x = Bay(index);
            Block(x,.37f,-15.4f,4.18f,.74f,1.3f,Bark);
            Trim(x,.41f,-14.74f,4.04f,.58f,.06f,Roof);
            for (int i = -1; i <= 1; i++)
            {
                float dx = x+i*1.32f;
                Trim(dx,.42f,-14.69f,1.25f,.49f,.08f,Fir);
                Trim(dx,.54f,-14.62f,.36f,.055f,.09f,Stone);
            }
            // Stepped shelves keep even the small rings visible from standing height.
            Block(x,CounterHeight-.06f,-15.38f,4.4f,.12f,1.36f,Stone);
            Block(x,ShelfHeight-.05f,-15.57f,4.4f,.1f,.94f,Stone);
            Block(x,1.16f,-16.08f,4.4f,.84f,.09f,Bark);
            Trim(x,.8f,-14.69f,4.4f,.065f,.03f,Gold);
            Trim(x,1.27f,-15.09f,4.4f,.055f,.04f,Red);
            for (int side = -1; side <= 1; side += 2)
                Block(x+side*2.15f,1.12f,-15.57f,.1f,.58f,.94f,Roof);
            Trim(x,3.26f,-14.78f,3.45f,.16f,.49f,Roof);
            Trim(x,3.16f,-14.78f,3.27f,.07f,.34f,Surface.Light);
        }

        static void RackLights(Transform parent)
        {
            for (int i = 0; i < 4; i++)
            {
                var lamp = new GameObject("Counter light").AddComponent<UnityEngine.Light>();
                lamp.transform.SetParent(parent,false);
                lamp.transform.localPosition = new(Bay(i),2.94f,-39.55f);
                lamp.type = LightType.Point;
                lamp.color = new Color(1f,.86f,.7f);
                lamp.range = 4.1f;
                lamp.intensity = 6;
                lamp.shadows = LightShadows.None;
            }
        }

        // Called once by the server at startup, never when streaming a chunk back in.
        internal static void StockEquipment(Transform route)
        {
            foreach (var obj in route.gameObject.scene.GetRootGameObjects())
            {
                if (!obj.TryGetComponent(out LootItem item) || item.IsHeld.Value) continue;
                switch (obj.name)
                {
                    case "Weapon_M107": Place(route,item,0,-1,true); break;
                    case "Weapon_RPG7": Place(route,item,0,1,true); break;
                    case "Weapon_M249": Place(route,item,0,-1,false); break;
                    case "Weapon_Bennelli_M4": Place(route,item,0,1,false); break;
                    case "Weapon_AK74": Place(route,item,1,-1,true); break;
                    case "Weapon_M4_8": Place(route,item,1,1,true); break;
                    case "Weapon_Uzi": Place(route,item,1,-1.45f,false); break;
                    case "Weapon_M1911": Place(route,item,1,-.45f,false); break;
                    case "Weapon_RGD-5": Place(route,item,1,.58f,false,false); break;
                    case "Weapon_Smoke": Place(route,item,1,1.46f,false,false); break;
                    case "Tool_Shovel": Place(route,item,2,-.62f,false,false,90); break;
                    case "FuelCan": Place(route,item,2,1.83f,false,false); break;
                }
            }
        }

        internal static void StockBandage(Transform route, LootItem item, int slot) =>
            Place(route,item,2,.32f+slot*.24f,false,false);

        internal static void StockAntiseptic(Transform route,LootItem item,int slot) =>
            Place(route,item,2,1.38f+slot*.27f,false,false);

        internal static void StockSuture(Transform route,LootItem item) =>
            Place(route,item,2,1.90f,false,false);

        internal static void StockInjector(Transform route,LootItem item) =>
            Place(route,item,2,1.95f,true,false);

        internal static void StockPainkiller(Transform route,LootItem item) =>
            Place(route,item,2,1.28f,true,false);

        internal static void StockMelee(Transform route, LootItem item, float offset)
        {
            item.StationSlot = "melee/" + item.name;
            var box = item.CarryBox;
            var rotation = route.rotation * Quaternion.Euler(0,0,-90);
            var center = route.TransformPoint(Bay(2)+offset,ShelfHeight+box.size.x*.5f+.006f,ShelfZ-25);
            item.PlaceAt(center-rotation*box.center,rotation);
        }

        internal static void StockSample(Transform route, LootItem item, int slot)
        {
            // Reserve the right end of the upper shelf for the route map.
            if (slot < 8) Place(route,item,3,slot>=4 ? -1.62f+(slot-4)*.89f :
                (slot-1.5f)*.98f,slot>=4,false);
            item.StationSlot = "sample/" + slot;
        }

        internal static void StockMap(Transform route, LootItem item)
        {
            Place(route,item,3,1.72f,true,false);
            item.StationSlot = "route/map";
        }

        static void Place(Transform route, LootItem item, int bay, float offset, bool upper,
            bool layOnSide = true, float yaw = 0)
        {
            var box = item.GetComponent<BoxCollider>();
            if (!box) return;
            var turn = layOnSide ? Quaternion.Euler(0,90,90) : Quaternion.Euler(0,yaw,0);
            item.StationSlot = $"rack/{bay}/{upper}/{Mathf.RoundToInt(offset*1000)}";
            var rotation = route.rotation * turn;
            var scale = item.transform.lossyScale;
            var half = Vector3.Scale(box.size,scale)*.5f;
            float height = Mathf.Abs(layOnSide ? half.x : half.y);
            var surface = new Vector3(Bay(bay)+offset,upper ? ShelfHeight : CounterHeight,
                (upper ? ShelfZ : CounterZ)-25);
            var center = route.TransformPoint(surface) + Vector3.up*(height+.008f);
            item.PlaceAt(center - rotation*Vector3.Scale(box.center,scale),rotation);
        }
    }
}

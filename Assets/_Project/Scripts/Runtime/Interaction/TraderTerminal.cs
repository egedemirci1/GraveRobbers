using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

namespace GraveRobbers.Interaction
{
    internal sealed class TraderTerminal : MonoBehaviour
    {
        static readonly HashSet<TraderTerminal> Active = new();
        int stockCount;

        void OnEnable() => Active.Add(this);

        void OnDisable() => Active.Remove(this);

        internal static bool CanReachAny(PickupSystem player)
        {
            foreach (var terminal in Active)
                if (terminal && terminal.CanReach(player)) return true;
            return false;
        }

        internal static TraderTerminal ReachableFrom(PickupSystem player)
        {
            foreach (var terminal in Active)
                if (terminal && terminal.CanReach(player)) return terminal;
            return null;
        }

        internal LootItem SpawnStock(byte stock, NetworkManager manager)
        {
            if (!manager || !manager.IsServer) return null;
            GameObject prefab = null;
            foreach (var entry in manager.NetworkConfig.Prefabs.Prefabs)
            {
                if (!entry.Prefab || !entry.Prefab.TryGetComponent(out LootItem item)) continue;
                if ((stock == 1 && item.fuelCan) ||
                    (stock == 3 && entry.Prefab.TryGetComponent<BandageRoll>(out _)) ||
                    (stock == 6 && entry.Prefab.TryGetComponent<AntisepticBottle>(out _)) ||
                    (stock == 7 && entry.Prefab.TryGetComponent<SutureKit>(out _)) ||
                    (stock == 8 && entry.Prefab.TryGetComponent<Injector>(out _)) ||
                    (stock == 9 && entry.Prefab.TryGetComponent<Painkiller>(out _)))
                {
                    prefab = entry.Prefab;
                    break;
                }
            }
            if (!prefab) return null;
            var bounds = GetComponent<Collider>().bounds;
            float side = (stockCount++ % 3 - 1) * .43f;
            Vector3 position = bounds.center + transform.forward * .85f + transform.right * side;
            var instance = Instantiate(prefab, position, transform.rotation);
            if (!instance.TryGetComponent(out NetworkObject networkObject) ||
                !instance.TryGetComponent(out LootItem loot))
            {
                Destroy(instance);
                return null;
            }
            networkObject.Spawn(true);
            return loot;
        }

        internal static void Build(Transform parent, Vector3 position, Material ledgerMaterial)
        {
            var terminal = new GameObject("İstasyon · satış defteri");
            terminal.transform.SetParent(parent, false);
            terminal.transform.localPosition = position;
            terminal.AddComponent<TraderTerminal>();
            var collider = terminal.AddComponent<BoxCollider>();
            collider.size = new Vector3(1.8f, 1.55f, 1.45f);
            collider.center = new Vector3(0, .68f, 0);

            var ledger = GameObject.CreatePrimitive(PrimitiveType.Cube);
            ledger.name = "Satış defteri";
            ledger.transform.SetParent(terminal.transform, false);
            ledger.transform.localPosition = new Vector3(0, .93f, -.12f);
            ledger.transform.localRotation = Quaternion.Euler(-8, 0, 0);
            ledger.transform.localScale = new Vector3(.44f, .12f, .32f);
            if (ledger.TryGetComponent(out Renderer renderer)) renderer.sharedMaterial = ledgerMaterial;
            if (ledger.TryGetComponent(out Collider bookCollider)) Object.Destroy(bookCollider);
        }

        internal bool CanReach(PickupSystem player)
        {
            if (!player || player.SeatedIndex >= 0) return false;
            var collider = GetComponent<Collider>();
            Vector3 point = collider ? collider.bounds.center : transform.position;
            Vector3 delta = point - (player.transform.position + Vector3.up * 1.15f);
            if (delta.magnitude > 2.7f || Vector3.Dot(player.transform.forward, delta) < -.1f) return false;
            foreach (var hit in Physics.RaycastAll(player.transform.position + Vector3.up * 1.15f,
                delta, delta.magnitude, ~0, QueryTriggerInteraction.Ignore))
                if (!hit.transform.IsChildOf(player.transform) && !hit.transform.IsChildOf(transform)) return false;
            return true;
        }
    }
}

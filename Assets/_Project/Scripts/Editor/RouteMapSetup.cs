#if UNITY_EDITOR
using GraveRobbers.Interaction;
using UnityEditor;
using UnityEngine;
using Unity.Netcode;
using Unity.Netcode.Components;

public static class RouteMapSetup
{
    const string PrefabPath = "Assets/_Project/Prefabs/Loot/RouteMap.prefab";
    const string PrefabListPath = "Assets/_Project/Settings/Networking/GraveRobbersNetworkPrefabs.asset";

    [MenuItem("GraveRobbers/Setup Physical Route Map")]
    public static void Build()
    {
        var root = new GameObject("RouteMap");
        int lootLayer = LayerMask.NameToLayer("Loot");
        if (lootLayer >= 0) root.layer = lootLayer;

        var board = GameObject.CreatePrimitive(PrimitiveType.Cube);
        board.name = "Folded map board";
        board.transform.SetParent(root.transform, false);
        board.transform.localScale = new Vector3(.48f, .72f, .045f);
        Object.DestroyImmediate(board.GetComponent<Collider>());
        var paper = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/RouteSurface.mat");
        if (paper) board.GetComponent<Renderer>().sharedMaterial = paper;

        var collider = root.AddComponent<BoxCollider>();
        collider.size = new Vector3(.48f, .72f, .045f);
        var body = root.AddComponent<Rigidbody>();
        body.mass = .45f;
        body.interpolation = RigidbodyInterpolation.Interpolate;
        body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        root.AddComponent<NetworkObject>();
        root.AddComponent<NetworkTransform>();
        root.AddComponent<NetworkRigidbody>();
        var loot = root.AddComponent<LootItem>();
        loot.leftPalm = new Vector3(.18f, -.22f, 0);
        loot.rightPalm = new Vector3(-.18f, -.22f, 0);
        root.AddComponent<RouteMapProp>();

        var prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
        Object.DestroyImmediate(root);
        if (!prefab) { Debug.LogError("Route map prefab could not be saved."); return; }

        var list = AssetDatabase.LoadAssetAtPath<NetworkPrefabsList>(PrefabListPath);
        if (list)
        {
            bool found = false;
            foreach (var entry in list.PrefabList)
                if (entry.Prefab == prefab) { found = true; break; }
            if (!found) list.Add(new NetworkPrefab { Prefab = prefab });
            EditorUtility.SetDirty(list);
        }
        AssetDatabase.SaveAssets();
        Debug.Log("Physical route map prefab created and registered.");
    }
}
#endif

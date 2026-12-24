#if UNITY_EDITOR
using GraveRobbers.Interaction;
using UnityEditor;
using UnityEngine;
using Unity.Netcode;
using Unity.Netcode.Components;

public static class SutureKitSetup
{
    const string PrefabPath = "Assets/_Project/Prefabs/Loot/SutureKit.prefab";
    const string ListPath = "Assets/_Project/Settings/Networking/GraveRobbersNetworkPrefabs.asset";

    [MenuItem("GraveRobbers/Setup Suture Kit")]
    public static void Build()
    {
        var root = new GameObject("SutureKit");
        root.layer = LayerMask.NameToLayer("Loot");
        var body = root.AddComponent<Rigidbody>();
        body.mass = .16f;
        body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        body.interpolation = RigidbodyInterpolation.Interpolate;
        var collider = root.AddComponent<BoxCollider>();
        collider.center = new Vector3(0,.08f,0);
        collider.size = new Vector3(.22f,.17f,.17f);
        root.AddComponent<NetworkObject>();
        root.AddComponent<NetworkTransform>();
        root.AddComponent<NetworkRigidbody>();
        var loot = root.AddComponent<LootItem>();
        loot.leftPalm = new Vector3(-.08f,.08f,0);
        loot.rightPalm = new Vector3(.08f,.08f,0);
        root.AddComponent<SutureKit>();
        var prefab = PrefabUtility.SaveAsPrefabAsset(root,PrefabPath);
        Object.DestroyImmediate(root);
        var list = AssetDatabase.LoadAssetAtPath<NetworkPrefabsList>(ListPath);
        if (!list) { Debug.LogError("Network prefab list missing."); return; }
        foreach (var entry in list.PrefabList) if (entry.Prefab == prefab) { AssetDatabase.SaveAssets(); return; }
        list.Add(new NetworkPrefab { Prefab = prefab });
        EditorUtility.SetDirty(list);
        AssetDatabase.SaveAssets();
        Debug.Log("Suture kit prefab created and registered.");
    }
}
#endif

#if UNITY_EDITOR
using GraveRobbers.Interaction;
using UnityEditor;
using UnityEngine;
using Unity.Netcode;
using Unity.Netcode.Components;

public static class PainkillerSetup
{
    const string PrefabPath = "Assets/_Project/Prefabs/Loot/Painkiller.prefab";
    const string ListPath = "Assets/_Project/Settings/Networking/GraveRobbersNetworkPrefabs.asset";

    [MenuItem("GraveRobbers/Setup Painkiller")]
    public static void Build()
    {
        var root = new GameObject("Painkiller");
        root.layer = LayerMask.NameToLayer("Loot");
        var body = root.AddComponent<Rigidbody>();
        body.mass = .14f;
        body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        body.interpolation = RigidbodyInterpolation.Interpolate;
        var collider = root.AddComponent<BoxCollider>();
        collider.center = new Vector3(0,.055f,0);
        collider.size = new Vector3(.21f,.12f,.16f);
        root.AddComponent<NetworkObject>();
        root.AddComponent<NetworkTransform>();
        root.AddComponent<NetworkRigidbody>();
        var loot = root.AddComponent<LootItem>();
        loot.leftPalm = new Vector3(-.08f,.06f,0);
        loot.rightPalm = new Vector3(.08f,.06f,0);
        root.AddComponent<Painkiller>();
        var prefab = PrefabUtility.SaveAsPrefabAsset(root,PrefabPath);
        Object.DestroyImmediate(root);
        var list = AssetDatabase.LoadAssetAtPath<NetworkPrefabsList>(ListPath);
        if (!list) { Debug.LogError("Network prefab list missing."); return; }
        foreach (var entry in list.PrefabList) if (entry.Prefab == prefab) { AssetDatabase.SaveAssets(); return; }
        list.Add(new NetworkPrefab { Prefab = prefab });
        EditorUtility.SetDirty(list);
        AssetDatabase.SaveAssets();
        Debug.Log("Painkiller prefab created and registered.");
    }
}
#endif

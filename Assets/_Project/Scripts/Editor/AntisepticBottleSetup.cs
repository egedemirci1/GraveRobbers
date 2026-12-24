#if UNITY_EDITOR
using GraveRobbers.Interaction;
using UnityEditor;
using UnityEngine;
using Unity.Netcode;
using Unity.Netcode.Components;

public static class AntisepticBottleSetup
{
    const string PrefabPath = "Assets/_Project/Prefabs/Loot/Antiseptic.prefab";
    const string ListPath = "Assets/_Project/Settings/Networking/GraveRobbersNetworkPrefabs.asset";

    [MenuItem("GraveRobbers/Setup Antiseptic Bottle")]
    public static void Build()
    {
        var root = new GameObject("Antiseptic");
        root.layer = LayerMask.NameToLayer("Loot");
        var body = root.AddComponent<Rigidbody>();
        body.mass = .25f;
        body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        body.interpolation = RigidbodyInterpolation.Interpolate;
        var collider = root.AddComponent<BoxCollider>();
        collider.center = new Vector3(0,.15f,0);
        collider.size = new Vector3(.21f,.34f,.21f);
        root.AddComponent<NetworkObject>();
        root.AddComponent<NetworkTransform>();
        root.AddComponent<NetworkRigidbody>();
        var loot = root.AddComponent<LootItem>();
        loot.leftPalm = new Vector3(-.085f,.16f,0);
        loot.rightPalm = new Vector3(.085f,.16f,0);
        root.AddComponent<AntisepticBottle>();
        var prefab = PrefabUtility.SaveAsPrefabAsset(root,PrefabPath);
        Object.DestroyImmediate(root);
        var list = AssetDatabase.LoadAssetAtPath<NetworkPrefabsList>(ListPath);
        if (!list) { Debug.LogError("Network prefab list missing."); return; }
        foreach (var entry in list.PrefabList) if (entry.Prefab == prefab) { AssetDatabase.SaveAssets(); return; }
        list.Add(new NetworkPrefab { Prefab = prefab });
        EditorUtility.SetDirty(list);
        AssetDatabase.SaveAssets();
        Debug.Log("Antiseptic bottle prefab created and registered.");
    }
}
#endif

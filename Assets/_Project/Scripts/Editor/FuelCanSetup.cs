#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Unity.Netcode;
using Unity.Netcode.Components;
using GraveRobbers.Interaction;

public static class FuelCanSetup
{
    const string Dir = "Assets/_Project/Art/Props/FuelCan/";
    public static void ConfigureGrip(LootItem loot)
    {
        loot.fuelCan = true;
        loot.rightPalm = new Vector3(.015f, .63f, 0);
        loot.leftPalm = new Vector3(-.195f, .39f, .052f);
        // Leave a 14 cm wide slot for the widest rig. FBX local Z is vertical.
        foreach (Transform part in loot.GetComponentsInChildren<Transform>(true))
        {
            if (part.name == "Handle grip")
            {
                part.localPosition = new Vector3(.015f, .6475f, 0);
                part.localScale = new Vector3(120, 100, 100);
            }
            else if (part.name == "Handle left" || part.name == "Handle right")
            {
                part.localPosition = new Vector3(part.name == "Handle left" ? .1025f : -.0725f, .58125f, 0);
                part.localScale = new Vector3(100, 100, 118.75f);
            }
            else continue;
            PrefabUtility.RecordPrefabInstancePropertyModifications(part);
        }
    }

    [MenuItem("GraveRobbers/Setup Fuel Can")]
    public static void Build()
    {
        var model = AssetDatabase.LoadAssetAtPath<GameObject>(Dir + "FuelCan.fbx");
        if (model == null) { Debug.LogError("Fuel can model missing."); return; }
        var root = new GameObject("FuelCan");
        root.layer = LayerMask.NameToLayer("Loot");
        var visual = (GameObject)PrefabUtility.InstantiatePrefab(model);
        visual.transform.SetParent(root.transform, false);
        var body = root.AddComponent<Rigidbody>();
        body.mass = 4;
        body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        body.interpolation = RigidbodyInterpolation.Interpolate;
        var box = root.AddComponent<BoxCollider>();
        box.center = new Vector3(0, .32f, 0);
        box.size = new Vector3(.40f, .64f, .20f);
        root.AddComponent<NetworkObject>();
        root.AddComponent<NetworkTransform>();
        root.AddComponent<NetworkRigidbody>();
        ConfigureGrip(root.AddComponent<LootItem>());
        var prefab = PrefabUtility.SaveAsPrefabAsset(root, Dir + "FuelCan.prefab");
        Object.DestroyImmediate(root);
        var list = AssetDatabase.LoadAssetAtPath<NetworkPrefabsList>("Assets/_Project/Settings/Networking/GraveRobbersNetworkPrefabs.asset");
        if (list != null)
        {
            bool found = false;
            foreach (var entry in list.PrefabList) if (entry.Prefab == prefab) found = true;
            if (!found) list.Add(new NetworkPrefab { Prefab = prefab });
            EditorUtility.SetDirty(list);
        }
        var previous = SceneManager.GetActiveScene();
        var scene = EditorSceneManager.OpenScene("Assets/_Project/Scenes/Prototype.unity", OpenSceneMode.Additive);
        SceneManager.SetActiveScene(scene);
        var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
        instance.transform.position = new Vector3(1.5f, .12f, 2f);
        instance.transform.rotation = Quaternion.Euler(0, 25, 0);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        SceneManager.SetActiveScene(previous);
        EditorSceneManager.CloseScene(scene, true);
        AssetDatabase.SaveAssets();
        Debug.Log("Fuel can prefab registered and placed in Prototype.");
    }
}
#endif


using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using GraveRobbers.Interaction;
using System.Reflection;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

[InitializeOnLoad]
public static class MeleePhaseOneCheck
{
    const string Key = "Melee.PhaseOneCheck";
    const string Rewards = "Melee.PhaseTwoCheck";
    [MenuItem("Tools/Grave Robbers/MeleeTest/Check Phase 2")]
    public static void RunRewards()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode ||
            UnityEngine.SceneManagement.SceneManager.GetActiveScene().name!="MeleeTest") return;
        SessionState.SetBool(Rewards,true);
        Run();
    }
    static int step;
    static double until;
    static float next;
    static PickupSystem player;
    static MeleeRange range;
    static MeleeDummy target;

    static MeleePhaseOneCheck()
    {
        if (SessionState.GetBool(Key,false)) Watch();
    }

    [MenuItem("Tools/Grave Robbers/MeleeTest/Check Phase 1")]
    public static void Run()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        if (Application.isBatchMode)
            EditorSceneManager.OpenScene("Assets/_Project/Scenes/MeleeTest.unity");
        else if (UnityEngine.SceneManagement.SceneManager.GetActiveScene().name != "MeleeTest") return;
        SessionState.SetBool(Key,true);
        Watch();
        EditorApplication.EnterPlaymode();
    }

    static void Watch()
    {
        step = 0;
        next = 0;
        until = EditorApplication.timeSinceStartup + 65;
        EditorApplication.update -= Tick;
        EditorApplication.update += Tick;
    }

    static void Invoke(object obj, string method, params object[] args)
    {
        obj.GetType().GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic).Invoke(obj,args);
    }

    static void Tick()
    {
        try
        {
            if (EditorApplication.timeSinceStartup > until) throw new System.Exception("Timeout");
            if (!EditorApplication.isPlaying || Time.time < next) return;
            if (step>=2 && SessionState.GetBool(Rewards,false))
            {
                if (RewardCheck.Check(step,player,range,out float delay)) Finish(0);
                next = Time.time+delay;
                step++;
                return;
            }
            switch (step)
            {
                case 0:
                    range = Object.FindAnyObjectByType<MeleeRange>();
                    player = Object.FindAnyObjectByType<PickupSystem>();
                    if (!range || !player || !player.IsSpawned) return;
                    if (!range.Axe) return;
                    target = GameObject.Find("Canlı").GetComponent<MeleeDummy>();
                    next = Time.time + .5f;
                    break;
                case 1:
                    var point = Camera.main.WorldToViewportPoint(range.Axe.CarryBox.bounds.center);
                    if (point.z <= 0 || point.x < 0 || point.x > 1 || point.y < 0 || point.y > 1)
                        throw new System.Exception("Axe outside camera view " + point);
                    Interact(range.Axe.CarryBox.bounds.center);
                    next = Time.time + 2;
                    break;
                case 2:
                    if (!range.Axe.IsHeld.Value) throw new System.Exception("Pickup failed");
                    target.transform.position = player.transform.position + player.transform.forward * 1.1f;
                    next = Time.time + .2f;
                    break;
                case 3:
                    Invoke(range.Axe.GetComponent<MeleeAxe>(),"Strike",player);
                    Invoke(range.Axe.GetComponent<MeleeAxe>(),"Strike",player);
                    next = Time.time + .9f;
                    break;
                case 4:
                    if (target.Health != 60 || target.Hits != 1)
                        throw new System.Exception("Health " + target.Health + " hits " + target.Hits);
                    target.transform.position += Vector3.right * 2;
                    Physics.SyncTransforms();
                    Invoke(player,"RequestDropServerRpc");
                    if (!player.IsPlacing) throw new System.Exception("Placement rejected");
                    next = Time.time + 2;
                    break;
                case 5:
                    if (range.Axe.IsHeld.Value || target.Hits != 1)
                        throw new System.Exception("Drop failed");
                    Debug.Log("MELEE CHECK PASS");
                    Finish(0);
                    break;
            }
            step++;
        }
        catch (System.Exception ex)
        {
            Debug.LogError("MELEE CHECK step " + step + " " + ex);
            Finish(1);
        }
    }

    internal static void Interact(Vector3 aim)
    {
        var view = Camera.main.transform;
        var rotation = view.rotation;
        var keyboard = InputSystem.AddDevice<Keyboard>();
        try
        {
            view.LookAt(aim);
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(UnityEngine.InputSystem.Key.E));
            InputSystem.Update();
            Invoke(player,"UpdateLookTarget");
            Invoke(player,"HandleInput");
        }
        finally
        {
            view.rotation = rotation;
            InputSystem.RemoveDevice(keyboard);
        }
    }

    static void Finish(int result)
    {
        EditorApplication.update -= Tick;
        SessionState.EraseBool(Key);
        SessionState.EraseBool(Rewards);
        RewardCheck.Cleanup();
        if (Application.isBatchMode) EditorApplication.Exit(result);
        else EditorApplication.ExitPlaymode();
    }
}

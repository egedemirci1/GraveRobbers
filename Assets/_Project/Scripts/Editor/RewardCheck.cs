using System;
using System.Reflection;
using GraveRobbers.Interaction;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using Object = UnityEngine.Object;

internal static class RewardCheck
{
    static ulong identity;
    static Mouse testMouse;

    internal static void Cleanup()
    {
        if (testMouse != null && testMouse.added) InputSystem.RemoveDevice(testMouse);
        testMouse = null;
    }

    static void Buttons(PickupSystem player, bool left, bool cancel=false)
    {
        testMouse ??= InputSystem.AddDevice<Mouse>();
        var state = new MouseState().WithButton(MouseButton.Left,left).WithButton(MouseButton.Right,cancel);
        InputSystem.QueueStateEvent(testMouse,state);
        InputSystem.Update();
        typeof(PickupSystem).GetMethod("HandleInput",BindingFlags.NonPublic|BindingFlags.Instance)
            .Invoke(player,null);
    }
    static void Require(bool ok,string reason)
    {
        if (!ok) throw new Exception(reason);
    }

    static void Move(PickupSystem player,Vector3 point)
    {
        var cc = player.GetComponent<CharacterController>();
        cc.enabled = false;
        player.transform.position = point;
        cc.enabled = true;
        Physics.SyncTransforms();
    }

    static void Throw(PickupSystem player,MeleeAxe axe)
    {
        typeof(PickupSystem).GetMethod("TryThrowAxe",BindingFlags.NonPublic|BindingFlags.Instance)
            .Invoke(player,new object[]{axe,player.transform.forward});
    }

    internal static bool Check(int step,PickupSystem player,MeleeRange range,out float delay)
    {
        var loot = range.Axe;
        var axe = loot.GetComponent<MeleeAxe>();
        var normal = range.Graves[0].transform.position;
        var rare = range.Graves[1].transform.position;
        normal.y = rare.y = 0;
        delay = .25f;
        switch(step)
        {
            case 2:
                var wood = range.Graves[0].GetComponent<GraveRobbers.World.DigSite>();
                for (int i=0;i<8;i++) wood.GetType().GetMethod("Strike",BindingFlags.NonPublic|BindingFlags.Instance)
                    .Invoke(wood,null);
                Require(loot.IsHeld.Value && !axe.Unlocked,"Expected locked axe");
                identity = loot.NetworkObjectId;
                Throw(player,axe);
                Require(loot.IsHeld.Value,"Locked throw");
                Move(player,normal-Vector3.forward*1.25f);
                break;
            case 3:
            case 4:
            case 7:
            case 8:
                Vector3 point = (step<5 ? normal : rare)-Vector3.up*.10f;
                MeleePhaseOneCheck.Interact(point);
                MeleePhaseOneCheck.Interact(point);
                delay = step==8 ? 6.2f : 1.1f;
                break;
            case 5:
                int watches = 0;
                LootItem watch = null;
                foreach (var item in Object.FindObjectsByType<LootItem>())
                    if (item.name.StartsWith("TarnishedWatch")) { watches++; watch=item; }
                Require(watches==1 && !axe.Unlocked,"Ordinary reward count "+watches);
                MeleePhaseOneCheck.Interact(watch.CarryBox.bounds.center);
                Require(watch.IsHeld.Value,"Watch pickup");
                delay = 2;
                Move(player,rare-Vector3.forward*1.25f);
                break;
            case 6:
                var site = range.Graves[1].GetComponent<GraveRobbers.World.DigSite>();
                var strike = site.GetType().GetMethod("Strike",BindingFlags.NonPublic|BindingFlags.Instance);
                for (int i=0;i<8;i++) strike.Invoke(site,null);
                break;
            case 9:
                Require(axe.Unlocked && loot.IsHeld.Value,"Sealed reward");
                Move(player,new Vector3(-6,0,-2));
                Buttons(player,true);
                Buttons(player,false);
                Require(axe.Swinging && loot.IsHeld.Value,"Tap must only cut");
                delay = .9f;
                break;
            case 10:
                Buttons(player,true);
                delay = .4f;
                break;
            case 11:
                Buttons(player,true,true);
                Buttons(player,false);
                Require(!axe.Swinging && loot.IsHeld.Value,"Cancelled charge");
                break;
            default:
                int shot = (step-12)/5;
                float distance = new[]{5f,10f,20f}[shot];
                var board = Array.Find(Object.FindObjectsByType<MeleeDummy>(),d=>d.name=="Ahşap");
                if ((step-12)%5==0)
                {
                    Require(loot.IsHeld.Value && loot.NetworkObjectId==identity,"Recovery failed");
                    board.transform.position = player.transform.position+Vector3.forward*(distance+.695f);
                    Physics.SyncTransforms();
                    Buttons(player,true);
                    delay = .7f;
                }
                else if ((step-12)%5==1)
                {
                    Require(!axe.Swinging && loot.IsHeld.Value,"Premature attack");
                    Buttons(player,false);
                    Require(axe.Flying,"Launch failed");
                    delay = 1.2f;
                }
                else if ((step-12)%5==2)
                {
                    Require(!axe.Flying && !loot.IsHeld.Value && loot.GetComponent<Rigidbody>().isKinematic,"No embed");
                    var edge = loot.transform.TransformPoint(new Vector3(0,.438f,.168f));
                    float drop = player.GetComponent<CharacterController>().height*.93f+player.transform.position.y-edge.y;
                    Debug.Log($"MELEE {distance} m, drop {drop:F3}, edge {edge}, board {board.transform.position}, player {player.transform.position}");
                    Require(Mathf.Abs(drop-.0036f*distance*distance)<.055f,"Trajectory");
                    MeleePhaseOneCheck.Interact(loot.CarryBox.bounds.center);
                    Require(range.Session.Returning && !loot.IsHeld.Value,"E did not start recall");
                    delay = .29f;
                }
                else if ((step-12)%5==3)
                {
                    Require(range.Session.Returning && !loot.IsHeld.Value,"Instant pickup instead of flight");
                    Require(Vector3.Distance(loot.transform.position,player.transform.position)<distance+.5f,
                        "Axe did not approach player");
                    delay = 1.2f;
                }
                else
                {
                    Require(loot.IsHeld.Value && loot.NetworkObjectId==identity,"Retrieve at "+distance);
                    if (shot==2)
                    {
                        Debug.Log("MELEE REWARDS PASS");
                        return true;
                    }
                    Move(player,new Vector3(-6,0,-2));
                    delay = 2;
                }
                break;
        }
        return false;
    }
}

using UnityEngine;
using UnityEngine.InputSystem;
using Unity.Netcode;
using GraveRobbers.Player;

namespace GraveRobbers.Interaction
{
    public sealed partial class MeleeAxe : MonoBehaviour
    {
        const float Windup = .20f, Contact = .12f, Total = .64f;
        float start = float.NegativeInfinity;
        float previous;
        bool blocked;
        LootItem item;
        PickupSystem owner;
        float tiredUntil;
        const double HoldThreshold = .25;
        double pressedAt = -1;
        const float CastTime = .11f;
        double castAt = -1;
        double HeldSeconds => pressedAt < 0 ? 0 : Time.unscaledTimeAsDouble - pressedAt;

        internal void CancelPress() => castAt = pressedAt = -1;
        void OnDisable() => CancelPress();
        void OnApplicationFocus(bool focused)
        {
            if (!focused) CancelPress();
        }

        internal void ReadPress(PickupSystem player, Mouse mouse, Vector3 aim)
        {
            var button = mouse.leftButton;
            if (mouse.rightButton.wasPressedThisFrame || Swinging || player.IsPlacing)
            {
                CancelPress();
                return;
            }
            if (castAt>=0)
            {
                if (Time.timeAsDouble-castAt<CastTime) return;
                CancelPress();
                player.TryThrowAxe(this,aim);
                return;
            }
            if (button.wasPressedThisFrame && pressedAt<0)
            {
                if (!Unlocked)
                {
                    Strike(player);
                    return;
                }
                pressedAt = Time.unscaledTimeAsDouble;
            }
            if (pressedAt<0) return;
            if (!button.wasReleasedThisFrame)
            {
                if (!button.isPressed) CancelPress();
                return;
            }
            // Resolve once on release. The two actions never share a press.
            double duration = HeldSeconds;
            CancelPress();
            if (duration < HoldThreshold)
            {
                if (Strike(player)) start -= Mathf.Min((float)duration,Windup);
            }
            else if (!player.GetComponent<PlayerStamina>().CanSpendMelee(20))
                tiredUntil = Time.time + .7f;
            else castAt = Time.timeAsDouble;
        }

        public bool Swinging => Time.time-start<Total;
        void Awake()
        {
            item = GetComponent<LootItem>();
            body = GetComponent<Rigidbody>();
            session = GetComponent<MeleeSession>();
        }

        internal bool Strike(PickupSystem player)
        {
            if (!player.IsOwner || !item.IsHeld.Value ||
                player.RightHeldItem != item || player.SeatedIndex >= 0 ||
                Time.time - start < Total) return false;
            if (!player.GetComponent<PlayerStamina>().TrySpendMelee(12))
            {
                tiredUntil = Time.time + .7f;
                return false;
            }
            player.SwingAxe(item.NetworkObject);
            return true;
        }

        internal void BeginCut(PickupSystem player)
        {
            owner = player;
            start = Time.time;
            blocked = false;
            previous = 0;
        }

        void Update()
        {
            if (!item.IsHeld.Value || item.HeldByClientId.Value!=item.NetworkManager.LocalClientId)
                CancelPress();
            if (!item.IsHeld.Value || !owner || owner.RightHeldItem != item || owner.SeatedIndex >= 0)
                start = float.NegativeInfinity;
        }

        static float Ease(float t) => Mathf.SmoothStep(0,1,t);

        internal void Pose(Transform player, Transform hand, Vector3 axis, float shoulders)
        {
            // Press and attack share the same shoulder pose and time cursor.
            float elapsed = castAt>=0 ? Windup : pressedAt<0 ? Time.time-start : Mathf.Min((float)HeldSeconds,Windup);
            float progress = Mathf.Clamp01((elapsed-Windup)/Contact);
            float draw = elapsed < Windup ? Ease(elapsed/Windup) : 1-Ease(progress);
            float swing = elapsed < Windup+Contact ? - .68f*draw + Ease(progress) :
                1-Ease((elapsed-Windup-Contact)/(Total-Windup-Contact));
            var grip = axis + player.right * (.29f-.26f*swing)
                + player.forward * (.41f+.1f*Mathf.Sin(progress*Mathf.PI)-.21f*draw);
            grip.y = shoulders - .22f - .24f*swing + .14f*draw;
            var rotation = player.rotation * Quaternion.Euler(24+78*swing,0,-10+36*swing);
            if (castAt<0) PickupSystem.SwingWeapon(player,ref grip,ref rotation,.78f,1-Mathf.Abs(swing)-draw);
            BlendCatch(player,ref grip,ref rotation);
            if (castAt>=0)
            {
                var ray = player.GetComponent<PlayerController>().DigSight();
                Vector3 center = ReleaseCenter(ray,player.right);
                var end = FlightRotation(ThrowVelocity(center,ray.GetPoint(11f)),0);
                float t = Mathf.Clamp01((float)(Time.timeAsDouble-castAt)/CastTime);
                float drive = t*t*(2-t);
                grip = Vector3.Lerp(grip,center-end*item.CarryBox.center,drive)
                    + Vector3.up*(.065f*Mathf.Sin(t*Mathf.PI));
                rotation = Quaternion.Slerp(rotation,end,drive);
            }
            item.PlaceAt(grip,rotation);
            AxeGrip.Carry(hand,player,grip,rotation);
            if (castAt>=0 || pressedAt>=0 || blocked || elapsed < Windup || previous >= 1 || !owner || !owner.IsServer) return;
            // Sample skipped portions of the arc too, even at low frame rates.
            while (previous < progress && !blocked)
            {
                previous = Mathf.Min(progress, previous + .05f);
                owner.CheckAxeContact(previous, out blocked);
            }
        }

        void OnGUI()
        {
            if (UnityEngine.SceneManagement.SceneManager.GetActiveScene().name == GameScenes.Gameplay) return;
            if (!item || !item.IsSpawned) return;
            if (!item.IsHeld.Value)
            {
                if (session.Caller.Value==item.NetworkManager.LocalClientId)
                    GUI.Box(new Rect(Screen.width/2-115,Screen.height-88,230,26),
                        session.Returning ? "Balta geri dönüyor" : "E  ·  Baltayı çağır");
                return;
            }
            if (!item.InActiveHand) return;
            GUI.Box(new Rect(Screen.width/2-190,Screen.height-95,380,46),
                Time.time < tiredUntil ? "Yetersiz stamina" :
                HeldSeconds >= HoldThreshold ? "Fırlatma hazır  ·  Sol tuşu bırak\nSağ tık  ·  İptal" :
                Unlocked ? "Balta  ·  Sol tık  Kes  /  Basılı tut ve bırak  Fırlat\nE  Baltayı çağır     /     G  Bırak" :
                "Balta  ·  Sol tık  Kes  /  G  Bırak\nFırlatma kilitli  ·  Mühürlü sandıktan açılır");
        }
    }

    public partial class PickupSystem
    {
        internal void SwingAxe(NetworkObjectReference expected) => AxeCutServerRpc(expected);

        [ServerRpc]
        void AxeCutServerRpc(NetworkObjectReference expected)
        {
            if (InTransit || IsPlacing || IsPouring || SeatedIndex>=0 || !_serverHeld ||
                !expected.TryGet(out var net) || net!=_serverHeld.NetworkObject ||
                !_serverHeld.IsHeld.Value || _serverHeld.HeldByClientId.Value!=OwnerClientId ||
                !_serverHeld.TryGetComponent(out MeleeAxe axe) || axe.Swinging) return;
            axe.BeginCut(this);
            AxeCutClientRpc(expected);
        }

        [ClientRpc]
        void AxeCutClientRpc(NetworkObjectReference expected)
        {
            if (!IsServer && expected.TryGet(out var net) && net.TryGetComponent(out MeleeAxe axe))
                axe.BeginCut(this);
        }

        internal void CheckAxeContact(float phase, out bool blocked)
        {
            blocked = false;
            var aim = playerController.DigSight();
            var dir = Quaternion.LookRotation(aim.direction) * Quaternion.Euler(Mathf.Lerp(-13,13,phase),
                Mathf.Lerp(26,-26,phase),0) * Vector3.forward;
            RaycastHit nearest = default;
            float distance = float.PositiveInfinity;
            foreach (var hit in Physics.SphereCastAll(aim.origin,.105f,dir,1.36f,
                         Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))
            {
                if (hit.transform.IsChildOf(transform) || hit.distance >= distance) continue;
                nearest = hit;
                distance = hit.distance;
            }
            if (!nearest.collider) return;
            blocked = true;
            if (nearest.collider.TryGetComponent<World.CemeteryZombie>(out var zombie))
                zombie.TakeHit(transform.position,40);
            if (nearest.collider.TryGetComponent(out MeleeDummy dummy)) dummy.Hit();
        }
    }
}

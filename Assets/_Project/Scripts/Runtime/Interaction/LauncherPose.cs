using GraveRobbers.Player;
using UnityEngine;

namespace GraveRobbers.Interaction
{
    // The RPG model faces local -Z. The front grip houses the trigger.
    internal static class LauncherPose
    {
        static readonly Vector3 Trigger = new(0f, -.042f, -.146f);
        static readonly Vector3 ForeEnd = new(0f, -.008f, -.271f);
        static readonly Quaternion Model = Quaternion.Euler(0f, 180f, 0f);

        internal static void Apply(Transform player, LootItem item, Transform right, Transform left,
            Vector3 axis, float shoulders, Quaternion facing, float reload, float phase, float lowered)
        {
            float pitch = player.TryGetComponent(out PlayerController controller) ? controller.LookPitch : 0f;
            float kick = item.Kick;
            Vector3 side = facing * Vector3.right;
            Vector3 forward = facing * Vector3.forward;
            Quaternion look = facing * Quaternion.Euler(pitch, 0f, 0f);
            float steep = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(22f, 70f, Mathf.Abs(pitch)));
            float rest = Mathf.Max(reload, Mathf.SmoothStep(0f, 1f, lowered));
            Vector3 anchor = axis + side * Mathf.Lerp(.19f, .145f, steep) + forward * .31f;
            anchor.y = shoulders + .018f - steep * .085f - rest * .15f;
            anchor -= look * Vector3.forward * (.035f * kick);
            Vector3 scale = item.transform.lossyScale;
            Vector3 muzzle = Model * Vector3.Scale(item.flashPoint - Trigger, scale);
            Vector3 separation = Model * Vector3.Scale(ForeEnd - Trigger, scale);
            Vector3 target = player.TryGetComponent(out PickupSystem pickup)
                ? pickup.RifleTarget(item, look * Vector3.forward) : anchor + look * Vector3.forward * 100f;
            PickupSystem.SwingWeapon(player,ref anchor,ref facing,1f,
                .55f*(1-reload)*(1-Mathf.Clamp01(kick)),true);
            if (pickup) anchor = pickup.ReadyGrip(anchor, look, new Vector3(.19f, -.14f, .235f - .035f * kick), 1f - rest);
            Quaternion aim = look;
            for (int i = 0; i < 3; i++)
            {
                aim = CarryGrip.AlignBarrel(look, anchor, muzzle, target) * Quaternion.Euler(-4f * kick, 0f, 0f);
                aim = Quaternion.Slerp(aim, facing * Quaternion.Euler(16f, -14f, 17f * reload), rest);
                if (!left || i == 2) break;
                Vector3 support = anchor + aim * separation;
                anchor += WeaponGrip.ReachableContact(left, support, side) - support;
            }
            if (pickup) pickup.AlignSight(item,look,muzzle,kick,ref anchor,ref aim);
            Quaternion rotation = aim * Model;
            item.PlaceAt(anchor - rotation * Vector3.Scale(Trigger, scale), rotation);
            Vector3 guide = Vector3.down + forward * (.32f * steep);
            WeaponGrip.TriggerHand(right, anchor, aim, side, guide, 1f);
            if (!left) return;
            Vector3 contact = anchor + aim * separation;
            float draw = Mathf.Sin(Mathf.PI * Mathf.InverseLerp(.08f, .8f, phase));
            Vector3 loading = contact + aim * new Vector3(-.055f, -.19f * draw, .075f);
            Vector3 fingers = aim * Vector3.Slerp(Vector3.right, Vector3.forward, .17f + .55f * draw);
            WeaponGrip.Plant(left, Vector3.Lerp(contact, loading, reload), aim * Vector3.down,
                fingers, -side, guide, 1f - draw);
        }
    }
}

using UnityEngine;

namespace GraveRobbers.Interaction
{
    // Capture the last solved frame before the replicated slots change. Store it
    // relative to the player so turning and walking don't leave the item behind.
    internal sealed class HandTransfer
    {
        const int Right = 0, Left = 1, Belt = 2;
        struct Grip
        {
            internal LootItem item;
            internal Pose pose;
        }

        readonly Grip[] last = new Grip[3], from = new Grip[3], target = new Grip[3];
        readonly Transform[] hands = new Transform[2];
        readonly Pose[] wrists = new Pose[2], initial = new Pose[2];
        double start;
        float duration;
        internal bool Active(double now) => duration > 0 && now < start + duration;
        internal float Progress(double now) => duration > 0 ? Mathf.Clamp01((float)((now-start)/duration)) : 1f;

        internal void FingerItems(int side, out LootItem old, out LootItem next, out float blend, float phase)
        {
            old = from[side].item;
            next = target[side].item;
            bool crossedHands = from[Right].item && from[Left].item &&
                target[Right].item == from[Left].item && target[Left].item == from[Right].item;
            bool swap = from[Belt].item && target[Belt].item && from[Belt].item != target[Belt].item;
            bool stow = old && old == target[Belt].item;
            bool draw = next && next == from[Belt].item;
            float release = stow ? (swap ? .44f : .76f) : .47f;
            float take = draw ? (swap ? .56f : .24f) : .53f;
            if (stow && next) take = .93f;
            if (draw && old) release = swap ? .44f : .07f;
            if (stow && draw) take = .56f;
            if (crossedHands)
            {
                float offset = side == Right ? -.075f : .075f;
                release += offset;
                take += offset;
            }
            if (!old) release = 0f;
            if (!next) take = 1f;
            blend = old == next ? 1f : Ease(Mathf.InverseLerp(Mathf.Max(0f,release-.09f),Mathf.Min(1f,take+.09f),phase));
        }

        internal void Begin(double time, float seconds)
        {
            start = time;
            duration = seconds;
            last.CopyTo(from,0);
            wrists.CopyTo(initial,0);
        }

        internal void Reset()
        {
            duration = 0;
            System.Array.Clear(last,0,last.Length);
            System.Array.Clear(hands,0,hands.Length);
        }

        static Pose Local(Transform root, Transform bone) =>
            new(root.InverseTransformPoint(bone.position),Quaternion.Inverse(root.rotation)*bone.rotation);

        static Grip Sample(Transform root, LootItem item) =>
            item ? new Grip { item = item, pose = Local(root,item.transform) } : default;

        internal void Apply(Transform root, LootItem right, LootItem left, LootItem belt, double now)
        {
            if (!right && !left && !belt)
            {
                if (duration > 0 || last[0].item || last[1].item || last[2].item) Reset();
                return;
            }
            if (!hands[0] || !hands[1])
            {
                var rig = root.Find("Character");
                if (!rig) return;
                hands[0] = CarryGrip.Find(rig,"hand.R");
                hands[1] = CarryGrip.Find(rig,"hand.L");
                if (!hands[0] || !hands[1]) return;
            }
            target[Right] = Sample(root,right);
            target[Left] = Sample(root,left == right ? null : left);
            target[Belt] = Sample(root,belt);
            if (duration > 0 && now < start+duration)
                Animate(root,Mathf.Clamp01((float)(now-start)/duration));
            else duration = 0;

            for (int i=0;i<3;i++) last[i] = Sample(root,target[i].item);
            for (int i=0;i<2;i++) wrists[i] = Local(root,hands[i]);
        }

        static int Slot(Grip[] slots, LootItem item)
        {
            if (item)
                for (int i=0;i<3;i++)
                    if (slots[i].item == item) return i;
            return -1;
        }

        static float Ease(float t) => Mathf.SmoothStep(0,1,t);

        void Animate(Transform root, float phase)
        {
            // Wait for the slot update if the RPC arrived first.
            for (int i=0;i<3;i++)
                if (from[i].item && Slot(target,from[i].item)<0 ||
                    target[i].item && Slot(from,target[i].item)<0) return;
            if (target[0].item == from[0].item && target[1].item == from[1].item) return;

            bool swap = from[Belt].item && target[Belt].item && from[Belt].item != target[Belt].item;
            var shoulders = (hands[0].parent.parent.position+hands[1].parent.parent.position)*.5f;
            var chest = root.InverseTransformPoint(shoulders)+new Vector3(0,-.27f,.4f);
            for (int i=0;i<3;i++)
            {
                var item = target[i].item;
                int old = Slot(from,item);
                if (old<0 || old==i) continue;
                var a = from[old].pose;
                var b = target[i].pose;
                float t = Ease(phase);
                Vector3 via;
                if (old==Belt || i==Belt)
                {
                    bool stow = i==Belt;
                    float progress = swap ? (stow ? phase*2 : phase*2-1) : phase;
                    t = Ease((progress-(stow ? 0 : .24f))/.76f);
                    var mount = stow ? b : a;
                    bool sword = item.TryGetComponent<MeleeSword>(out _);
                    bool high = mount.position.z < -.1f && mount.position.y > chest.y-.12f;
                    if (sword)
                    {
                        // Align the hilt with the scabbard mouth, then slide the blade
                        // along its axis before continuing to the hand pose.
                        float u = Mathf.Clamp01((progress-(stow ? 0f : .24f))/.76f);
                        if (!stow) u = 1f-u;
                        var held = stow ? a : b;
                        var mountPose = CarryGrip.SwordMount(root);
                        Vector3 entry = root.InverseTransformPoint(mountPose.position-mountPose.rotation*Vector3.up*.75f);
                        Vector3 swordPosition;
                        Quaternion swordRotation;
                        if (u < .5f)
                        {
                            float align = Ease(u*2f);
                            swordPosition = Vector3.Lerp(held.position,entry,align);
                            swordRotation = Quaternion.Slerp(held.rotation,Quaternion.Inverse(root.rotation)*mountPose.rotation,align);
                        }
                        else
                        {
                            float slide = Ease(2f*u-1f);
                            swordPosition = Vector3.Lerp(entry,root.InverseTransformPoint(mountPose.position),slide);
                            swordRotation = Quaternion.Inverse(root.rotation)*mountPose.rotation;
                        }
                        item.PlaceAt(root.TransformPoint(swordPosition),root.rotation*swordRotation);
                        continue;
                    }
                    if (item.IsMeleeTool)
                    {
                        bool meleeStow = i == Belt;
                        Pose mountPose = meleeStow ? b : a;
                        Pose handPose = meleeStow ? a : b;
                        float side = Mathf.Sign(handPose.position.x-mountPose.position.x);
                        if (side == 0) side = (meleeStow ? old : i) == Left ? -1f : 1f;
                        Vector3 entry = mountPose.position + new Vector3(side*.32f,.035f,.08f);
                        float split = meleeStow ? .72f : .28f;
                        Vector3 meleePosition = phase < split
                            ? Vector3.Lerp(a.position,entry,Ease(phase/split))
                            : Vector3.Lerp(entry,b.position,Ease((phase-split)/(1f-split)));
                        Quaternion rotation = Quaternion.Slerp(a.rotation,b.rotation,Ease(phase));
                        item.PlaceAt(root.TransformPoint(meleePosition),root.rotation*rotation);
                        continue;
                    }
                    via =
                        chest+new Vector3((stow ? old : i)==Left ? -.42f : .42f,
                            high ? .33f : -.14f,-.21f);
                }
                else
                {
                    // Keep exchanged objects on opposite, staggered paths across the torso.
                    float side = old==Right ? 1 : -1;
                    via = chest+new Vector3(0,.16f*side,.12f*side);
                }
                var position = Vector3.Lerp(a.position,b.position,t);
                position += (via-(a.position+b.position)*.5f)*(4*t*(1-t));
                item.PlaceAt(root.TransformPoint(position),root.rotation*Quaternion.Slerp(a.rotation,b.rotation,t));
            }

            for (int i=0;i<2;i++)
            {
                var hand = hands[i];
                var end = Local(root,hand);
                float blend = Ease(phase);
                var wrist = Vector3.Lerp(initial[i].position,end.position,blend);
                var old = from[i].item;
                var next = target[i].item;
                float grip = blend;
                Vector3 outgoing = old ? Contact(root,old,from[i].pose,initial[i]) : wrist;
                Vector3 incoming = next ? Contact(root,next,target[i].pose,end) : wrist;
                Quaternion outgoingRotation = old ? ContactRotation(root,old,from[i].pose,initial[i]) : initial[i].rotation;
                Quaternion incomingRotation = next ? ContactRotation(root,next,target[i].pose,end) : end.rotation;
                if (old != next)
                {
                    bool stow = old && old==target[Belt].item;
                    bool draw = next && next==from[Belt].item;
                    FingerItems(i,out _,out _,out grip,phase);
                    wrist = Vector3.Lerp(outgoing,incoming,grip);
                }
                var upper = hand.parent.parent;
                var pole = upper.position-root.up*.41f+root.right*(i==Right ? .29f : -.29f);
                WeaponGrip.SolveTwoBone(upper,hand.parent,hand,root.TransformPoint(wrist),pole);
                hand.rotation = root.rotation*Quaternion.Slerp(outgoingRotation,incomingRotation,grip);
            }
        }

        static Vector3 Contact(Transform root,LootItem item,Pose grip,Pose wrist)
        {
            var offset = Quaternion.Inverse(grip.rotation)*(wrist.position-grip.position);
            return root.InverseTransformPoint(item.transform.position+item.transform.rotation*offset);
        }

        static Quaternion ContactRotation(Transform root,LootItem item,Pose grip,Pose wrist) =>
            Quaternion.Inverse(root.rotation) * item.transform.rotation * Quaternion.Inverse(grip.rotation) * wrist.rotation;
    }
}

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
                    via = sword ? mount.position-mount.rotation*Vector3.up*.41f :
                        chest+new Vector3(.42f,high ? .33f : -.14f,-.21f);
                }
                else
                {
                    // Keep the two objects on distinct paths through the handoff.
                    float side = old==Right ? 1 : -1;
                    via = chest+new Vector3(0,.085f*side,.075f*side);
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
                if (old != next)
                {
                    bool stow = old && old==target[Belt].item;
                    bool draw = next && next==from[Belt].item;
                    float release = stow ? (swap ? .44f : .76f) : .47f;
                    float take = draw ? (swap ? .56f : .24f) : .53f;
                    var outgoing = old ? Contact(root,old,from[i].pose,initial[i]) : wrist;
                    var incoming = next ? Contact(root,next,target[i].pose,end) : wrist;
                    if (stow && next) take = .93f;
                    if (draw && old) release = swap ? .44f : .07f;
                    if (stow && draw) take = .56f;
                    if (!old) release = 0;
                    if (!next) take = 1;
                    wrist = Vector3.Lerp(outgoing,incoming,Ease(Mathf.InverseLerp(release-.09f,take+.09f,phase)));
                }
                var upper = hand.parent.parent;
                var pole = upper.position-root.up*.41f+root.right*(i==Right ? .29f : -.29f);
                WeaponGrip.SolveTwoBone(upper,hand.parent,hand,root.TransformPoint(wrist),pole);
                hand.rotation = root.rotation*Quaternion.Slerp(initial[i].rotation,end.rotation,blend);
            }
        }

        static Vector3 Contact(Transform root,LootItem item,Pose grip,Pose wrist)
        {
            var offset = Quaternion.Inverse(grip.rotation)*(wrist.position-grip.position);
            return root.InverseTransformPoint(item.transform.position+item.transform.rotation*offset);
        }
    }
}

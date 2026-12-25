using UnityEngine;

namespace GraveRobbers.Interaction
{
    // Construct the roll before LootItem caches the renderers for highlighting.
    [DefaultExecutionOrder(-100)]
    public sealed class BandageRoll : MonoBehaviour
    {
        internal const float Duration = 3.2f;
        LootItem item;
        Material cloth, stripe, core;
        Mesh rollMesh, wrapMesh;
        Transform wrap, left, right;
        AudioSource fabric;
        int lastPose = -1;

        void Awake()
        {
            item = GetComponent<LootItem>();
            var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            cloth = new Material(shader) { color = new Color(.93f,.89f,.76f) };
            stripe = new Material(shader) { color = new Color(.51f,.12f,.08f) };
            core = new Material(shader) { color = new Color(.29f,.21f,.14f) };
            var b = new ChestMesh();
            b.Rod(cloth,Vector3.down*.052f,Vector3.up*.052f,.048f,24);
            b.Rod(stripe,Vector3.down*.014f,Vector3.up*.014f,.049f,24);
            b.Rod(core,Vector3.down*.053f,Vector3.up*.053f,.018f,16);
            for (int i=-2;i<=2;i+=4)
                b.Rod(cloth,Vector3.up*(i*.02f-.003f),Vector3.up*(i*.02f+.003f),.049f,24);
            rollMesh = b.Apply(transform);
        }

        void Prepare()
        {
            wrap = new GameObject("Gauze").transform;
            wrap.SetParent(transform,false);
            var b = new ChestMesh();
            for (int i=0;i<6;i++)
            {
                float y = .017f*i;
                b.Rod(cloth,Vector3.up*y,Vector3.up*(y+.022f),.053f-.0016f*i+.001f*(i%2),18);
            }
            wrapMesh = b.Apply(wrap);
            fabric = gameObject.AddComponent<AudioSource>();
            fabric.playOnAwake = false;
            fabric.spatialBlend = 1;
            fabric.dopplerLevel = 0;
            fabric.maxDistance = 7;
            fabric.volume = .36f;
            fabric.clip = Rustle();
        }

        static AudioClip Rustle()
        {
            const int rate = 22050;
            var samples = new float[(int)(Duration*rate)];
            var random = new System.Random(193);
            float low = 0, high = 0;
            for (int i=0;i<samples.Length;i++)
            {
                float t = (float)i/rate;
                float hiss = (float)random.NextDouble()*2-1;
                high += .55f*(hiss-high);
                low += .12f*(hiss-low);
                float tug = Mathf.Repeat((t-.48f)*2,1);
                float rub = Mathf.Sin(Mathf.PI*tug);
                float rip = Mathf.Clamp01(1-Mathf.Abs(t-2.62f)*8);
                samples[i] = (high-low) * (.47f*rub*rub + rip) * Focus(t);
            }
            var clip = AudioClip.Create("Gauze rustle",samples.Length,1,rate,false);
            clip.SetData(samples,0);
            return clip;
        }

        internal static float Focus(float time) =>
            Mathf.SmoothStep(0,1,Mathf.Min(time/.55f,(Duration-time)/.52f));

        internal bool TryGetWrapFocus(out Vector3 point)
        {
            point = default;
            if (lastPose != Time.frameCount || !wrap) return false;
            point = wrap.position + wrap.up * .045f;
            return true;
        }

        internal void Wrap(Transform player, float time)
        {
            if (!left || !right || !left.IsChildOf(player))
            {
                var model = player.Find("Character");
                if (!model) return;
                left = CarryGrip.Find(model,"hand.L");
                right = CarryGrip.Find(model,"hand.R");
                if (!left || !right) return;
            }
            if (!wrap) Prepare();
            if (lastPose < 0 && time < Duration)
            {
                fabric.time = Mathf.Max(0,time);
                fabric.Play();
            }
            lastPose = Time.frameCount;
            float blend = Focus(time);
            float progress = Mathf.SmoothStep(0,1,Mathf.InverseLerp(.48f,2.62f,time));
            Vector3 side = player.right, forward = player.forward;
            Vector3 shoulders = (left.parent.parent.position + right.parent.parent.position)*.5f;
            Vector3 wrist = shoulders + forward*.46f + side*.075f - Vector3.up*.19f;
            Guide(left,wrist,(side+.24f*forward).normalized,Vector3.up,-side,blend);

            Vector3 axis = (left.position-left.parent.position).normalized;
            Vector3 up = Vector3.ProjectOnPlane(Vector3.up,axis).normalized;
            float turn = progress * 720;
            Vector3 radial = Quaternion.AngleAxis(turn,axis)*up;
            Vector3 start = left.position - axis*.16f;
            Vector3 roll = start + axis*(.1f*progress) + radial*(.101f-.007f*progress);
            Vector3 fingers = (forward*.62f-side).normalized;
            Vector3 palm = Vector3.ProjectOnPlane(-radial,fingers).normalized;
            Vector3 target = roll + WeaponGrip.WristOffset(right,fingers,palm) - palm*.031f;
            Guide(right,target,fingers,palm,side,blend);
            var facing = Quaternion.LookRotation(radial,axis);
            item.PlaceAt(Vector3.Lerp(transform.position,roll,blend),
                Quaternion.Slerp(transform.rotation,facing,blend));
            wrap.gameObject.SetActive(progress > .01f);
            wrap.SetPositionAndRotation(start,Quaternion.LookRotation(up,axis));
            wrap.localScale = new Vector3(1,Mathf.Max(.05f,progress),1);
        }

        static void Guide(Transform hand, Vector3 goal, Vector3 fingers, Vector3 palm, Vector3 side, float blend)
        {
            var elbow = hand.parent;
            var shoulder = elbow.parent;
            Quaternion rest = hand.rotation;
            Vector3 pole = shoulder.position + side*.3f - Vector3.up*.38f;
            WeaponGrip.SolveTwoBone(shoulder,elbow,hand,Vector3.Lerp(hand.position,goal,blend),
                Vector3.Lerp(elbow.position,pole,blend));
            var solved = elbow.rotation;
            HeirloomGrip.AlignArm(hand,palm,0);
            elbow.rotation = Quaternion.Slerp(solved,elbow.rotation,blend);
            WeaponGrip.PoseHand(hand,fingers,palm);
            hand.rotation = Quaternion.Slerp(rest,hand.rotation,blend);
        }

        void Update()
        {
            if (lastPose < 0 || Time.frameCount <= lastPose+1) return;
            lastPose = -1;
            wrap.gameObject.SetActive(false);
            fabric.Stop();
        }

        void OnDestroy()
        {
            if (fabric && fabric.clip) Destroy(fabric.clip);
            if (wrapMesh) Destroy(wrapMesh);
            Destroy(rollMesh);
            Destroy(cloth);
            Destroy(stripe);
            Destroy(core);
        }
    }
}

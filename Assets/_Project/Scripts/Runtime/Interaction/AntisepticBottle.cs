using UnityEngine;

namespace GraveRobbers.Interaction
{
    [DefaultExecutionOrder(-100)]
    public sealed class AntisepticBottle : MonoBehaviour
    {
        internal const float Duration = 2.8f;
        static Material glass, label, cap;
        LootItem item;
        Transform left, right;
        int lastPose = -1;

        void Awake()
        {
            item = GetComponent<LootItem>();
            var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            glass ??= new Material(shader) { color = new Color(.20f,.40f,.29f) };
            label ??= new Material(shader) { color = new Color(.84f,.78f,.59f) };
            cap ??= new Material(shader) { color = new Color(.23f,.17f,.12f) };
            Part(PrimitiveType.Cylinder,"Bottle",new Vector3(0,.115f,0),new Vector3(.095f,.115f,.095f),glass);
            Part(PrimitiveType.Cylinder,"Neck",new Vector3(0,.25f,0),new Vector3(.048f,.035f,.048f),glass);
            Part(PrimitiveType.Cylinder,"Cork",new Vector3(0,.298f,0),new Vector3(.043f,.022f,.043f),cap);
            Part(PrimitiveType.Cube,"Label",new Vector3(0,.12f,-.097f),new Vector3(.09f,.095f,.006f),label);
        }

        void Part(PrimitiveType type,string name,Vector3 position,Vector3 scale,Material material)
        {
            var part = GameObject.CreatePrimitive(type);
            part.name = name;
            part.transform.SetParent(transform,false);
            part.transform.localPosition = position;
            part.transform.localScale = scale;
            if (part.TryGetComponent(out Collider collider)) Destroy(collider);
            if (part.TryGetComponent(out Renderer renderer)) renderer.sharedMaterial = material;
        }

        internal static float Focus(float time) => Mathf.SmoothStep(0,1,Mathf.Min(time/.5f,(Duration-time)/.42f));

        internal void Carry(Transform player, Transform hand, float shoulderHeight, bool offHand)
        {
            if (!hand || !hand.parent || !hand.parent.parent) return;
            Vector3 side = player.right * (offHand ? -1f : 1f);
            Vector3 grip = player.position + player.forward * .33f + side * .22f;
            grip.y = shoulderHeight - .46f;
            Quaternion upright = Quaternion.LookRotation(player.forward, player.up);
            GripBottle(hand, grip, player.forward, -side, side, upright, 1f);
        }

        void GripBottle(Transform hand, Vector3 grip, Vector3 fingers, Vector3 palm, Vector3 side,
            Quaternion rotation, float blend)
        {
            Vector3 wrist = grip + WeaponGrip.WristOffset(hand, fingers, palm);
            Guide(hand, wrist, fingers, palm, side, blend);
            Vector3 bodyCenter = rotation * Vector3.Scale(Vector3.up * .115f, transform.lossyScale);
            item.PlaceAt(Vector3.Lerp(transform.position, grip - bodyCenter, blend),
                Quaternion.Slerp(transform.rotation, rotation, blend));
        }

        internal void Apply(Transform player,float time)
        {
            if (!left || !right || !left.IsChildOf(player))
            {
                var model = player.Find("Character");
                if (!model) return;
                left = CarryGrip.Find(model,"hand.L");
                right = CarryGrip.Find(model,"hand.R");
                if (!left || !right) return;
            }
            float blend = Focus(time);
            float dab = Mathf.Sin(Mathf.Clamp01((time-.55f)/1.65f)*Mathf.PI)*.035f;
            Vector3 side = player.right, forward = player.forward;
            Vector3 shoulders = (left.parent.parent.position + right.parent.parent.position)*.5f;
            Vector3 wrist = shoulders + forward*.40f + side*.10f - Vector3.up*(.18f-dab);
            Guide(left,wrist-side*.12f,forward*.3f-side,Vector3.up,side,blend);
            Vector3 fingers = (forward*.8f+side*.2f).normalized;
            Vector3 palm = Vector3.ProjectOnPlane(-Vector3.up,fingers).normalized;
            Vector3 target = wrist + side*.13f + forward*.025f;
            Quaternion tilt = Quaternion.LookRotation(-Vector3.up,forward) * Quaternion.Euler(0,0,Mathf.Sin(time*2.1f)*7f);
            GripBottle(right,target,fingers,palm,side,tilt,blend);
            lastPose = Time.frameCount;
        }

        static void Guide(Transform hand,Vector3 goal,Vector3 fingers,Vector3 palm,Vector3 side,float blend)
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
        }
    }
}

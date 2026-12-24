using UnityEngine;

namespace GraveRobbers.Interaction
{
    [DefaultExecutionOrder(-100)]
    public sealed class Injector : MonoBehaviour
    {
        internal const float Duration = 1.8f;
        static Material glass, fluid, steel, rubber;
        LootItem item;
        Transform left, right, plunger;

        void Awake()
        {
            item = GetComponent<LootItem>();
            var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            glass ??= new Material(shader) { color = new Color(.70f,.76f,.66f) };
            fluid ??= new Material(shader) { color = new Color(.80f,.56f,.18f) };
            steel ??= new Material(shader) { color = new Color(.62f,.65f,.63f) };
            rubber ??= new Material(shader) { color = new Color(.16f,.17f,.16f) };
            Part(PrimitiveType.Cylinder,"Syringe barrel",new Vector3(0,.14f,0),new Vector3(.027f,.13f,.027f),glass);
            Part(PrimitiveType.Cylinder,"Medicine",new Vector3(0,.14f,0),new Vector3(.028f,.066f,.028f),fluid);
            Part(PrimitiveType.Cylinder,"Needle",new Vector3(0,.303f,0),new Vector3(.003f,.035f,.003f),steel);
            plunger = Part(PrimitiveType.Cylinder,"Plunger",new Vector3(0,-.025f,0),new Vector3(.03f,.018f,.03f),rubber).transform;
            Part(PrimitiveType.Cube,"Thumb rest",new Vector3(0,-.055f,0),new Vector3(.11f,.012f,.018f),steel);
        }

        GameObject Part(PrimitiveType type,string name,Vector3 position,Vector3 scale,Material material)
        {
            var part = GameObject.CreatePrimitive(type);
            part.name = name;
            part.transform.SetParent(transform,false);
            part.transform.localPosition = position;
            part.transform.localScale = scale;
            if (part.TryGetComponent(out Collider collider)) Destroy(collider);
            if (part.TryGetComponent(out Renderer renderer)) renderer.sharedMaterial = material;
            return part;
        }

        internal static float Focus(float time) => Mathf.SmoothStep(0,1,Mathf.Min(time/.24f,(Duration-time)/.4f));

        internal void Inject(Transform player,float time)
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
            Vector3 side = player.right, forward = player.forward;
            Vector3 shoulders = (left.parent.parent.position+right.parent.parent.position)*.5f;
            Vector3 arm = shoulders-side*.23f+forward*.035f-Vector3.up*.025f;
            Guide(left,arm+forward*.12f,forward*.3f+side,Vector3.up,side,blend);
            Vector3 fingers = (-forward*.7f+Vector3.down*.25f+side*.2f).normalized;
            Vector3 palm = Vector3.ProjectOnPlane(side,fingers).normalized;
            float press = Mathf.SmoothStep(0,.035f,Mathf.Clamp01((time-.55f)/.38f));
            Vector3 target = arm + forward*(.055f-press);
            Guide(right,target,fingers,palm,-side,blend);
            Quaternion angle = Quaternion.LookRotation(forward,side)*Quaternion.Euler(90,0,0);
            item.PlaceAt(Vector3.Lerp(transform.position,target,blend),Quaternion.Slerp(transform.rotation,angle,blend));
            plunger.localPosition = new Vector3(0,-.025f-press,0);
        }

        static void Guide(Transform hand,Vector3 goal,Vector3 fingers,Vector3 palm,Vector3 side,float blend)
        {
            var elbow = hand.parent;
            var shoulder = elbow.parent;
            Quaternion rest = hand.rotation;
            Vector3 pole = shoulder.position+side*.3f-Vector3.up*.38f;
            WeaponGrip.SolveTwoBone(shoulder,elbow,hand,Vector3.Lerp(hand.position,goal,blend),
                Vector3.Lerp(elbow.position,pole,blend));
            var solved = elbow.rotation;
            HeirloomGrip.AlignArm(hand,palm,0);
            elbow.rotation = Quaternion.Slerp(solved,elbow.rotation,blend);
            WeaponGrip.PoseHand(hand,fingers,palm);
            hand.rotation = Quaternion.Slerp(rest,hand.rotation,blend);
        }
    }
}

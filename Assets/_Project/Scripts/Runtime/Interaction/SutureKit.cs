using UnityEngine;

namespace GraveRobbers.Interaction
{
    [DefaultExecutionOrder(-100)]
    public sealed class SutureKit : MonoBehaviour
    {
        internal const float Duration = 4.2f;
        static Material pouch, linen, steel;
        LootItem item;
        Transform needle, left, right;

        void Awake()
        {
            item = GetComponent<LootItem>();
            var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            pouch ??= new Material(shader) { color = new Color(.28f,.19f,.14f) };
            linen ??= new Material(shader) { color = new Color(.75f,.67f,.48f) };
            steel ??= new Material(shader) { color = new Color(.48f,.52f,.51f) };
            Part(PrimitiveType.Cube,"Suture pouch",new Vector3(0,.06f,0),new Vector3(.20f,.11f,.15f),pouch);
            Part(PrimitiveType.Cube,"Linen wrap",new Vector3(0,.122f,0),new Vector3(.16f,.025f,.11f),linen);
            needle = Part(PrimitiveType.Cylinder,"Needle",new Vector3(.105f,.135f,0),new Vector3(.008f,.065f,.008f),steel).transform;
            needle.localRotation = Quaternion.Euler(0,0,90);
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

        internal static float Focus(float time) => Mathf.SmoothStep(0,1,Mathf.Min(time/.55f,(Duration-time)/.48f));

        internal void Stitch(Transform player,float time)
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
            float motion = Mathf.Sin(time*8.5f)*.022f;
            Vector3 side = player.right, forward = player.forward;
            Vector3 shoulders = (left.parent.parent.position + right.parent.parent.position)*.5f;
            Vector3 wound = shoulders + forward*.40f + side*.08f - Vector3.up*.19f;
            Guide(left,wound-side*.13f,forward*.24f-side,Vector3.up,side,blend);
            Vector3 fingers = (forward*.8f+side*.2f).normalized;
            Vector3 palm = Vector3.ProjectOnPlane(-Vector3.up,fingers).normalized;
            Vector3 target = wound + side*(.10f+motion) + forward*.015f;
            Guide(right,target,fingers,palm,-side,blend);
            Quaternion turn = Quaternion.LookRotation(forward,Vector3.up)*Quaternion.Euler(0,0,Mathf.Sin(time*8.5f)*12);
            item.PlaceAt(Vector3.Lerp(transform.position,target,blend),Quaternion.Slerp(transform.rotation,turn,blend));
            needle.localRotation = Quaternion.Euler(0,0,90+Mathf.Sin(time*8.5f)*18);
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
    }
}

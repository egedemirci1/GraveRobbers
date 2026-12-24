using UnityEngine;

namespace GraveRobbers.Interaction
{
    [DefaultExecutionOrder(-100)]
    public sealed class Painkiller : MonoBehaviour
    {
        internal const float Duration = 1.55f;
        static Material caseMat, foil, tablet;
        LootItem item;
        Transform right;

        void Awake()
        {
            item = GetComponent<LootItem>();
            var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            caseMat ??= new Material(shader) { color = new Color(.30f,.34f,.30f) };
            foil ??= new Material(shader) { color = new Color(.73f,.73f,.65f) };
            tablet ??= new Material(shader) { color = new Color(.76f,.56f,.34f) };
            Part(PrimitiveType.Cube,"Tablet tin",new Vector3(0,.055f,0),new Vector3(.20f,.075f,.15f),caseMat);
            Part(PrimitiveType.Cube,"Foil label",new Vector3(0,.096f,-.077f),new Vector3(.13f,.035f,.006f),foil);
            for (int i=0;i<3;i++) Part(PrimitiveType.Cylinder,"Tablet",new Vector3(-.055f+i*.055f,.101f,.015f),new Vector3(.018f,.008f,.018f),tablet);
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

        internal static float Focus(float time) => Mathf.SmoothStep(0,1,Mathf.Min(time/.2f,(Duration-time)/.32f));

        internal void Take(Transform player,float time)
        {
            if (!right || !right.IsChildOf(player))
            {
                var model = player.Find("Character");
                if (!model) return;
                right = CarryGrip.Find(model,"hand.R");
                if (!right) return;
            }
            float blend = Focus(time);
            var head = CarryGrip.Find(player.Find("Character"),"head");
            Vector3 mouth = head ? head.position - Vector3.up*.06f : player.position+Vector3.up*1.48f+player.forward*.13f;
            Vector3 fingers = player.forward;
            Vector3 palm = -player.forward;
            Quaternion rest = right.rotation;
            var elbow = right.parent;
            var shoulder = elbow.parent;
            Vector3 pole = shoulder.position+player.right*.3f-Vector3.up*.38f;
            WeaponGrip.SolveTwoBone(shoulder,elbow,right,Vector3.Lerp(right.position,mouth,blend),
                Vector3.Lerp(elbow.position,pole,blend));
            var solved = elbow.rotation;
            HeirloomGrip.AlignArm(right,palm,0);
            elbow.rotation = Quaternion.Slerp(solved,elbow.rotation,blend);
            WeaponGrip.PoseHand(right,fingers,palm);
            right.rotation = Quaternion.Slerp(rest,right.rotation,blend);
            Quaternion tilt = Quaternion.LookRotation(player.forward,player.up)*Quaternion.Euler(0,0,Mathf.Sin(time*4)*5);
            item.PlaceAt(Vector3.Lerp(transform.position,mouth,blend),Quaternion.Slerp(transform.rotation,tilt,blend));
        }
    }
}

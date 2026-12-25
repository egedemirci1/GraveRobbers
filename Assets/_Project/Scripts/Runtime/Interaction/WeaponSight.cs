using GraveRobbers.World;
using UnityEngine;

namespace GraveRobbers.Interaction
{
    // The weapon models face local -Z. The sight moves with the barrel and recoil.
    internal sealed class WeaponSight : MonoBehaviour
    {
        Mesh mesh;
        Material finish;

        internal static float Height(LootItem gun) => gun.CarryBox.center.y +
            gun.CarryBox.size.y*.5f + (CarryGrip.IsM107(gun) ? .061f : .012f);

        internal void Build(LootItem gun)
        {
            if (mesh || !gun.CarryBox) return;
            var source = GetComponentInChildren<MeshRenderer>(true);
            if (!source || !source.sharedMaterial) return;
            var model = new RouteMesh();
            const Surface metal = Surface.Turf;
            if (CarryGrip.IsM107(gun))
            {
                const int segments = 64;
                for (int i=0;i<segments;i++)
                {
                    Vector3 u = Quaternion.Euler(0,0,i*360f/segments)*Vector3.right;
                    Vector3 v = Quaternion.Euler(0,0,(i+1)*360f/segments)*Vector3.right;
                    Vector3 back = Vector3.forward*.29f, front = Vector3.forward*.15f;
                    Vector3 a = u*.043f, b = v*.043f, c = u*.054f, d = v*.054f;
                    model.Quad(back+a,back+c,back+d,back+b,metal);
                    model.Quad(front+b,front+d,front+c,front+a,metal);
                    model.Quad(front+c,front+d,back+d,back+c,metal);
                    model.Quad(back+a,back+b,front+b,front+a,metal);
                }
                AddMount(model, gun, .17f, -.041f, .029f, .042f);
                AddMount(model, gun, .27f, -.041f, .029f, .042f);
                model.Box(new(0,-.061f,.22f),new(.036f,.024f,.15f),metal);
                model.Box(new(0,.058f,.21f),new(.028f,.018f,.03f),metal);
            }
            else
            {
                float rear = Mathf.Min(gun.rightPalm.z,gun.CarryBox.center.z+gun.CarryBox.size.z*.4f);
                float front = Mathf.Lerp(rear,gun.flashPoint.z,.77f);
                AddMount(model, gun, rear, -.009f, .027f, .025f);
                AddMount(model, gun, front, -.014f, .011f, .018f);
                model.Box(new(0,-.012f,rear),new(.026f,.009f,.022f),metal);
                for (int side=-1;side<=1;side+=2)
                    model.Box(new(side*.009f,-.004f,rear),new(.008f,.008f,.015f),metal);
                model.Box(new(0,-.009f,front),new(.004f,.018f,.009f),metal);
            }
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            finish = shader ? new Material(shader) : new Material(source.sharedMaterial);
            if (finish.HasProperty("_BaseColor")) finish.SetColor("_BaseColor",new Color(.035f,.039f,.045f));
            model.Create(transform,"Weapon sights",new[]{finish},false);
            var sight = transform.GetChild(transform.childCount-1);
            sight.localPosition = new(gun.flashPoint.x,Height(gun),0);
            sight.gameObject.layer = gameObject.layer;
            mesh = sight.GetComponent<MeshFilter>().sharedMesh;
        }

        static void AddMount(RouteMesh model, LootItem gun, float z, float top, float width, float depth)
        {
            float axis = Height(gun);
            // Extend the support to the receiver or barrel, below the sight line.
            float foot = Mathf.Clamp(gun.flashPoint.y - axis - .012f, top - .14f, top - .012f);
            model.Box(new Vector3(0f, (top + foot) * .5f, z), new Vector3(width, top - foot, depth), Surface.Turf);
        }

        void OnDestroy()
        {
            if (mesh) Destroy(mesh);
            if (finish) Destroy(finish);
        }
    }
}

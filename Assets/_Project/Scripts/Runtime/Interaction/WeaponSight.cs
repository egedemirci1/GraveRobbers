using GraveRobbers.World;
using UnityEngine;

namespace GraveRobbers.Interaction
{
    // The base meshes provide their iron sights. Only the M107 needs an optic.
    internal sealed class WeaponSight : MonoBehaviour
    {
        Mesh mesh;
        Material finish;

        internal static float Height(LootItem gun) => gun.CarryBox.center.y +
            gun.CarryBox.size.y*.5f + (CarryGrip.IsM107(gun) ? .050f : 0f);

        internal void Build(LootItem gun)
        {
            if (mesh || !gun.CarryBox || !CarryGrip.IsM107(gun)) return;
            var source = GetComponentInChildren<MeshRenderer>(true);
            if (!source || !source.sharedMaterial) return;
            var model = new RouteMesh();
            const Surface metal = Surface.Turf;
            const int segments = 48;
            for (int i=0;i<segments;i++)
            {
                Vector3 u = Quaternion.Euler(0,0,i*360f/segments)*Vector3.right;
                Vector3 v = Quaternion.Euler(0,0,(i+1)*360f/segments)*Vector3.right;
                Vector3 back = Vector3.forward*.225f, front = Vector3.back*.065f;
                Vector3 a = u*.037f, b = v*.037f, c = u*.046f, d = v*.046f;
                model.Quad(back+a,back+c,back+d,back+b,metal);
                model.Quad(front+b,front+d,front+c,front+a,metal);
                model.Quad(front+c,front+d,back+d,back+c,metal);
                model.Quad(back+a,back+b,front+b,front+a,metal);
            }
            model.Box(new(0,-.070f,.075f),new(.038f,.028f,.21f),metal);
            model.Box(new(0,-.045f,.01f),new(.034f,.027f,.036f),metal);
            model.Box(new(0,-.045f,.15f),new(.034f,.027f,.036f),metal);
            model.Box(new(0,.049f,.09f),new(.025f,.013f,.025f),metal);
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            finish = shader ? new Material(shader) : new Material(source.sharedMaterial);
            if (finish.HasProperty("_BaseColor")) finish.SetColor("_BaseColor",new Color(.035f,.039f,.045f));
            model.Create(transform,"M107 optic",new[]{finish},false);
            var sight = transform.GetChild(transform.childCount-1);
            sight.localPosition = new(gun.flashPoint.x,Height(gun),0);
            sight.gameObject.layer = gameObject.layer;
            mesh = sight.GetComponent<MeshFilter>().sharedMesh;
        }

        void OnDestroy()
        {
            if (mesh) Destroy(mesh);
            if (finish) Destroy(finish);
        }
    }
}

using System.Collections.Generic;
using UnityEngine;

namespace GraveRobbers.World
{
    // Bake material regions and bind-space coordinates on a private mesh.
    // This keeps the stains attached to the moving skin without changing the player assets.
    internal sealed class ZombieSkin
    {
        static readonly int NightStrength = Shader.PropertyToID("_NightStrength");
        readonly Mesh mesh;
        readonly Material material;
        static readonly int[] Clothes = { 0x465965,0x66362d,0x6b6743,0x385648,0x48404e,0x806048 };

        public ZombieSkin(SkinnedMeshRenderer renderer,int variant)
        {
            mesh = Object.Instantiate(renderer.sharedMesh);
            var slots = renderer.sharedMaterials;
            var vertices = mesh.vertices;
            var colors = new Color32[vertices.Length];
            var faces = new List<int>();
            float eye = 2.43f;
            for (int i=0;i<slots.Length;i++)
            {
                if (slots[i].name!="eyes") continue;
                var bounds = mesh.GetSubMesh(i).bounds;
                eye = bounds.center.y;
            }
            for (int i=0;i<slots.Length;i++)
            {
                string part = slots[i].name;
                int color = part switch
                {
                    "skin" => 0x949579,
                    "tshirt" or "cardigan" => Clothes[variant%Clothes.Length],
                    "pants" => variant%2==0 ? 0x43413a : 0x353941,
                    "eyes" => 0xffca70,
                    "eyes_white" => 0x291518,
                    "mouth" => 0x250f0c,
                    _ => 0x282121
                };
                byte kind = part=="eyes" ? (byte)255 : part=="skin" ? (byte)160 : (byte)0;
                var triangles = mesh.GetTriangles(i);
                faces.AddRange(triangles);
                foreach (int j in triangles)
                    colors[j] = new Color32((byte)(color>>16),(byte)(color>>8),(byte)color,kind);
            }
            for (int i=0;i<vertices.Length;i++)
            {
                ref Vector3 v = ref vertices[i];
                if (v.z<.115f || v.y<eye-.22f) continue;
                // Hollow the cheeks, open the jaw and widen the glazed eyes.
                float jaw = Mathf.Clamp01((eye-.073f-v.y)*26);
                v.x *= 1-.15f*jaw;
                v.y -= jaw*.038f;
                if (colors[i].a==255)
                {
                    v.y = eye+(v.y-eye)*1.45f;
                    v.z += .003f;
                }
            }
            mesh.vertices = vertices;
            mesh.SetUVs(2,vertices);
            mesh.colors32 = colors;
            mesh.subMeshCount = 1;
            mesh.SetTriangles(faces,0);
            material = new Material(Resources.Load<Shader>("GraveDecay"));
            material.SetFloat("_Variant",variant);
            material.SetFloat("_Eye",eye);
            renderer.sharedMesh = mesh;
            renderer.sharedMaterials = new[]{material};
            renderer.localBounds = new Bounds(Vector3.up*1.26f,Vector3.one*3.3f);
            foreach (var curl in new[]{"CarryCurlL","CarryCurlR"})
            {
                int index = mesh.GetBlendShapeIndex(curl);
                if (index>=0) renderer.SetBlendShapeWeight(index,46);
            }
        }

        float impact;
        float night = -1;
        internal void Impact(float amount)
        {
            if (impact == amount) return;
            impact = amount;
            material.SetFloat("_Impact",amount);
        }

        internal void SetNight(float amount)
        {
            amount = Mathf.Clamp01(amount);
            if (Mathf.Abs(night-amount)<.01f) return;
            night = amount;
            material.SetFloat(NightStrength,amount);
        }

        internal void Dispose()
        {
            Object.Destroy(mesh);
            Object.Destroy(material);
        }
    }
}

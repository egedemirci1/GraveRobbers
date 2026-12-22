#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace GraveRobbers.Interaction
{
    internal sealed partial class GraveChest
    {
        Mesh sparks;
        MeshRenderer sparkRenderer;
        Texture2D sprite;
        Light bounce;
        Transform emblem;
        readonly List<Vector3> vertices=new(512);
        readonly List<Vector2> uv=new(512);
        readonly List<Color> colors=new(512);
        readonly List<int> indices=new(768);
        Vector3 right,up;
        bool finished;

        void InitEffects()
        {
            var node=Child(transform,"Dust and glints",Vector3.zero);
            sparks=new Mesh{name="Opening sparks"};
            sparks.MarkDynamic();
            meshes.Add(sparks);
            node.gameObject.AddComponent<MeshFilter>().sharedMesh=sparks;
            sparkRenderer=node.gameObject.AddComponent<MeshRenderer>();
            sparkRenderer.shadowCastingMode=ShadowCastingMode.Off;
            sparkRenderer.receiveShadows=false;
            var particle=new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"));
            finishes.Add(particle);
            particle.SetFloat("_Surface",1);
            particle.SetFloat("_Blend",2);
            particle.SetFloat("_SrcBlend",(float)BlendMode.SrcAlpha);
            particle.SetFloat("_DstBlend",(float)BlendMode.One);
            particle.SetFloat("_ZWrite",0);
            particle.SetFloat("_Cull",0);
            particle.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            particle.renderQueue=3000;
            sprite=new Texture2D(64,64,TextureFormat.RGBA32,false){name="Soft glint",wrapMode=TextureWrapMode.Clamp};
            for(int y=0;y<64;y++)
            for(int x=0;x<64;x++)
            {
                float d=new Vector2(x-31.5f,y-31.5f).magnitude/31.5f;
                sprite.SetPixel(x,y,new Color(1,1,1,Mathf.Pow(Mathf.Clamp01(1-d*d),3)));
            }
            sprite.Apply(false,true);
            particle.SetTexture("_BaseMap",sprite);
            sparkRenderer.sharedMaterial=particle;
            sparkRenderer.enabled=false;
            if(!Ornate) return;
            bounce=Child(transform,"Reflected light",new(0,.42f,-.04f)).gameObject.AddComponent<Light>();
            bounce.type=LightType.Point;
            bounce.range=1.35f;
            bounce.shadows=LightShadows.None;
            bounce.color=Magic?new(.39f,.83f,1):new(1,.55f,.14f);
            bounce.enabled=false;
            if (!Magic) return;
            emblem=Child(transform,"Throwing axe sigil",Vector3.zero);
            var crest=new ChestMesh();
            var glow=Finish(0x94eafa);
            glow.EnableKeyword("_EMISSION");
            glow.SetColor("_EmissionColor",new Color(.19f,1.35f,1.8f));
            crest.Ring(glow,Vector3.zero,.086f,.0017f,24);
            crest.Ring(highlight,Vector3.zero,.079f,.0016f,12);
            AxeMark(crest,glow,Vector3.zero,1.07f);
            meshes.Add(crest.Apply(emblem));
            emblem.gameObject.SetActive(false);
        }

        void DisposeEffects()
        {
            if(sprite) Destroy(sprite);
        }

        void Glow(Vector3 p,Vector3 x,Vector3 y,Color color)
        {
            int n=vertices.Count;
            vertices.Add(p-x-y); vertices.Add(p-x+y); vertices.Add(p+x+y); vertices.Add(p+x-y);
            uv.Add(Vector2.zero); uv.Add(Vector2.up); uv.Add(Vector2.one); uv.Add(Vector2.right);
            for(int i=0;i<4;i++) colors.Add(color);
            indices.Add(n); indices.Add(n+1); indices.Add(n+2);
            indices.Add(n); indices.Add(n+2); indices.Add(n+3);
        }

        void Spot(Vector3 p,float r,Color c) => Glow(p,right*r,up*r,c);

        void ShowEffects(float time,float delay)
        {
            if(time<=0 || time>=Duration+.44f)
            {
                if(!finished)
                {
                    sparkRenderer.enabled=false;
                    if(bounce) bounce.enabled=false;
                    if(emblem) emblem.gameObject.SetActive(false);
                    finished=true;
                }
                return;
            }
            finished=false;
            var camera=Camera.main;
            if(!camera) return;
            right=transform.InverseTransformDirection(camera.transform.right);
            up=transform.InverseTransformDirection(camera.transform.up);
            vertices.Clear(); indices.Clear(); colors.Clear(); uv.Clear();
            float age=time-delay;
            float flash=Smooth(-.07f,.08f,age)*(1-Smooth(.08f,.42f,age));
            var tint=tier switch
            {
                ChestTier.Wood => new Color(.75f,.48f,.28f),
                ChestTier.Iron => new Color(.84f,.91f,1),
                ChestTier.Gilded => new Color(1,.62f,.14f),
                _ => new Color(.19f,.78f,1)
            };
            if(Ornate)
            {
                float energy=Smooth(.02f,delay,time)*(1-Smooth(.08f,Duration-delay+.2f,age));
                bounce.enabled=energy>.01f;
                bounce.intensity=energy*(Magic?.34f:.22f);
                Glow(new(0,.243f,-.205f),Vector3.right*.34f,Vector3.up*.022f,
                    new Color(tint.r,tint.g,tint.b,energy));
                if(Magic && age<.06f)
                    Spot(new(0,.36f,0),.125f,new Color(1,.18f,.035f,energy));
                Spot(new(0,.306f,0),.32f,new Color(tint.r,tint.g,tint.b,flash*.67f));
                if(Magic)
                {
                    var focus=transform.InverseTransformPoint(lid.TransformPoint(0,-.022f,-.192f));
                    float rise=Smooth(.96f,1.55f,time);
                    float pulse=rise*(1-Smooth(1.85f,2.19f,time));
                    emblem.gameObject.SetActive(pulse>.001f);
                    emblem.localPosition=new(0,.275f+.24f*rise,-.055f);
                    emblem.localScale=Vector3.one*pulse;
                    emblem.localRotation=Quaternion.Euler(-48*rise,0,0);
                    Spot(emblem.localPosition,.145f,new Color(.1f,.54f,1,pulse*.62f));
                    Spot(focus,.098f,new Color(.16f,.72f,1,pulse));
                    Glow(focus,right*.12f,up*.006f,new Color(.8f,1,1,pulse));
                    for(int n=0;n<9 && age>0 && age<.48f;n++)
                    {
                        float a=n*2.4f;
                        float u=age/.48f;
                        var shard=new Vector3(Mathf.Cos(a)*.18f*u,.35f+.47f*u-.58f*u*u,Mathf.Sin(a)*.14f*u);
                        Glow(shard,right*.012f,up*.024f,new Color(1,.18f,.04f,1-u));
                    }
                }
            }
            int count=8+Rank*6;
            for(int i=0;i<count;i++)
            {
                float a=i*2.39996f;
                float t=(age-(i%5)*.027f)/(.51f+.105f*Rank+.056f*(i%4));
                if(t<=0 || t>=1) continue;
                float fade=Mathf.Sin(t*Mathf.PI);
                Vector3 radial=new(Mathf.Cos(a),0,Mathf.Sin(a));
                var p=new Vector3(.21f*radial.x,.262f,.12f*radial.z)+radial*(.12f*t);
                p.y+=Ornate ? (.22f+.052f*(i%6))*t : (.075f+.018f*(i%4))*fade;
                tint.a=fade*(Rank==0?.22f:.92f);
                if(Rank==0) Spot(p,.021f+t*.026f,tint);
                else
                {
                    Spot(p,.024f,tint);
                    Glow(p,right*.004f,up*(.012f+.015f*fade),new Color(1,1,.85f,fade));
                    if(Ornate && i%3==0) Glow(p,right*.022f,up*.004f,tint);
                }
            }
            sparks.Clear();
            sparks.SetVertices(vertices);
            sparks.SetUVs(0,uv);
            sparks.SetColors(colors);
            sparks.SetTriangles(indices,0);
            sparkRenderer.enabled=indices.Count!=0;
        }
    }
}
#endif

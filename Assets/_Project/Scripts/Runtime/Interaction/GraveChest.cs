#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEngine;

namespace GraveRobbers.Interaction
{
    internal enum ChestTier { Wood, Iron, Gilded, Sealed }

    internal sealed partial class GraveChest : MonoBehaviour
    {
        readonly List<Mesh> meshes = new();
        readonly List<Material> finishes = new();
        Material plank,stain,trim,highlight,iron,lining,wax;
        Texture2D grain;
        Transform lid, seal;
        readonly List<Transform> latches = new();
        ChestTier tier;
        bool Ornate => tier>=ChestTier.Gilded;
        bool Magic => tier==ChestTier.Sealed;
        int Rank => (int)tier;
        float Crown => tier switch { ChestTier.Wood=>.015f, ChestTier.Iron=>.036f, _=>.046f };
        float bandOffset;
        // Leave room for the watch below the closed lid. The quilt tops sit 8.5 mm above the seams.
        internal const float Bed = .1885f;
        Transform Child(Transform parent,string label,Vector3 position)
        {
            var child=new GameObject(label).transform;
            child.SetParent(parent,false);
            child.localPosition=position;
            return child;
        }

        Material Finish(int rgb,float metal=0,float gloss=.18f)
        {
            var mat=new Material(Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard"));
            mat.color=new Color32((byte)(rgb>>16),(byte)(rgb>>8),(byte)rgb,255);
            mat.SetFloat("_Metallic",metal);
            mat.SetFloat("_Smoothness",gloss);
            finishes.Add(mat);
            return mat;
        }

        internal void Build(ChestTier quality)
        {
            tier=quality;
            bandOffset=Ornate ? .218f : .201f;
            grain=WoodGrain();
            plank=Finish(new[]{0xb5713e,0x80472d,0x7c3024,0x37254e}[Rank]);
            stain=Finish(new[]{0x89502b,0x572f20,0x5c231d,0x241832}[Rank]);
            plank.mainTexture=stain.mainTexture=grain;
            trim=Finish(new[]{0xc59454,0x55616c,0xcb8833,0xb57738}[Rank],Rank==0?0:.38f,.36f);
            highlight=Finish(new[]{0xd3ac71,0x9aa6af,0xffda80,0xffcb73}[Rank],.28f,.38f);
            iron=Finish(0x28242a,.36f,.3f);
            lining=Finish(Magic ? 0x341c3f : 0x561922);
            wax=Finish(0xb71932);
            lid=Child(transform,"Barrel lid",new(0,.24f,.192f));
            BuildBody();
            BuildLid();
            BuildHardware();
            InitEffects();
        }

        void BuildBody()
        {
            var b=new ChestMesh();
            b.Block(iron,new(0,.016f,0),new(.593f,.029f,.397f),.006f);
            b.Block(stain,new(0,.098f,0),new(.569f,.153f,.365f));
            b.Block(lining,new(0,.172f,0),new(.55f,.016f,.35f),.007f);
            var piping=Finish(Magic ? 0x805491 : 0x993a40);
            for(int row=-1;row<=1;row++)
            for(int col=-2;col<=2;col++)
            {
                Vector3 p=new(col*.106f,Bed-.0085f,row*.108f);
                b.Block(piping,p,new(.104f,.012f,.106f),.009f);
                b.Block(lining,p+Vector3.up*.004f,new(.098f,.009f,.100f),.011f);
                if(row<1 && col<2)
                {
                    var stud=p+new Vector3(.053f,.003f,.054f);
                    b.Rod(Ornate?trim:piping,stud-Vector3.up*.004f,stud+Vector3.up*.004f,.005f);
                }
            }
            foreach(int s in new[]{-1,1})
            {
                for(int j=0;j<4;j++)
                {
                    var mat=j%2==0?plank:stain;
                    b.Block(mat,new(0,.05f+.051f*j,s*.182f),new(.576f,.05f,.017f));
                    b.Block(mat,new(s*.281f,.05f+.051f*j,0),new(.02f,.05f,.363f));
                }
                b.Block(trim,new(0,.231f,s*.183f),new(.58f,.014f,.018f));
                b.Block(trim,new(s*.282f,.231f,0),new(.017f,.014f,.365f));
                float x=s*bandOffset;
                b.Block(trim,new(x,.128f,-.194f),new(.039f,.217f,.012f));
                for(int j=0;j<4;j++)
                    b.Rod(highlight,new(x,.055f+.05f*j,-.198f),new(x,.055f+.05f*j,-.204f),.005f);
                b.Rod(iron,new(x-.039f,.24f,.19f),new(x+.039f,.24f,.19f),.012f);
                b.Block(iron,new(s*.294f,.14f,0),new(.01f,.05f,.136f));
                b.Rod(trim,new(s*.3f,.126f,-.07f),new(s*.3f,.126f,.07f),.008f);
                if(!Ornate) continue;
                foreach(int z in new[]{-1,1})
                {
                    b.Block(trim,new(s*.27f,.047f,z*.169f),new(.061f,.066f,.062f),.008f);
                    b.Block(trim,new(s*.286f,.132f,z*.185f),new(.022f,.192f,.023f));
                }
                b.Block(highlight,new(0,.033f,s*.193f),new(.58f,.006f,.005f));
            }
            meshes.Add(b.Apply(Child(transform,"Coffer",Vector3.zero)));
        }

        float Roof(float z) => .028f+Crown*(1-z*z/(.19f*.19f));

        void BuildLid()
        {
            var b=new ChestMesh();
            b.Block(iron,new(0,.012f,-.192f),new(.584f,.023f,.382f),.005f);
            b.Block(lining,new(0,-.001f,-.192f),new(.534f,.008f,.337f));
            foreach(int side in new[]{-1,1})
            {
                var inset = Ornate?trim:stain;
                for(int j=-12;j<=12;j++)
                {
                    var stitch=new Vector3(j*.018f,-.0056f,-.192f+side*.137f);
                    b.Rod(Ornate?highlight:trim,stitch-Vector3.right*.005f,stitch+Vector3.right*.005f,.0012f,5);
                }
                b.Block(inset,new(0,-.006f,-.192f+side*.151f),new(.502f,.003f,.005f));
                b.Block(inset,new(side*.249f,-.006f,-.192f),new(.005f,.003f,.305f));
                foreach(int corner in new[]{-1,1})
                    b.Block(inset,new(.243f*side,-.007f,-.192f+corner*.145f),new(.022f,.004f,.022f),.002f,0,45);
            }
            const int slats=9;
            for(int i=0;i<slats;i++)
            {
                float z0=-.19f+i*.38f/slats, z1=z0+.38f/slats;
                float y0=Roof(z0),y1=Roof(z1);
                float pitch=-Mathf.Atan2(y1-y0,z1-z0)*Mathf.Rad2Deg;
                float depth=Vector2.Distance(new(z0,y0),new(z1,y1));
                float z=(z0+z1)*.5f-.192f;
                float y=(y0+y1)*.5f;
                b.Block(stain,new(0,y*.5f,z),new(.573f,y-.009f,.043f));
                b.Block(i%3==1 ? stain : plank,new(0,y,z),new(.58f,.012f,depth-.0006f),.0018f,pitch);
                foreach(int sign in new[]{-1,1})
                {
                    float x=sign*bandOffset;
                    if(tier==ChestTier.Wood)
                    {
                        for(int cord=-1;cord<=1;cord++)
                        {
                            float u=x+cord*.009f;
                            b.Rod(cord==0?highlight:trim,new(u,y0+.009f,z0-.192f),
                                new(u,y1+.009f,z1-.192f),.005f);
                        }
                        continue;
                    }
                    b.Block(trim,new(x,y+.011f,z),new(.041f,.012f,depth+.002f),.001f,pitch);
                    if (i%2==0) b.Rod(highlight,new(x,y+.015f,z),new(x,y+.023f,z),.006f);
                    if(!Ornate) continue;
                    b.Block(trim,new(sign*.282f,y+.009f,z),new(.019f,.012f,depth+.002f),.001f,pitch);
                    b.Block(highlight,new(sign*.193f,y+.009f,z),new(.005f,.005f,depth+.001f),.0007f,pitch);
                }
            }
            if(Ornate) Inlay(b);
            meshes.Add(b.Apply(lid));
        }

        void Inlay(ChestMesh b)
        {
            foreach(int s in new[]{-1,1})
            {
                foreach(int j in new[]{-1,1})
                {
                    Vector3 p=new(.185f*s,Roof(.12f)+.011f,-.192f+.12f*j);
                    b.Rod(highlight,p,new(.104f*s,p.y,p.z),.003f);
                    b.Rod(highlight,p,new(.126f*s,Roof(.06f)+.012f,-.192f+.06f*j),.003f);
                    b.Block(highlight,new(.137f*s,Roof(.085f)+.012f,-.192f+.085f*j),
                        new(.018f,.006f,.018f),.001f,0,45);
                }
            }
            var c=new Vector3(0,Roof(0)+.007f,-.192f);
            b.Block(trim,c,new(.124f,.008f,.124f),.008f,0,45);
            b.Block(iron,c+Vector3.up*.004f,new(.108f,.006f,.108f),.006f,0,45);
            b.Ring(highlight,c+Vector3.up*.009f,.05f,.003f);
            if(!Magic) b.Block(highlight,c+Vector3.up*.012f,new(.044f,.012f,.044f),.005f,0,45);
            else
            {
                seal=Child(lid,"Wax seal",c+Vector3.up*.012f);
                var stamp=new ChestMesh();
                stamp.Rod(wax,Vector3.down*.006f,Vector3.up*.008f,.044f,14);
                stamp.Ring(trim,Vector3.up*.01f,.033f,.002f);
                AxeMark(stamp,highlight,Vector3.up*.012f,.48f);
                meshes.Add(stamp.Apply(seal));
            }
        }

        static void AxeMark(ChestMesh b,Material mat,Vector3 at,float scale)
        {
            b.Rod(mat,at+new Vector3(-.04f,0,-.045f)*scale,at+new Vector3(.027f,0,.046f)*scale,.006f*scale);
            var eye=at+new Vector3(.019f,0,.035f)*scale;
            b.Block(mat,eye,new Vector3(.032f,.01f,.021f)*scale,.002f,0,36);
            for(int i=0;i<7;i++)
            {
                float t=i/6f;
                var offset=Quaternion.Euler(0,36,0)*new Vector3(.01f+.03f*t,0,-.004f*t);
                b.Block(mat,eye+offset*scale,new Vector3(.006f,.01f,.018f+.038f*t*t)*scale,.0006f,0,36);
            }
        }

        void OnDestroy()
        {
            foreach(var mesh in meshes) if(mesh) Destroy(mesh);
            foreach(var finish in finishes) if(finish) Destroy(finish);
            if(grain) Destroy(grain);
            DisposeEffects();
        }
    }
}
#endif

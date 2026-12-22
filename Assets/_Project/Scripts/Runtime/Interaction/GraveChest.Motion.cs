#if UNITY_EDITOR
using UnityEngine;

namespace GraveRobbers.Interaction
{
    internal sealed partial class GraveChest
    {
        static readonly float[] Delays={.18f,.42f,.50f,.55f};
        static readonly float[] Durations={.85f,1.25f,1.35f,1.85f};
        float previousTime=-1, previousAngle;
        internal float Duration => Durations[Rank];

        internal static Texture2D WoodGrain()
        {
            var tex=new Texture2D(256,128,TextureFormat.RGB24,true){name="Sawn oak"};
            var pixels=new Color32[256*128];
            var rng=new System.Random(141);
            for(int i=0;i<pixels.Length;i++)
            {
                float x=(i%256)/256f,z=(i/256)/128f;
                float y=z+.046f*Mathf.PerlinNoise(4*x,6*z);
                float v=.65f+.34f*Mathf.PerlinNoise(x*4,y*65)+.06f*(float)rng.NextDouble();
                v-=.17f*Mathf.Pow(Mathf.Abs(Mathf.Sin(y*120)),14);
                pixels[i]=new Color(v,v,v);
            }
            tex.SetPixels32(pixels);
            tex.Apply(true,true);
            return tex;
        }

        void BuildHardware()
        {
            int count=tier==ChestTier.Gilded?2:1;
            for(int i=0;i<count;i++)
            {
                float x=count==1?0:(i==0?-.125f:.125f);
                var latch=Child(lid,"Clasp",new(x,.024f,-.389f));
                var b=new ChestMesh();
                if(tier==ChestTier.Iron)
                {
                    var guides=new ChestMesh();
                    foreach(int side in new[]{-1,1})
                    {
                        float u=side*.063f;
                        guides.Block(trim,new(u,.014f,-.39f),new(.042f,.041f,.021f),.004f);
                        guides.Block(iron,new(u,-.002f,-.407f),new(.028f,.042f,.04f),.005f);
                        guides.Rod(highlight,new(u,.022f,-.40f),new(u,.022f,-.406f),.005f);
                    }
                    meshes.Add(guides.Apply(Child(lid,"Bolt guides",Vector3.zero)));
                    b.Rod(highlight,new(-.106f,-.026f,-.018f),new(.106f,-.026f,-.018f),.014f);
                    b.Block(trim,new(.092f,-.043f,-.019f),new(.021f,.046f,.026f));
                }
                else
                {
                    b.Block(Ornate?trim:iron,new(0,-.042f,0),new(.061f,.094f,.017f),.004f);
                    b.Rod(highlight,new(-.038f,0,0),new(.038f,0,0),.009f);
                    b.Rod(Ornate?iron:trim,new(0,-.052f,-.008f),new(0,-.052f,-.014f),.012f);
                    b.Block(Ornate?iron:trim,new(0,-.066f,-.011f),new(.011f,.022f,.005f));
                }
                meshes.Add(b.Apply(latch));
                latches.Add(latch);
            }

            if(!Magic) return;
            // Five reliefs on the inside of the lid, with the axe at the centre.
            var panel=new ChestMesh();
            for(int i=-2;i<=2;i++)
            {
                Vector3 c=new(.098f*i,-.009f,-.192f);
                panel.Ring(trim,c,.044f,.0025f,12);
                if (i==0)
                {
                    selectedMark=Finish(0xffda80,.28f,.38f);
                    selectedMark.EnableKeyword("_EMISSION");
                    selectedMark.SetColor("_EmissionColor",Color.black);
                    panel.Ring(selectedMark,c,.039f,.0015f,24);
                    AxeMark(panel,selectedMark,c,.58f);
                    continue;
                }
                void Line(float x,float z,float u,float v) =>
                    panel.Rod(highlight,c+new Vector3(x,0,z)*.01f,c+new Vector3(u,0,v)*.01f,.003f);
                Line(0,-3,0,2);
                switch(i)
                {
                    case -2: Line(-1.5f,-1,1.5f,-1); Line(0,2,0,3.5f); break;
                    case -1: panel.Block(highlight,c+Vector3.forward*.016f,new(.05f,.007f,.019f)); break;
                    case 1: Line(0,2,1.8f,2.5f); Line(1.8f,2.5f,2.5f,1); Line(2.5f,1,2,-1); break;
                    case 2: Line(-1,1,0,3); Line(1,1,0,3); break;
                }
            }
            meshes.Add(panel.Apply(Child(lid,"Five weapons",Vector3.zero)));
        }

        static float Smooth(float from,float to,float t) =>
            Mathf.SmoothStep(0,1,Mathf.InverseLerp(from,to,t));

        static float Kick(float time,float start,float duration)
        {
            float t=Mathf.Clamp01((time-start)/duration);
            return Mathf.Sin(t*2*Mathf.PI)*Mathf.Sin(t*Mathf.PI);
        }

        // Absolute network time keeps recoil, clasp release and light in step on late frames.
        internal float Sample(float time)
        {
            time=Mathf.Clamp(time,0,Duration+.45f);
            if (time==previousTime) return previousAngle;
            previousTime=time;
            float delay=Delays[Rank];
            float open=Magic?1.5f:Duration;
            float shake=tier switch
            {
                ChestTier.Wood => .75f*Kick(time,0,.22f),
                ChestTier.Iron => 2.2f*Kick(time,.045f,.34f)+.8f*Kick(time,.34f,.18f),
                ChestTier.Gilded => 2.1f*Kick(time,.02f,.25f)-2.65f*Kick(time,.25f,.27f),
                _ => Mathf.Sin(time*(27+58*time))*Smooth(0,.45f,time)*4.1f*(1-Smooth(.47f,.57f,time))
                    +3*Kick(time,.55f,.27f)
            };
            float t=Mathf.Clamp01((time-delay)/(open-delay));
            float lift=Magic?.034f*Mathf.Sin(t*Mathf.PI):0;
            transform.localPosition=new(.002f*shake,.08f+lift+.0049f*Mathf.Abs(shake),0);
            transform.localRotation=Quaternion.Euler(.36f*shake,-.48f*shake,shake);
            float final=Ornate?110:105;
            float angle=final*Smooth(0,.72f,t)+(Ornate?8:5)*Kick(t,.62f,.38f);
            lid.localRotation=Quaternion.Euler(angle,0,0);
            for(int i=0;i<latches.Count;i++)
            {
                float start=tier==ChestTier.Gilded?.22f*i:0;
                float release=Smooth(start,start+(delay-start)*(latches.Count==2 && i==0?.46f:1),time);
                if(tier==ChestTier.Iron)
                    latches[i].localPosition=new(.128f*release,.024f,-.389f);
                else latches[i].localRotation=Quaternion.Euler(97*release,0,0);
            }
            if(seal)
            {
                seal.gameObject.SetActive(time<delay);
                seal.localScale=Vector3.one*(1+.18f*Smooth(.1f,.49f,time));
            }
            ShowEffects(time,delay);
            return previousAngle=angle;
        }
    }
}
#endif

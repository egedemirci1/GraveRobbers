#if UNITY_EDITOR
using UnityEngine;
using UnityEngine.Rendering;

namespace GraveRobbers.Interaction
{
    internal sealed class SickleEffects : MonoBehaviour
    {
        Vector3[] edge;
        LineRenderer glow, pulse;
        TrailRenderer arc;
        Material light;
        AudioSource source;
        AudioClip swish, bell, heal;
        float pulseStart = -1, lastSound = -1;

        internal void Init(Vector3[] path)
        {
            edge = path;
            light = new Material(Resources.Load<Shader>("ShotGlow"));
            glow = Stroke("Kan Hasadı",.028f,new Color(.63f,.012f,.022f,.89f),path.Length);
            glow.SetPositions(path);
            pulse = Stroke("Hasat",.043f,new Color(1,.25f,.095f,.97f),8);
            var tip = new GameObject("Kesik").transform;
            tip.SetParent(transform,false);
            tip.localPosition = path[path.Length-1];
            arc = tip.gameObject.AddComponent<TrailRenderer>();
            arc.sharedMaterial = light;
            arc.shadowCastingMode = ShadowCastingMode.Off;
            arc.time = .06f;
            arc.minVertexDistance = .012f;
            arc.startWidth = .074f;
            arc.endWidth = .002f;
            arc.endColor = Color.clear;
            arc.emitting = false;

            source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = .9f;
            source.minDistance = 2;
            swish = Clip("Kesik",.14f,0);
            bell = Clip("Kan Hasadı",.3f,143);
            heal = Clip("İyileşme",.17f,426);
        }

        LineRenderer Stroke(string label,float width,Color color,int count)
        {
            var node = new GameObject(label);
            node.transform.SetParent(transform,false);
            var line = node.AddComponent<LineRenderer>();
            line.sharedMaterial = light;
            line.shadowCastingMode = ShadowCastingMode.Off;
            line.useWorldSpace = false;
            line.positionCount = count;
            line.startColor = line.endColor = color;
            line.widthMultiplier = width;
            line.enabled = false;
            return line;
        }

        static AudioClip Clip(string label,float seconds,float hz)
        {
            const int rate = 22050;
            var samples = new float[(int)(rate*seconds)];
            var rng = new System.Random(75);
            float noise = 0;
            for(int i=0;i<samples.Length;i++)
            {
                float t = i/(float)rate;
                float u = t/seconds;
                if (hz==0)
                {
                    noise = Mathf.Lerp(noise,(float)rng.NextDouble()*2-1,.38f);
                    samples[i] = noise*Mathf.Sin(u*Mathf.PI)*.63f;
                }
                else
                {
                    float phase = 2*Mathf.PI*hz*t*(hz>400 ? 1+.16f*u : 1);
                    samples[i] = .25f*(Mathf.Sin(phase)+.36f*Mathf.Sin(phase*2.02f))*
                        Mathf.Exp(-4*u)*Mathf.Clamp01(t*120);
                }
            }
            var clip = AudioClip.Create(label,samples.Length,1,rate,false);
            clip.SetData(samples,0);
            return clip;
        }

        internal void Chime() => source.PlayOneShot(bell);
        internal void Swing()
        {
            arc.Clear();
            source.PlayOneShot(swish);
        }

        internal void Heal()
        {
            pulseStart = Time.time;
            if (Time.time-lastSound<1f/3) return;
            lastSound = Time.time;
            source.PlayOneShot(heal,.7f);
        }

        Vector3 AlongBlade(float t)
        {
            if (t>.78f) return Vector3.Lerp(edge[0],new Vector3(0,.014f,-.027f),(t-.78f)/.22f);
            float index = Mathf.Clamp01(1-t/.78f)*(edge.Length-1);
            int i = Mathf.Min((int)index,edge.Length-2);
            return Vector3.Lerp(edge[i],edge[i+1],index-i);
        }

        internal void Show(bool active,bool swinging)
        {
            glow.enabled = active;
            arc.emitting = swinging;
            arc.startColor = active ? new(1,.025f,.04f,.72f) : new(.78f,.89f,1,.42f);
            float t = (Time.time-pulseStart)/.2f;
            pulse.enabled = active && t<1;
            if (!pulse.enabled) return;
            for(int i=0;i<pulse.positionCount;i++)
                pulse.SetPosition(i,AlongBlade(t*1.23f-i*.032f));
        }

        internal void Stop()
        {
            Show(false,false);
            arc.Clear();
            source.Stop();
        }

        void OnDestroy()
        {
            if (light) Destroy(light);
            if (swish) Destroy(swish);
            if (bell) Destroy(bell);
            if (heal) Destroy(heal);
        }
    }
}
#endif

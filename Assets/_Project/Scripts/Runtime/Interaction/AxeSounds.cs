#if UNITY_EDITOR
using UnityEngine;

namespace GraveRobbers.Interaction
{
    // Generate the short range sounds once, without touching Unity's gameplay RNG.
    internal sealed class AxeSounds
    {
        readonly AudioClip[] clips = new AudioClip[8];
        AudioSource air, hit;
        const int Rate = 44100;
        const float Tau = 2*Mathf.PI;

        internal void Init(Transform axe)
        {
            air = Source(axe,"Axe movement");
            hit = Source(axe,"Axe contact");
            for (int i=1;i<clips.Length;i++) clips[i] = Create((AxeCue)i);
        }

        static AudioSource Source(Transform axe,string label)
        {
            var node = new GameObject(label);
            node.transform.SetParent(axe,false);
            var source = node.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 1;
            source.dopplerLevel = 0;
            source.minDistance = 3;
            source.maxDistance = 25;
            source.rolloffMode = AudioRolloffMode.Logarithmic;
            return source;
        }

        internal void Play(AxeCue cue,Vector3 point)
        {
            bool moving = cue==AxeCue.Throw || cue==AxeCue.Return;
            var source = moving ? air : hit;
            if (moving) source.transform.localPosition = new(0,.24f,0);
            else source.transform.position = point;
            source.PlayOneShot(clips[(int)cue],moving ? .64f : .83f);
        }

        static AudioClip Create(AxeCue cue)
        {
            bool rush = cue==AxeCue.Throw || cue==AxeCue.Return;
            bool metal = cue==AxeCue.Metal;
            float duration = metal ? .76f : rush ? .37f : .29f;
            var data = new float[(int)(duration*Rate)];
            var rng = new System.Random(81+(int)cue);
            float slow=0, fast=0, phase=0;
            for (int i=0;i<data.Length;i++)
            {
                float t = i/(float)Rate;
                float u = t/duration;
                float noise = (float)rng.NextDouble()*2-1;
                slow += .036f*(noise-slow);
                fast += .29f*(noise-fast);
                float sample;
                if (rush)
                {
                    float sweep = cue==AxeCue.Throw ? 1-u : u;
                    phase += Tau*(290+520*sweep)/Rate;
                    float envelope = Mathf.Sin(Mathf.PI*Mathf.Pow(u,cue==AxeCue.Throw ? .62f : 1.45f));
                    sample = (slow*2.6f+(fast-slow)*(.42f+.41f*sweep)+.042f*Mathf.Sin(phase))
                        *envelope*(.77f+.23f*Mathf.Sin(36*t));
                }
                else if (metal)
                {
                    sample = .45f*noise*Mathf.Exp(-140*t)
                        + (.29f*Mathf.Sin(Tau*973*t)+.18f*Mathf.Sin(Tau*1451*t))*Mathf.Exp(-7*t)
                        + .16f*Mathf.Sin(Tau*3175*t)*Mathf.Exp(-16*t);
                }
                else
                {
                    float tone = cue switch
                    {
                        AxeCue.Wood => 176, AxeCue.Catch => 119, AxeCue.Target => 73, _ => 55
                    };
                    phase += Tau*tone*(1+.9f*Mathf.Exp(-56*t))/Rate;
                    sample = (.6f*Mathf.Sin(phase)+slow*1.8f)*Mathf.Exp(-23*t)
                        + fast*Mathf.Exp(-52*t);
                    if (cue==AxeCue.Wood)
                        sample += .33f*Mathf.Sin(Tau*486*t)*Mathf.Exp(-37*t);
                    if (cue==AxeCue.Catch && t>.038f)
                        sample += (.44f*fast+.23f*Mathf.Sin(Tau*247*t))*Mathf.Exp(-44*(t-.038f));
                }
                data[i] = Mathf.Clamp(sample,-.97f,.97f)*Mathf.Clamp01(t*1300)*Mathf.Clamp01((duration-t)*100);
            }
            var clip = AudioClip.Create("Axe "+cue,data.Length,1,Rate,false);
            clip.SetData(data,0);
            return clip;
        }

        internal void Dispose()
        {
            foreach (var clip in clips) if (clip) Object.Destroy(clip);
        }
    }
}
#endif

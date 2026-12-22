#if UNITY_EDITOR
using UnityEngine;
using UnityEngine.Rendering;

namespace GraveRobbers.Interaction
{
    internal sealed class StakeEffects : MonoBehaviour
    {
        readonly LineRenderer[] rings = new LineRenderer[3];
        AudioSource source;
        AudioClip swing, chime, end;
        Material glow;

        void Awake()
        {
            source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = .9f;
            source.minDistance = 2;
            swing = Sound("Saplama",.19f,0);
            chime = Sound("Mühürleme",.53f,178);
            end = Sound("Mühür sonu",.34f,295);
        }

        static AudioClip Sound(string label,float seconds,int tone)
        {
            const int rate = 22050;
            var samples = new float[(int)(seconds*rate)];
            var rng = new System.Random(123);
            float noise = 0;
            for(int i=0;i<samples.Length;i++)
            {
                float t = i/(float)rate;
                noise = Mathf.Lerp(noise,(float)rng.NextDouble()*2-1,.18f);
                if (tone==0)
                    samples[i] = noise*Mathf.Sin(t*Mathf.PI/seconds);
                else
                {
                    float phase = 2*Mathf.PI*t*tone;
                    float strike = tone==178 ? noise*1.6f*Mathf.Exp(-95*t) : 0;
                    samples[i] = strike+.19f*(Mathf.Sin(phase)+.45f*Mathf.Sin(phase*2.016f))*
                        Mathf.Exp(-5*t/seconds);
                }
            }
            var clip = AudioClip.Create(label,samples.Length,1,rate,false);
            clip.SetData(samples,0);
            return clip;
        }

        internal void Swing() => source.PlayOneShot(swing);

        internal void Open(Vector3 point,float age)
        {
            if (age<.5f) source.PlayOneShot(chime);
            if (!glow) glow = new Material(Shader.Find("Sprites/Default"));
            int mask = Physics.DefaultRaycastLayers & ~LayerMask.GetMask("Loot","Water");
            for(int j=0;j<rings.Length;j++)
            {
                if (!rings[j])
                {
                    var node = new GameObject("Mühür");
                    node.transform.SetParent(transform,false);
                    var line = rings[j] = node.AddComponent<LineRenderer>();
                    line.sharedMaterial = glow;
                    line.useWorldSpace = true;
                    line.loop = true;
                    line.shadowCastingMode = ShadowCastingMode.Off;
                    line.alignment = LineAlignment.TransformZ;
                    line.positionCount = j==2 ? 16 : 96;
                }
                var ring = rings[j];
                ring.enabled = true;
                ring.transform.rotation = Quaternion.LookRotation(Vector3.up,Vector3.forward);
                for(int i=0;i<ring.positionCount;i++)
                {
                    float a = 2*Mathf.PI*i/ring.positionCount;
                    float r = j==2 ? (i%2==0 ? .68f : .34f) : MeleeStake.Radius-.14f*j;
                    var p = point+new Vector3(Mathf.Cos(a),0,Mathf.Sin(a))*r;
                    if (Physics.Raycast(p+Vector3.up*2.5f,Vector3.down,out var hit,5,mask,
                        QueryTriggerInteraction.Ignore) && !hit.rigidbody && !(hit.collider is CharacterController)
                        && !hit.collider.GetComponentInParent<MeleeDummy>()) p.y = hit.point.y;
                    ring.SetPosition(i,p+Vector3.up*.022f);
                }
            }
        }

        internal void Fade(float age)
        {
            float strength = Mathf.SmoothStep(0,1,age/.6f)*Mathf.Clamp01((MeleeStake.Duration-age)/.5f);
            for(int i=0;i<rings.Length;i++)
            {
                var ring = rings[i];
                ring.widthMultiplier = (i==0 ? .055f : .024f)*strength;
                ring.startColor = ring.endColor = i==1 ? new Color(1,.77f,.38f,.64f*strength)
                    : new Color(.33f,1,.85f,.76f*strength);
            }
        }

        internal void Close()
        {
            foreach(var ring in rings) ring.enabled = false;
            source.PlayOneShot(end);
        }

        void OnDestroy()
        {
            if (glow) Destroy(glow);
            if (swing) Destroy(swing);
            if (chime) Destroy(chime);
            if (end) Destroy(end);
        }
    }
}
#endif

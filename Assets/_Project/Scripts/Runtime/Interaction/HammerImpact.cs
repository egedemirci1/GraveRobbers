#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace GraveRobbers.Interaction
{
    internal sealed class HammerImpact : MonoBehaviour
    {
        GameObject ground;
        Mesh fissures;
        Vector3[] rest, closing;
        Color[] ink;
        Material rock, ember;
        ParticleSystem debris;
        AudioSource sound;
        AudioClip thump;
        float start = float.NegativeInfinity;
        float kick;
        bool quake;
        Camera shaken;
        Quaternion saved;

        void Awake()
        {
            ground = new GameObject("Yer Sarsıntısı");
            rock = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"));
            ember = new Material(Resources.Load<Shader>("ShotGlow"));
            fissures = new Mesh {name="Fractures"};
            var node = new GameObject("Cracks");
            node.transform.SetParent(ground.transform,false);
            node.AddComponent<MeshFilter>().sharedMesh = fissures;
            var surface = node.AddComponent<MeshRenderer>();
            surface.sharedMaterials = new[]{rock,ember};
            surface.shadowCastingMode = ShadowCastingMode.Off;
            debris = ground.AddComponent<ParticleSystem>();
            debris.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = debris.main;
            main.playOnAwake = main.loop = false;
            main.gravityModifier = 1.45f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var emission = debris.emission;
            emission.enabled = false;
            var shape = debris.shape;
            shape.enabled = false;
            var shrink = debris.sizeOverLifetime;
            shrink.enabled = true;
            shrink.size = new ParticleSystem.MinMaxCurve(1,AnimationCurve.EaseInOut(.33f,1,1,0));
            var renderer = debris.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Mesh;
            renderer.mesh = Resources.GetBuiltinResource<Mesh>("Cube.fbx");
            renderer.sharedMaterial = rock;
            sound = ground.AddComponent<AudioSource>();
            sound.spatialBlend = .85f;
            sound.minDistance = 3;
            thump = CreateThump();
            ground.SetActive(false);
        }

        static AudioClip CreateThump()
        {
            const int rate = 44100;
            var data = new float[rate];
            var random = new System.Random(17);
            float phase = 0, rumble = 0;
            for (int i=0;i<rate;i++)
            {
                float t = i/(float)rate;
                float noise = (float)random.NextDouble()*2-1;
                rumble += .054f*(noise-rumble);
                phase += 2*Mathf.PI*(48+113*Mathf.Exp(-31*t))/rate;
                float bass = Mathf.Sin(phase)*.65f+rumble*1.6f;
                float crack = .48f*noise+.28f*Mathf.Sin(1520*t);
                data[i] = Mathf.Clamp(bass*Mathf.Exp(-5.8f*t)+crack*Mathf.Exp(-48*t),-.98f,.98f)
                    *Mathf.Clamp01(t*2400)*(1-t);
            }
            var clip = AudioClip.Create("Hammer shock",rate,1,rate,false);
            clip.SetData(data,0);
            return clip;
        }

        internal void Play(Vector3 point,bool slam,bool local,float radius)
        {
            start = Time.time;
            kick = local ? (slam ? 2.6f : .79f) : 0;
            quake = slam;
            ground.transform.position = point+Vector3.up*.016f;
            ground.SetActive(true);
            var cracks = ground.transform.GetChild(0);
            cracks.gameObject.SetActive(slam);
            if (slam)
            {
                BuildCracks(radius);
                cracks.localScale = Vector3.one*.12f;
            }
            sound.pitch = slam ? .93f : 1.39f;
            sound.PlayOneShot(thump,slam ? 1 : .68f);
            for (int i=0;i<(slam ? 56 : 12);i++)
            {
                float a = i*2.39996f;
                Vector3 dir = new(Mathf.Cos(a),0,Mathf.Sin(a));
                float size = .027f+.009f*(i%7);
                debris.Emit(new ParticleSystem.EmitParams
                {
                    position = point+dir*(slam ? .038f*(i%13) : .03f)+Vector3.up*.04f,
                    velocity = (dir*(1.45f+.35f*(i%7))+Vector3.up*(1.5f+.38f*(i%9)))*(slam ? 1 : .46f),
                    startLifetime = slam ? .31f+.047f*(i%8) : .23f,
                    startSize = size,
                    rotation = i*83, angularVelocity = 215+i*19,
                    startColor = new Color(.42f,.31f,.24f)*(.54f+.15f*(i%6))
                },1);
            }
        }

        void BuildCracks(float radius)
        {
            var vertices = new List<Vector3>();
            var colors = new List<Color>();
            var uv = new List<Vector2>();
            var dark = new List<int>();
            var hot = new List<int>();
            void Strip(Vector3 a,Vector3 b,float width,bool lit)
            {
                int n = vertices.Count;
                Vector3 side = Vector3.Cross(Vector3.up,b-a).normalized*width;
                Vector3 height = Vector3.up*(lit ? .004f : 0);
                vertices.Add(a-side+height); vertices.Add(a+side+height);
                vertices.Add(b+side*.76f+height); vertices.Add(b-side*.76f+height);
                uv.Add(new(0,.41f)); uv.Add(new(1,.41f)); uv.Add(new(1,.59f)); uv.Add(new(0,.59f));
                for (int j=0;j<4;j++) colors.Add(lit ? new Color(1,.33f,.05f,.89f) : new Color(.085f,.046f,.035f));
                var indices = lit ? hot : dark;
                indices.Add(n); indices.Add(n+2); indices.Add(n+1);
                indices.Add(n); indices.Add(n+3); indices.Add(n+2);
            }
            var rng = new System.Random(783);
            float Vary() => (float)rng.NextDouble();
            for (int i=0;i<10;i++)
            {
                float a = (i+.56f*Vary())*Mathf.PI/5;
                Vector3 dir = new(Mathf.Cos(a),0,Mathf.Sin(a));
                Vector3 side = Vector3.Cross(dir,Vector3.up);
                Vector3 prev = Vector3.zero;
                float length = radius*(.58f+.42f*Vary());
                for (int j=1;j<=10;j++)
                {
                    Vector3 next = dir*(length*(j-.3f*Vary())*.1f)+side*(.24f*(Vary()-.5f));
                    float width = (.051f-.0044f*j)*(.72f+.43f*Vary());
                    Strip(prev,next,width,false);
                    Strip(prev,next,width*.55f,true);
                    if (j>1 && j<9 && Vary()<.33f)
                    {
                        Vector3 fork = side*(Vary()>.5f ? 1 : -1);
                        Vector3 joint = prev+fork*(.12f+.14f*Vary())+dir*.08f;
                        Strip(prev,joint,width*.51f,false);
                        Strip(prev,joint,width*.21f,true);
                        Strip(joint,joint+dir*.14f+fork*.06f,width*.28f,false);
                    }
                    prev = next;
                }
            }
            fissures.Clear();
            fissures.SetVertices(vertices);
            fissures.SetColors(colors);
            fissures.SetUVs(0,uv);
            fissures.subMeshCount = 2;
            fissures.SetTriangles(dark,0);
            fissures.SetTriangles(hot,1);
            rest = vertices.ToArray();
            closing = new Vector3[rest.Length];
            ink = colors.ToArray();
        }

        void Update()
        {
            if (!ground.activeSelf) return;
            float age = Time.time-start;
            if (age>1.3f) { ground.SetActive(false); return; }
            if (!quake) return;
            float scale = Mathf.SmoothStep(.12f,1,age/.17f);
            ground.transform.GetChild(0).localScale = Vector3.one*scale;
            float glow = 1-Mathf.SmoothStep(0,1,(age-.15f)/.61f);
            float close = Mathf.SmoothStep(0,1,(age-.76f)/.5f);
            for (int i=0;i<rest.Length;i+=2)
            {
                Vector3 mid = (rest[i]+rest[i+1])*.5f;
                closing[i] = Vector3.Lerp(rest[i],mid,close);
                closing[i+1] = Vector3.Lerp(rest[i+1],mid,close);
                if (rest[i].y>0) ink[i].a = ink[i+1].a = glow*.86f;
            }
            fissures.vertices = closing;
            fissures.colors = ink;
        }

        void Begin(ScriptableRenderContext context,Camera cam)
        {
            float t = Time.time-start;
            if (kick==0 || t>.42f || shaken || cam!=Camera.main) return;
            shaken = cam;
            saved = cam.transform.localRotation;
            float k = kick*Mathf.Exp(-9*t);
            cam.transform.localRotation = saved*Quaternion.Euler(k*Mathf.Sin(52*t),0,k*.52f*Mathf.Sin(75*t));
        }

        void End(ScriptableRenderContext context,Camera cam)
        {
            if (!shaken || cam!=shaken) return;
            cam.transform.localRotation = saved;
            shaken = null;
        }

        void OnEnable()
        {
            RenderPipelineManager.beginCameraRendering += Begin;
            RenderPipelineManager.endCameraRendering += End;
        }

        void OnDisable()
        {
            RenderPipelineManager.beginCameraRendering -= Begin;
            RenderPipelineManager.endCameraRendering -= End;
            if (shaken) End(default,shaken);
        }

        void OnDestroy()
        {
            if (ground) Destroy(ground);
            if (rock) Destroy(rock);
            if (ember) Destroy(ember);
            if (fissures) Destroy(fissures);
            if (thump) Destroy(thump);
        }
    }
}
#endif

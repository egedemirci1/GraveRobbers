#if UNITY_EDITOR
using Unity.Netcode;
using UnityEngine;
using UnityEngine.Rendering;

namespace GraveRobbers.Interaction
{
    internal enum AxeCue : byte { Stop, Throw, Return, Catch, Wood, Metal, Target, Dirt }

    public sealed partial class MeleeSession
    {
        AxeFeedback feedback;

        [ClientRpc]
        internal void FeedbackClientRpc(AxeCue cue,Vector3 point,Vector3 normal,ulong player)
        {
            if (!feedback) feedback = gameObject.AddComponent<AxeFeedback>();
            feedback.Play(cue,point,normal,player==NetworkManager.LocalClientId);
        }
    }

    internal sealed class AxeFeedback : MonoBehaviour
    {
        Material glow, chip;
        TrailRenderer trail;
        ParticleSystem flakes, sparks;
        readonly AxeSounds sounds = new();
        float kickTime = float.NegativeInfinity;
        bool catching;
        Camera affected;
        Quaternion neutral;

        void Awake()
        {
            glow = new Material(Resources.Load<Shader>("ShotGlow"));
            chip = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"));
            flakes = Burst("Splinters",chip,false);
            sparks = Burst("Strike sparks",glow,true);
            var edge = new GameObject("Blade wake").transform;
            edge.SetParent(transform,false);
            edge.localPosition = new(0,.428f,.12f);
            trail = edge.gameObject.AddComponent<TrailRenderer>();
            trail.sharedMaterial = glow;
            trail.emitting = false;
            trail.time = .078f;
            trail.minVertexDistance = .018f;
            trail.startWidth = .074f;
            trail.endWidth = .01f;
            trail.endColor = new Color(.32f,.65f,.9f,0);
            trail.shadowCastingMode = ShadowCastingMode.Off;
            trail.receiveShadows = false;
            sounds.Init(transform);
        }

        ParticleSystem Burst(string label,Material material,bool stretch)
        {
            var node = new GameObject(label);
            node.transform.SetParent(transform,false);
            var ps = node.AddComponent<ParticleSystem>();
            ps.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.loop = false;
            main.playOnAwake = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.gravityModifier = stretch ? .68f : 1;
            main.maxParticles = 64;
            main.startSize3D = true;
            var emission = ps.emission;
            emission.enabled = false;
            var shape = ps.shape;
            shape.enabled = false;
            var size = ps.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1,AnimationCurve.EaseInOut(0,1,1,0));
            var renderer = ps.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            if (stretch)
            {
                renderer.renderMode = ParticleSystemRenderMode.Stretch;
                renderer.lengthScale = 1.35f;
                renderer.velocityScale = .038f;
            }
            return ps;
        }

        internal void Play(AxeCue cue,Vector3 point,Vector3 normal,bool local)
        {
            bool returning = cue==AxeCue.Return;
            trail.emitting = false;
            if (cue==AxeCue.Stop) return;
            if (cue==AxeCue.Throw || returning)
            {
                trail.Clear();
                trail.startColor = returning ? new(.32f,.78f,1,.66f) : new(.86f,.95f,1,.36f);
                trail.emitting = true;
            }
            else if (cue!=AxeCue.Catch) Impact(cue,point,normal);
            sounds.Play(cue,point);
            if (local && (cue==AxeCue.Throw || cue==AxeCue.Catch))
            {
                kickTime = Time.time;
                catching = cue==AxeCue.Catch;
            }
        }

        void Impact(AxeCue cue,Vector3 point,Vector3 normal)
        {
            bool metal = cue==AxeCue.Metal;
            bool wood = cue==AxeCue.Wood;
            bool target = cue==AxeCue.Target;
            var ps = metal ? sparks : flakes;
            var basis = Quaternion.FromToRotation(Vector3.forward,normal);
            int count = metal ? 23 : wood ? 15 : 11;
            for (int i=0;i<count;i++)
            {
                float a = i*2.4f;
                var outward = basis*new Vector3(Mathf.Cos(a),Mathf.Sin(a),.38f+.16f*(i%4));
                float speed = (metal ? 3.5f : 1.6f)*(.52f+.18f*(i%6));
                float width = metal ? .028f : .009f+.002f*(i%4);
                Color tint = metal ? new(1,.38f+.09f*(i%6),.065f) :
                    wood ? new(.89f,.55f,.24f) : target ? new(.78f,.14f,.08f) : new(.49f,.33f,.19f);
                ps.Emit(new ParticleSystem.EmitParams
                {
                    position = point+normal*.018f,
                    velocity = outward*speed+Vector3.up*.72f,
                    startColor = tint*(.68f+.08f*(i%5)),
                    startLifetime = (metal ? .13f : .26f)+.034f*(i%6),
                    startSize3D = new Vector3(width,width*(wood ? 3.7f : 1),width),
                    rotation = i*137f,
                    angularVelocity = metal ? 0 : 210+i*19
                },1);
            }
        }

        // Only offset the local render. Input rays and replicated pitch stay unchanged.
        void OnEnable()
        {
            RenderPipelineManager.beginCameraRendering += Begin;
            RenderPipelineManager.endCameraRendering += End;
        }

        void Begin(ScriptableRenderContext context,Camera cam)
        {
            float t = (Time.time-kickTime)/(catching ? .24f : .17f);
            if (t>=1 || affected || cam!=Camera.main) return;
            float punch = Mathf.Sin(t*Mathf.PI*2.4f)*(1-t)*(1-t);
            affected = cam;
            neutral = cam.transform.localRotation;
            cam.transform.localRotation = neutral*Quaternion.Euler(
                punch*(catching ? 1.3f : -.86f),0,punch*(catching ? -.86f : .52f));
        }

        void End(ScriptableRenderContext context,Camera cam)
        {
            if (!affected || affected!=cam) return;
            affected.transform.localRotation = neutral;
            affected = null;
        }

        void OnDisable()
        {
            RenderPipelineManager.beginCameraRendering -= Begin;
            RenderPipelineManager.endCameraRendering -= End;
            if (affected) End(default,affected);
        }

        void OnDestroy()
        {
            sounds.Dispose();
            if (glow) Destroy(glow);
            if (chip) Destroy(chip);
        }
    }
}
#endif

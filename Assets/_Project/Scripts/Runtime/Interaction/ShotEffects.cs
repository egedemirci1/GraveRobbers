using UnityEngine;

namespace GraveRobbers.Interaction
{
    // Cosmetic only. The server resolves the hit before peers receive the event.
    public sealed class ShotEffects : MonoBehaviour
    {
        ParticleSystem _flash;
        ParticleSystem _sparks;
        Material _material;
        float _started = float.NegativeInfinity;

        public float Kick
        {
            get
            {
                float t = Mathf.Clamp01((Time.time - _started) / .19f);
                return (1f - t) * (1f - t);
            }
        }

        public void ResetPose()
        {
            _started = float.NegativeInfinity;
            if (_flash != null)
                _flash.Clear();
        }

        public void Play(Vector3 tip, Vector3 point, Vector3 normal)
        {
            _started = Time.time;
            if (_flash == null)
            {
                _material = new Material(Resources.Load<Shader>("ShotGlow"));
                _flash = CreateBurst("Flash", ParticleSystemSimulationSpace.Local);
                _flash.transform.localPosition = tip;
                _flash.transform.localRotation = Quaternion.Euler(0, 180, 0);
                _sparks = CreateBurst("Hit sparks", ParticleSystemSimulationSpace.World);
            }

            Emit(_flash, Vector3.zero, Vector3.forward * .3f, .22f, .065f, Color.white);
            for (int i = 0; i < 12; i++)
            {
                float a = i * 2.4f;
                Vector3 spread = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0);
                Emit(_flash, Vector3.zero, Vector3.forward * (1f + i % 4) + spread * .85f,
                    .12f, .055f + .01f * (i % 3), new Color(1f, .43f, .06f));
            }

            if (normal.sqrMagnitude < .5f)
                return;
            Quaternion face = Quaternion.LookRotation(normal);
            for (int i = 0; i < 8; i++)
            {
                float a = i * 2.4f;
                Vector3 velocity = face * new Vector3(Mathf.Cos(a), Mathf.Sin(a), .75f);
                Emit(_sparks, point + normal * .015f, velocity * (1 + i % 3),
                    .045f, .13f, new Color(1f, .65f, .18f));
            }
        }

        ParticleSystem CreateBurst(string label, ParticleSystemSimulationSpace space)
        {
            var go = new GameObject(label);
            go.transform.SetParent(transform, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.loop = false;
            main.playOnAwake = false;
            main.simulationSpace = space;
            main.maxParticles = 32;
            var emission = ps.emission;
            emission.enabled = false;
            var shape = ps.shape;
            shape.enabled = false;
            var size = ps.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0, 1, 1, 0));
            go.GetComponent<ParticleSystemRenderer>().sharedMaterial = _material;
            return ps;
        }

        static void Emit(ParticleSystem ps, Vector3 position, Vector3 velocity, float size, float lifetime, Color color)
        {
            ps.Emit(new ParticleSystem.EmitParams
            {
                position = position, velocity = velocity, startColor = color,
                startSize = size, startLifetime = lifetime
            }, 1);
        }

        void OnDestroy()
        {
            if (_material != null)
                Destroy(_material);
        }
    }
}

using UnityEngine;
using UnityEngine.Rendering;

namespace GraveRobbers.Interaction
{
    // Lives at the hit point, independent of the weapon and its owner.
    internal sealed class RocketExplosion : MonoBehaviour
    {
        Material _cloud, _glow;
        Light _light;
        float _age;

        internal static void Play(Vector3 point, Vector3 normal)
        {
            var root = new GameObject("Rocket explosion");
            root.transform.position = point + normal * .12f;
            Destroy(root, 2.6f);
            root.AddComponent<RocketExplosion>().Burst(normal);
        }

        internal static void SmokeScreen(Vector3 point)
        {
            var root = new GameObject("Grenade smoke");
            root.transform.position = point + Vector3.up * .12f;
            Destroy(root, 11f);
            var effect = root.AddComponent<RocketExplosion>();
            effect.enabled = false;
            effect._cloud = new Material(Resources.Load<Shader>("RocketCloud"));
            var smoke = effect.Layer("Screen", effect._cloud, 0, .45f, 1.5f);
            var main = smoke.main;
            main.maxParticles = 128;
            Fade(smoke, new Color(.66f, .65f, .59f), new Color(.58f, .59f, .58f),
                new Color(.72f, .72f, .7f), .85f, .96f);
            effect.StartCoroutine(effect.Billow(smoke));
        }

        System.Collections.IEnumerator Billow(ParticleSystem smoke)
        {
            float start = Time.time;
            for (int i = 0; i < 156; i++)
            {
                float angle = i * 2.4f;
                float speed = .36f + .12f * (i % 6);
                Vector3 drift = new Vector3(Mathf.Cos(angle) * speed, .24f + .11f * (i % 5),
                    Mathf.Sin(angle) * speed);
                Emit(smoke, drift, 2.35f + .25f * (i % 4), 3.2f + .14f * (i % 5), angle, Color.white);
                while (Time.time - start < (i - 12) * .046f) yield return null;
            }
        }

        void Burst(Vector3 normal)
        {
            _cloud = new Material(Resources.Load<Shader>("RocketCloud"));
            _glow = new Material(Resources.Load<Shader>("ShotGlow"));
            _light = gameObject.AddComponent<Light>();
            _light.color = new Color(1f, .47f, .12f);
            _light.range = 8f;
            _light.intensity = 14f;

            var smoke = Layer("Smoke", _cloud, 0, .25f, 1.5f);
            var fire = Layer("Fire", _cloud, 1, .38f, 1.18f);
            var flash = Layer("Flash", _glow, 2, 1f, 0f);
            var sparks = Layer("Embers", _glow, 3, 1f, 0f);
            var streaks = sparks.GetComponent<ParticleSystemRenderer>();
            streaks.renderMode = ParticleSystemRenderMode.Stretch;
            streaks.lengthScale = 2f;
            streaks.velocityScale = .045f;
            var main = sparks.main;
            main.gravityModifier = 1.3f;
            var rise = smoke.forceOverLifetime;
            rise.enabled = true;
            rise.space = ParticleSystemSimulationSpace.World;
            rise.y = .65f;

            Fade(smoke, new Color(.28f, .22f, .18f), new Color(.12f, .115f, .11f),
                new Color(.38f, .37f, .36f), .1f, .84f);
            Fade(fire, new Color(1f, .94f, .53f), new Color(1f, .43f, .04f),
                new Color(.58f, .09f, .01f), 1f, 1f);
            Emit(flash, normal * .8f, 5.5f, .19f, 0f, Color.white);
            Emit(flash, normal * .3f, 7f, .32f, 0f, new Color(1f, .31f, .04f, .55f));

            // Distribute lobes over the exposed hemisphere of the struck surface.
            Quaternion face = Quaternion.FromToRotation(Vector3.up, normal);
            for (int i = 0; i < 42; i++)
            {
                float angle = i * 2.4f;
                float height = .08f + .9f * Mathf.Repeat(i * .373f, 1f);
                float radius = Mathf.Sqrt(1f - height * height);
                Vector3 dir = face * new Vector3(Mathf.Cos(angle) * radius, height, Mathf.Sin(angle) * radius);
                Emit(sparks, dir * (5f + i % 10) + Vector3.up, .085f, .35f + .08f * (i % 8),
                    0f, new Color(1f, .52f, .075f));
                if (i >= 16) continue;
                Emit(fire, dir * (2.1f + i % 4) + Vector3.up * .65f, 1.55f + .24f * (i % 4),
                    .34f + .06f * (i % 5), angle, Color.white);
                Emit(smoke, dir * (.55f + .25f * (i % 4)) + Vector3.up * .65f,
                    1.45f + .32f * (i % 5), 1.55f + .21f * (i % 5), -angle, Color.white);
            }
        }

        ParticleSystem Layer(string label, Material material, int order, float start, float end)
        {
            var obj = new GameObject(label);
            obj.transform.SetParent(transform, false);
            var ps = obj.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.playOnAwake = main.loop = false;
            main.maxParticles = 48;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var emission = ps.emission;
            emission.enabled = false;
            var shape = ps.shape;
            shape.enabled = false;
            var size = ps.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0, start, 1, end));
            var renderer = obj.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = material;
            renderer.sortingOrder = order;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            ps.Play();
            return ps;
        }

        static void Fade(ParticleSystem ps, Color start, Color middle, Color end, float alpha, float peak)
        {
            var gradient = new Gradient();
            gradient.SetKeys(new[] { new GradientColorKey(start, 0f), new GradientColorKey(middle, .35f),
                new GradientColorKey(end, 1f) }, new[] { new GradientAlphaKey(alpha, 0f),
                new GradientAlphaKey(peak, .2f), new GradientAlphaKey(peak * .65f, .6f),
                new GradientAlphaKey(0f, 1f) });
            var tint = ps.colorOverLifetime;
            tint.enabled = true;
            tint.color = gradient;
        }

        void Emit(ParticleSystem ps, Vector3 velocity, float size, float lifetime, float angle, Color color)
        {
            ps.Emit(new ParticleSystem.EmitParams
            {
                position = transform.position, velocity = velocity, startSize = size,
                startLifetime = lifetime, rotation = angle * Mathf.Rad2Deg, startColor = color
            }, 1);
        }

        void Update()
        {
            _age += Time.deltaTime;
            _light.intensity = 14f * Mathf.Pow(Mathf.Clamp01(1f - _age / .32f), 2);
            if (_age < .32f) return;
            _light.enabled = false;
            enabled = false;
        }

        void OnDestroy()
        {
            if (_glow) Destroy(_glow);
            if (_cloud) Destroy(_cloud);
        }
    }
}

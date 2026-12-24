using GraveRobbers.Interaction;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace GraveRobbers.World
{
    // The route seed and NGO clock are shared, including for late joiners.
    internal sealed class RouteAtmosphere
    {
        readonly Light sun, previousSun = RenderSettings.sun;
        readonly Material original = RenderSettings.skybox;
        readonly Material sky;
        readonly Color oldSky = RenderSettings.ambientSkyColor;
        readonly Color oldHorizon = RenderSettings.ambientEquatorColor;
        readonly Color oldGround = RenderSettings.ambientGroundColor;
        readonly Color oldFog = RenderSettings.fogColor;
        readonly bool fogEnabled = RenderSettings.fog;
        readonly FogMode mode = RenderSettings.fogMode;
        readonly float density = RenderSettings.fogDensity;
        readonly Quaternion rotation;
        readonly Color tint;
        readonly float intensity;
        readonly Light[] beams = new Light[2];
        ParticleSystem drops;
        Material rainMaterial;
        GameObject ambience;
        AudioSource rainSound, windSound;
        internal float Rain { get; private set; }
        internal float NightStrength { get; private set; }

        internal RouteAtmosphere(Scene scene)
        {
            foreach (var root in scene.GetRootGameObjects())
                if (root.TryGetComponent<Light>(out var light) && light.type == LightType.Directional)
                {
                    sun = light;
                    break;
                }
            if (!sun) return;
            rotation = sun.transform.rotation;
            intensity = sun.intensity;
            tint = sun.color;
            RenderSettings.sun = sun;
            if (original && original.HasProperty("_Exposure"))
            {
                sky = new Material(original);
                RenderSettings.skybox = sky;
            }
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fog = true;
        }

        static Vector2 Weather(int seed, int slot)
        {
            if (slot <= 0 || slot % 3 == 0) return Vector2.zero;
            // Each three-period block contains clear skies, rain and fog.
            uint hash = unchecked((uint)seed + (uint)(slot/3)*2654435761u);
            bool rainFirst = (hash & 1) == 0;
            return (slot%3 == 1) == rainFirst ? Vector2.right : Vector2.up;
        }

        internal void Tick(double time, int seed, float minutes, float hour, float interval)
        {
            double period = time / Mathf.Max(30,interval);
            int slot = (int)period;
            float fade = Mathf.SmoothStep(0,1,(float)(period-slot)*5);
            var weather = Vector2.Lerp(Weather(seed,slot-1),Weather(seed,slot),fade);
            Rain = weather.x;
            float fog = weather.y;
            float angle = (float)(time/(60*Mathf.Max(1,minutes))%1)*360f + (hour-6)*15;
            float altitude = Mathf.Sin(angle*Mathf.Deg2Rad);
            float day = Mathf.SmoothStep(0,1,Mathf.InverseLerp(-.14f,.34f,altitude));
            NightStrength = 1-day;
            float dusk = Mathf.Clamp01(1-Mathf.Abs(altitude-.07f)*3.8f);
            float cloud = .63f*Rain+.44f*fog;
            if (sun)
            {
                sun.transform.rotation = Quaternion.Euler(angle,-30,0);
                sun.intensity = intensity*Mathf.Lerp(.035f,1,day)*(1-cloud);
                sun.color = Color.Lerp(Color.Lerp(new Color(.4f,.53f,1),tint,day),
                    new Color(1,.51f,.26f),dusk*(1-cloud));
                RenderSettings.ambientSkyColor = Color.Lerp(new Color(.072f,.103f,.18f),oldSky,day)*(1-cloud*.55f);
                RenderSettings.ambientEquatorColor = Color.Lerp(new Color(.045f,.057f,.099f),oldHorizon,day);
                RenderSettings.ambientGroundColor = oldGround*Mathf.Lerp(.23f,1,day);
                var horizon = Color.Lerp(new Color(.028f,.047f,.091f),new Color(.67f,.76f,.85f),day);
                RenderSettings.fogColor = Color.Lerp(horizon,new Color(.94f,.52f,.33f),dusk*.56f)*(1-cloud*.44f);
                RenderSettings.fogDensity = .0016f + .009f*Rain + .026f*fog;
                if (sky) sky.SetFloat("_Exposure",original.GetFloat("_Exposure")*
                    Mathf.Lerp(.065f,1f,day)*(1-cloud*.65f));
            }
            Headlights(Mathf.Max(1-day,Mathf.Max(Rain,fog)));
            if (!Application.isBatchMode) Soundscape(time,day,fog);
            Rainfall();
        }

        void Soundscape(double time,float day,float fog)
        {
            if (!ambience)
            {
                ambience = new GameObject("Route ambience");
                rainSound = Loop("WeatherRain");
                windSound = Loop("WeatherWind");
            }
            float gust = .5f+.5f*Mathf.Sin((float)(time%120)*Mathf.PI/6);
            float breeze = .082f + .04f*(1-day) + .09f*Rain + .03f*fog;
            windSound.volume = breeze*(.82f+.18f*gust);
            rainSound.volume = .36f*Rain;
        }

        AudioSource Loop(string resource)
        {
            var source = ambience.AddComponent<AudioSource>();
            source.clip = Resources.Load<AudioClip>(resource);
            source.playOnAwake = false;
            source.spatialBlend = 0;
            source.volume = 0;
            source.loop = true;
            if (source.clip) source.Play();
            return source;
        }

        internal static void ApplyGrip(WheelCollider wheel,float wet)
        {
            var lateral = wheel.sidewaysFriction;
            float grip = Mathf.Lerp(1.55f,1.30f,wet);
            if (Mathf.Abs(lateral.stiffness-grip) <= .0001f) return;
            var longitudinal = wheel.forwardFriction;
            longitudinal.stiffness = Mathf.Lerp(1.4f,1.26f,wet);
            lateral.stiffness = grip;
            wheel.forwardFriction = longitudinal;
            wheel.sidewaysFriction = lateral;
        }

        void Headlights(float need)
        {
            var truck = PickupVehicle.Current;
            bool on = truck && truck.TryGetComponent<PickupEngineAudio>(out var motor) && motor.Running;
            for (int i=0;i<2;i++)
            {
                if (!beams[i])
                {
                    if (!on || need<.01f) continue;
                    var lamp = new GameObject("Low beam").AddComponent<Light>();
                    lamp.transform.SetParent(truck.transform,false);
                    lamp.transform.localPosition = new(i==0 ? -.82f : .82f,1.02f,2.89f);
                    lamp.transform.localRotation = Quaternion.Euler(6,i==0 ? -4 : 4,0);
                    lamp.type = LightType.Spot;
                    lamp.range = 46;
                    lamp.spotAngle = 52;
                    lamp.innerSpotAngle = 24;
                    lamp.color = new Color(1,.91f,.73f);
                    beams[i] = lamp;
                }
                beams[i].enabled = on && need>.01f;
                beams[i].intensity = 32*need;
            }
        }

        void Rainfall()
        {
            if (!drops && Rain<=.001f) return;
            var camera = Camera.main;
            if (!camera) return;
            if (!drops)
            {
                var obj = new GameObject("Local rainfall");
                drops = obj.AddComponent<ParticleSystem>();
                drops.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
                var main = drops.main;
                main.simulationSpace = ParticleSystemSimulationSpace.World;
                main.startSpeed = 0;
                main.startLifetime = .78f;
                main.startSize = .018f;
                main.startColor = new Color(.56f,.72f,.9f,.23f);
                main.maxParticles = 2600;
                var shape = drops.shape;
                shape.shapeType = ParticleSystemShapeType.Box;
                shape.scale = new(24,.25f,24);
                var velocity = drops.velocityOverLifetime;
                velocity.enabled = true;
                velocity.space = ParticleSystemSimulationSpace.World;
                velocity.x = 1.3f;
                velocity.y = -19f;
                velocity.z = -.6f;
                var collision = drops.collision;
                collision.enabled = true;
                collision.type = ParticleSystemCollisionType.World;
                collision.lifetimeLoss = 1;
                collision.quality = ParticleSystemCollisionQuality.Medium;
                var renderer = obj.GetComponent<ParticleSystemRenderer>();
                renderer.renderMode = ParticleSystemRenderMode.Stretch;
                renderer.velocityScale = .015f;
                renderer.lengthScale = 1;
                rainMaterial = new Material(Resources.Load<Shader>("ShotGlow"));
                renderer.sharedMaterial = rainMaterial;
                drops.Play();
            }
            drops.transform.position = camera.transform.position + Vector3.up*10;
            var emission = drops.emission;
            emission.rateOverTime = 3000*Rain;
        }

        internal void Release()
        {
            if (ambience) Object.Destroy(ambience);
            if (drops) Object.Destroy(drops.gameObject);
            if (rainMaterial) Object.Destroy(rainMaterial);
            foreach (var lamp in beams) if (lamp) Object.Destroy(lamp.gameObject);
            if (sky) Object.Destroy(sky);
            if (!sun) return;
            sun.transform.rotation = rotation;
            sun.color = tint;
            sun.intensity = intensity;
            RenderSettings.skybox = original;
            RenderSettings.sun = previousSun;
            RenderSettings.fog = fogEnabled;
            RenderSettings.fogMode = mode;
            RenderSettings.fogDensity = density;
            RenderSettings.fogColor = oldFog;
            RenderSettings.ambientSkyColor = oldSky;
            RenderSettings.ambientEquatorColor = oldHorizon;
            RenderSettings.ambientGroundColor = oldGround;
        }
    }
}

using UnityEngine;

namespace GraveRobbers.Interaction
{
    // One spatial engine loop per truck. Remote listeners derive revs from vehicle travel.
    public sealed class PickupEngineAudio : MonoBehaviour
    {
        AudioSource _source;
        PickupSystem _driver;
        Vector3 _lastPosition;
        float _speed;
        float _cutoff;
        bool _running;

        internal static void SetDriver(PickupSystem player, bool driving)
        {
            var truck = PickupVehicle.Current;
            if (!truck) return;
            if (!truck.TryGetComponent(out PickupEngineAudio engine))
            {
                if (!driving) return;
                engine = truck.gameObject.AddComponent<PickupEngineAudio>();
            }
            if (driving) engine._driver = player;
            else if (engine._driver == player) engine._driver = null;
        }

        void Awake()
        {
            _lastPosition = transform.position;
            _source = gameObject.AddComponent<AudioSource>();
            _source.playOnAwake = false;
            _source.loop = true;
            _source.spatialBlend = 1;
            _source.dopplerLevel = 0;
            _source.minDistance = 3;
            _source.maxDistance = 32;
            _source.volume = 0;
            _source.clip = CreateLoop();
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0) return;
            float speed = Vector3.Distance(transform.position, _lastPosition) / dt;
            _lastPosition = transform.position;
            _speed = Mathf.Lerp(_speed, Mathf.Min(speed, 34f), 1f - Mathf.Exp(-5f * dt));
            var tank = FuelFiller.Current;
            bool running = _driver && _driver.IsSpawned && _driver.EngineRunning && (!tank || !tank.Empty);
            if (_running && !running && tank && tank.Empty) _cutoff = .52f;
            _running = running;
            float revs = Mathf.Clamp01(_speed / 28f);
            float volume = running ? .24f + .16f * revs : 0;
            float pitch = .85f + 1.6f * revs;
            if (running) _cutoff = 0;
            if (_cutoff > 0)
            {
                // Two fading misfires as the fuel supply runs out.
                float fade = _cutoff / .52f;
                pitch *= .55f + .45f * fade;
                volume = Mathf.Repeat(fade * 2, 1) > .45f ? .28f * fade : 0;
                _cutoff -= dt;
            }
            _source.pitch = pitch;
            _source.volume = Mathf.MoveTowards(_source.volume, volume, dt * 4);
            if (_source.volume > 0 && !_source.isPlaying) _source.Play();
            if (_source.volume == 0 && _cutoff <= 0 && _source.isPlaying) _source.Stop();
        }

        static AudioClip CreateLoop()
        {
            const int rate = 24000;
            var samples = new float[rate * 2];
            var random = new System.Random(164);
            float noise = 0;
            for (int i = 0; i < samples.Length; i++)
            {
                float t = i * (2f * Mathf.PI / rate);
                float phase = 42 * t + .12f * Mathf.Sin(3 * t) + .06f * Mathf.Sin(7 * t);
                noise += .15f * ((float)random.NextDouble() * 2 - 1 - noise);
                float pulse = .5f + .5f * Mathf.Cos(phase);
                samples[i] = .36f * Mathf.Sin(phase) + .23f * Mathf.Sin(phase * 2)
                    + .13f * Mathf.Sin(phase * 3) + .08f * Mathf.Sin(phase * .5f)
                    + .19f * noise * pulse;
            }
            var clip = AudioClip.Create("Pickup engine", samples.Length, 1, rate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        void OnDestroy()
        {
            if (_source && _source.clip) Destroy(_source.clip);
        }
    }
}

using UnityEngine;

namespace GraveRobbers.Interaction
{
    // One spatial engine loop per truck. Remote listeners derive revs from vehicle travel.
    public sealed class PickupEngineAudio : MonoBehaviour
    {
        AudioSource _source;
        AudioSource _switch;
        AudioClip _start, _stop;
        float _phase, _vibration, _kick;
        internal Vector3 SeatOffset { get; private set; }
        internal float CabinRoll { get; private set; }
        PickupSystem _driver;
        Vector3 _lastPosition;
        float _speed;
        float _cutoff;
        bool _running;
        internal bool Running => _running;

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
            else if (engine._driver == player)
            {
                engine._driver = null;
                engine._switch.Stop();
            }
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
            _switch = gameObject.AddComponent<AudioSource>();
            _switch.playOnAwake = false;
            _switch.spatialBlend = 1;
            _switch.dopplerLevel = 0;
            _switch.minDistance = 1.5f;
            _switch.maxDistance = 14f;
            _switch.volume = .48f;
            _start = CreateSwitch(true);
            _stop = CreateSwitch(false);
        }

        internal void TurnKey(bool starting, float elapsed)
        {
            var clip = starting ? _start : _stop;
            if (elapsed >= clip.length) return;
            _switch.Stop();
            _switch.clip = clip;
            // Seek past network transit time so the click follows the visible turn.
            _switch.timeSamples = Mathf.Clamp((int)(elapsed * clip.frequency), 0, clip.samples - 1);
            _switch.Play();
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
            float revs = Mathf.Clamp01(_speed / 28f);
            if (running && !_running) _kick = 1;
            _running = running;
            UpdateVibration(dt, revs);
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

        AudioSource _impact;
        float _hitTime = -1f, _hitSide;

        internal void CabinStrike(Vector3 point)
        {
            if (Time.time - _hitTime < .09f) return;
            if (!_impact)
            {
                _impact = gameObject.AddComponent<AudioSource>();
                _impact.playOnAwake = false;
                _impact.spatialBlend = 1;
                _impact.dopplerLevel = 0;
                _impact.minDistance = 2;
                _impact.maxDistance = 16;
                _impact.volume = .42f;
                _impact.clip = CabinThump();
            }
            _hitSide = Mathf.Sign(transform.InverseTransformPoint(point).x);
            _hitTime = Time.time;
            if (TryGetComponent(out PickupVehicle truck))
                truck.ReactToCabinStrike(point, _hitSide);
            _impact.pitch = 1f + .06f*Mathf.Sin(_hitTime*13f);
            _impact.Play();
        }

        static AudioClip CabinThump()
        {
            const int rate = 24000;
            var samples = new float[rate/3];
            var rng = new System.Random(513);
            for (int i=0; i<samples.Length; i++)
            {
                float t = i/(float)rate;
                float noise = (float)rng.NextDouble()*2-1;
                samples[i] = .48f*Mathf.Sin(530*t)*Mathf.Exp(-19*t)
                    + .21f*Mathf.Sin(1740*t)*Mathf.Exp(-31*t)
                    + .28f*noise*Mathf.Exp(-95*t);
            }
            var clip = AudioClip.Create("Cabin strike",samples.Length,1,rate,false);
            clip.SetData(samples,0);
            return clip;
        }

        void UpdateVibration(float dt, float revs)
        {
            _phase = Mathf.Repeat(_phase + (8.5f + 6f * revs) * dt, 1f);
            _vibration = Mathf.MoveTowards(_vibration, _running ? 1f : 0f, dt * 7f);
            _kick = Mathf.MoveTowards(_kick, 0f, dt * 3.5f);
            float angle = _phase * 2f * Mathf.PI;
            float amplitude = .00085f * _vibration + .002f * _kick;
            SeatOffset = new Vector3(.42f * Mathf.Cos(angle), Mathf.Sin(angle), 0) * amplitude;
            float age = Time.time - _hitTime;
            float impact = CabinDeflection(age);
            SeatOffset += Vector3.left * (_hitSide * .008f * impact);
            CabinRoll = _hitSide * .65f * impact;
        }

        static float CabinDeflection(float age)
        {
            const float pushTime = .06f, settleTime = .24f;
            if (age < 0f || age >= pushTime + settleTime) return 0f;
            return age < pushTime
                ? Mathf.SmoothStep(0f, 1f, age / pushTime)
                : Mathf.SmoothStep(1f, 0f, (age - pushTime) / settleTime);
        }

        static AudioClip CreateSwitch(bool starting)
        {
            const int rate = 24000;
            const float turn = VehicleIgnition.SwitchTime;
            const float tau = 2f * Mathf.PI;
            var samples = new float[(int)(rate * (turn + (starting ? .34f : .15f)))];
            var random = new System.Random(327);
            float rotor = 0, noise = 0;
            for (int i = 0; i < samples.Length; i++)
            {
                float t = (float)i / rate - turn;
                float white = (float)random.NextDouble() * 2f - 1f;
                noise += .23f * (white - noise);
                float sample = Click(t + .115f, white) * .65f + Click(t, white);
                if (starting)
                {
                    // Starter winds up against compression, then spins down as the key springs back.
                    float u = t + .095f;
                    float load = .5f + .5f * Mathf.Sin(tau * (8f + 6f * u) * u);
                    float rpmHz = 38f + 43f * Mathf.Clamp01(u * 5f) - 11f * load;
                    rotor += tau * rpmHz / rate;
                    float envelope = Mathf.Clamp01(u * 65f) * Mathf.Clamp01((.25f - t) * 7f);
                    sample += envelope * (.16f * Mathf.Sin(rotor) + .09f * Mathf.Sin(2 * rotor)
                        + .065f * Mathf.Sin(9 * rotor) + .3f * noise) * (.65f + .35f * load);
                    sample += .45f * Click(t - .18f, white);
                }
                samples[i] = Mathf.Clamp(sample, -1f, 1f);
            }
            var clip = AudioClip.Create(starting ? "Pickup starter" : "Pickup key off", samples.Length, 1, rate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        static float Click(float t, float noise)
        {
            if (t < 0 || t > .09f) return 0;
            return .48f * noise * Mathf.Exp(-310f * t)
                + .29f * Mathf.Sin(2f * Mathf.PI * 1260f * t) * Mathf.Exp(-120f * t)
                + .2f * Mathf.Sin(2f * Mathf.PI * 365f * t) * Mathf.Exp(-85f * t);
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
            if (_impact && _impact.clip) Destroy(_impact.clip);
            if (_start) Destroy(_start);
            if (_stop) Destroy(_stop);
        }
    }
}

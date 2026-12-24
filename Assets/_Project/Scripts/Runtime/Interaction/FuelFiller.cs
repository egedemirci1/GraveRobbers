using UnityEngine;

namespace GraveRobbers.Interaction
{
    public sealed class FuelFiller : MonoBehaviour
    {
        [SerializeField, Min(1)] int capacityLitres = 60;
        [SerializeField, Min(0)] float startingLitres = 30f;
        [SerializeField, Min(1)] float metresPerLitre = 100f;
        public int CapacityMl => (Mathf.Max(1, capacityLitres) +
            (World.SeededRoute.Current ? World.SeededRoute.Current.TankUpgrade * 20 : 0)) * 1000;
        internal float RouteBudget(bool departure) =>
            (departure ? Mathf.Clamp(startingLitres, 0, CapacityMl / 1000f) : CapacityMl / 1000f)
            * Mathf.Max(1, metresPerLitre) * .8f;
        public int Millilitres { get; private set; }
        public float Fraction => (float)Millilitres / CapacityMl;
        public bool Empty => Millilitres == 0;
        public bool Open { get; private set; }
        internal PickupSystem Pourer { get; set; }
        public bool Moving => _phase != (Open ? 1f : 0f);

        Transform _flap, _plug;
        Vector3 _seat;
        float _phase;
        static FuelFiller _current;

        void OnDestroy()
        {
            if (_current == this) _current = null;
        }

        public static FuelFiller Current
        {
            get
            {
                if (_current) return _current;
                PickupVehicle.Ensure();
                var truck = PickupVehicle.Current;
                if (!truck) return null;
                var socket = truck.transform.Find("FuelFiller");
                if (!socket) return null;
                if (!socket.TryGetComponent(out _current))
                    _current = socket.gameObject.AddComponent<FuelFiller>();
                return _current;
            }
        }

        void Awake()
        {
            Millilitres = Mathf.Clamp(Mathf.RoundToInt(startingLitres * 1000f), 0, CapacityMl);
            _flap = transform.Find("FillerFlap");
            _plug = transform.Find("FillerPlug");
            _seat = _plug.localPosition;
            var gauge = transform.parent.Find("DashFuelGauge");
            if (gauge && !gauge.TryGetComponent<DashFuelGauge>(out _))
                gauge.gameObject.AddComponent<DashFuelGauge>().Bind(this);
        }

        public bool InReach(Vector3 feet)
        {
            Vector3 offset = feet + Vector3.up - transform.position;
            return offset.sqrMagnitude <= 1.65f * 1.65f && Vector3.Dot(offset, transform.forward) > .05f;
        }

        public bool AimedAt(Transform eye, RaycastHit hit)
        {
            var plane = new Plane(transform.forward, transform.position);
            var ray = new Ray(eye.position, eye.forward);
            if (!plane.Raycast(ray, out float distance) || distance > 2.1f) return false;
            if (hit.collider && hit.distance < distance &&
                !hit.collider.transform.IsChildOf(transform.parent)) return false;
            return (ray.GetPoint(distance) - transform.position).sqrMagnitude < .18f * .18f;
        }

        double _partialMl;

        // Server only. Carry sub-millilitre distance across samples and driver changes.
        internal void Consume(float metres)
        {
            if (Empty || metres <= 0) return;
            _partialMl += metres * 1000.0 / Mathf.Max(1f, metresPerLitre);
            int used = (int)_partialMl;
            Millilitres = Mathf.Max(0, Millilitres - used);
            _partialMl = Empty ? 0 : _partialMl - used;
        }

        public void SetState(bool open, int millilitres, bool snap)
        {
            Millilitres = Mathf.Clamp(millilitres, 0, CapacityMl);
            Open = open;
            if (snap)
            {
                _phase = open ? 1f : 0f;
                Pose();
            }
        }

        void Update()
        {
            if (!Moving) return;
            _phase = Mathf.MoveTowards(_phase, Open ? 1f : 0f, Time.deltaTime / .95f);
            Pose();
        }

        float Ease(float start, float end) =>
            Mathf.SmoothStep(0, 1, Mathf.InverseLerp(start, end, _phase));

        void Pose()
        {
            _flap.localRotation = Quaternion.Euler(0, -108f * Ease(0, .4f), 0);
            float twist = Ease(.4f, .72f);
            float park = Ease(.72f, 1);
            // Stow the plug against the inside face of the open flap.
            Vector3 holder = _flap.localPosition + _flap.localRotation * new Vector3(.106f, 0, -.015f);
            _plug.localPosition = Vector3.Lerp(_seat + Vector3.forward * (.047f * twist), holder, park)
                + Vector3.forward * (.036f * Mathf.Sin(park * Mathf.PI));
            _plug.localRotation = Quaternion.Euler(0, 72f * park, 360f * twist);
        }
    }
}

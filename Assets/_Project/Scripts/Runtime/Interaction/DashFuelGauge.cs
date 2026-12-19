using UnityEngine;

namespace GraveRobbers.Interaction
{
    public sealed class DashFuelGauge : MonoBehaviour
    {
        const float Sweep = 66f;
        static readonly int Emission = Shader.PropertyToID("_EmissionColor");
        static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        MaterialPropertyBlock _bulb;
        FuelFiller _tank;
        Transform _needle;
        Renderer _lamp;
        float _angle;
        int _lastLight = -1;

        internal static int WarningLevel(float fraction)
        {
            if (fraction <= 0) return 3;
            if (fraction <= .10f) return 2;
            return fraction <= .20f ? 1 : 0;
        }

        internal void Bind(FuelFiller tank)
        {
            _bulb ??= new MaterialPropertyBlock();
            _tank = tank;
            _needle = transform.Find("FuelNeedle");
            _lamp = transform.Find("ReserveLamp").GetComponent<Renderer>();
            _angle = TargetAngle();
            Update();
        }

        float TargetAngle() => Mathf.Lerp(-Sweep, Sweep, _tank.Fraction);

        void Update()
        {
            if (!_tank) return;
            _angle = Mathf.Lerp(_angle, TargetAngle(), 1f - Mathf.Exp(-7f * Time.deltaTime));
            _needle.localRotation = Quaternion.Euler(0, 0, _angle);

            int light = WarningLevel(_tank.Fraction);
            if (light == 2 && Mathf.Repeat(Time.time, .9f) > .55f) light = 0;
            if (light == _lastLight) return;
            _lastLight = light;
            Color tint = light == 1 ? new Color(1f, .34f, .015f) : new Color(1f, .018f, .005f);
            _bulb.SetColor(BaseColor, light == 0 ? new Color(.22f, .045f, .025f) : tint);
            _bulb.SetColor(Emission, light == 0 ? Color.black : tint * 2f);
            _lamp.SetPropertyBlock(_bulb);
        }
    }
}

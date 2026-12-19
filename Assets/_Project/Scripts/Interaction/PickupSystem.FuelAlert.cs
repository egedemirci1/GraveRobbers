using UnityEngine;
using UnityEngine.UI;

namespace GraveRobbers.Interaction
{
    public partial class PickupSystem
    {
        Text _fuelAlert;
        AudioSource _fuelChime;
        int _lastFuelAlert;
        float _hideFuelAlert;

        void UpdateFuelAlert()
        {
            var tank = _driving && !InTransit ? FuelFiller.Current : null;
            int level = tank ? DashFuelGauge.WarningLevel(tank.Fraction) : 0;
            if (level < 2 || level < _lastFuelAlert)
            {
                if (_fuelAlert) _fuelAlert.enabled = false;
                if (_fuelChime && _fuelChime.isPlaying) _fuelChime.Stop();
            }
            else if (level > _lastFuelAlert)
            {
                EnsureFuelAlert();
                _fuelAlert.text = level == 3 ? "YAKIT BİTTİ  •  Bidonla yakıt ekle" : "KRİTİK YAKIT SEVİYESİ";
                _fuelAlert.enabled = true;
                _hideFuelAlert = Time.unscaledTime + 3f;
                _fuelChime.Play();
            }
            else if (_fuelAlert && Time.unscaledTime >= _hideFuelAlert)
                _fuelAlert.enabled = false;
            _lastFuelAlert = level;
        }

        void EnsureFuelAlert()
        {
            if (_fuelAlert) return;
            EnsureHud();
            var go = new GameObject("Low fuel", typeof(RectTransform));
            go.transform.SetParent(_hudRoot.transform, false);
            _fuelAlert = go.AddComponent<Text>();
            var rect = _fuelAlert.rectTransform;
            rect.anchorMin = rect.anchorMax = new Vector2(.5f, .18f);
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = new Vector2(560, 60);
            _fuelAlert.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            _fuelAlert.fontSize = 25;
            _fuelAlert.fontStyle = FontStyle.Bold;
            _fuelAlert.alignment = TextAnchor.MiddleCenter;
            _fuelAlert.color = new Color(1, .72f, .32f);
            _fuelAlert.raycastTarget = false;
            go.AddComponent<Outline>().effectColor = new Color(0, 0, 0, .9f);
            _fuelChime = go.AddComponent<AudioSource>();
            _fuelChime.playOnAwake = false;
            _fuelChime.spatialBlend = 0;
            _fuelChime.clip = CreateFuelChime();
        }

        static AudioClip CreateFuelChime()
        {
            const int rate = 24000;
            var samples = new float[rate / 2];
            for (int i = 0; i < samples.Length; i++)
            {
                float t = (float)i / rate;
                float pulse = t % .25f;
                float envelope = Mathf.Clamp01(pulse * 120) * Mathf.Exp(-18f * pulse);
                float frequency = t < .25f ? 880 : 660;
                samples[i] = .17f * envelope * Mathf.Sin(2f * Mathf.PI * frequency * pulse);
            }
            var clip = AudioClip.Create("Fuel chime", samples.Length, 1, rate, false);
            clip.SetData(samples, 0);
            return clip;
        }
    }
}

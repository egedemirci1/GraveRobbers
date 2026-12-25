using UnityEngine;

namespace GraveRobbers.World
{
    internal sealed class LampBudget : MonoBehaviour
    {
        internal static LampBudget Instance { get; private set; }
        const int Count = 6;
        readonly Light[] lights = new Light[Count];
        readonly RouteLamp[] selected = new RouteLamp[Count];
        readonly float[] distances = new float[Count];
        Camera view;
        float next;

        void Awake()
        {
            Instance = this;
            for (int i = 0; i < Count; i++)
            {
                var go = new GameObject("Pooled roadside light");
                go.transform.SetParent(transform, false);
                lights[i] = go.AddComponent<Light>();
                lights[i].type = LightType.Spot;
                lights[i].spotAngle = 105;
                lights[i].innerSpotAngle = 65;
                lights[i].color = new Color(1f,.72f,.42f);
                lights[i].shadows = LightShadows.None;
                lights[i].enabled = false;
            }
        }

        void LateUpdate()
        {
            if (Time.unscaledTime < next) return;
            next = Time.unscaledTime + .35f;
            if (!view || !view.isActiveAndEnabled) view = Camera.main;
            if (!view)
            {
                foreach (var light in lights) light.enabled = false;
                return;
            }
            Vector3 eye = view.transform.position;
            for (int i = 0; i < Count; i++)
            {
                selected[i] = null;
                distances[i] = 65f * 65f;
            }
            foreach (var lamp in RouteLamp.Active)
            {
                if (!lamp) continue;
                float d = (lamp.transform.position - eye).sqrMagnitude;
                for (int i = 0; i < Count; i++)
                {
                    if (d >= distances[i]) continue;
                    for (int j = Count - 1; j > i; j--)
                    {
                        distances[j] = distances[j-1];
                        selected[j] = selected[j-1];
                    }
                    distances[i] = d;
                    selected[i] = lamp;
                    break;
                }
            }
            for (int i = 0; i < Count; i++)
            {
                var lamp = selected[i];
                lights[i].enabled = lamp;
                if (!lamp) continue;
                lights[i].transform.position = lamp.transform.position;
                lights[i].transform.rotation = Quaternion.LookRotation(Vector3.down, Vector3.forward);
                lights[i].range = lamp.range;
                lights[i].intensity = lamp.intensity;
            }
        }

        void OnDestroy() { if (Instance == this) Instance = null; }
    }
}

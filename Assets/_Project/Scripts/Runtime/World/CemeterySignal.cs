using UnityEngine;

namespace GraveRobbers.World
{
    internal sealed class CemeterySignal : MonoBehaviour
    {
        static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        static readonly int LegacyColor = Shader.PropertyToID("_Color");
        static readonly int Emission = Shader.PropertyToID("_EmissionColor");
        readonly MaterialPropertyBlock block = new();
        Light lamp;
        Renderer source;
        Color tint;
        float strength, speed, phase;

        internal void Bind(Light light,Renderer renderer,Color color,float intensity,float pulseSpeed,float offset)
        {
            lamp=light; source=renderer; tint=color;
            strength=intensity; speed=pulseSpeed; phase=offset;
        }

        void Update()
        {
            if (!lamp || !source) return;
            float pulse=.55f+.45f*(.5f+.5f*Mathf.Sin(Time.time*speed+phase));
            lamp.intensity=strength*pulse;
            source.GetPropertyBlock(block);
            block.SetColor(BaseColor,tint*(.52f+.48f*pulse));
            block.SetColor(LegacyColor,tint*(.52f+.48f*pulse));
            block.SetColor(Emission,tint*(.2f+.8f*pulse));
            source.SetPropertyBlock(block);
        }
    }
}

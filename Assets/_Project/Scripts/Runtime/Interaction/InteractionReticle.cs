using UnityEngine;
using UnityEngine.UI;

namespace GraveRobbers.Interaction
{
    internal enum AimCue { Hidden, Dot, Use, Blocked, Ground, Weapon }

    // Local overlay only. Keep this separate from the prompt's fading CanvasGroup.
    public sealed class InteractionReticle : MonoBehaviour
    {
        const float Transition = .12f;
        const int Size = 96;
        const float Units = 32f;
        static readonly Color Paper = new Color32(255, 249, 232, 255);
        static readonly Color Red = new Color32(255, 128, 113, 255);
        static readonly Color Amber = new Color32(246, 201, 132, 255);

        RawImage _dot, _ring, _slash, _cross;
        AimCue _cue;
        float _kick, _focus, _blocked, _ground, _armed;

        void Awake()
        {
            _dot = Layer("Aim point", Shape.Point);
            _ring = Layer("Interaction ring", Shape.Ring);
            _slash = Layer("Blocked", Shape.Slash);
            _cross = Layer("Weapon sight", Shape.Cross);
        }

        internal void Set(AimCue cue, float kick = 0)
        {
            _cue = cue;
            _kick = Mathf.Clamp01(kick);
        }

        void LateUpdate()
        {
            if (_cue == AimCue.Hidden || Cursor.visible)
            {
                _focus = _blocked = _ground = _armed = 0;
                _dot.enabled = _ring.enabled = _slash.enabled = _cross.enabled = false;
                return;
            }

            float step = Time.unscaledDeltaTime / Transition;
            bool ring = _cue is AimCue.Use or AimCue.Blocked or AimCue.Ground;
            _focus = Mathf.MoveTowards(_focus, ring ? 1 : 0, step);
            _blocked = Mathf.MoveTowards(_blocked, _cue == AimCue.Blocked ? 1 : 0, step);
            _ground = Mathf.MoveTowards(_ground, _cue == AimCue.Ground ? 1 : 0, step);
            _armed = Mathf.MoveTowards(_armed, _cue == AimCue.Weapon ? 1 : 0, step);

            float t = Mathf.SmoothStep(0, 1, _focus);
            Color tint = Color.Lerp(Color.Lerp(Paper, Amber, _ground), Red, _blocked);
            float scale = Mathf.Lerp(.65f, 1f, t);
            Draw(_dot, tint, (.75f + .2f * t) * (1 - Mathf.Max(_armed, _blocked)), 1);
            Draw(_ring, tint, t, scale);
            Draw(_slash, Red, _blocked, scale);
            Draw(_cross, Paper, _armed, 1 + .38f * _kick);
        }

        static void Draw(RawImage layer, Color color, float opacity, float scale)
        {
            layer.enabled = opacity > .001f;
            if (!layer.enabled) return;
            color.a = opacity;
            layer.color = color;
            layer.rectTransform.localScale = Vector3.one * scale;
        }

        enum Shape { Point, Ring, Slash, Cross }

        RawImage Layer(string label, Shape shape)
        {
            var go = new GameObject(label, typeof(RectTransform), typeof(RawImage));
            var layer = go.GetComponent<RawImage>();
            var rect = layer.rectTransform;
            rect.SetParent(transform, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(.5f, .5f);
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = Vector2.one * Units;
            layer.raycastTarget = false;
            layer.enabled = false;
            layer.texture = Icon(shape);
            return layer;
        }

        // Rasterize once at 3x resolution. Mipmaps preserve the thin outline on small screens.
        static Texture2D Icon(Shape shape)
        {
            var tex = new Texture2D(Size, Size, TextureFormat.RGBA32, true)
            {
                name = "Reticle " + shape,
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Trilinear
            };
            var pixels = new Color32[Size * Size];
            for (int y = 0; y < Size; y++)
            for (int x = 0; x < Size; x++)
            {
                float u = (x + .5f - Size / 2) * Units / Size;
                float v = (y + .5f - Size / 2) * Units / Size;
                float r = Mathf.Sqrt(u * u + v * v);
                float distance = shape switch
                {
                    Shape.Point => r - 2.35f,
                    Shape.Ring => Mathf.Abs(r - 9f) - .85f,
                    Shape.Slash => Mathf.Max(Mathf.Abs(u - v) * .7071f - .85f, r - 8.5f),
                    _ => Mathf.Max(Mathf.Min(Mathf.Abs(u), Mathf.Abs(v)) - .8f, Mathf.Abs(r - 7) - 3)
                };
                float ink = Mathf.Clamp01(.5f - distance * 3);
                float alpha = Mathf.Lerp(.72f * Mathf.Clamp01((1.45f - distance) * 2), 1, ink);
                pixels[y * Size + x] = new Color(ink, ink, ink, alpha);
            }
            tex.SetPixels32(pixels);
            tex.Apply(true, true);
            return tex;
        }

        void OnDestroy()
        {
            Release(_dot);
            Release(_ring);
            Release(_slash);
            Release(_cross);
        }

        static void Release(RawImage layer)
        {
            if (layer && layer.texture) Destroy(layer.texture);
        }
    }
}

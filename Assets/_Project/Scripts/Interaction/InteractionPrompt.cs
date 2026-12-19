using UnityEngine;
using UnityEngine.UI;

namespace GraveRobbers.Interaction
{
    // A single non-interactive overlay. All positions are relative to the sight line.
    public sealed class InteractionPrompt : MonoBehaviour
    {
        static readonly Color Paper = new Color32(255, 249, 232, 255);
        static readonly Color Amber = new Color32(246, 201, 132, 255);
        static readonly Color Ink = new Color32(35, 29, 24, 255);
        RectTransform _root, _keys, _meter, _fill;
        CanvasGroup _group;
        CanvasGroup _exitHint;
        bool _showExit;
        Text _title, _reading, _key, _action, _secondary;
        RectTransform _keycap, _mouse, _leftRule, _rightRule;
        Font _font;
        Texture2D _shade, _mouseIcon;
        float _visibility;
        bool _visible;

        public void Build()
        {
            _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            _root = Rect(transform, "Interaction", 400, 136);
            _group = _root.gameObject.AddComponent<CanvasGroup>();
            _group.blocksRaycasts = false;
            _group.interactable = false;
            _group.alpha = 0;
            _root.anchoredPosition = new Vector2(0, -116);
            CreateShade();
            _title = Label(_root, "Subject", 19, Amber, true);
            _leftRule = Rule(-1);
            _rightRule = Rule(1);
            _keys = Rect(_root, "Actions", 400, 30);
            _keycap = Panel(_keys, "Key", 25, 25, Paper);
            _keycap.gameObject.AddComponent<Shadow>().effectDistance = new Vector2(0, -2);
            _key = Label(_keycap, "Letter", 17, Ink, true, false);
            _action = Label(_keys, "Action", 21, Paper);
            _mouse = Rect(_keys, "Mouse", 20, 28);
            CreateMouseIcon();
            _secondary = Label(_keys, "Secondary", 21, Paper);
            _reading = Label(_root, "Volume", 18, Paper);
            _meter = Panel(_root, "Tank", 182, 4, new Color(0, 0, 0, .62f));
            _fill = Panel(_meter, "Level", 0, 4, Amber);
            _fill.pivot = new Vector2(0, .5f);
            _fill.anchorMin = _fill.anchorMax = new Vector2(0, .5f);
            _fill.anchoredPosition = Vector2.zero;
            BuildExitHint();
        }

        void BuildExitHint()
        {
            // Keep this outside the fading aim prompt, including at a fuel station.
            var row = Rect(transform, "Vehicle exit", 180, 36);
            row.anchoredPosition = new Vector2(0, -127);
            _exitHint = row.gameObject.AddComponent<CanvasGroup>();
            _exitHint.alpha = 0;
            _exitHint.blocksRaycasts = false;
            _exitHint.interactable = false;
            var shade = Rect(row, "Contrast", 230, 78).gameObject.AddComponent<RawImage>();
            shade.texture = _shade;
            shade.raycastTarget = false;
            var key = Panel(row, "Key", 25, 25, Paper);
            key.gameObject.AddComponent<Shadow>().effectDistance = new Vector2(0, -2);
            Label(key, "Letter", 17, Ink, true, false).text = "E";
            var action = Label(row, "Action", 21, Paper);
            action.text = "Araçtan in";
            key.anchoredPosition = new Vector2(-Mathf.Round(action.preferredWidth / 2) - 5, 0);
            action.rectTransform.anchoredPosition = new Vector2(16, 0);
        }

        public void SetExitHint(bool visible) => _showExit = visible;

        public void Show(string title, string key, string action, string secondary = null,
            string reading = null, float level = 0)
        {
            bool metered = reading != null;
            _visible = true;
            if (_title.text != title || _key.text != (key ?? "") || _action.text != action ||
                _secondary.text != (secondary ?? "") || _meter.gameObject.activeSelf != metered)
            {
                _title.text = title;
                float y = metered ? 45 : 17;
                _title.rectTransform.anchoredPosition = new Vector2(0, y);
                float edge = Mathf.Ceil(_title.preferredWidth * .5f) + 24;
                _leftRule.anchoredPosition = new Vector2(-edge, y);
                _rightRule.anchoredPosition = new Vector2(edge, y);
                _keys.anchoredPosition = new Vector2(0, metered ? -40 : -16);
                _meter.gameObject.SetActive(metered);
                _reading.gameObject.SetActive(metered);
                _reading.rectTransform.anchoredPosition = new Vector2(0, 17);
                _meter.anchoredPosition = new Vector2(0, -8);
                LayoutActions(key, action, secondary);
            }
            if (metered)
            {
                _reading.text = reading;
                _fill.sizeDelta = new Vector2(182 * Mathf.Clamp01(level), 4);
            }
        }

        void LayoutActions(string key, string action, string secondary)
        {
            _key.text = key ?? "";
            _action.text = action;
            _secondary.text = secondary ?? "";
            _keycap.gameObject.SetActive(key != null);
            _mouse.gameObject.SetActive(secondary != null);
            float first = _action.preferredWidth, second = _secondary.preferredWidth;
            float width = first + (key != null ? 34 : 0) + (secondary != null ? 51 + second : 0);
            float x = -Mathf.Round(width / 2);
            _keycap.anchoredPosition = new Vector2(x + 12, 0);
            if (key != null) x += 34;
            _action.rectTransform.anchoredPosition = new Vector2(x + first / 2, 0);
            _mouse.anchoredPosition = new Vector2(x + first + 33, 0);
            _secondary.rectTransform.anchoredPosition = new Vector2(x + first + 51 + second / 2, 0);
        }

        public void Hide() => _visible = false;

        void LateUpdate()
        {
            if (_showExit)
            {
                var row = (RectTransform)_exitHint.transform;
                float y = !_visible ? -127f : _meter.gameObject.activeSelf ? -193f : -168f;
                row.anchoredPosition = new Vector2(0, Mathf.Lerp(row.anchoredPosition.y, y, 16f * Time.unscaledDeltaTime));
            }
            _exitHint.alpha = Mathf.MoveTowards(_exitHint.alpha, _showExit ? .9f : 0f, Time.unscaledDeltaTime * 7);
            float target = _visible ? 1 : 0;
            if (_visibility == target) return;
            _visibility = Mathf.MoveTowards(_visibility, target, Time.unscaledDeltaTime * (_visible ? 8 : 6));
            _group.alpha = Mathf.SmoothStep(0, 1, _visibility);
            _root.anchoredPosition = new Vector2(0, -116 + 5 * _group.alpha);
        }

        RectTransform Rule(int side)
        {
            var rule = Panel(_root, "Rule", 24, 1.6f, new Color(1f, .8f, .51f, .55f));
            var mark = Panel(rule, "Diamond", 4, 4, Amber);
            mark.anchoredPosition = new Vector2(-12 * side, 0);
            mark.localRotation = Quaternion.Euler(0, 0, 45);
            return rule;
        }

        void CreateMouseIcon()
        {
            _mouseIcon = new Texture2D(80, 112, TextureFormat.RGBA32, true);
            _mouseIcon.wrapMode = TextureWrapMode.Clamp;
            _mouseIcon.filterMode = FilterMode.Trilinear;
            for (int y = 0; y < 112; y++)
            for (int x = 0; x < 80; x++)
            {
                float dx = x - 39.5f, dy = y - 55.5f;
                float radius = new Vector2(dx, Mathf.Max(0, Mathf.Abs(dy) - 16)).magnitude;
                bool divider = Mathf.Abs(dy - 6) < 3 || (dy > 6 && Mathf.Abs(dx) < 3);
                Color color = radius > 38 ? Color.clear : radius > 31 ? Paper :
                    divider ? Ink : dy > 6 && dx < 0 ? Amber : dy > 6 ? new Color(.42f, .38f, .32f) : Ink;
                _mouseIcon.SetPixel(x, y, color);
            }
            _mouseIcon.Apply(true, true);
            var icon = _mouse.gameObject.AddComponent<RawImage>();
            icon.texture = _mouseIcon;
            icon.raycastTarget = false;
        }

        // Feather the contrast into the world instead of drawing a rectangular panel.
        void CreateShade()
        {
            const int size = 64;
            _shade = new Texture2D(size, size, TextureFormat.RGBA32, false);
            _shade.wrapMode = TextureWrapMode.Clamp;
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float radius = new Vector2(x - 31.5f, y - 31.5f).magnitude / 31.5f;
                float alpha = .52f * (1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.15f, 1, radius)));
                _shade.SetPixel(x, y, new Color(.035f, .025f, .015f, alpha));
            }
            _shade.Apply(false, true);
            var shade = Rect(_root, "Contrast", 460, 190).gameObject.AddComponent<RawImage>();
            shade.texture = _shade;
            shade.raycastTarget = false;
        }

        void OnDestroy()
        {
            if (_shade) Destroy(_shade);
            if (_mouseIcon) Destroy(_mouseIcon);
        }

        Text Label(Transform parent, string name, int size, Color color, bool bold = false, bool shadow = true)
        {
            var rect = Rect(parent, name, 400, 32);
            var text = rect.gameObject.AddComponent<Text>();
            text.font = _font;
            text.fontSize = size;
            text.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
            text.alignment = TextAnchor.MiddleCenter;
            text.color = color;
            text.raycastTarget = false;
            text.supportRichText = false;
            if (shadow)
            {
                var fx = rect.gameObject.AddComponent<Shadow>();
                fx.effectDistance = new Vector2(0, -1.5f);
                fx.effectColor = new Color(0, 0, 0, .85f);
            }
            return text;
        }

        static RectTransform Panel(Transform parent, string name, float w, float h, Color color)
        {
            var rect = Rect(parent, name, w, h);
            var image = rect.gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return rect;
        }

        static RectTransform Rect(Transform parent, string name, float w, float h)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.sizeDelta = new Vector2(w, h);
            return rect;
        }
    }
}

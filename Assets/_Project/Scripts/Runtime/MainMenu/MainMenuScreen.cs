using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.InputSystem;

namespace GraveRobbers.MainMenu
{
    public sealed class MainMenuScreen : MonoBehaviour
    {
        [SerializeField] MenuBackdrop backdrop;
        RectTransform frame, panel;
        GameObject page;
        Font font;
        Material selection;
        Texture2D lettering;
        float beamY, trailY, pulse;
        RadioOption focused;
        readonly System.Collections.Generic.List<RadioOption> rows = new();
        float velocity;
        bool home;
        readonly Color ink = new Color(.65f, .94f, .65f, 1);


        void Awake()
        {
            Application.runInBackground = true;
            AudioListener.volume = PlayerPrefs.GetFloat("MasterVolume", 1);
        }

        void Start()
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            var cursor = Resources.Load<Texture2D>("Cursor/RadioCursor");
            if (cursor != null) Cursor.SetCursor(cursor, new Vector2(2, 2), CursorMode.Auto);
            font = Resources.Load<Font>("Radio/VT323");
            selection = new Material(Resources.Load<Shader>("Radio/RadioSelection"));
            var canvasGo = new GameObject("Menu Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasGo.transform.SetParent(transform, false);
            canvasGo.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            scaler.referenceResolution = new Vector2(1920, 1080);
            if (EventSystem.current == null)
                new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            frame = Rect("Video Frame", canvasGo.transform);
            frame.sizeDelta = scaler.referenceResolution;
            var raw = Rect("Background", frame).gameObject.AddComponent<RawImage>();
            Stretch(raw.rectTransform);
            raw.raycastTarget = false;
            backdrop.Initialize(raw);
            panel = Rect("Radio Screen", frame);
            panel.anchorMin = panel.anchorMax = new Vector2(.513f, .245f);
            panel.sizeDelta = new Vector2(800, 366);
            panel.anchoredPosition = Vector2.zero;
            var result = SessionLaunch.TakeReturnPage();
            if (result == SessionLaunch.ReturnPage.Main) ShowMain();
            else ShowDefeat(result);
        }

        void ShowDefeat(SessionLaunch.ReturnPage result)
        {
            ResetPage();
            TextAt("TEAM LOST", page.transform, 0, .78f, 1, .98f, 27);
            if (result == SessionLaunch.ReturnPage.Guest)
                Label("REJOIN GAME", .45f, .72f, ShowJoin);
            else
            {
                if (result == SessionLaunch.ReturnPage.Station && World.SeededRoute.HasStationSave)
                    Label("RETRY FROM STATION", .52f, .75f, () => SessionLaunch.Begin(true, "", 7777, true));
                Label("NEW GAME", .28f, .50f, () =>
                {
                    if (World.SeededRoute.HasStationSave) ConfirmNewGame();
                    else SessionLaunch.Begin(true, "", 7777);
                });
            }
            Label("MAIN MENU", .03f, .25f, ShowMain);
        }

        void ShowMain()
        {
            ResetPage();
            home = true;
            page.GetComponent<Image>().enabled = false;
            var strip = Rect("Phosphor", page.transform).gameObject.AddComponent<RawImage>();
            strip.raycastTarget = false;
            strip.material = selection;
            strip.rectTransform.sizeDelta = new Vector2(RadioLegends.Width, RadioLegends.Height);
            AddRow("HOST GAME", ShowHost);
            AddRow("JOIN GAME", ShowJoin);
            AddRow("SETTINGS", ShowSettings);
            AddRow("QUIT", ShowQuit);
            if (lettering == null) lettering = RadioLegends.Create(rows);
            strip.texture = lettering;
            focused = rows[0];
            beamY = trailY = RadioLegends.FirstRow;
            pulse = 0;
            UpdateBeam();
            focused.Select();
            if (!string.IsNullOrEmpty(SessionLaunch.Message))
            {
                var message = TextAt(SessionLaunch.Message, page.transform, 0, 0, 1, .10f, 25);
                message.color = new Color(1, .75f, .42f);
                SessionLaunch.Message = "";
            }
        }

        void AddRow(string title, UnityEngine.Events.UnityAction action, float left = .08f, float right = .92f)
        {
            var rect = Rect(title, page.transform);
            rect.sizeDelta = new Vector2(748, 78);
            rect.anchoredPosition = new Vector2(0, RadioLegends.FirstRow - RadioLegends.Pitch * rows.Count);
            var hit = rect.gameObject.AddComponent<Image>();
            hit.color = Color.clear;
            var row = rect.gameObject.AddComponent<RadioOption>();
            row.targetGraphic = hit;
            row.onClick.AddListener(action);
            row.transition = Selectable.Transition.None;
            row.Focus = option =>
            {
                if (option == focused) return;
                trailY = beamY;
                pulse = 1;
                focused = option;
            };
            rows.Add(row);
        }

        void Update()
        {
            if (!home)
            {
                if (Keyboard.current?.escapeKey.wasPressedThisFrame == true) ShowMain();
                return;
            }
            if (EventSystem.current.currentSelectedGameObject == null) focused.Select();
            float target = focused.GetComponent<RectTransform>().anchoredPosition.y;
            beamY = Mathf.SmoothDamp(beamY, target, ref velocity,
                .045f, Mathf.Infinity, Time.unscaledDeltaTime);
            pulse *= Mathf.Exp(-Time.unscaledDeltaTime * 15f);
            UpdateBeam();
        }

        void UpdateBeam()
        {
            selection.SetVector("_Beam", new Vector4(beamY, trailY, pulse, 0));
        }

        void OnDestroy()
        {
            Cursor.SetCursor(null, Vector2.zero, CursorMode.Auto);
            if (selection != null) Destroy(selection);
            if (lettering != null) Destroy(lettering);
        }

        void ShowJoin()
        {
            ResetPage();
            TextAt("JOIN GAME", page.transform, 0, .78f, 1, .98f, 27);
            FieldLabel("IP", .53f, .74f);
            FieldLabel("PORT", .29f, .50f);
            var address = Input("127.0.0.1", .53f, .74f);
            address.Select();
            var port = Input("7777", .29f, .50f);
            Label("CONNECT", .12f, .27f, () =>
            {
                if (string.IsNullOrWhiteSpace(address.text) || !ushort.TryParse(port.text, out ushort p) || p == 0)
                {
                    port.text = "7777";
                    return;
                }
                SessionLaunch.Begin(false, address.text.Trim(), p);
            });
            Label("BACK", .01f, .11f, ShowMain);
        }

        void ShowSettings()
        {
            ResetPage();
            TextAt("SETTINGS", page.transform, 0, .78f, 1, .98f, 27);
            float volume = PlayerPrefs.GetFloat("MasterVolume", 1);
            var label = TextAt("VOLUME  " + Mathf.RoundToInt(volume * 100) + "%", page.transform, 0, .58f, 1, .76f, 22);
            Label("-", .30f, .52f, () => { volume = Mathf.Clamp01(volume - .1f); SaveVolume(volume, label); }, .12f, .45f);
            Label("+", .30f, .52f, () => { volume = Mathf.Clamp01(volume + .1f); SaveVolume(volume, label); }, .55f, .88f);
            Label("BACK", .01f, .14f, ShowMain);
        }

        void SaveVolume(float volume, Text label)
        {
            AudioListener.volume = volume;
            PlayerPrefs.SetFloat("MasterVolume", volume);
            PlayerPrefs.Save();
            label.text = "VOLUME  " + Mathf.RoundToInt(volume * 100) + "%";
        }

        void ShowHost()
        {
            if (!World.SeededRoute.HasStationSave)
            {
                SessionLaunch.Begin(true, "", 7777);
                return;
            }
            ResetPage();
            TextAt("HOST GAME", page.transform, 0, .78f, 1, .98f, 27);
            Label("CONTINUE FROM STATION", .52f, .75f, () => SessionLaunch.Begin(true, "", 7777, true));
            Label("NEW GAME", .28f, .50f, ConfirmNewGame);
            Label("BACK", .03f, .25f, ShowMain);
        }

        void ConfirmNewGame()
        {
            ResetPage();
            TextAt("FIRST STATION SAVE WILL REPLACE YOUR SAVE", page.transform, 0, .62f, 1, .95f, 24);
            Label("START NEW GAME", .34f, .58f, () => SessionLaunch.Begin(true, "", 7777));
            Label("BACK", .05f, .30f, ShowHost);
        }

        void ShowQuit()
        {
            ResetPage();
            TextAt("LEAVE THE GAME?", page.transform, 0, .62f, 1, .95f, 27);
            Label("QUIT", .34f, .58f, Application.Quit);
            Label("BACK", .05f, .30f, ShowMain);
        }

        void ResetPage()
        {
            EventSystem.current.SetSelectedGameObject(null);
            home = false;
            velocity = 0;
            rows.Clear();
            if (page != null) { page.SetActive(false); Destroy(page); }
            page = Rect("Radio Menu", panel).gameObject;
            Stretch((RectTransform)page.transform);
            var bg = page.AddComponent<Image>();
            bg.enabled = false;
            bg.raycastTarget = false;
        }

        void Label(string text, float bottom, float top, UnityEngine.Events.UnityAction action, float left = .08f, float right = .92f)
        {
            var r = Rect(text, page.transform);
            r.anchorMin = new Vector2(left, bottom);
            r.anchorMax = new Vector2(right, top);
            r.offsetMin = r.offsetMax = Vector2.zero;
            var img = r.gameObject.AddComponent<Image>();
            img.color = Color.clear;
            var button = r.gameObject.AddComponent<RadioPageButton>();
            button.targetGraphic = img;
            button.onClick.AddListener(action);
            var caption = TextAt(text, r, .04f, 0, 1, 1, 30);
            caption.alignment = TextAnchor.MiddleLeft;
            button.Bind(caption);
            if (EventSystem.current.currentSelectedGameObject == null) button.Select();
        }

        void FieldLabel(string title, float bottom, float top)
        {
            var label = TextAt(title, page.transform, .08f, bottom, .35f, top, 28);
            label.alignment = TextAnchor.MiddleLeft;
        }

        InputField Input(string initial, float bottom, float top)
        {
            var r = Rect("Input", page.transform);
            r.anchorMin = new Vector2(.36f, bottom);
            r.anchorMax = new Vector2(.92f, top);
            r.offsetMin = r.offsetMax = Vector2.zero;
            r.gameObject.AddComponent<Image>().color = new Color(.02f, .09f, .04f, .65f);
            var input = r.gameObject.AddComponent<InputField>();
            var text = TextAt("", r, .03f, 0, .97f, 1, 24);
            text.alignment = TextAnchor.MiddleLeft;
            text.color = new Color(.5f, 1, .67f);
            input.targetGraphic = r.GetComponent<Image>();
            input.textComponent = text;
            input.text = initial;
            return input;
        }

        Text TextAt(string value, Transform parent, float x, float y, float X, float Y, int size)
        {
            var r = Rect("Text", parent);
            r.anchorMin = new Vector2(x, y);
            r.anchorMax = new Vector2(X, Y);
            r.offsetMin = r.offsetMax = Vector2.zero;
            var t = r.gameObject.AddComponent<Text>();
            t.font = font;
            t.fontSize = size < 32 ? Mathf.RoundToInt(size * 1.38f) : size;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.fontStyle = FontStyle.Normal;
            t.alignment = TextAnchor.MiddleCenter;
            t.color = ink;
            t.raycastTarget = false;
            var glow = t.gameObject.AddComponent<Outline>();
            glow.effectDistance = new Vector2(2, -2);
            glow.effectColor = new Color(.06f, 1, .32f, .10f);
            t.text = value;
            return t;
        }

        static RectTransform Rect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        static void Stretch(RectTransform r)
        {
            r.anchorMin = Vector2.zero;
            r.anchorMax = Vector2.one;
            r.offsetMin = r.offsetMax = Vector2.zero;
        }
    }
}


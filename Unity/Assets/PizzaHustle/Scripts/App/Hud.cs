using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace PizzaHustle
{
    /// <summary>The printed ticket, the hint line and the buttons, in the restaurant's colours.</summary>
    public class Hud
    {
        public static Font TypeFont { get; private set; }
        public static Font TitleFont { get; private set; }
        public static Sprite PlaqueSprite => _plaque;
        readonly Canvas _canvas;
        static Sprite _plaque, _paper;
        public static readonly Color Maroon = Look.Hex(0x561512);
        public static readonly Color Red = Look.Hex(0x8e1b1b), Cream = Look.Hex(0xf2e6cc), Charcoal = Look.Hex(0x222224), Gold = Look.Hex(0xb8913d), Kraft = Look.Hex(0xa77b4f);

        readonly RectTransform _safe, _buttons;
        readonly Font _type, _title;
        readonly RectTransform _paperRect;
        readonly GameObject _ticket, _card, _hintBar, _banner;
        readonly Text _ticketText, _hint, _stage, _cardText, _size, _number;
        readonly List<(RectTransform box, Text text, Vector3 at, int tray)> _labels = new();
        RectTransform _labelRoot;
        readonly List<GameObject> _made = new();

        public Hud()
        {
            _type = Font.CreateDynamicFontFromOSFont(new[] { "Courier New", "Courier" }, 24);
            _title = Font.CreateDynamicFontFromOSFont(new[] { "Georgia", "Times New Roman" }, 30);
            var events = new GameObject("events").AddComponent<EventSystem>();
            events.gameObject.AddComponent<InputSystemUIInputModule>().AssignDefaultActions();

            TypeFont = _type; TitleFont = _title;
            var canvas = _canvas = new GameObject("hud").AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scale = canvas.gameObject.AddComponent<CanvasScaler>();
            scale.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scale.referenceResolution = new Vector2(1688, 780);
            scale.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;      // nothing overlaps on any landscape shape
            canvas.gameObject.AddComponent<GraphicRaycaster>();

            _safe = Panel(canvas.transform, "safe", Color.clear).rectTransform;
            var area = Screen.safeArea;
            _safe.anchorMin = new Vector2(area.xMin / Screen.width, area.yMin / Screen.height);
            _safe.anchorMax = new Vector2(area.xMax / Screen.width, area.yMax / Screen.height);
            _safe.offsetMin = _safe.offsetMax = Vector2.zero;

            _plaque = Plaque(Maroon);
            _paper = Paper();
            var paper = Place(Panel(_safe, "ticket", Color.white), new Vector2(0, 1), new Vector2(20, -28), new Vector2(322, 228));
            paper.sprite = _paper;
            _ticket = paper.gameObject;
            _paperRect = paper.rectTransform;
            var shade = _ticket.AddComponent<Shadow>();
            shade.effectColor = new Color(0, 0, 0, 0.5f);
            shade.effectDistance = new Vector2(5, -6);
            var steel = Look.Hex(0x9a9ca0);
            Place(Panel(paper.transform, "clip", steel), new Vector2(0.5f, 1), new Vector2(0, 14), new Vector2(120, 34)).gameObject.AddComponent<Outline>().effectColor = Charcoal;
            Place(Panel(paper.transform, "clip ring", Look.Hex(0xc9cbce)), new Vector2(0.5f, 1), new Vector2(0, 26), new Vector2(34, 22)).gameObject.AddComponent<Outline>().effectColor = Charcoal;
            _number = Label(paper.transform, _type, 30, Red, TextAnchor.UpperLeft);
            _number.fontStyle = FontStyle.Bold;
            Place(_number, new Vector2(0, 1), new Vector2(24, -26), new Vector2(320, 42));
            Place(Panel(paper.transform, "rule", Red), new Vector2(0.5f, 1), new Vector2(0, -66), new Vector2(276, 3));
            _ticketText = Label(paper.transform, _type, 21, Charcoal, TextAnchor.UpperLeft);
            _ticketText.fontStyle = FontStyle.Bold;
            _ticketText.lineSpacing = 1.12f;
            Stretch(_ticketText.rectTransform, 24, 8);
            _ticketText.rectTransform.offsetMax = new Vector2(-8, -76);

            var bar = Banner("hint", new Vector2(0.5f, 0), new Vector2(0, 12), new Vector2(780, 48));
            _hintBar = bar.gameObject;
            _hint = Label(bar.transform, _title, 22, Cream, TextAnchor.MiddleCenter);
            Stretch(_hint.rectTransform, 30, 4);
            _hint.resizeTextForBestFit = true; _hint.resizeTextMinSize = 15; _hint.resizeTextMaxSize = 22;

            _banner = Banner("banner", new Vector2(0.5f, 1), new Vector2(0, -10), new Vector2(560, 66)).gameObject;
            foreach (int s in new[] { -1, 1 })
                Place(Panel(_banner.transform, "flourish", Gold), new Vector2(0.5f, 0.5f), new Vector2(s * 325, 0), new Vector2(86, 3));
            _stage = Label(_safe, _title, 36, Cream, TextAnchor.MiddleCenter);
            Place(_stage, new Vector2(0.5f, 1), new Vector2(0, -20), new Vector2(700, 46));
            _stage.gameObject.AddComponent<Shadow>().effectDistance = new Vector2(2, -2);
            _size = Label(_safe, _title, 25, Look.Hex(0xf0c868), TextAnchor.MiddleCenter);
            Place(_size, new Vector2(0.5f, 1), new Vector2(0, -64), new Vector2(700, 34));
            _size.gameObject.AddComponent<Shadow>().effectDistance = new Vector2(2, -2);

            _buttons = Place(Panel(_safe, "buttons", Color.clear), new Vector2(1, 0), new Vector2(-18, 18), new Vector2(260, 500)).rectTransform;

            var card = Place(Panel(_safe, "card", Cream), new Vector2(1, 1), new Vector2(-18, -18), new Vector2(500, 640));
            _card = card.gameObject;
            _cardText = Label(card.transform, _type, 25, Charcoal, TextAnchor.UpperCenter);
            _cardText.fontStyle = FontStyle.Bold;
            Stretch(_cardText.rectTransform, 18, 22);
            _cardText.resizeTextForBestFit = true; _cardText.resizeTextMinSize = 14; _cardText.resizeTextMaxSize = 23;
            _cardText.verticalOverflow = VerticalWrapMode.Truncate;
            _card.SetActive(false);
        }

        public enum Tone { Baking, Ready, Spoiled }
        const float MeterSeconds = 55f, MeterWide = 280f;
        class Meter { public GameObject box; public Image back; public Text words; public RectTransform marker, perfect, baking, over; }
        readonly Meter[] _meters = new Meter[4];
        GameObject _chip;
        Image _chipBack;
        Text _chipText;
        Action _chipAct;
        CanvasGroup _blink;

        readonly Sprite[] _tags = new Sprite[3];
        Sprite Tag(Tone t)
        {
            if (!_tags[(int)t]) _tags[(int)t] = Plaque(t == Tone.Ready ? Look.Hex(0x2f7a1e) : t == Tone.Spoiled ? Look.Hex(0xa3170f) : Look.Hex(0x4a2a12));
            return _tags[(int)t];
        }

        RectTransform Zone(Transform parent, int color, float from, float to)
        {
            var z = Panel(parent, "zone", Look.Hex(color));
            z.raycastTarget = false;
            var r = z.rectTransform;
            r.anchorMin = r.anchorMax = r.pivot = new Vector2(0, 0.5f);
            Span(r, from, to);
            return r;
        }

        static void Span(RectTransform r, float from, float to)
        {
            r.anchoredPosition = new Vector2(from / MeterSeconds * MeterWide, 0);
            r.sizeDelta = new Vector2(Mathf.Max(0f, to - from) / MeterSeconds * MeterWide, 16);
        }

        /// <summary>The cooking meter under a pizza: raw, baking, perfect and burnt, with a marker moving along.</summary>
        public void Pill(int i, bool show, Vector2 screen, string words, Tone tone, float seconds, float low, float high)
        {
            var m = _meters[i];
            if (m == null)
            {
                if (!show) return;
                m = _meters[i] = new Meter();
                m.back = Place(Panel(_safe.parent, "meter", Color.white), Vector2.zero, Vector2.zero, new Vector2(312, 82));
                m.back.rectTransform.pivot = Vector2.one * 0.5f;
                m.back.raycastTarget = false;
                m.back.type = Image.Type.Sliced;
                m.box = m.back.gameObject;
                m.words = Label(m.box.transform, _title, 21, Cream, TextAnchor.UpperCenter);
                m.words.fontStyle = FontStyle.Bold;
                Stretch(m.words.rectTransform, 6, 5);
                var track = Place(Panel(m.box.transform, "track", Look.Hex(0xbfae90)), new Vector2(0.5f, 0), new Vector2(0, 24), new Vector2(MeterWide, 16));
                track.raycastTarget = false;
                Zone(track.transform, 0xd8c9a8, 0, 8);
                m.baking = Zone(track.transform, 0xe59a22, 8, 22);
                m.perfect = Zone(track.transform, 0x45b02c, 22, 29);
                m.over = Zone(track.transform, 0x8a3a12, 29, 48);
                Zone(track.transform, 0x140c0a, 48, MeterSeconds);
                var marker = Zone(track.transform, 0xffffff, 0, 0);
                marker.sizeDelta = new Vector2(6, 26);
                marker.gameObject.AddComponent<Outline>().effectColor = Charcoal;
                m.marker = marker;
                string[] names = { "RAW", "BAKING", "PERFECT", "BURNT" };
                float[] at = { -118, -58, 14, 118 };
                for (int k = 0; k < 4; k++)
                {
                    var t = Label(m.box.transform, _title, 13, Cream, TextAnchor.MiddleCenter);
                    Place(t, new Vector2(0.5f, 0), new Vector2(at[k], 6), new Vector2(90, 16));
                    t.text = names[k];
                }
            }
            m.box.SetActive(show);
            if (!show) return;
            m.back.rectTransform.anchoredPosition = screen / _safe.parent.lossyScale.x;
            m.back.sprite = Tag(tone);
            m.words.fontSize = words.Length > 22 ? 16 : 21;
            m.words.text = words;
            Span(m.baking, 8, low);
            Span(m.perfect, low, high);
            Span(m.over, high, 48);
            m.marker.anchoredPosition = new Vector2(Mathf.Clamp01(seconds / MeterSeconds) * MeterWide - 3, 0);
        }

        // ---- the ticket rail, the picker strip, the pause button ----
        float _ticketBottom = 256;
        GameObject _queue, _pause;
        Text _queueText;
        RectTransform _queueBar;
        readonly List<GameObject> _strip = new();

        public void Visible(bool on) => _canvas.enabled = on;

        /// <summary>Who else is waiting, and how patient this customer still is (share used; below 0 means no clock).</summary>
        public void Queue(string words, float used)
        {
            if (_queue == null)
            {
                if (words == null) return;
                var back = Banner("queue", new Vector2(1, 1), new Vector2(-18, -6), new Vector2(330, 60));
                _queue = back.gameObject;
                _queueText = Label(_queue.transform, _title, 17, Cream, TextAnchor.UpperCenter);
                Stretch(_queueText.rectTransform, 8, 6);
                var track = Place(Panel(_queue.transform, "track", Look.Hex(0x2a1a14)), new Vector2(0.5f, 0), new Vector2(0, 7), new Vector2(280, 8));
                track.raycastTarget = false;
                var bar = Place(Panel(track.transform, "bar", Gold), new Vector2(0, 0.5f), Vector2.zero, new Vector2(280, 10));
                bar.raycastTarget = false;
                _queueBar = bar.rectTransform;
            }
            _queue.SetActive(words != null);
            if (words == null) return;
            _queueText.text = words;
            _queueBar.parent.gameObject.SetActive(used >= 0f);
            if (used < 0f) return;
            _queueBar.sizeDelta = new Vector2(280 * Mathf.Clamp01(1f - used), 10);
            _queueBar.GetComponent<Image>().color = used < 0.6f ? Gold : used < 0.85f ? Look.Hex(0xe57a22) : Look.Hex(0xe02a1a);
        }

        /// <summary>A row of small choices above the hint: toppings and sauces.</summary>
        public void Strip(params (string label, bool on, Action act)[] list)
        {
            foreach (var g in _strip) UnityEngine.Object.Destroy(g);
            _strip.Clear();
            float wide = list.Length > 8 ? 100 : 140;
            for (int i = 0; i < list.Length; i++)
            {
                var (label, on, act) = list[i];
                var b = Place(Panel(_safe, "choice", on ? Look.Hex(0xf6d77e) : Look.Hex(0xe4dcc8)), new Vector2(0.5f, 0), new Vector2((i - (list.Length - 1) * 0.5f) * (wide + 6), 68), new Vector2(wide, 52));
                b.gameObject.AddComponent<Button>().onClick.AddListener(() => act());
                b.gameObject.AddComponent<Outline>().effectColor = Charcoal;
                var text = Label(b.transform, _title, list.Length > 8 ? 16 : 20, Charcoal, TextAnchor.MiddleCenter);
                text.fontStyle = FontStyle.Bold;
                Stretch(text.rectTransform, 4, 2);
                text.text = label;
                _strip.Add(b.gameObject);
            }
        }

        public void Pause(bool show, Action act)
        {
            if (_pause == null)
            {
                if (!show) return;
                var b = Banner("pause", new Vector2(0, 1), new Vector2(356, -28), new Vector2(64, 60));
                b.raycastTarget = true;
                _pause = b.gameObject;
                _pause.AddComponent<Button>().onClick.AddListener(() => act());
                var text = Label(b.transform, _title, 26, Cream, TextAnchor.MiddleCenter);
                text.fontStyle = FontStyle.Bold;
                Stretch(text.rectTransform, 0, 0);
                text.text = "II";
            }
            _pause.SetActive(show);
        }

        Image _face;
        /// <summary>The customer's face at the top of the report card.</summary>
        public void Face(Sprite face)
        {
            if (_face == null)
            {
                if (face == null) return;
                _face = Place(Panel(_card.transform, "face", Color.white), new Vector2(0.5f, 1), new Vector2(0, -10), new Vector2(128, 128));
                _face.raycastTarget = false;
            }
            _face.gameObject.SetActive(face != null);
            _face.sprite = face;
            _cardText.rectTransform.offsetMax = new Vector2(-18, face == null ? -22 : -142);
        }

        /// <summary>The reminder at the counter that something is baking. Tap it to go and look.</summary>
        public void Chip(string words, Tone tone, Action act)
        {
            _chipAct = act;
            if (_chip == null)
            {
                if (words == null) return;
                _chipBack = Place(Panel(_safe, "chip", Color.white), new Vector2(1, 1), new Vector2(-18, -250), new Vector2(330, 72));
                _chip = _chipBack.gameObject;
                _chip.AddComponent<Button>().onClick.AddListener(() => _chipAct?.Invoke());
                _chipBack.type = Image.Type.Sliced;
                _chipText = Label(_chip.transform, _title, 22, Cream, TextAnchor.MiddleCenter);
                _chipText.fontStyle = FontStyle.Bold;
                Stretch(_chipText.rectTransform, 8, 2);
            }
            _chip.SetActive(words != null);
            if (words == null) return;
            _chipBack.sprite = Tag(tone);
            _chipText.text = words;
        }

        /// <summary>A quick dip to dark when the view moves to another station.</summary>
        public void Blink()
        {
            if (_blink == null)
            {
                var dark = Panel(_safe.parent, "blink", Color.black);
                dark.raycastTarget = false;
                Stretch(dark.rectTransform, 0, 0);
                _blink = dark.gameObject.AddComponent<CanvasGroup>();
            }
            _blink.alpha = 1f;
        }

        public void Fade(float dt)
        {
            if (_blink) _blink.alpha = Mathf.MoveTowards(_blink.alpha, 0f, dt * 4f);
        }

        public void Stage(string title, string hint)
        {
            _stage.text = title;
            _banner.SetActive(title.Length > 0);
            Fit();
            _hint.text = hint;
            _hintBar.SetActive(hint.Length > 0);
        }

        public void Hint(string hint) => _hint.text = hint;
        public void Size(string text)
        {
            _size.text = text;
            Fit();
        }

        // the dark strip is only as deep as the words on it
        void Fit() => ((RectTransform)_banner.transform).sizeDelta = new Vector2(540, _size.text.Length > 0 ? 100 : 66);

        public void Ticket(string text)
        {
            _ticket.SetActive(text != null);
            int line = text == null ? -1 : text.IndexOf('\n');
            _number.text = line < 0 ? "" : text.Substring(0, line);
            _ticketText.text = line < 0 ? "" : text.Substring(line + 1);
            Canvas.ForceUpdateCanvases();
            _paperRect.sizeDelta = new Vector2(322, Mathf.Max(228, _ticketText.preferredHeight + 96));
            _ticketBottom = 28 + _paperRect.sizeDelta.y;
        }

        public void Card(string text)
        {
            _card.SetActive(text != null);
            _cardText.text = text ?? "";
        }

        /// <summary>Replaces the buttons. The first is nearest the thumb; the last is the way forward, in red.</summary>
        public void Buttons(params (string label, Action act)[] list)
        {
            foreach (var g in _made) UnityEngine.Object.Destroy(g);
            _made.Clear();
            for (int i = 0; i < list.Length; i++)
            {
                var (label, act) = list[i];
                bool forward = i == list.Length - 1;
                var b = Place(Panel(_buttons, label, forward ? Color.white : new Color(0.42f, 0.5f, 0.55f)), new Vector2(1, 0), new Vector2(0, (list.Length - 1 - i) * 84), new Vector2(260, 74));
                b.sprite = _plaque;
                b.type = Image.Type.Sliced;
                b.gameObject.AddComponent<Button>().onClick.AddListener(() => act());
                var text = Label(b.transform, _title, 27, Cream, TextAnchor.MiddleCenter);
                Stretch(text.rectTransform, 6, 4);
                text.text = label;
                _made.Add(b.gameObject);
            }
        }

        Image Banner(string name, Vector2 anchor, Vector2 at, Vector2 size)
        {
            var i = Place(Panel(_safe, name, Color.white), anchor, at, size);
            i.sprite = _plaque;
            i.type = Image.Type.Sliced;
            i.raycastTarget = false;
            return i;
        }

        /// <summary>A maroon sign with rounded corners and a double gold line.</summary>
        static Sprite Plaque(Color fill)
        {
            const int n = 64;
            var t = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float dx = Mathf.Max(16 - x - 0.5f, x + 0.5f - (n - 16), 0), dy = Mathf.Max(16 - y - 0.5f, y + 0.5f - (n - 16), 0);
                    float edge = dx > 0 || dy > 0 ? 16f - Mathf.Sqrt(dx * dx + dy * dy) : Mathf.Min(x, y, n - 1 - x, n - 1 - y) + 0.5f;
                    var c = edge < 3f ? Gold : edge > 5.5f && edge < 7f ? Gold * 0.8f : fill;
                    c.a = Mathf.Clamp01(edge);
                    t.SetPixel(x, y, c);
                }
            t.Apply();
            return Sprite.Create(t, new Rect(0, 0, n, n), Vector2.one * 0.5f, 100f, 0, SpriteMeshType.FullRect, Vector4.one * 20f);
        }

        /// <summary>A worn kitchen slip.</summary>
        static Sprite Paper()
        {
            const int w = 360, h = 260;
            var t = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float edge = Mathf.Min(x, y, w - 1 - x, h - 1 - y);
                    var c = Color.Lerp(Look.Hex(0xf4e7c8), Look.Hex(0xe4cfa3), Mathf.Clamp01(Look.Fbm(x * 0.02f, y * 0.02f) * 1.6f - 0.6f));
                    c = Color.Lerp(Look.Hex(0xc9a771), c, Mathf.Clamp01(edge / 22f + (Look.Noise(x * 0.1f, y * 0.1f) - 0.5f)));
                    if (Look.Hash(x, y) > 0.992f) c *= 0.86f;
                    c.a = edge + Look.Noise(x * 0.25f, y * 0.25f) * 3f > 1.6f ? 1f : 0f;
                    t.SetPixel(x, y, c);
                }
            t.Apply();
            return Sprite.Create(t, new Rect(0, 0, w, h), Vector2.one * 0.5f);
        }

        /// <summary>The little engraved plates under the pans and trays. They sit beneath everything else on screen.</summary>
        public void MakeLabels(Kitchen kitchen)
        {
            var root = new GameObject("labels").AddComponent<RectTransform>();
            root.SetParent(_safe.parent, false);
            root.SetAsFirstSibling();
            Stretch(root, 0, 0);
            _labelRoot = root;
            for (int i = 0; i < 7; i++) Add(kitchen.labels[i].at, kitchen.labels[i].name, -1);
            string[] sizes = { "SMALL", "MEDIUM", "LARGE" };
            for (int i = 0; i < 3; i++) Add(kitchen.trayFront[i], sizes[i], i);

            void Add(Vector3 at, string name, int tray)
            {
                var plate = Panel(root, name, Look.Hex(0xd8d2c2));
                plate.raycastTarget = false;
                Place(plate, Vector2.zero, Vector2.zero, new Vector2(tray < 0 ? 156 : 124, 28));
                plate.rectTransform.pivot = Vector2.one * 0.5f;
                plate.gameObject.AddComponent<Outline>().effectColor = Look.Hex(0x5c584f);
                var text = Label(plate.transform, _type, 18, Charcoal, TextAnchor.MiddleCenter);
                text.fontStyle = FontStyle.Bold;
                Stretch(text.rectTransform, 0, 0);
                text.text = name;
                _labels.Add((plate.rectTransform, text, at, tray));
            }
        }

        public void Labels(Camera eye, bool show, int chosen)
        {
            _labelRoot.gameObject.SetActive(show);
            if (!show) return;
            float scale = _labelRoot.lossyScale.x;
            string[] sizes = { "SMALL", "MEDIUM", "LARGE" };
            foreach (var (box, text, at, tray) in _labels)
            {
                Vector2 p = eye.WorldToScreenPoint(at);
                box.anchoredPosition = p / scale;
                if (tray < 0) continue;
                bool on = tray == chosen;
                box.GetComponent<Image>().color = on ? Look.Hex(0xf6d77e) : Look.Hex(0xd8d2c2);
                text.text = on ? sizes[tray] + "  \u2713" : sizes[tray];
            }
        }

        static Image Panel(Transform parent, string name, Color color)
        {
            var i = new GameObject(name).AddComponent<Image>();
            i.transform.SetParent(parent, false);
            i.color = color;
            i.raycastTarget = color.a > 0f;
            return i;
        }

        static Text Label(Transform parent, Font font, int size, Color color, TextAnchor align)
        {
            var t = new GameObject("text").AddComponent<Text>();
            t.transform.SetParent(parent, false);
            t.font = font; t.fontSize = size; t.color = color; t.alignment = align;
            t.raycastTarget = false;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            return t;
        }

        static T Place<T>(T g, Vector2 anchor, Vector2 at, Vector2 size) where T : Graphic
        {
            var r = g.rectTransform;
            r.anchorMin = r.anchorMax = r.pivot = anchor;
            r.anchoredPosition = at;
            r.sizeDelta = size;
            return g;
        }

        static void Stretch(RectTransform r, float x, float y)
        {
            r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one;
            r.offsetMin = new Vector2(x, y); r.offsetMax = new Vector2(-x, -y);
        }
    }
}

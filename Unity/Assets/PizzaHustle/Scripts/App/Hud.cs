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
        readonly Canvas _canvas;
        static Sprite _plaque;
        public static readonly Color Maroon = Look.Hex(0x561512);
        public static readonly Color Red = Look.Hex(0x8e1b1b), Cream = Look.Hex(0xf2e6cc), Charcoal = Look.Hex(0x222224), Gold = Look.Hex(0xb8913d), Kraft = Look.Hex(0xa77b4f);

        readonly RectTransform _safe, _buttons;
        readonly Font _type, _title;
        readonly RectTransform _paperRect;
        readonly GameObject _ticket, _hintBar, _banner;
        GameObject _card;
        readonly Text _ticketText, _hint, _stage, _size, _number;
        readonly List<(RectTransform box, Text text, Vector3 at, int tray)> _labels = new();
        RectTransform _labelRoot;
        readonly List<GameObject> _made = new();

        public Hud()
        {
            _type = Art.Bold;
            _title = Art.Bold;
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
            var paper = Art.Piece(_safe, "ticket").At(new Vector2(0, 1), 20, -28, 322, 228);
            paper.raycastTarget = true;
            _ticket = paper.gameObject;
            _paperRect = paper.rectTransform;
            var shade = _ticket.AddComponent<Shadow>();
            shade.effectColor = new Color(0, 0, 0, 0.5f);
            shade.effectDistance = new Vector2(5, -6);
            Art.Checker(paper.transform).At(new Vector2(0.5f, 1), 0, -8, 296, 14);
            Art.Picture(paper.transform, Art.Get("ticket_clip")).At(new Vector2(0.5f, 1), 0, 28, 112, 72);
            _number = Art.Words(paper.transform, Art.Sign, 29, Art.Red, TextAnchor.UpperLeft, "").At(new Vector2(0, 1), 24, -30, 290, 44);
            Art.Flat(paper.transform, Art.Red).At(new Vector2(0.5f, 1), 0, -76, 276, 3);
            _ticketText = Art.Words(paper.transform, Art.Bold, 23, Art.Ink, TextAnchor.UpperLeft, "").In(24, 8, 12, 84);

            var bar = Art.Piece(_safe, "hint_bar").At(new Vector2(0.5f, 0), 0, 10, 780, 58);
            _hintBar = bar.gameObject;
            Art.Checker(bar.transform).At(new Vector2(0, 0.5f), 14, 0, 40, 16);
            Art.Checker(bar.transform).At(new Vector2(1, 0.5f), -14, 0, 40, 16);
            _hint = Art.Words(bar.transform, Art.Bold, 24, Art.Ink, TextAnchor.MiddleCenter, "").In(62, 4, 62, 4).Fit(17);

            _banner = Art.Piece(_safe, "title_bar").At(new Vector2(0.5f, 1), 0, -6, 560, 76).gameObject;
            _stage = Art.Words(_safe, Art.Sign, 36, Art.Cream, TextAnchor.MiddleCenter, "").At(new Vector2(0.5f, 1), 0, -14, 500, 48);
            _stage.gameObject.AddComponent<Shadow>().effectDistance = new Vector2(2, -2);
            _size = Art.Words(_safe, Art.Bold, 25, Art.Gold, TextAnchor.MiddleCenter, "").At(new Vector2(0.5f, 1), 0, -62, 500, 32);
            _size.Fit(18);
            _size.gameObject.AddComponent<Shadow>().effectDistance = new Vector2(2, -2);

            _buttons = Art.Node("buttons", _safe).At(new Vector2(1, 0), -18, 18, 290, 500);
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
                Art.Piece(track.transform, "meter_frame").In(-7, -7, -7, -7);
                var marker = Art.Picture(track.transform, Art.Get("meter_marker")).At(new Vector2(0, 0.5f), 0, 0, 16, 32);
                marker.rectTransform.pivot = new Vector2(0, 0.5f);
                m.marker = marker.rectTransform;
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
            m.marker.anchoredPosition = new Vector2(Mathf.Clamp01(seconds / MeterSeconds) * MeterWide - 8, 0);
        }

        // ---- the ticket rail, the picker strip, the pause button ----
        float _ticketBottom = 256;
        GameObject _queue, _pause;
        Text _queueText;
        RectTransform _queueBack;
        RectTransform _queueBar;
        readonly List<GameObject> _strip = new();

        public void Visible(bool on) => _canvas.enabled = on;

        /// <summary>Who else is waiting, and how patient this customer still is (share used; below 0 means no clock).</summary>
        public void Queue(string words, float used)
        {
            if (_queue == null)
            {
                if (words == null) return;
                var back = Art.Piece(_safe, "button_secondary", "queue").At(new Vector2(1, 1), -18, -3, 440, 68);
                _queue = back.gameObject;
                _queueBack = back.rectTransform;
                _queueText = Label(_queue.transform, _title, 22, Cream, TextAnchor.UpperCenter);
                _queueText.resizeTextForBestFit = true; _queueText.resizeTextMinSize = 16; _queueText.resizeTextMaxSize = 22;
                _queueText.verticalOverflow = VerticalWrapMode.Truncate;
                _queueText.lineSpacing = 0.85f;
                Stretch(_queueText.rectTransform, 10, 4);
                _queueText.rectTransform.offsetMin += new Vector2(0f, 10f);          // the patience bar has its own strip
                var track = Place(Panel(_queue.transform, "track", Look.Hex(0x2a1a14)), new Vector2(0.5f, 0), new Vector2(0, 5), new Vector2(360, 6));
                track.raycastTarget = false;
                var bar = Place(Panel(track.transform, "bar", Gold), new Vector2(0, 0.5f), Vector2.zero, new Vector2(360, 8));
                bar.raycastTarget = false;
                _queueBar = bar.rectTransform;
            }
            _queue.SetActive(words != null);
            if (words == null) return;
            _queueText.text = words;
            _queueBar.parent.gameObject.SetActive(used >= 0f);
            if (used < 0f) return;
            _queueBar.sizeDelta = new Vector2(360 * Mathf.Clamp01(1f - used), 8);
            _queueBar.GetComponent<Image>().color = used < 0.6f ? Gold : used < 0.85f ? Look.Hex(0xe57a22) : Look.Hex(0xe02a1a);
        }

        /// <summary>A row of small choices above the hint: toppings and sauces.</summary>
        public void Strip(params (string label, bool on, Action act)[] list)
        {
            foreach (var g in _strip) UnityEngine.Object.Destroy(g);
            _strip.Clear();
            // a long row sits narrower and left of centre, clear of the buttons even on a notched phone
            float wide = list.Length > 8 ? 86 : 140, shift = list.Length > 8 ? -70 : 0;
            for (int i = 0; i < list.Length; i++)
            {
                var (label, on, act) = list[i];
                var b = Art.Piece(_safe, on ? "tab_on" : "tab_off", label).At(new Vector2(0.5f, 0), shift + (i - (list.Length - 1) * 0.5f) * (wide + 6), 70, wide, 60);
                b.raycastTarget = true;
                b.gameObject.AddComponent<Button>().onClick.AddListener(() => act());
                var text = Label(b.transform, _title, list.Length > 8 ? 19 : 23, on ? Art.Cream : Art.Red, TextAnchor.MiddleCenter);
                Stretch(text.rectTransform, 4, 2);
                text.text = label;
                text.Fit(15);
                _strip.Add(b.gameObject);
            }
        }

        public void Pause(bool show, Action act)
        {
            if (_pause == null)
            {
                if (!show) return;
                var b = Art.Piece(_safe, "button_secondary", "II").At(new Vector2(0, 1), 356, -20, 88, 88);
                Art.Click(b, act);
                _pause = b.gameObject;
                Art.Picture(b.transform, Art.Icon(Art.Pause), Art.Cream).At(Vector2.one * 0.5f, 0, 0, 46, 46);
            }
            _pause.SetActive(show);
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

        /// <summary>A small extra button under the order count, for testing.</summary>
        public GameObject TestButton(string label, Action act) =>
            Art.Button(_safe, label, "button_secondary", act, 24).At(new Vector2(1, 1), -20, -112, 250, 70).gameObject;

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
        void Fit() => ((RectTransform)_banner.transform).sizeDelta = new Vector2(560, _size.text.Length > 0 ? 98 : 72);

        public void Ticket(string text)
        {
            _ticket.SetActive(text != null);
            int line = text == null ? -1 : text.IndexOf('\n');
            _number.text = line < 0 ? "" : text.Substring(0, line);
            _ticketText.text = line < 0 ? "" : text.Substring(line + 1);
            Canvas.ForceUpdateCanvases();
            _paperRect.sizeDelta = new Vector2(322, Mathf.Max(228, _ticketText.preferredHeight + 112));
            _ticketBottom = 28 + _paperRect.sizeDelta.y;
        }

        /// <summary>Everything the customer report shows.</summary>
        public class Slip
        {
            public string name, order, line, mood, grade, feedback, sale, tip;
            public Sprite face;
            public int score, xp;
            public bool refused, redo;
            public readonly List<(string part, int percent)> rows = new();
            public readonly List<string> bonuses = new();
        }

        /// <summary>The receipt on its clipboard: face and words on the left, marks on the right, the money along the foot.</summary>
        public void Card(Slip s, string button = null, Action act = null)
        {
            if (_card) UnityEngine.Object.Destroy(_card);
            _card = null;
            if (s == null) return;
            var mid = Vector2.one * 0.5f;
            _card = Art.Node("report", _safe).In().gameObject;
            var dim = Art.Flat(_card.transform, new Color(0.07f, 0.045f, 0.035f, 0.82f)).In(-200, -200, -200, -200);
            dim.raycastTarget = true;
            var card = Art.Piece(_card.transform, "report_card").At(mid, 0, -6, 1220, 710);
            card.raycastTarget = true;
            var on = card.transform;
            var top = new Vector2(0.5f, 1);
            Art.Checker(on).At(top, 0, -18, 1120, 16);
            Art.Checker(on).At(new Vector2(0.5f, 0), 0, 16, 1120, 16);
            Art.Picture(on, Art.Get("ticket_clip")).At(top, 0, 34, 150, 112);
            var topLeft = new Vector2(0, 1);

            // who
            var ring = Art.Picture(on, Art.Disc, Art.Red).At(topLeft, 70, -52, 270, 270);
            var disc = Art.Picture(ring.transform, Art.Disc, Look.Hex(0xe9c9a0)).In(7, 7, 7, 7);
            disc.gameObject.AddComponent<Mask>().showMaskGraphic = true;
            Art.Picture(disc.transform, s.face).In();
            Art.Words(on, Art.Sign, 42, Art.Red, TextAnchor.UpperCenter, s.name).At(topLeft, 30, -330, 350, 56).Fit(24);
            Art.Words(on, Art.Bold, 24, Art.Ink, TextAnchor.UpperCenter, s.order + "  •  " + s.mood).At(topLeft, 30, -386, 350, 32).Fit(18);
            Art.Words(on, Art.Body, 27, Art.Ink, TextAnchor.UpperCenter, "“" + s.line + "”").At(topLeft, 44, -426, 322, 120).Fit(20);
            Art.Flat(on, Art.Red).At(topLeft, 408, -56, 3, 486);

            // marks
            Art.Words(on, Art.Sign, 46, Art.Red, TextAnchor.UpperLeft, "Customer report").At(topLeft, 448, -44, 700, 64);
            float y = -112;
            foreach (var (part, percent) in s.rows)
            {
                Art.Words(on, Art.Bold, 28, Art.Ink, TextAnchor.UpperLeft, part).At(topLeft, 448, y, 380, 36).Fit(20);
                // a row that says why is longer: start its dots further along
                float from = part.Length > 12 ? 840 : 650;
                var dots = Art.Words(on, Art.Body, 24, Art.Faded, TextAnchor.UpperLeft, new string('.', 60)).At(topLeft, from, y - 3, 1050 - from, 32);
                dots.verticalOverflow = VerticalWrapMode.Truncate;
                Art.Words(on, Art.Bold, 28, Art.Ink, TextAnchor.UpperRight, percent + "%").At(topLeft, 1062, y, 100, 36);
                y -= 38;
            }
            Art.Words(on, Art.Body, 26, Art.Red, TextAnchor.UpperLeft, s.feedback).At(topLeft, 448, -424, 714, 36).Fit(20);
            Art.Words(on, Art.Sign, 46, Art.Red, TextAnchor.MiddleLeft, "Score " + s.score).At(topLeft, 448, -466, 330, 80);
            var stamp = Art.Piece(on, "stamp_frame").At(topLeft, 800, -468, 340, 82);
            Art.Words(stamp.transform, Art.Sign, 36, Look.Hex(0x8a5a14), TextAnchor.MiddleCenter, s.grade).In(14, 6, 14, 6).Fit(22);
            stamp.rectTransform.localRotation = Quaternion.Euler(0, 0, 3f);

            // money
            Art.Flat(on, Art.Red).At(top, 0, -562, 1140, 3);
            var foot = new Vector2(0, 0);
            if (s.refused) Art.Words(on, Art.Sign, 34, Art.Red, TextAnchor.MiddleLeft, s.redo ? "No pay yet: make it again" : "Refused: no sale").At(foot, 56, 60, 500, 70);
            else
            {
                Art.Words(on, Art.Bold, 30, Art.Ink, TextAnchor.MiddleLeft, $"Sale {s.sale}     Tip {s.tip}     +{s.xp} XP").At(foot, 56, s.bonuses.Count > 0 ? 88 : 60, 760, 48).Fit(22);
                Art.Words(on, Art.Bold, 22, Art.Red, TextAnchor.UpperLeft, string.Join("     ", s.bonuses)).At(foot, 56, 44, 760, 40).Fit(18);
            }
            if (button != null) Art.Button(on, button, "button_primary", act, 32).At(new Vector2(1, 0), -48, 40, 320, 92);
        }

        /// <summary>Replaces the buttons. The first is nearest the thumb; the last is the way forward, in red.</summary>
        public void Buttons(params (string label, Action act)[] list) => Buttons(true, list);

        /// <summary>The same, with no red button while there is still something to do first.</summary>
        public void Buttons(bool ready, params (string label, Action act)[] list)
        {
            foreach (var g in _made) UnityEngine.Object.Destroy(g);
            _made.Clear();
            for (int i = 0; i < list.Length; i++)
            {
                var (label, act) = list[i];
                bool forward = ready && i == list.Length - 1;
                int icon = label == "Undo cut" ? Art.Undo : label == "Hand it over" ? Art.BoxIt : -1;
                var b = Art.Button(_buttons, label, forward ? "button_primary" : "button_secondary", act, 30, icon).At(new Vector2(1, 0), 0, (list.Length - 1 - i) * 96, 290, 90);
                // something already stuck on or added turns green
                if (label == "Ticket is on" || label == "Remove sauce cup")
                {
                    b.color = new Color(0.34f, 0.6f, 0.26f);
                    foreach (var words in b.GetComponentsInChildren<Text>()) words.color = Color.white;
                }
                _made.Add(b.gameObject);
            }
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

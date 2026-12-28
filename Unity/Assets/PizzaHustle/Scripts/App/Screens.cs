using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PizzaHustle
{
    public class Row
    {
        public string title, sub = "", button;
        public Action act;
        public bool enabled = true, mark;
    }

    /// <summary>A menu page: heading, tabs, a scrolling list and the buttons along the foot.</summary>
    public class Page
    {
        public string title, note = "", purse = "";
        public readonly List<(string label, bool on, Action act)> tabs = new();
        public readonly List<Row> rows = new();
        public readonly List<(string label, Action act)> foot = new();
        public string field;                    // a text box holding this, when set
        public Action<string> typed;
        public Sprite face;
        public float scroll = 1f;

        public void Add(string title, string sub = "", string button = null, Action act = null, bool enabled = true, bool mark = false) =>
            rows.Add(new Row { title = title, sub = sub, button = button, act = act, enabled = enabled, mark = mark });
    }

    public class Screens
    {
        readonly Canvas _canvas;
        readonly RectTransform _safe;
        GameObject _root;
        ScrollRect _scroll;

        public bool Open => _root != null;
        public Page Page { get; private set; }

        public Screens()
        {
            _canvas = new GameObject("screens").AddComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.sortingOrder = 10;
            var scale = _canvas.gameObject.AddComponent<CanvasScaler>();
            scale.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scale.referenceResolution = new Vector2(1688, 780);
            scale.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            _canvas.gameObject.AddComponent<GraphicRaycaster>();
            _safe = Rect("safe", _canvas.transform);
            var area = Screen.safeArea;
            _safe.anchorMin = new Vector2(area.xMin / Screen.width, area.yMin / Screen.height);
            _safe.anchorMax = new Vector2(area.xMax / Screen.width, area.yMax / Screen.height);
            _safe.offsetMin = _safe.offsetMax = Vector2.zero;
        }

        /// <summary>Where the list is scrolled to, so a purchase does not throw the player back to the top.</summary>
        public float Scroll => _scroll ? _scroll.verticalNormalizedPosition : 1f;

        public void Close()
        {
            if (_root) { _root.SetActive(false); UnityEngine.Object.Destroy(_root); }
            _root = null;
            _scroll = null;
        }

        public void Show(Page page)
        {
            Close();
            Page = page;
            _root = Rect("page", _safe).gameObject;
            var root = (RectTransform)_root.transform;
            Fill(root, 0, 0, 0, 0);
            // the kitchen stays visible, dimmed, behind the page
            var dim = Paint(Rect("dim", root), new Color(0.07f, 0.045f, 0.035f, 0.9f));
            Fill(dim.rectTransform, -300, -300, -300, -300);

            var head = Plate(root, "head", new Vector2(0.5f, 1), new Vector2(0, -14), new Vector2(760, 76));
            var title = Words(head.transform, Hud.TitleFont, 36, Hud.Cream, TextAnchor.MiddleCenter, page.title);
            Fill(title.rectTransform, 10, 2, 10, 2);
            var purse = Words(root, Hud.TitleFont, 24, Look.Hex(0xf0c868), TextAnchor.UpperRight, page.purse);
            Place(purse.rectTransform, new Vector2(1, 1), new Vector2(-24, -20), new Vector2(420, 70));
            var note = Words(root, Hud.TitleFont, 22, Hud.Cream, TextAnchor.UpperCenter, page.note);
            Place(note.rectTransform, new Vector2(0.5f, 1), new Vector2(0, -96), new Vector2(1500, 58));

            float top = 150f;
            if (page.tabs.Count > 0)
            {
                float wide = Mathf.Min(220f, 1600f / page.tabs.Count);
                for (int i = 0; i < page.tabs.Count; i++)
                {
                    var (label, on, act) = page.tabs[i];
                    var b = Paint(Rect("tab", root), on ? Look.Hex(0xf6d77e) : Look.Hex(0x6a3a2a));
                    Place(b.rectTransform, new Vector2(0.5f, 1), new Vector2((i - (page.tabs.Count - 1) * 0.5f) * wide, -top), new Vector2(wide - 8, 54));
                    Click(b, act);
                    var t = Words(b.transform, Hud.TitleFont, 19, on ? Hud.Charcoal : Hud.Cream, TextAnchor.MiddleCenter, label);
                    Fill(t.rectTransform, 4, 2, 4, 2);
                }
                top += 64;
            }
            if (page.face)
            {
                var face = Paint(Rect("face", root), Color.white);
                face.sprite = page.face;
                Place(face.rectTransform, new Vector2(0.5f, 1), new Vector2(0, -top), new Vector2(150, 150));
                top += 160;
            }
            if (page.field != null)
            {
                var box = Paint(Rect("field", root), Hud.Cream);
                Place(box.rectTransform, new Vector2(0.5f, 1), new Vector2(0, -top), new Vector2(560, 60));
                var text = Words(box.transform, Hud.TitleFont, 28, Hud.Charcoal, TextAnchor.MiddleLeft, "");
                Fill(text.rectTransform, 18, 4, 18, 4);
                text.supportRichText = false;
                var input = box.gameObject.AddComponent<InputField>();
                input.textComponent = text;
                input.characterLimit = 22;
                input.text = page.field;
                input.onValueChanged.AddListener(v => page.typed?.Invoke(v));
                top += 72;
            }

            // the list
            var view = Paint(Rect("view", root), new Color(0, 0, 0, 0.01f));
            var vr = view.rectTransform;
            vr.anchorMin = new Vector2(0.5f, 0); vr.anchorMax = new Vector2(0.5f, 1); vr.pivot = new Vector2(0.5f, 1);
            vr.offsetMin = new Vector2(-600, 108); vr.offsetMax = new Vector2(600, -top);
            view.gameObject.AddComponent<RectMask2D>();
            var list = Rect("list", vr);
            list.anchorMin = new Vector2(0, 1); list.anchorMax = new Vector2(1, 1); list.pivot = new Vector2(0.5f, 1);
            float y = 0f;
            foreach (var row in page.rows) y += AddRow(list, row, y);
            list.sizeDelta = new Vector2(0, y);
            _scroll = view.gameObject.AddComponent<ScrollRect>();
            _scroll.content = list;
            _scroll.viewport = vr;
            _scroll.horizontal = false;
            _scroll.scrollSensitivity = 40f;
            _scroll.movementType = ScrollRect.MovementType.Clamped;
            Canvas.ForceUpdateCanvases();
            _scroll.verticalNormalizedPosition = page.scroll;

            float fw = 300f;
            for (int i = 0; i < page.foot.Count; i++)
            {
                var (label, act) = page.foot[i];
                var b = Plate(root, "foot", new Vector2(0.5f, 0), new Vector2((i - (page.foot.Count - 1) * 0.5f) * (fw + 16), 18), new Vector2(fw, 74));
                if (i < page.foot.Count - 1) b.color = new Color(0.55f, 0.62f, 0.66f);
                Click(b, act);
                var t = Words(b.transform, Hud.TitleFont, 27, Hud.Cream, TextAnchor.MiddleCenter, label);
                Fill(t.rectTransform, 6, 4, 6, 4);
            }
        }

        float AddRow(RectTransform list, Row row, float y)
        {
            bool tall = row.sub.Length > 92 || row.sub.Contains("\n");
            float high = row.sub.Length == 0 ? 68 : tall ? 118 : 90;
            var card = Paint(Rect("row", list), row.mark ? Look.Hex(0xf8e2a0) : row.enabled ? Hud.Cream : Look.Hex(0xb9ad94));
            var r = card.rectTransform;
            r.anchorMin = new Vector2(0, 1); r.anchorMax = new Vector2(1, 1); r.pivot = new Vector2(0.5f, 1);
            r.anchoredPosition = new Vector2(0, -y);
            r.sizeDelta = new Vector2(0, high);
            float room = row.button == null ? 30 : 260;
            var t = Words(card.transform, Hud.TitleFont, 26, row.enabled ? Hud.Maroon : Hud.Charcoal, TextAnchor.UpperLeft, row.title);
            t.fontStyle = FontStyle.Bold;
            Fill(t.rectTransform, 22, 4, room, 10);
            var s = Words(card.transform, Hud.TypeFont, 19, Hud.Charcoal, TextAnchor.UpperLeft, row.sub);
            s.fontStyle = FontStyle.Bold;
            Fill(s.rectTransform, 22, 2, room, 46);
            if (row.button != null)
            {
                var b = Plate(r, "button", new Vector2(1, 0.5f), new Vector2(-12, 0), new Vector2(228, Mathf.Min(62, high - 12)));
                if (!row.enabled) b.color = new Color(0.45f, 0.45f, 0.45f);
                if (row.act != null && row.enabled) Click(b, row.act);
                var words = Words(b.transform, Hud.TitleFont, 21, Hud.Cream, TextAnchor.MiddleCenter, row.button);
                Fill(words.rectTransform, 6, 3, 6, 3);
            }
            return high + 8;
        }

        static RectTransform Rect(string name, Transform parent)
        {
            var r = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            r.SetParent(parent, false);
            return r;
        }

        static Image Paint(RectTransform r, Color c)
        {
            var i = r.gameObject.AddComponent<Image>();
            i.color = c;
            return i;
        }

        static Image Plate(Transform parent, string name, Vector2 anchor, Vector2 at, Vector2 size)
        {
            var i = Paint(Rect(name, parent), Color.white);
            i.sprite = Hud.PlaqueSprite;
            i.type = Image.Type.Sliced;
            Place(i.rectTransform, anchor, at, size);
            return i;
        }

        static void Click(Image i, Action act) => i.gameObject.AddComponent<Button>().onClick.AddListener(() => act());

        static Text Words(Transform parent, Font font, int size, Color color, TextAnchor align, string words)
        {
            var t = Rect("text", parent).gameObject.AddComponent<Text>();
            t.font = font; t.fontSize = size; t.color = color; t.alignment = align;
            t.raycastTarget = false;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.text = words;
            return t;
        }

        static void Place(RectTransform r, Vector2 anchor, Vector2 at, Vector2 size)
        {
            r.anchorMin = r.anchorMax = r.pivot = anchor;
            r.anchoredPosition = at;
            r.sizeDelta = size;
        }

        static void Fill(RectTransform r, float left, float bottom, float right, float top)
        {
            r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one;
            r.offsetMin = new Vector2(left, bottom); r.offsetMax = new Vector2(-right, -top);
        }
    }
}

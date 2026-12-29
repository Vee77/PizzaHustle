using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PizzaHustle
{
    public class Row
    {
        public string title, sub = "", button, price;
        public Action act;
        public bool enabled = true, mark;
        public Sprite icon, picture;
        public Color tint = Art.Red;        // of the icon
        public int stars = -1;              // out of three; below 0 shows none
    }

    /// <summary>A big choice on the main menu.</summary>
    public class Tile
    {
        public string title, sub = "";
        public int icon;
        public Action act;
        public bool enabled = true;
    }

    /// <summary>A menu page: heading, tabs, a scrolling list and the buttons along the foot.</summary>
    public class Page
    {
        public string title, note = "", purse = "";
        public readonly List<(string label, bool on, Action act)> tabs = new();
        public readonly List<Row> rows = new();
        public readonly List<(string label, Action act)> foot = new();
        public readonly List<Tile> tiles = new();   // any tiles make this the main menu: campaign, open shift, then the grid
        public string field;                    // a text box holding this, when set
        public Action<string> typed;
        public Sprite face;
        public string story, heading, speaker;   // a picture to fill the screen, under a chapter name and a speaker
        public float scroll = 1f;
        public bool overKitchen;                // the kitchen shows through, dimmed (in the middle of a shift)
            public float dim = 0.82f;              // how dark that is

        public Row Add(string title, string sub = "", string button = null, Action act = null, bool enabled = true, bool mark = false)
        {
            var row = new Row { title = title, sub = sub, button = button, act = act, enabled = enabled, mark = mark };
            rows.Add(row);
            return row;
        }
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
            _safe = Art.Node("safe", _canvas.transform);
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

        static readonly Vector2 Top = new(0.5f, 1), Bottom = new(0.5f, 0), Mid = new(0.5f, 0.5f), TopLeft = new(0, 1), TopRight = new(1, 1), Left = new(0, 0.5f), Right = new(1, 0.5f);

        public void Show(Page page)
        {
            Close();
            Page = page;
            _root = Art.Node("page", _canvas.transform).gameObject;
            var root = ((RectTransform)_root.transform).In();
            Canvas.ForceUpdateCanvases();
            var canvas = ((RectTransform)_canvas.transform).rect.size;

            // behind everything; this also stops taps reaching the kitchen
            var dim = Art.Flat(root, new Color(0.07f, 0.045f, 0.035f, page.overKitchen ? page.dim : 1f)).In(-50, -50, -50, -50);
            dim.raycastTarget = true;
            if (page.story != null) Picture(root, canvas, page.story);
            else if (!page.overKitchen)
            {
                float wide = Mathf.Max(canvas.x, canvas.y * 2532f / 1900f);
                Art.Picture(root, Art.Get("menu_bg")).At(Mid, 0, 0, wide, wide * 1900f / 2532f);
            }

            var safe = Art.Node("safe", root);
            safe.anchorMin = _safe.anchorMin; safe.anchorMax = _safe.anchorMax;
            safe.offsetMin = safe.offsetMax = Vector2.zero;
            Canvas.ForceUpdateCanvases();
            var size = safe.rect.size;

            if (page.story != null) Story(safe, size, page);
            else if (page.tiles.Count > 0) Main(safe, size, page);
            else Sheet(safe, size, page);
        }

        // ---- a chapter opening: the picture fills the screen, the words sit in its dark left side ----
        Texture2D _picture, _shade;

        void Picture(RectTransform root, Vector2 canvas, string path)
        {
            var next = Resources.Load<Texture2D>(path);
            if (!next) { Debug.LogError("PHART missing " + path); return; }
            if (_picture && _picture != next) Resources.UnloadAsset(_picture);
            _picture = next;

            float shape = (float)next.width / next.height;
            float wide = Mathf.Max(canvas.x, canvas.y * shape), high = wide / shape;
            var image = Art.Node("story", root).gameObject.AddComponent<RawImage>();
            image.texture = next;
            image.raycastTarget = false;
            // a squarer screen loses mostly the empty left side, so whoever is on the right stays in view
            image.rectTransform.At(Mid, -(wide - canvas.x) * 0.3f, 0, wide, high);

            if (!_shade)
            {
                _shade = new Texture2D(128, 1, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
                for (int x = 0; x < 128; x++)
                    _shade.SetPixel(x, 0, new Color(0.05f, 0.025f, 0.02f, 0.92f * (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(48f, 127f, x)))));
                _shade.Apply();
            }
            var shade = Art.Node("shade", root).gameObject.AddComponent<RawImage>();
            shade.texture = _shade;
            shade.raycastTarget = false;
            shade.rectTransform.In();
            shade.rectTransform.anchorMax = new Vector2(0.68f, 1);
        }

        void Story(RectTransform safe, Vector2 size, Page page)
        {
            float wide = Mathf.Min(700f, size.x * 0.45f);
            Text Line(Font font, int high, Color color, TextAnchor align, string words, float x, float y, float tall, Vector2 from)
            {
                var t = Art.Words(safe, font, high, color, align, words).At(from, x, y, wide, tall);
                t.gameObject.AddComponent<Shadow>().effectDistance = new Vector2(2, -2);
                return t;
            }
            Line(Art.Bold, 30, Art.Gold, TextAnchor.UpperLeft, page.title.StartsWith("CHAPTER") || page.title == "THE END" ? page.title : "CHAPTER 1", 48, -40, 40, TopLeft);
            Line(Art.Sign, 54, Art.Cream, TextAnchor.UpperLeft, page.heading, 48, -80, 140, TopLeft).Fit(32);
            Line(Art.Bold, 26, Art.Gold, TextAnchor.LowerLeft, page.speaker, 48, 366, 34, Vector2.zero);
            Line(Art.Bold, 36, Art.Cream, TextAnchor.UpperLeft, page.note, 48, 144, 214, Vector2.zero).Fit(24);

            float x = 48;
            for (int i = 0; i < page.foot.Count; i++)
            {
                var (label, act) = page.foot[i];
                float across = i == 0 ? 300 : 200;
                Art.Button(safe, label, i == 0 ? "button_primary" : "button_secondary", act, 32).At(Vector2.zero, x, 38, across, 90);
                x += across + 18;
            }
            Line(Art.Bold, 22, Art.Cream, TextAnchor.MiddleLeft, page.purse, x + 8, 68, 30, Vector2.zero);
        }

        // ---- the main menu: the sign on the left, the choices on a menu board at the right ----
        void Main(RectTransform safe, Vector2 size, Page page)
        {
            float boardWide = Mathf.Min(800f, size.x * 0.5f), boardHigh = Mathf.Min(size.y - 20f, 750f);
            var board = Art.Piece(safe, "panel_large").At(Right, -24, 0, boardWide, boardHigh);
            Art.Checker(board.transform).At(Top, 0, -22, boardWide - 90, 16);
            float inner = boardWide - 44, y = -48;

            for (int i = 0; i < 2 && i < page.tiles.Count; i++)
            {
                var tile = page.tiles[i];
                float high = i == 0 ? 128 : 100;
                var b = Art.Piece(board.transform, !tile.enabled ? "button_disabled" : i == 0 ? "button_primary" : "button_secondary", tile.title).At(Top, 0, y, inner, high);
                Art.Click(b, tile.act, tile.enabled);
                Art.Picture(b.transform, Art.Icon(tile.icon), Art.Cream).At(Left, 30, 0, 66, 66);
                Art.Words(b.transform, Art.Sign, i == 0 ? 44 : 36, Art.Cream, tile.sub.Length > 0 ? TextAnchor.LowerLeft : TextAnchor.MiddleLeft, i == 0 ? "Campaign" : tile.title).In(122, tile.sub.Length > 0 ? high * 0.44f : 6, 60, 6).Fit(24);
                if (tile.sub.Length > 0) Art.Words(b.transform, Art.Bold, 25, Art.Cream, TextAnchor.UpperLeft, tile.sub).In(122, 8, 60, high * 0.58f).Fit(20);
                Art.Words(b.transform, Art.Sign, 40, Art.Cream, TextAnchor.MiddleCenter, "›").At(Right, -18, 4, 40, high);
                y -= high + 10;
            }

            float cellWide = (inner - 10) / 2, cellHigh = 104;
            for (int i = 2; i < page.tiles.Count; i++)
            {
                var tile = page.tiles[i];
                int k = i - 2;
                bool last = i == page.tiles.Count - 1;          // settings runs the full width
                var b = Art.Piece(board.transform, tile.enabled ? "row_normal" : "row_locked", tile.title)
                    .At(Top, last ? 0 : (k % 2 == 0 ? -1 : 1) * (cellWide + 10) / 2, y - (k / 2) * (cellHigh + 8), last ? inner : cellWide, last ? 88 : cellHigh);
                Art.Click(b, tile.act, tile.enabled);
                Art.Picture(b.transform, Art.Icon(tile.icon), Art.Red).At(Left, last ? inner / 2 - 130 : 22, 0, 54, 54);
                Art.Words(b.transform, Art.Bold, 32, Art.Red, TextAnchor.MiddleLeft, tile.title).In(last ? inner / 2 - 60 : 92, 4, 10, 4).Fit(22);
            }

            // the sign, and who is reading it
            float left = size.x - boardWide - 48, signWide = Mathf.Min(700f, left - 20);
            Art.Picture(safe, Art.Get("logo")).At(TopLeft, (left - signWide) / 2 + 12, -(size.y * 0.5f - signWide * 0.1875f - 60), signWide, signWide * 0.375f);
            var plate = Art.Piece(safe, "button_secondary").At(TopLeft, left / 2 - 210, -(size.y * 0.5f + signWide * 0.1875f - 40), 420, 70);
            Art.Words(plate.transform, Art.Bold, 30, Art.Cream, TextAnchor.MiddleCenter, page.purse).In(14, 2, 14, 2).Fit(20);
            var note = Art.Words(safe, Art.Bold, 24, Art.Cream, TextAnchor.UpperCenter, page.note).At(TopLeft, 20, -(size.y * 0.5f + signWide * 0.1875f + 40), left - 20, 40);
            note.gameObject.AddComponent<Shadow>().effectDistance = new Vector2(2, -2);
            for (int i = 0; i < page.rows.Count; i++)           // the developer's way in
                Art.Button(safe, page.rows[i].title, "button_secondary", page.rows[i].act, 22).At(Vector2.zero, 24, 14 + i * 74, 340, 66);
        }

        // ---- every other page: a board with a title sign, tabs, a list and the foot buttons ----
        void Sheet(RectTransform safe, Vector2 size, Page page)
        {
            // mid-shift pages are small, so the kitchen stays in view around them
            float wide = Mathf.Min(page.overKitchen ? 1100f : 1488f, size.x - 20f), high = Mathf.Min(size.y - 12f, page.overKitchen ? (page.face ? 660f : 460f) : 1040f);
            var board = Art.Piece(safe, "panel_large").At(Mid, 0, 0, wide, high);
            var on = board.transform;
            Art.Checker(on).At(Top, 0, -12, wide - 90, 16);
            Art.Checker(on).At(Bottom, 0, 12, wide - 90, 16);

            var head = Art.Piece(on, "title_bar").At(Top, 0, -34, Mathf.Min(660f, wide - (page.purse.Length == 0 ? 440f : page.overKitchen ? 660f : 700f)), 94);
            Art.Words(head.transform, Art.Sign, 38, Art.Cream, TextAnchor.MiddleCenter, page.title).In(44, 6, 44, 6).Fit(22);
            if (page.purse.Length > 0)
            {
                var plate = Art.Piece(on, "button_secondary").At(TopRight, -30, -38, 300, 86);
                Art.Words(plate.transform, Art.Bold, 25, Art.Cream, TextAnchor.MiddleCenter, page.purse).In(12, 4, 12, 4).Fit(20);
            }
            bool backOnly = page.foot.Count == 1 && page.foot[0].label == "Back";
            if (backOnly) Art.Button(on, "Back", "button_secondary", page.foot[0].act, 30, Art.Back).At(TopLeft, 30, -38, 210, 88);

            float top = 134f;
            if (page.face)
            {
                float face = Mathf.Min(300f, high - 440f);
                Art.Picture(on, page.face).At(Top, 0, -top, face, face);
                top += face + 6;
                if (page.note.Length > 0)
                {
                    var speech = Art.Piece(on, "row_highlight").At(Top, 0, -top, Mathf.Min(1200f, wide - 120f), 130);
                    Art.Words(speech.transform, Art.Bold, 32, Art.Ink, TextAnchor.MiddleCenter, page.note).In(30, 10, 30, 10).Fit(22);
                    top += 140;
                }
            }
            else if (page.note.Length > 0)
            {
                Art.Words(on, Art.Bold, 25, Art.Ink, TextAnchor.UpperCenter, page.note).At(Top, 0, -top, wide - 120f, 34).Fit(20);
                top += 36;
            }
            if (page.tabs.Count > 0)
            {
                float each = Mathf.Min(340f, (wide - 60f) / page.tabs.Count);
                for (int i = 0; i < page.tabs.Count; i++)
                {
                    var (label, chosen, act) = page.tabs[i];
                    var tab = Art.Piece(on, chosen ? "tab_on" : "tab_off", label).At(Top, (i - (page.tabs.Count - 1) * 0.5f) * each, -top - 2, each - 8, 76);
                    Art.Click(tab, act);
                    tab.raycastPadding = new Vector4(0, -6, 0, -6);
                    Art.Words(tab.transform, Art.Bold, 27, chosen ? Art.Cream : Art.Red, TextAnchor.MiddleCenter, label).In(6, 4, 6, 4).Fit(20);
                }
                top += 88;
            }
            if (page.field != null)
            {
                var box = Art.Piece(on, "row_highlight", "field").At(Top, 0, -top, 620, 76);
                box.raycastTarget = true;
                var text = Art.Words(box.transform, Art.Bold, 32, Art.Ink, TextAnchor.MiddleLeft, "").In(24, 6, 24, 6);
                text.supportRichText = false;
                var input = box.gameObject.AddComponent<InputField>();
                input.textComponent = text;
                input.characterLimit = 22;
                input.text = page.field;
                input.onValueChanged.AddListener(v => page.typed?.Invoke(v));
                top += 84;
            }

            float below = backOnly || page.foot.Count == 0 ? 36f : 134f;
            var view = Art.Flat(on, new Color(0, 0, 0, 0.004f));
            view.raycastTarget = true;
            float across = wide - 60f;
            view.In(30, below, 30, top);
            view.gameObject.AddComponent<RectMask2D>();
            var list = Art.Node("list", view.transform);
            list.anchorMin = new Vector2(0, 1); list.anchorMax = new Vector2(1, 1); list.pivot = new Vector2(0.5f, 1);
            float y = 0f;
            foreach (var row in page.rows) y += AddRow(list, row, y, across);
            list.sizeDelta = new Vector2(0, y);
            _scroll = view.gameObject.AddComponent<ScrollRect>();
            _scroll.content = list;
            _scroll.viewport = view.rectTransform;
            _scroll.horizontal = false;
            _scroll.scrollSensitivity = 40f;
            _scroll.movementType = ScrollRect.MovementType.Clamped;
            Canvas.ForceUpdateCanvases();
            _scroll.verticalNormalizedPosition = page.scroll;

            if (backOnly) return;
            const float each2 = 340f;
            for (int i = 0; i < page.foot.Count; i++)
            {
                var (label, act) = page.foot[i];
                Art.Button(on, label, i < page.foot.Count - 1 ? "button_secondary" : "button_primary", act, 32)
                    .At(Bottom, (i - (page.foot.Count - 1) * 0.5f) * (each2 + 20), 38, each2, 90);
            }
        }

        float AddRow(RectTransform list, Row row, float y, float wide)
        {
            float leftRoom = row.picture ? 330 : row.icon ? 118 : 28;
            float rightRoom = (row.button != null ? 262 : 24) + (row.price != null ? 170 : 0) + (row.stars >= 0 ? 186 : 0);
            float textWide = wide - leftRoom - rightRoom;

            var card = Art.Piece(list, row.mark ? "row_highlight" : row.enabled ? "row_normal" : "row_locked", "row");
            card.raycastTarget = true;          // so a drag on a row scrolls the list
            var on = card.transform;
            var ink = row.enabled ? Art.Red : Art.Faded;

            var title = Art.Words(on, Art.Bold, 30, ink, TextAnchor.UpperLeft, row.title).At(TopLeft, leftRoom, -14, textWide, 40);
            float titleHigh = Mathf.Max(38f, title.preferredHeight);
            title.rectTransform.sizeDelta = new Vector2(textWide, titleHigh);
            float subHigh = 0f;
            if (row.sub.Length > 0)
            {
                var sub = Art.Words(on, Art.Body, 23, row.enabled ? Art.Ink : Color.Lerp(Art.Faded, Art.Ink, 0.6f), TextAnchor.UpperLeft, row.sub).At(TopLeft, leftRoom, -14 - titleHigh, textWide, 30);
                subHigh = sub.preferredHeight;
                sub.rectTransform.sizeDelta = new Vector2(textWide, subHigh);
            }
            float high = Mathf.Max(row.picture ? 124f : row.button != null ? 108f : 76f, titleHigh + subHigh + 30f);
            if (row.sub.Length == 0) title.At(Left, leftRoom, 0, textWide, titleHigh);
            card.At(Top, 0, -y, wide, high);

            if (row.picture) Art.Picture(on, row.picture).At(Left, 14, 0, 300, 100);
            else if (row.icon) Art.Picture(on, row.icon, row.enabled ? row.tint : new Color(row.tint.r, row.tint.g, row.tint.b, 0.45f)).At(Left, 26, 0, 70, 70);
            float x = row.button != null ? -262 : -24;
            if (row.price != null)
            {
                Art.Words(on, Art.Bold, 32, row.enabled || row.button == "Owned" ? Art.Ink : Art.Faded, TextAnchor.MiddleRight, row.price).At(Right, x, 0, 160, 50);
                x -= 170;
            }
            if (row.stars >= 0)
                for (int i = 0; i < 3; i++)
                {
                    var star = Art.Picture(on, Art.Get(i < row.stars ? "star_on" : "star_off")).At(Right, x - (2 - i) * 56, 0, 52, 52);
                    if (!row.enabled) star.color = new Color(1, 1, 1, 0.45f);
                }
            if (row.button != null)
            {
                bool quiet = row.button == "Owned" || row.button == "Installed" || row.button == "Fully trained";
                string skin = quiet ? "button_secondary" : !row.enabled ? "button_disabled" : "button_primary";
                int icon = row.button == "Owned" ? Art.Check : row.button == "Locked" ? Art.Lock : -1;
                Art.Button(on, row.button, skin, row.act, 27, icon, row.enabled).At(Right, -16, 0, 230, 88);
            }
            return high + 8;
        }
    }
}

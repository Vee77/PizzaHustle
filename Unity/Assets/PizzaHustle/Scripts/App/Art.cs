using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PizzaHustle
{
    /// <summary>The approved menu art (Resources/UI) and fonts, cut into sprites, and the few ways it is put on screen.</summary>
    public static class Art
    {
        public static readonly Color Cream = Look.Hex(0xfbecd0), Ink = Look.Hex(0x2a1512), Red = Look.Hex(0x8e1210), Gold = Look.Hex(0xf0c868), Faded = Look.Hex(0x7d6a62);

        static Font _sign, _body, _bold;
        public static Font Sign => _sign ? _sign : _sign = Resources.Load<Font>("UI/Fonts/AlfaSlabOne-Regular");
        public static Font Body => _body ? _body : _body = Resources.Load<Font>("UI/Fonts/SourceSans3-Semibold");
        public static Font Bold => _bold ? _bold : _bold = Resources.Load<Font>("UI/Fonts/SourceSans3-Bold");

        // name -> 9-slice border in source pixels (across, up) and how many source pixels make 100 screen units
        static readonly Dictionary<string, (float x, float y, float ppu)> Cuts = new()
        {
            ["panel_large"] = (52, 52, 130), ["report_card"] = (52, 52, 130), ["ticket"] = (24, 24, 200),
            ["row_normal"] = (32, 32, 190), ["row_highlight"] = (32, 32, 190), ["row_locked"] = (32, 32, 190),
            ["button_primary"] = (40, 40, 182), ["button_secondary"] = (40, 40, 182), ["button_primary_pressed"] = (40, 40, 182), ["button_disabled"] = (40, 40, 182),
            ["tab_on"] = (28, 28, 150), ["tab_off"] = (28, 28, 150), ["title_bar"] = (72, 56, 195), ["hint_bar"] = (32, 32, 220),
            ["stamp_frame"] = (28, 28, 150), ["meter_frame"] = (28, 28, 400), ["checker"] = (0, 0, 200),
        };

        static readonly Dictionary<string, Sprite> Made = new();

        public static Sprite Get(string name)
        {
            if (Made.TryGetValue(name, out var s)) return s;
            var t = Resources.Load<Texture2D>("UI/" + name);
            if (!t) { Debug.LogError("PHART missing " + name); return null; }
            var c = Cuts.TryGetValue(name, out var cut) ? cut : (0f, 0f, 100f);
            return Made[name] = Sprite.Create(t, new Rect(0, 0, t.width, t.height), Vector2.one * 0.5f, c.Item3, 0, SpriteMeshType.FullRect, new Vector4(c.Item1, c.Item2, c.Item1, c.Item2));
        }

        /// <summary>One square of a sheet, counted from the top left, across then down.</summary>
        static Sprite Cell(string sheet, int across, int index)
        {
            string key = sheet + index;
            if (Made.TryGetValue(key, out var s)) return s;
            var t = Resources.Load<Texture2D>("UI/" + sheet);
            if (!t) return null;
            float n = (float)t.width / across;
            return Made[key] = Sprite.Create(t, new Rect(index % across * n, t.height - (index / across + 1) * n, n, n), Vector2.one * 0.5f, 100f, 0, SpriteMeshType.FullRect);
        }

        public const int Pause = 0, Back = 1, Money = 2, Clock = 5, Lock = 6, Check = 7, Settings = 8, Talk = 18, Wipe = 19, Fold = 20, Station = 21, Shift = 22, Buy = 23, Lease = 24, Undo = 25, BoxIt = 26, Coins = 27, Cart = 28, Storefront = 29, Recipes = 30, Trophy = 31, Card = 32;
        public static Sprite Icon(int i) => Cell("icons", 8, i);
        public static Sprite Badge(int rank) => Cell("rank_badges", 5, rank);
        // one sheet per mood, loaded only when a face with that mood is first shown
        public static Sprite Customer(int i, Mood mood) => Cell(mood == Mood.Delighted ? "customers" : "customers_" + mood.ToString().ToLowerInvariant(), 4, i);

        static Sprite _disc;
        /// <summary>A plain filled circle, to frame the portraits.</summary>
        public static Sprite Disc
        {
            get
            {
                if (_disc) return _disc;
                const int n = 256;
                var t = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
                for (int y = 0; y < n; y++)
                    for (int x = 0; x < n; x++)
                        t.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01(n / 2f - new Vector2(x + 0.5f - n / 2f, y + 0.5f - n / 2f).magnitude)));
                t.Apply();
                return _disc = Sprite.Create(t, new Rect(0, 0, n, n), Vector2.one * 0.5f);
            }
        }

        // ---- putting things on screen ----
        public static RectTransform Node(string name, Transform parent)
        {
            var r = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            r.SetParent(parent, false);
            return r;
        }

        /// <summary>A piece of the art; stretchable pieces keep their corners.</summary>
        public static Image Piece(Transform parent, string art, string name = null)
        {
            var i = Node(name ?? art, parent).gameObject.AddComponent<Image>();
            i.sprite = Get(art);
            if (i.sprite && i.sprite.border != Vector4.zero) i.type = Image.Type.Sliced;
            i.raycastTarget = false;
            return i;
        }

        public static Image Picture(Transform parent, Sprite sprite, Color? tint = null)
        {
            var i = Node("picture", parent).gameObject.AddComponent<Image>();
            i.sprite = sprite;
            i.color = tint ?? Color.white;
            i.preserveAspect = true;
            i.raycastTarget = false;
            return i;
        }

        public static Image Flat(Transform parent, Color color)
        {
            var i = Node("flat", parent).gameObject.AddComponent<Image>();
            i.color = color;
            i.raycastTarget = false;
            return i;
        }

        public static Image Checker(Transform parent)
        {
            var i = Piece(parent, "checker");
            i.type = Image.Type.Tiled;
            return i;
        }

        public static Text Words(Transform parent, Font font, int size, Color color, TextAnchor align, string words)
        {
            var t = Node("text", parent).gameObject.AddComponent<Text>();
            t.font = font; t.fontSize = size; t.color = color; t.alignment = align;
            t.raycastTarget = false;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.text = words;
            return t;
        }

        /// <summary>Shrinks long words to stay inside their box.</summary>
        public static Text Fit(this Text t, int smallest = 18)
        {
            t.resizeTextForBestFit = true;
            t.resizeTextMaxSize = t.fontSize;
            t.resizeTextMinSize = smallest;
            t.verticalOverflow = VerticalWrapMode.Truncate;
            return t;
        }

        public static T At<T>(this T g, Vector2 anchor, float x, float y, float width, float height) where T : Component
        {
            var r = (RectTransform)g.transform;
            r.anchorMin = r.anchorMax = r.pivot = anchor;
            r.anchoredPosition = new Vector2(x, y);
            r.sizeDelta = new Vector2(width, height);
            return g;
        }

        /// <summary>Fills the parent, less a margin on each side.</summary>
        public static T In<T>(this T g, float left = 0, float bottom = 0, float right = 0, float top = 0) where T : Component
        {
            var r = (RectTransform)g.transform;
            r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one;
            r.offsetMin = new Vector2(left, bottom); r.offsetMax = new Vector2(-right, -top);
            return g;
        }

        public static void Click(Image i, System.Action act, bool enabled = true)
        {
            i.raycastTarget = true;
            var b = i.gameObject.AddComponent<Button>();
            if (i.sprite && i.sprite.texture.name == "button_primary")
            {
                b.transition = Selectable.Transition.SpriteSwap;
                b.spriteState = new SpriteState { pressedSprite = Get("button_primary_pressed"), selectedSprite = i.sprite, highlightedSprite = i.sprite };
            }
            if (enabled && act != null) b.onClick.AddListener(() => act());
            else b.transition = Selectable.Transition.None;
        }

        /// <summary>A button with its words, and a picture beside them when it has one.</summary>
        public static Image Button(Transform parent, string label, string skin, System.Action act, int size = 30, int icon = -1, bool enabled = true)
        {
            var b = Piece(parent, skin, label);
            Click(b, act, enabled);
            var text = Words(b.transform, Bold, size, Cream, TextAnchor.MiddleCenter, label).In(icon < 0 ? 12 : 72, 4, 12, 4);
            text.Fit(20);
            if (icon >= 0) Picture(b.transform, Icon(icon), Cream).At(new Vector2(0, 0.5f), 22, 0, 44, 44);
            return b;
        }
    }
}

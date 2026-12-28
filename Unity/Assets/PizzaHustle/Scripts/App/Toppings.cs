using System.Collections.Generic;
using UnityEngine;

namespace PizzaHustle
{
    /// <summary>The five toppings: their shapes and skins, the pieces on the pizza, and how they colour in the oven.</summary>
    public static class Food
    {
        static Mesh[] _mesh;
        static Material[] _material;
        static Texture[] _raw, _baked;
        static readonly int[] Cooked = { 0x9c6a52, 0xa4795c, 0xc79b72, 0xd8b48a, 0x9a9c6c };

        public static Mesh Mesh(Topping t) { Make(); return _mesh[(int)t]; }
        public static Material Skin(Topping t) { Make(); return _material[(int)t]; }
        public static string Name(Topping t) => t == Topping.GreenPepper ? "Green pepper" : t.ToString();

        /// <summary>Cooks one skin; 0 seconds is raw.</summary>
        public static void Tint(Material m, Topping t, float bake)
        {
            float done = Mathf.SmoothStep(0, 1, (bake - 8f) / 16f), burnt = Mathf.SmoothStep(0, 1, (bake - 34f) / 18f);
            bool cooked = bake >= 14f;
            m.SetTexture("_BaseMap", (cooked ? _baked : _raw)[(int)t]);
            var tone = cooked ? Color.white : Color.Lerp(Color.white, new Color(0.9f, 0.82f, 0.74f), done);
            m.SetColor("_BaseColor", Color.Lerp(tone, Look.Hex(0x3a281e), burnt));
            m.SetFloat("_Smoothness", Mathf.Lerp(0.45f, 0.72f, done) * (1f - burnt * 0.6f));
        }

        static void Make()
        {
            if (_mesh != null) return;
            _mesh = new[] { Pepperoni(), Sausage(), Mushroom(), Arc(0.017f, 3.6f, 0.0035f, 0.004f), Arc(0.022f, 1.7f, 0.0065f, 0.005f) };
            _material = new Material[5];
            _raw = new Texture[5]; _baked = new Texture[5];
            for (int i = 0; i < 5; i++)
            {
                var kind = (Topping)i;
                _material[i] = Skinned(kind, false);
                _raw[i] = _material[i].GetTexture("_BaseMap");
                var photo = Resources.Load<Texture2D>("Textures/Food/" + kind.ToString().ToLowerInvariant());
                _baked[i] = photo ? photo : Skinned(kind, true).GetTexture("_BaseMap");
            }
        }

        static Material Skinned(Topping kind, bool done)
        {
            int n = kind == Topping.Pepperoni ? 256 : 128;
            return Look.Painted(n, (u, v) => Colour(kind, u, v, done),
                (u, v) => kind == Topping.Pepperoni ? Look.Fbm(u * 22f, v * 22f) : kind == Topping.Mushroom ? Look.Fbm(u * 26f, v * 9f) : Look.Fbm(u * 14f, v * 14f),
                kind == Topping.Sausage ? 3f : 1.5f, 0.45f);
        }

        static Color Colour(Topping kind, float u, float v, bool done)
        {
            float fbm = Look.Fbm(u * 11f, v * 11f);
            switch (kind)
            {
                case Topping.Pepperoni:
                {
                    float r = new Vector2(u - 0.5f, v - 0.5f).magnitude * 2f;
                    var c = Color.Lerp(Look.Hex(done ? 0x8e1c10 : 0xa3231b), Look.Hex(done ? 0xc13a17 : 0xc33e2a), fbm);
                    float fat = Mathf.Clamp01((Look.Noise(u * 21f, v * 21f) - 0.60f) * 7f);
                    c = Color.Lerp(c, Look.Hex(done ? 0xe0782f : 0xe9a58a), fat * 0.8f);
                    if (Look.Noise(u * 37f + 4f, v * 37f) > 0.72f) c *= 0.72f;                        // pepper
                    if (done) c = Color.Lerp(c, Look.Hex(0x3c0d06), Mathf.Clamp01((r - 0.70f + (fbm - 0.5f) * 0.4f) * 4.5f));    // crisped edge
                    else if (r > 0.86f) c *= 0.75f;
                    return c;
                }
                case Topping.Sausage:
                {
                    var c = Color.Lerp(Look.Hex(done ? 0x5e2a14 : 0x9a5440), Look.Hex(done ? 0xa65a2a : 0xc9876a), fbm);
                    return Look.Noise(u * 26f, v * 26f) > 0.68f ? Color.Lerp(c, Look.Hex(done ? 0x2a1208 : 0xead2bd), 0.6f) : c;
                }
                case Topping.Mushroom:
                {
                    // the cap's cut face: brown skin outside, gills fanning from where the stem joins
                    float du = (u - 0.5f) / 0.47f, dv = (v - 0.53f) / 0.33f, r = dv >= -0.05f ? Mathf.Sqrt(du * du + dv * dv) : 0.2f;
                    var flesh = Color.Lerp(Look.Hex(done ? 0xb98a55 : 0xe4d3b4), Look.Hex(done ? 0xd9b47e : 0xf5ead2), fbm);
                    if (dv > 0f && r > 0.30f && r < 0.74f)
                    {
                        float fan = Mathf.Abs(Mathf.Sin(Mathf.Atan2(dv, du) * 26f));
                        flesh = Color.Lerp(flesh, Look.Hex(done ? 0x6e4628 : 0xa98a6c), fan * 0.65f);
                    }
                    return r > 0.80f ? Color.Lerp(flesh, Look.Hex(done ? 0x5a3315 : 0x9d7650), Mathf.Clamp01((r - 0.80f) * 9f)) : flesh;
                }
                case Topping.Onion:
                    return Color.Lerp(Look.Hex(done ? 0x9a5678 : 0xb77aa6), Look.Hex(done ? 0xe6c9b0 : 0xf1e4ea), Mathf.Clamp01(Look.Noise(u * 40f, v * 3f) * 1.6f - 0.2f));
                default:
                    return Color.Lerp(Look.Hex(done ? 0x355016 : 0x2f6b1c), Look.Hex(done ? 0x7c8a32 : 0x5c9a2e), fbm);
            }
        }

        static Mesh Pepperoni()
        {
            // a thin slice whose edge curls up, with the picture laid flat across it
            var m = Shapes.Lathe(new[] { new Vector2(0.0001f, 0.0006f), new Vector2(0.0165f, 0f), new Vector2(0.0196f, 0.0042f), new Vector2(0.0181f, 0.0058f), new Vector2(0.0145f, 0.0026f), new Vector2(0.0001f, 0.0026f) }, 28);
            Flat(m, 0.038f);
            return m;
        }

        static Mesh Sausage()
        {
            var m = Shapes.Lathe(new[] { new Vector2(0.0001f, 0f), new Vector2(0.008f, 0.001f), new Vector2(0.0115f, 0.0055f), new Vector2(0.009f, 0.0105f), new Vector2(0.0001f, 0.012f) }, 14);
            var v = m.vertices;
            for (int i = 0; i < v.Length; i++)
                v[i] *= 0.75f + Look.Noise(v[i].x * 260f + v[i].y * 190f, v[i].z * 260f) * 0.55f;
            m.vertices = v;
            m.RecalculateNormals();
            Flat(m, 0.03f);
            return m;
        }

        static void Flat(Mesh m, float across)
        {
            var v = m.vertices;
            var uv = new Vector2[v.Length];
            for (int i = 0; i < v.Length; i++) uv[i] = new Vector2(v[i].x, v[i].z) / across + Vector2.one * 0.5f;
            m.uv = uv;
            m.RecalculateTangents();
        }

        /// <summary>A sliced mushroom: the cap's half moon and the stem, both given a little thickness.</summary>
        static Mesh Mushroom()
        {
            var v = new List<Vector3>(); var n = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>();
            var cap = new List<Vector2>();
            for (int i = 0; i <= 12; i++)
            {
                float a = Mathf.PI * i / 12f;
                cap.Add(new Vector2(Mathf.Cos(a) * 0.017f, Mathf.Sin(a) * 0.012f + 0.001f));
            }
            Slab(cap);
            Slab(new List<Vector2> { new(0.0055f, -0.013f), new(0.0065f, 0.0012f), new(-0.0065f, 0.0012f), new(-0.0055f, -0.013f) });
            return Shapes.Make(v, n, uv, t);

            void Slab(List<Vector2> outline)          // a convex outline, listed anticlockwise
            {
                const float high = 0.004f;
                int top = v.Count;
                foreach (var p in outline) { v.Add(new Vector3(p.x, high, p.y)); n.Add(Vector3.up); uv.Add(p / 0.036f + Vector2.one * 0.5f); }
                for (int i = 1; i < outline.Count - 1; i++) { t.Add(top); t.Add(top + i + 1); t.Add(top + i); }
                for (int i = 0; i < outline.Count; i++)
                {
                    Vector2 a = outline[i], b = outline[(i + 1) % outline.Count], d = (b - a).normalized;
                    var normal = new Vector3(d.y, 0, -d.x);
                    int q = v.Count;
                    v.Add(new Vector3(a.x, 0, a.y)); v.Add(new Vector3(a.x, high, a.y)); v.Add(new Vector3(b.x, high, b.y)); v.Add(new Vector3(b.x, 0, b.y));
                    for (int k = 0; k < 4; k++) { n.Add(normal); uv.Add(new Vector2(0.05f, 0.05f)); }
                    t.AddRange(new[] { q, q + 1, q + 2, q, q + 2, q + 3 });
                }
            }
        }

        /// <summary>A curved strip: onion and pepper.</summary>
        static Mesh Arc(float radius, float sweep, float width, float height)
        {
            var v = new List<Vector3>(); var n = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>();
            const int parts = 14;
            for (int face = 0; face < 4; face++)          // top, outer side, inner side, underside
            {
                int start = v.Count;
                for (int i = 0; i <= parts; i++)
                {
                    float s = (float)i / parts, a = (s - 0.5f) * sweep, taper = 0.45f + 0.55f * Mathf.Sin(s * Mathf.PI);
                    var dir = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                    float ri = radius - width * 0.5f * taper, ro = radius + width * 0.5f * taper;
                    var centre = new Vector3(radius, 0, 0);
                    Vector3 lo = dir * ri - centre, hi = dir * ro - centre, up = Vector3.up * height;
                    Vector3 a0 = face == 0 ? lo + up : face == 1 ? hi + up : face == 2 ? lo : hi;
                    Vector3 b0 = face == 0 ? hi + up : face == 1 ? hi : face == 2 ? lo + up : lo;
                    var normal = face == 0 ? Vector3.up : face == 1 ? dir : face == 2 ? -dir : Vector3.down;
                    v.Add(a0); v.Add(b0); n.Add(normal); n.Add(normal);
                    uv.Add(new Vector2(0, s)); uv.Add(new Vector2(1, s));
                }
                for (int i = 0; i < parts; i++)
                {
                    int q = start + i * 2;
                    t.AddRange(new[] { q, q + 3, q + 1, q, q + 2, q + 3 });
                }
            }
            return Shapes.Make(v, n, uv, t);
        }
    }

    /// <summary>The pieces lying on the pizza.</summary>
    public class Toppings
    {
        public const int Most = 220;
        readonly Transform _root;
        readonly Pizza _pizza;
        readonly List<(Transform t, float surface, float lift)> _made = new();

        public Toppings(Transform parent, Pizza pizza)
        {
            _root = new GameObject("toppings").transform;
            _root.SetParent(parent, false);
            _pizza = pizza;
        }

        readonly Material[] _skins = new Material[5];         // this pizza's own, so it browns alone

        Material Skin(Topping t) => _skins[(int)t] ? _skins[(int)t] : _skins[(int)t] = new Material(Food.Skin(t));

        public void Tint(float bake)
        {
            for (int i = 0; i < _skins.Length; i++)
                if (_skins[i]) Food.Tint(_skins[i], (Topping)i, bake);
        }

        public void Dispose()
        {
            foreach (var m in _skins)
                if (m) Object.Destroy(m);
        }

        public int Count(Topping kind) => _pizza.pieces.FindAll(p => p.kind == kind).Count;

        public void Add(Topping kind, Vector2 units, float surface, float lift)
        {
            if (_made.Count >= Most) return;
            var go = Shapes.Spawn(kind.ToString(), Food.Mesh(kind), Skin(kind), _root,
                new Vector3(units.x * Dough.Metre, surface + lift, units.y * Dough.Metre));
            go.transform.localRotation = Quaternion.Euler(Random.Range(-7f, 7f), Random.value * 360f, Random.Range(-7f, 7f));
            go.transform.localScale = Vector3.one * Random.Range(0.9f, 1.08f);
            _made.Add((go.transform, surface, lift));
            _pizza.pieces.Add(new Piece { kind = kind, x = units.x, y = units.y });
        }

        public void Undo()
        {
            if (_made.Count == 0) return;
            Object.Destroy(_made[_made.Count - 1].t.gameObject);
            _made.RemoveAt(_made.Count - 1);
            _pizza.pieces.RemoveAt(_pizza.pieces.Count - 1);
        }

        public void Clear()
        {
            foreach (var m in _made) Object.Destroy(m.t.gameObject);
            _made.Clear();
            _pizza.pieces.Clear();
        }

        /// <summary>Pieces settle as the cheese under them melts.</summary>
        public void Settle(float melt, float rise)
        {
            foreach (var (t, surface, lift) in _made)
            {
                var p = t.localPosition;
                p.y = surface + rise + Mathf.Lerp(lift, 0.0012f, melt);
                t.localPosition = p;
            }
        }
    }
}

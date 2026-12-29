using System.Collections.Generic;
using UnityEngine;

namespace PizzaHustle
{
    /// <summary>
    /// The owner's place, seen from the street and from the door, after ChatGPT's two concept pictures.
    /// Life size, standing well to one side of the kitchen. What has been bought is what shows.
    /// </summary>
    public static class Places
    {
        public static readonly Vector3 Origin = new(30f, 0f, 0f);

        static readonly Dictionary<string, Material> Made = new();
        static Mesh _ring;

        // ---- materials, made once ----
        static Material Keep(string key, System.Func<Material> make) => Made.TryGetValue(key, out var m) && m ? m : Made[key] = make();
        static Material Flat(int color, float smooth = 0.3f, float metal = 0f) => Keep($"p{color}{smooth}{metal}", () => Look.Plain(color, smooth, metal));
        static Material Glow(int color, float power) => Keep($"g{color}{power}", () => Look.Emit(Look.Hex(color), power));
        static Material Brick => Keep("brick", () => Look.Photograph("brick", 0.12f, Vector2.one * 1.2f) ?? Look.Plain(0x7a3322, 0.15f));
        static Material Tile => Keep("tile", () => Look.Photograph("tile_red", 0.75f, new Vector2(1.7f, 2.2f)) ?? Look.Plain(0x96150e, 0.75f));

        static Material Wood(int dark, int light) => Keep($"w{dark}{light}", () => Look.Painted(256,
            (u, v) => Color.Lerp(Look.Hex(dark), Look.Hex(light), Look.Fbm(u * 3f, v * 40f)) * (Mathf.Repeat(u * 6f, 1f) < 0.04f ? 0.6f : 1f),
            (u, v) => Look.Noise(u * 6f, v * 90f), 0.4f, 0.5f, 0f, Vector2.one));

        static Material Checks => Keep("checks", () => Look.Painted(512, (u, v) =>
            (((int)(u * 4f) + (int)(v * 4f)) % 2 == 0 ? Look.Hex(0x1a1816) : Look.Hex(0xd9ccae)) * (0.88f + Look.Fbm(u * 40f, v * 40f) * 0.24f),
            (u, v) => 0f, 0f, 0.7f, 0f, Vector2.one));

        static Material Planks => Keep("planks", () => Look.Painted(512, (u, v) =>
        {
            int row = (int)(v * 8f);
            float along = u * 2f + row * 0.37f;
            var c = Color.Lerp(Look.Hex(0x5c3a1e), Look.Hex(0x8a5a30), Look.Hash((int)along, row) * 0.6f + Look.Fbm(u * 4f, v * 60f) * 0.4f);
            return Mathf.Repeat(v * 8f, 1f) < 0.05f || Mathf.Repeat(along, 1f) < 0.008f ? c * 0.55f : c;
        }, (u, v) => 0f, 0f, 0.55f, 0f, Vector2.one));

        static Material Tin => Keep("tin", () => Look.Painted(256, (u, v) => Look.Hex(0x6e5230) * (0.85f + Look.Fbm(u * 9f, v * 9f) * 0.3f),
            (u, v) => Mathf.Clamp01(Mathf.Min(Mathf.PingPong(u * 4f, 0.5f), Mathf.PingPong(v * 4f, 0.5f)) * 9f) + (new Vector2(Mathf.Repeat(u * 4f, 1f) - 0.5f, Mathf.Repeat(v * 4f, 1f) - 0.5f).magnitude < 0.22f ? 0.5f : 0f),
            2f, 0.55f, 0.6f, Vector2.one * 2f));

        static Material Plaster => Keep("plaster", () => Look.Painted(256, (u, v) => Look.Hex(0xc9ac7c) * (0.9f + Look.Fbm(u * 6f, v * 6f) * 0.2f), (u, v) => Look.Fbm(u * 30f, v * 30f), 0.6f, 0.1f, 0f, Vector2.one * 0.8f));

        static Material Wet => Keep("walk", () => Look.Painted(512, (u, v) =>
        {
            var c = Color.Lerp(Look.Hex(0x3a332f), Look.Hex(0x5a5048), Look.Fbm(u * 24f, v * 24f));
            return Mathf.Repeat(u * 3f, 1f) < 0.012f || Mathf.Repeat(v * 3f, 1f) < 0.012f ? c * 0.55f : c;
        }, (u, v) => 0f, 0f, 0.8f, 0f, Vector2.one * 0.5f));

        // ---- shapes ----
        static GameObject Box(Transform p, Material m, float x, float y, float z, float w, float h, float d, float bevel = 0.01f) =>
            Shapes.Box(p, m, new Vector3(x, y, z), new Vector3(w, h, d), bevel);

        static GameObject Turned(Transform p, Material m, Vector3 at, params Vector2[] profile) => Shapes.Spawn("turned", Shapes.Lathe(profile, 24), m, p, at);

        static GameObject Ball(Transform p, Material m, Vector3 at, float r) => Turned(p, m, at, new(0.001f, -r), new(r * 0.7f, -r * 0.7f), new(r, 0f), new(r * 0.7f, r * 0.7f), new(0.001f, r));

        /// <summary>A hoop of the given size standing in the x-y plane.</summary>
        static GameObject Ring(Transform p, Material m, Vector3 at, float radius, float thick)
        {
            if (!_ring)
            {
                var profile = new Vector2[9];
                for (int i = 0; i < 9; i++) { float a = i / 8f * Mathf.PI * 2f - Mathf.PI / 2f; profile[i] = new Vector2(1f + Mathf.Cos(a) * 0.05f, Mathf.Sin(a) * 0.05f); }
                _ring = Shapes.Lathe(profile, 40);
            }
            var go = Shapes.Spawn("ring", _ring, m, p, at, false);
            go.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            go.transform.localScale = new Vector3(radius, thick / 0.1f, radius);
            return go;
        }

        static void Bar(Transform p, Material m, Vector3 a, Vector3 b, float thick)
        {
            var go = Shapes.Box(p, m, (a + b) * 0.5f, new Vector3((b - a).magnitude, thick, thick), thick * 0.4f);
            go.transform.localRotation = Quaternion.FromToRotation(Vector3.right, (b - a).normalized);
        }

        /// <summary>A flat convex shape facing the street, corners listed clockwise as seen from the front.</summary>
        static void Cut(Transform p, Material m, float z, params Vector2[] corners)
        {
            var v = new List<Vector3>(); var n = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>();
            foreach (var c in corners) { v.Add(new Vector3(c.x, c.y, 0f)); n.Add(Vector3.back); uv.Add(c); }
            for (int i = 1; i < corners.Length - 1; i++) { t.Add(0); t.Add(i); t.Add(i + 1); }
            Shapes.Spawn("flat", Shapes.Make(v, n, uv, t), m, p, new Vector3(0f, 0f, z), false);
        }

        static void Lamp(Transform p, Vector3 at, float intensity, float range, int color = 0xffb86a)
        {
            var l = new GameObject("lamp").AddComponent<Light>();
            l.transform.SetParent(p, false);
            l.transform.localPosition = at;
            l.type = LightType.Point;
            l.color = Look.Hex(color);
            l.intensity = intensity;
            l.range = range;
        }

        static void Words(Transform p, string words, Vector3 at, float tall, float widest, Color color)
        {
            var text = new GameObject("name").AddComponent<TextMesh>();
            text.transform.SetParent(p, false);
            text.transform.localPosition = at;
            var font = Art.Sign;
            text.font = font;
            text.GetComponent<MeshRenderer>().sharedMaterial = font.material;
            text.fontSize = 96;
            text.anchor = TextAnchor.MiddleCenter;
            // a capital line is about 0.1 of fontSize * characterSize; long names shrink to the board
            text.characterSize = Mathf.Min(tall / 9.6f, widest / (Mathf.Max(1, words.Length) * 6.6f));
            text.color = color;
            text.text = words;
        }

        static Transform Root(Transform parent, string name)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            t.localPosition = Origin;
            return t;
        }

        static Transform Group(Transform parent, Vector3 at, float yaw = 0f)
        {
            var t = new GameObject("group").transform;
            t.SetParent(parent, false);
            t.localPosition = at;
            t.localRotation = Quaternion.Euler(0f, yaw, 0f);
            return t;
        }

        // ---- furniture ----

        /// <summary>A booth seat: the channelled red back and cushion, facing +z before it is turned.</summary>
        static void Booth(Transform p, Vector3 at, float yaw, float wide)
        {
            var g = Group(p, at, yaw);
            var vinyl = Flat(0x6e0f12, 0.72f);
            var frame = Wood(0x3a1d0c, 0x5c3015);
            int ribs = Mathf.Max(3, Mathf.RoundToInt(wide / 0.17f));
            float each = wide / ribs;
            for (int i = 0; i < ribs; i++) Box(g, vinyl, -wide / 2 + (i + 0.5f) * each, 0.82f, 0f, each - 0.012f, 0.72f, 0.16f, 0.07f);
            Box(g, frame, 0f, 1.21f, 0f, wide + 0.05f, 0.06f, 0.2f, 0.02f);
            Box(g, vinyl, 0f, 0.44f, 0.27f, wide, 0.14f, 0.46f, 0.06f);
            Box(g, frame, 0f, 0.2f, 0.2f, wide, 0.34f, 0.42f);
        }

        static void Table(Transform p, Vector3 at, float wide, float deep)
        {
            var g = Group(p, at);
            var steel = Flat(0xc4c7cc, 0.8f, 0.9f);
            Box(g, Wood(0x6a3b17, 0xa0662e), 0f, 0.75f, 0f, wide, 0.05f, deep, 0.02f);
            Box(g, steel, 0f, 0.38f, 0f, 0.07f, 0.72f, 0.07f);
            Box(g, steel, 0f, 0.02f, 0f, 0.4f, 0.03f, 0.4f);
            Box(g, steel, -0.06f, 0.85f, 0.05f, 0.13f, 0.15f, 0.08f, 0.025f);                       // napkins
            foreach (var (dx, fill) in new[] { (0.06f, 0x8e1a0e), (0.14f, 0xe8e4da) })
            {
                Turned(g, Flat(fill, 0.85f), new Vector3(dx, 0.775f, 0f), new(0.001f, 0f), new(0.032f, 0.005f), new(0.03f, 0.08f), new(0.001f, 0.085f));
                Turned(g, steel, new Vector3(dx, 0.855f, 0f), new(0.031f, 0f), new(0.022f, 0.025f), new(0.001f, 0.03f));
            }
        }

        static void Chair(Transform p, Vector3 at, float yaw)
        {
            var g = Group(p, at, yaw);
            var wood = Wood(0x4a2a12, 0x7a4a22);
            Box(g, wood, 0f, 0.46f, 0f, 0.4f, 0.05f, 0.4f);
            Box(g, wood, 0f, 0.82f, -0.18f, 0.4f, 0.22f, 0.04f);
            foreach (int x in new[] { -1, 1 })
            {
                Box(g, wood, x * 0.17f, 0.23f, 0.17f, 0.04f, 0.46f, 0.04f);
                Box(g, wood, x * 0.17f, 0.47f, -0.18f, 0.04f, 0.94f, 0.04f);
            }
        }

        /// <summary>The leaded amber shade, or a plain white globe before the copper lamps are bought.</summary>
        static void Hanging(Transform p, Vector3 at, float ceiling, bool fancy)
        {
            var dark = Flat(0x1c130c, 0.5f, 0.6f);
            Bar(p, dark, new Vector3(at.x, ceiling, at.z), at + Vector3.up * 0.16f, 0.015f);
            if (!fancy) { Ball(p, Glow(0xfff0d0, 1.5f), at + Vector3.up * 0.06f, 0.12f); Turned(p, dark, at + Vector3.up * 0.14f, new(0.07f, 0f), new(0.03f, 0.05f), new(0.001f, 0.06f)); return; }
            Turned(p, Glow(0xf0a032, 1.35f), at, new(0.24f, 0f), new(0.21f, 0.07f), new(0.13f, 0.14f), new(0.05f, 0.17f), new(0.001f, 0.175f));
            Turned(p, Glow(0xffe2a0, 1.9f), at + Vector3.down * 0.04f, new(0.001f, 0f), new(0.23f, 0.038f), new(0.238f, 0.042f));
            Turned(p, dark, at + Vector3.up * 0.17f, new(0.05f, 0f), new(0.02f, 0.04f), new(0.001f, 0.045f));
            for (int i = 0; i < 8; i++)
            {
                float a = i * Mathf.PI / 4f;
                var d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                Bar(p, dark, at + d * 0.242f, at + d * 0.132f + Vector3.up * 0.142f, 0.008f);
                Bar(p, dark, at + d * 0.132f + Vector3.up * 0.142f, at + Vector3.up * 0.176f, 0.008f);
            }
        }

        static void Picture(Transform p, Vector3 at, float yaw, float wide, float tall, int seed)
        {
            var g = Group(p, at, yaw);
            Box(g, Wood(0x24140a, 0x46260f), 0f, 0f, 0f, wide, tall, 0.04f);
            Box(g, Flat(0xd8ccb0, 0.2f), 0f, 0f, -0.022f, wide - 0.07f, tall - 0.07f, 0.004f, 0.001f);
            // an old street in sepia: a few roofs on a grey road
            var rng = new System.Random(seed);
            float x = -wide / 2 + 0.07f;
            while (x < wide / 2 - 0.11f)
            {
                float w = 0.05f + (float)rng.NextDouble() * 0.06f, h = tall * (0.2f + (float)rng.NextDouble() * 0.35f);
                Box(g, Flat(rng.Next(2) == 0 ? 0x6e5a44 : 0x4a3c2e, 0.1f), x + w / 2, -tall / 2 + 0.09f + h / 2, -0.026f, w, h, 0.003f, 0.001f);
                x += w + 0.008f;
            }
        }

        /// <summary>A framed photograph or clipping from Resources/UI, fitted inside the mat without stretching.</summary>
        static void Photo(Transform p, Vector3 at, float yaw, float wide, float tall, string name)
        {
            var g = Group(p, at, yaw);
            Box(g, Wood(0x24140a, 0x46260f), 0f, 0f, 0f, wide, tall, 0.04f);
            Box(g, Flat(0xd8ccb0, 0.2f), 0f, 0f, -0.022f, wide - 0.07f, tall - 0.07f, 0.004f, 0.001f);
            var t = Resources.Load<Texture2D>("UI/" + name);
            if (!t) { Debug.LogError("PHART missing " + name); return; }
            float fit = Mathf.Min((wide - 0.08f) / t.width, (tall - 0.08f) / t.height), x = t.width * fit / 2f, y = t.height * fit / 2f;
            var mesh = new Mesh
            {
                vertices = new Vector3[] { new(-x, -y), new(-x, y), new(x, y), new(x, -y) },
                uv = new Vector2[] { new(0f, 0f), new(0f, 1f), new(1f, 1f), new(1f, 0f) },
                triangles = new[] { 0, 1, 2, 0, 2, 3 },
            };
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            var print = Keep("photo " + name, () =>
            {
                var m = new Material(Look.Mapped);
                m.SetTexture("_BaseMap", t);
                m.SetTexture("_BumpMap", Texture2D.normalTexture);
                m.SetColor("_BaseColor", Color.white);
                m.SetFloat("_Smoothness", 0.15f);
                m.SetFloat("_Metallic", 0f);
                return m;
            });
            Shapes.Spawn("print", mesh, print, g, new Vector3(0f, 0f, -0.026f));
        }

        static void BoxStack(Transform p, Vector3 at, int count, bool printed)
        {
            var card = Flat(0xc39a64, 0.08f);
            var ink = Flat(0x8e1b10, 0.15f);
            for (int i = 0; i < count; i++)
            {
                Box(p, card, at.x + (i % 3 - 1) * 0.004f, at.y + 0.025f + i * 0.052f, at.z, 0.38f, 0.048f, 0.3f, 0.004f);
                if (printed) Box(p, ink, at.x + (i % 3 - 1) * 0.004f, at.y + 0.025f + i * 0.052f, at.z - 0.152f, 0.09f, 0.014f, 0.002f, 0.001f);
            }
        }

        static void Arcade(Transform p, Vector3 at, float yaw, int accent, int seed)
        {
            var g = Group(p, at, yaw);
            var shell = Flat(0x141230, 0.55f);
            var stripe = Glow(accent, 0.8f);
            Box(g, shell, 0f, 0.5f, 0f, 0.66f, 1.0f, 0.62f, 0.02f);
            Box(g, shell, 0f, 1.42f, 0.12f, 0.66f, 0.84f, 0.38f, 0.02f);
            Box(g, shell, 0f, 1.95f, 0f, 0.66f, 0.26f, 0.6f, 0.02f);
            Box(g, Glow(0x1c2a78, 0.9f), 0f, 1.45f, -0.08f, 0.52f, 0.5f, 0.02f);
            Box(g, Flat(0x0c0a14, 0.6f), 0f, 1.08f, -0.24f, 0.66f, 0.07f, 0.28f, 0.02f).transform.localRotation = Quaternion.Euler(-12f, 0f, 0f);
            Box(g, stripe, 0f, 1.95f, -0.31f, 0.58f, 0.15f, 0.01f);
            var rng = new System.Random(seed);
            for (int i = 0; i < 26; i++)
                Box(g, Glow(0xfff6d0, 1.6f), (float)rng.NextDouble() * 0.46f - 0.23f, 1.24f + (float)rng.NextDouble() * 0.42f, -0.093f, 0.008f, 0.008f, 0.002f, 0.001f);
            foreach (int k in new[] { 0, 1 })
                Bar(g, stripe, new Vector3(-0.3f, 0.14f + k * 0.1f, -0.315f), new Vector3(0.3f, 0.62f + k * 0.14f, -0.315f), 0.035f);
            Box(g, Flat(0x222028, 0.5f, 0.5f), 0f, 0.62f, -0.316f, 0.24f, 0.26f, 0.008f);
            Bar(g, Flat(0x222228, 0.7f, 0.8f), new Vector3(-0.16f, 1.1f, -0.26f), new Vector3(-0.16f, 1.19f, -0.27f), 0.018f);
            Ball(g, Flat(0xc01c10, 0.8f), new Vector3(-0.16f, 1.2f, -0.27f), 0.032f);
            for (int i = 0; i < 3; i++) Ball(g, Glow(0xffc030, 0.8f), new Vector3(0.05f + i * 0.08f, 1.125f, -0.27f), 0.022f);
        }

        /// <summary>A pepperoni slice, point down.</summary>
        static void Slice(Transform p, float z, Vector2 mid, float size)
        {
            Vector2 At(float x, float y) => mid + new Vector2(x, y) * size;
            Cut(p, Flat(0xd8a038, 0.25f), z, At(-0.42f, 0.36f), At(0.42f, 0.36f), At(0f, -0.62f));
            Cut(p, Flat(0xa86420, 0.25f), z - 0.004f, At(-0.46f, 0.36f), At(-0.34f, 0.52f), At(0f, 0.58f), At(0.34f, 0.52f), At(0.46f, 0.36f));
            foreach (var (x, y, r) in new[] { (-0.16f, 0.18f, 0.11f), (0.17f, 0.12f, 0.1f), (-0.04f, -0.12f, 0.1f), (0.01f, -0.37f, 0.07f) })
            {
                var disc = new Vector2[14];
                for (int i = 0; i < 14; i++) { float a = -i / 14f * Mathf.PI * 2f; disc[i] = At(x + Mathf.Cos(a) * r, y + Mathf.Sin(a) * r); }
                Cut(p, Flat(0x9c2414, 0.3f), z - 0.008f, disc);
            }
        }

        static void NeonSlice(Transform p, Vector3 at, float size)
        {
            var warm = Glow(0xffb030, 3f);
            var red = Glow(0xff2a18, 3f);
            Vector3 a = at + new Vector3(-0.5f, 0.35f, 0f) * size, b = at + new Vector3(0.5f, 0.35f, 0f) * size, c = at + new Vector3(0f, -0.6f, 0f) * size;
            Bar(p, warm, a, b, 0.025f); Bar(p, warm, b, c, 0.025f); Bar(p, warm, c, a, 0.025f);
            foreach (var d in new[] { new Vector3(-0.19f, 0.16f, 0f), new Vector3(0.19f, 0.14f, 0f), new Vector3(0f, -0.18f, 0f) })
                Ring(p, red, at + d * size, size * 0.11f, 0.02f);
        }

        /// <summary>Striped cloth sloping out over a window, with a scalloped hem.</summary>
        static void Awning(Transform p, float left, float right, float top, float wallZ)
        {
            var red = Flat(0x8e1512, 0.15f);
            var cream = Flat(0xe6d5ae, 0.15f);
            int n = Mathf.RoundToInt((right - left) / 0.16f);
            float each = (right - left) / n;
            for (int i = 0; i < n; i++)
            {
                var m = i % 2 == 0 ? red : cream;
                float x = left + (i + 0.5f) * each;
                Box(p, m, x, top - 0.2f, wallZ - 0.26f, each + 0.002f, 0.025f, 0.66f, 0.004f).transform.localRotation = Quaternion.Euler(-37f, 0f, 0f);
                var hem = new Vector2[8];
                for (int k = 0; k < 8; k++) { float a = Mathf.PI + Mathf.PI * (7 - k) / 7f; hem[k] = new Vector2(x + Mathf.Cos(a) * each * 0.5f, top - 0.47f + Mathf.Sin(a) * 0.06f); }
                Cut(p, m, wallZ - 0.522f, hem);
                Box(p, m, x, top - 0.43f, wallZ - 0.52f, each + 0.002f, 0.08f, 0.008f, 0.001f);
            }
        }

        static void Bicycle(Transform p, Vector3 at)
        {
            var g = Group(p, at);
            var black = Flat(0x0e0e10, 0.6f, 0.5f);
            var steel = Flat(0x9a9ca2, 0.8f, 0.9f);
            foreach (float x in new[] { -0.52f, 0.52f })
            {
                Ring(g, black, new Vector3(x, 0.34f, 0f), 0.33f, 0.045f);
                Ring(g, steel, new Vector3(x, 0.34f, 0f), 0.29f, 0.014f);
                for (int i = 0; i < 6; i++) { float a = i * Mathf.PI / 6f; var d = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * 0.29f; Bar(g, steel, new Vector3(x, 0.34f, 0f) - d, new Vector3(x, 0.34f, 0f) + d, 0.005f); }
            }
            Vector3 back = new(-0.52f, 0.34f, 0f), front = new(0.52f, 0.34f, 0f), pedal = new(-0.1f, 0.31f, 0f), seat = new(-0.24f, 0.78f, 0f), head = new(0.33f, 0.76f, 0f);
            Bar(g, black, back, pedal, 0.03f); Bar(g, black, pedal, seat, 0.035f); Bar(g, black, back, seat, 0.025f);
            Bar(g, black, pedal, head, 0.035f); Bar(g, black, seat, head, 0.035f); Bar(g, black, head, front, 0.03f);
            Bar(g, black, head, new Vector3(0.3f, 0.92f, 0f), 0.025f);
            Box(g, black, 0.37f, 0.93f, 0f, 0.2f, 0.035f, 0.05f);
            Box(g, black, -0.27f, 0.84f, 0f, 0.24f, 0.05f, 0.09f, 0.02f);
            Ring(g, steel, pedal, 0.09f, 0.015f);
        }

        static void Barrel(Transform p, Vector3 at, int bloom, int seed)
        {
            var wood = Wood(0x3c2410, 0x6e4722);
            var iron = Flat(0x1a1a1c, 0.5f, 0.7f);
            Turned(p, wood, at, new(0.001f, 0f), new(0.21f, 0f), new(0.25f, 0.22f), new(0.22f, 0.46f), new(0.001f, 0.45f));
            foreach (float y in new[] { 0.09f, 0.37f }) Turned(p, iron, at + Vector3.up * y, new(0.245f, 0f), new(0.247f, 0.035f));
            var rng = new System.Random(seed);
            for (int i = 0; i < 70; i++)
            {
                float a = (float)rng.NextDouble() * Mathf.PI * 2f, r = Mathf.Sqrt((float)rng.NextDouble()) * 0.25f;
                var q = at + new Vector3(Mathf.Cos(a) * r, 0.5f + (0.27f - r) * 0.6f + (float)rng.NextDouble() * 0.05f, Mathf.Sin(a) * r);
                Ball(p, i % 3 == 0 || r > 0.2f ? Flat(0x3c5a1e, 0.2f) : Flat(bloom, 0.25f), r > 0.2f ? q + Vector3.down * 0.12f : q, 0.045f);
            }
        }

        static void Tree(Transform p, Vector3 at)
        {
            var bark = Wood(0x1e140c, 0x3a281a);
            Turned(p, bark, at, new(0.17f, 0f), new(0.13f, 0.5f), new(0.11f, 2.3f), new(0.05f, 3.4f));
            Bar(p, bark, at + new Vector3(0f, 2.2f, 0f), at + new Vector3(0.8f, 3.1f, 0.1f), 0.08f);
            Bar(p, bark, at + new Vector3(0f, 1.9f, 0f), at + new Vector3(-0.7f, 2.9f, -0.1f), 0.07f);
            var rng = new System.Random(11);
            int[] leaves = { 0xc98a14, 0xd9a51c, 0xa8660e };
            for (int i = 0; i < 520; i++)
            {
                var q = at + new Vector3(((float)rng.NextDouble() - 0.45f) * 1.9f, 3.0f + ((float)rng.NextDouble() - 0.4f) * 1.5f, ((float)rng.NextDouble() - 0.5f) * 0.9f);
                var leaf = Box(p, Flat(leaves[i % 3], 0.2f), q.x, q.y, q.z, 0.09f, 0.008f, 0.07f, 0.002f);
                leaf.transform.localRotation = Quaternion.Euler(rng.Next(-70, 70), rng.Next(360), rng.Next(-60, 60));
            }
            for (int i = 0; i < 260; i++)
            {
                var leaf = Box(p, Flat(leaves[i % 3], 0.6f), at.x + ((float)rng.NextDouble() - 0.3f) * 4f, 0.008f, at.z + ((float)rng.NextDouble() - 0.5f) * 1.4f, 0.08f, 0.004f, 0.06f, 0.001f);
                leaf.transform.localRotation = Quaternion.Euler(0f, rng.Next(360), 0f);
            }
        }

        static Material Floor(SaveData s) => s.decor.Contains("floorWood") ? Planks : s.decor.Contains("floorChecker") ? Checks : Keep("bare", () => Look.Plain(0x6e655a, 0.35f));
        static Material Walls(SaveData s) => s.decor.Contains("wallBrick") ? Brick : s.decor.Contains("wallCream") ? Plaster : Keep("drab", () => Look.Plain(0xa89a80, 0.1f));

        // ---- the dining room ----

        public static Transform Dining(Transform parent, SaveData s)
        {
            var t = Root(parent, "dining room");
            const float left = -2.3f, right = 2.3f, back = 5.2f, top = 2.9f;
            bool booths = s.decor.Contains("booths"), tables = s.decor.Contains("tables"), copper = s.decor.Contains("lampCopper");
            var wain = Wood(0x3a1e0c, 0x63361a);
            var walls = Walls(s);

            Box(t, Floor(s), 0f, -0.05f, 2.5f, 4.8f, 0.1f, 7f, 0.002f);
            Box(t, Tin, 0f, top + 0.05f, 2.5f, 4.8f, 0.1f, 7f, 0.002f);
            // right wall, with wooden panelling and a rail
            Box(t, walls, right + 0.1f, top / 2, 2.6f, 0.2f, top, 6.6f, 0.002f);
            Box(t, wain, right - 0.02f, 0.55f, 2.6f, 0.05f, 1.1f, 6.6f);
            Box(t, wain, right - 0.05f, 1.13f, 2.6f, 0.06f, 0.07f, 6.6f);
            // left wall: the front window beside the first table, then solid
            Box(t, walls, left - 0.1f, top / 2, 3.95f, 0.2f, top, 2.9f, 0.002f);
            Box(t, wain, left + 0.02f, 0.55f, 3.95f, 0.05f, 1.1f, 2.9f);
            Box(t, walls, left - 0.1f, top - 0.2f, 1.2f, 0.2f, 0.4f, 2.6f, 0.002f);
            Box(t, wain, left - 0.1f, 0.45f, 1.2f, 0.2f, 0.9f, 2.6f);
            Box(t, wain, left + 0.04f, 0.93f, 1.2f, 0.14f, 0.07f, 2.6f);
            foreach (float z in new[] { -0.1f, 1.2f, 2.5f }) Box(t, wain, left, 1.75f, z, 0.1f, 1.65f, 0.09f);
            // the wet street at dusk behind the glass
            Box(t, Glow(0x27395c, 0.9f), left - 0.9f, 2.1f, 1.2f, 0.02f, 1.6f, 3.6f);
            Box(t, Glow(0x12100f, 1f), left - 0.85f, 1.0f, 1.2f, 0.02f, 0.7f, 3.6f);
            var rng = new System.Random(5);
            for (int i = 0; i < 34; i++)
                Box(t, Glow(0xffc870, 1.7f), left - 0.83f, 1.2f + (float)rng.NextDouble() * 0.7f, (float)rng.NextDouble() * 2.8f - 0.2f, 0.01f, 0.09f, 0.06f, 0.002f);
            var cloth = Group(t, new Vector3(left - 0.35f, 2.42f, 1.2f), 90f);
            for (int i = 0; i < 18; i++) Box(cloth, i % 2 == 0 ? Flat(0x8e1512) : Flat(0xe6d5ae), -1.36f + i * 0.16f, 0f, 0f, 0.162f, 0.24f, 0.03f);
            if (s.decor.Contains("neon"))
            {
                var hung = Group(t, new Vector3(left + 0.12f, 1.95f, 1.85f), -55f);
                NeonSlice(hung, Vector3.zero, 0.5f);
                Lamp(t, new Vector3(left + 0.45f, 1.9f, 1.85f), 0.5f, 2f, 0xff5a28);
            }
            Photo(t, new Vector3(left + 0.02f, 1.75f, 3.25f), -90f, 0.85f, 0.66f, "nino_opening_day");
            Picture(t, new Vector3(left + 0.02f, 1.72f, 4.25f), -90f, 0.5f, 0.6f, 7);
            Picture(t, new Vector3(right - 0.02f, 1.75f, 3.3f), 90f, 0.45f, 0.65f, 4);
            Picture(t, new Vector3(right - 0.02f, 1.7f, 4.2f), 90f, 0.4f, 0.55f, 9);

            // the far wall: the counter in red tile, and the kitchen seen over it
            Box(t, walls, -1.85f, top / 2, back + 0.1f, 1.1f, top, 0.2f, 0.002f);
            Box(t, walls, 0.5f, top - 0.3f, back + 0.1f, 3.8f, 0.6f, 0.2f, 0.002f);
            Box(t, Tile, 0.45f, 0.5f, back - 0.45f, 3.4f, 1.0f, 0.34f, 0.01f);
            Box(t, Flat(0x14100e, 0.5f), 0.45f, 0.05f, back - 0.63f, 3.42f, 0.1f, 0.03f);
            Box(t, Wood(0xb07c3c, 0xd9a55a), 0.45f, 1.04f, back - 0.48f, 3.52f, 0.08f, 0.48f, 0.02f);
            var steel = Flat(0x9a9da4, 0.7f, 0.85f);
            Box(t, Flat(0x2a2420, 0.2f), 0.45f, 1.5f, back + 0.95f, 3.6f, 2.9f, 0.1f);
            Box(t, Tile, 1.65f, 1.55f, back + 0.88f, 1.2f, 1.1f, 0.03f);
            Box(t, steel, -0.2f, 1.45f, back + 0.55f, 1.5f, 0.95f, 0.55f, 0.02f);
            foreach (float y in new[] { 1.26f, 1.66f })
            {
                Box(t, Glow(0xff8a24, 1.6f), -0.32f, y, back + 0.262f, 0.7f, 0.12f, 0.01f);
                Box(t, Flat(0x222226, 0.6f, 0.7f), -0.32f, y + 0.11f, back + 0.25f, 0.74f, 0.03f, 0.04f);
                foreach (float k in new[] { -0.08f, 0.07f }) Ball(t, Flat(0x151517, 0.7f), new Vector3(0.4f, y + k, back + 0.26f), 0.035f);
            }
            if (s.decor.Contains("hood")) Box(t, Flat(0xa8622c, 0.75f, 0.85f), -0.2f, 2.22f, back + 0.45f, 1.7f, 0.22f, 0.7f, 0.05f);
            Box(t, steel, 0.5f, 2.02f, back + 0.6f, 3.2f, 0.04f, 0.4f);
            bool printed = s.decor.Contains("boxes");
            float[] stackAt = { -0.9f, -0.45f, 1.1f, 1.55f, 2.0f };
            int[] stackOf = { 6, 5, 4, 6, 5 };
            for (int i = 0; i < 5; i++) BoxStack(t, new Vector3(stackAt[i], 2.04f, back + 0.55f), s.decor.Contains("hood") && i < 2 ? stackOf[i] - 3 : stackOf[i], printed);
            Box(t, Wood(0xa87436, 0xcf9a52), 1.75f, 1.55f, back + 0.84f, 0.26f, 0.34f, 0.025f, 0.04f);       // the peel on its hook
            Box(t, Wood(0xa87436, 0xcf9a52), 1.75f, 1.84f, back + 0.84f, 0.05f, 0.24f, 0.022f, 0.01f);
            Box(t, Flat(0xcdbb92, 0.4f), 1.75f, 1.17f, back - 0.48f, 0.36f, 0.18f, 0.3f, 0.03f);             // till
            Box(t, Flat(0x2c3a2c, 0.8f), 1.75f, 1.29f, back - 0.44f, 0.2f, 0.07f, 0.04f);
            Box(t, Glow(0xfff2d8, 2f), 0.5f, 2.28f, back + 0.3f, 1.1f, 0.05f, 0.08f);

            // seats down the left side: booths once bought, otherwise plain tables and chairs
            for (int i = 0; i < 3; i++)
            {
                float z = 1.25f + i * 1.3f;
                Table(t, new Vector3(-1.45f, 0f, z), 1.0f, 0.62f);
                if (booths)
                {
                    Booth(t, new Vector3(-1.55f, 0f, z + 0.66f), 180f, 1.3f);
                    if (i == 0) Booth(t, new Vector3(-1.55f, 0f, z - 0.66f), 0f, 1.3f);
                }
                else
                {
                    Chair(t, new Vector3(-1.45f, 0f, z + 0.52f), 180f);
                    Chair(t, new Vector3(-1.45f, 0f, z - 0.52f), 0f);
                }
            }
            if (tables)
                foreach (float z in new[] { 2.0f, 3.5f })
                {
                    Table(t, new Vector3(0.35f, 0f, z), 0.62f, 0.62f);
                    Chair(t, new Vector3(-0.17f, 0f, z), 90f);
                    Chair(t, new Vector3(0.87f, 0f, z), -90f);
                }
            if (s.decor.Contains("arcade"))
            {
                Arcade(t, new Vector3(1.93f, 0f, 3.0f), 68f, 0xff4a20, 21);
                Arcade(t, new Vector3(1.93f, 0f, 3.75f), 68f, 0xffc020, 42);
            }

            foreach (float z in new[] { 1.3f, 2.6f, 3.9f }) Hanging(t, new Vector3(-1.25f, 2.05f, z), top, copper);
            foreach (float z in new[] { 2.4f, 4.0f })
            {
                Ball(t, Glow(0xfff0d0, 1.6f), new Vector3(0.7f, top - 0.2f, z), 0.11f);
                Turned(t, Flat(0x24180e, 0.5f, 0.7f), new Vector3(0.7f, top - 0.12f, z), new(0.08f, 0f), new(0.03f, 0.07f), new(0.001f, 0.12f));
            }
            Lamp(t, new Vector3(-1.1f, 1.9f, 1.5f), 1.6f, 3.6f);
            Lamp(t, new Vector3(-1.1f, 1.9f, 3.8f), 1.4f, 3.6f);
            Lamp(t, new Vector3(0.9f, 2.4f, 2.4f), 1.5f, 4.5f);
            Lamp(t, new Vector3(0.3f, 2.2f, back - 0.9f), 1.3f, 3.5f, 0xffd8a0);
            return t;
        }

        // ---- Nino's, where the first job is ----

        static Material Panelling => Keep("panel", () => Look.Painted(512, (u, v) =>
        {
            float board = u * 8f;
            var c = Color.Lerp(Look.Hex(0x5a2f10), Look.Hex(0x93561f), Look.Hash((int)board, 3) * 0.4f + Look.Fbm(u * 60f, v * 3f) * 0.6f);
            return Mathf.Repeat(board, 1f) < 0.07f ? c * 0.45f : c;
        }, (u, v) => Mathf.Clamp01(Mathf.Repeat(u * 8f, 1f) / 0.1f), 1.5f, 0.35f, 0f, Vector2.one));

        static Material Squares(string key, int face, int grout, int across, float smooth) => Keep(key, () => Look.Painted(256, (u, v) =>
            Mathf.Repeat(u * across, 1f) < 0.05f || Mathf.Repeat(v * across, 1f) < 0.05f ? Look.Hex(grout)
                : Look.Hex(face) * (0.88f + Look.Fbm(u * 20f, v * 20f) * 0.24f),
            (u, v) => Mathf.Clamp01(Mathf.Min(Mathf.Repeat(u * across, 1f), Mathf.Repeat(v * across, 1f)) / 0.12f), 1.2f, smooth, 0f, Vector2.one * 1.6f));

        static Material Lino => Squares("lino", 0xa08660, 0x75603f, 4, 0.55f);
        static Material CounterTile => Squares("saltile", 0x7c1612, 0xb09a86, 4, 0.6f);
        static Material CeilingTile => Squares("ceil", 0xb9a883, 0x6e6250, 2, 0.1f);

        static void Checker(Transform p, float left, float right, float y, float z)
        {
            var red = Flat(0x97160f, 0.4f);
            var cream = Flat(0xead9ae, 0.4f);
            int n = Mathf.RoundToInt((right - left) / 0.07f);
            float each = (right - left) / n;
            for (int i = 0; i < n; i++)
                for (int k = 0; k < 2; k++)
                    Box(p, (i + k) % 2 == 0 ? red : cream, left + (i + 0.5f) * each, y + (k - 0.5f) * 0.06f, z, each, 0.06f, 0.012f, 0.001f);
        }

        /// <summary>A moulded red chair on chrome legs, facing +z before it is turned.</summary>
        static void Plastic(Transform p, Vector3 at, float yaw)
        {
            var g = Group(p, at, yaw);
            var red = Flat(0x9c1a10, 0.7f);
            var chrome = Flat(0xc8cbd0, 0.85f, 0.95f);
            Box(g, red, 0f, 0.45f, 0f, 0.42f, 0.05f, 0.4f, 0.025f);
            Box(g, red, 0f, 0.71f, -0.21f, 0.4f, 0.34f, 0.045f, 0.02f).transform.localRotation = Quaternion.Euler(-10f, 0f, 0f);
            Box(g, red, 0f, 0.51f, -0.19f, 0.22f, 0.12f, 0.035f, 0.015f);
            foreach (int x in new[] { -1, 1 })
                foreach (int z in new[] { -1, 1 })
                    Bar(g, chrome, new Vector3(x * 0.15f, 0.43f, z * 0.14f), new Vector3(x * 0.2f, 0f, z * 0.2f), 0.022f);
        }

        static void Laminate(Transform p, Vector3 at)
        {
            var g = Group(p, at);
            var chrome = Flat(0xc8cbd0, 0.85f, 0.95f);
            Box(g, chrome, 0f, 0.74f, 0f, 0.82f, 0.045f, 0.66f, 0.02f);
            Box(g, Flat(0xd6c9ae, 0.6f), 0f, 0.766f, 0f, 0.79f, 0.012f, 0.63f, 0.005f);
            Box(g, Flat(0x151517, 0.5f, 0.6f), 0f, 0.37f, 0f, 0.07f, 0.72f, 0.07f);
            Box(g, Flat(0x151517, 0.5f, 0.6f), 0f, 0.02f, 0f, 0.42f, 0.03f, 0.42f);
            Box(g, chrome, 0.05f, 0.85f, 0.08f, 0.13f, 0.16f, 0.08f, 0.025f);
            foreach (var (dx, fill) in new[] { (-0.1f, 0x8e1a0e), (-0.03f, 0xe8e4da) })
            {
                Turned(g, Flat(fill, 0.85f), new Vector3(dx, 0.772f, 0.06f), new(0.001f, 0f), new(0.03f, 0.005f), new(0.028f, 0.08f), new(0.001f, 0.085f));
                Turned(g, chrome, new Vector3(dx, 0.852f, 0.06f), new(0.029f, 0f), new(0.021f, 0.024f), new(0.001f, 0.029f));
            }
        }

        static void Fluorescent(Transform p, Vector3 at, float wide)
        {
            Box(p, Flat(0xcfc6ae, 0.3f), at.x, at.y + 0.025f, at.z, wide + 0.08f, 0.03f, 0.2f);
            Box(p, Glow(0xfff0c8, 1.9f), at.x, at.y, at.z, wide, 0.035f, 0.14f, 0.015f);
        }

        /// <summary>One table-height room: the counter in red tile, one deck oven behind it, flat boxes.</summary>
        static void SalsCounter(Transform p, float x, float z, float wide)
        {
            var steel = Flat(0x9a9da4, 0.7f, 0.85f);
            Box(p, CounterTile, x, 0.52f, z, wide, 1.02f, 0.45f, 0.03f);
            Box(p, Flat(0x1e1412, 0.3f), x, 0.04f, z - 0.02f, wide + 0.02f, 0.08f, 0.47f);
            Box(p, Flat(0xbdb2a0, 0.7f), x, 1.06f, z - 0.02f, wide + 0.08f, 0.06f, 0.55f, 0.02f);
            // the oven and its hood, on the wall behind
            Box(p, CounterTile, x + 0.1f, 1.62f, z + 0.98f, wide, 1.1f, 0.04f);
            Box(p, steel, x + 0.25f, 0.55f, z + 0.72f, 1.15f, 1.0f, 0.45f, 0.02f);
            Box(p, steel, x + 0.25f, 1.3f, z + 0.72f, 1.15f, 0.48f, 0.45f, 0.025f);
            Box(p, Glow(0xff8a24, 1.6f), x + 0.15f, 1.33f, z + 0.485f, 0.72f, 0.13f, 0.01f);
            Box(p, Flat(0x151517, 0.6f, 0.7f), x + 0.15f, 1.2f, z + 0.48f, 0.5f, 0.025f, 0.03f);
            foreach (float y in new[] { 1.24f, 1.38f }) Ball(p, Flat(0x151517, 0.7f), new Vector3(x + 0.69f, y, z + 0.49f), 0.035f);
            Box(p, steel, x + 0.25f, 2.04f, z + 0.68f, 1.3f, 0.32f, 0.58f, 0.04f);
            // the peel on its hook and the tickets
            Box(p, Wood(0x8a5a26, 0xbd8842), x - wide * 0.34f, 1.42f, z + 0.93f, 0.27f, 0.36f, 0.025f, 0.05f);
            Box(p, Wood(0x8a5a26, 0xbd8842), x - wide * 0.34f, 1.72f, z + 0.93f, 0.05f, 0.26f, 0.022f, 0.01f);
            for (int i = 0; i < 3; i++)
            {
                Box(p, Flat(0xf0e6cc, 0.1f), x - wide * 0.19f + i * 0.13f, 1.52f, z + 0.95f, 0.09f, 0.15f, 0.006f, 0.001f);
                Box(p, steel, x - wide * 0.19f + i * 0.13f, 1.61f, z + 0.945f, 0.05f, 0.025f, 0.012f, 0.003f);
            }
            BoxStack(p, new Vector3(x - wide * 0.34f, 1.09f, z), 5, false);
            BoxStack(p, new Vector3(x + wide * 0.43f, 1.3f, z + 0.75f), 10, false);
            Box(p, Flat(0xcdbb92, 0.4f), x + wide * 0.33f, 1.18f, z, 0.34f, 0.18f, 0.3f, 0.03f);
            Box(p, Flat(0x2c3a2c, 0.8f), x + wide * 0.33f, 1.3f, z + 0.04f, 0.18f, 0.07f, 0.04f);
            Turned(p, steel, new Vector3(x + wide * 0.2f, 1.09f, z), new(0.05f, 0f), new(0.05f, 0.17f), new(0.02f, 0.2f), new(0.001f, 0.21f));
        }

        public static Transform SalsInside(Transform parent)
        {
            var t = Root(parent, "sals inside");
            const float top = 2.75f;
            var walls = Panelling;
            Box(t, Lino, 0f, -0.05f, 2.4f, 4.8f, 0.1f, 6.8f, 0.002f);
            Box(t, CeilingTile, 0f, top + 0.05f, 2.4f, 4.8f, 0.1f, 6.8f, 0.002f);
            Box(t, walls, -2.4f, top / 2, 2.4f, 0.2f, top, 6.8f, 0.002f);
            Box(t, walls, 2.4f, top / 2, 2.4f, 0.2f, top, 6.8f, 0.002f);
            Box(t, walls, -1.95f, top / 2, 5.45f, 0.9f, top, 0.1f, 0.002f);
            Box(t, walls, 0.45f, top - 0.2f, 5.45f, 3.9f, 0.4f, 0.1f, 0.002f);
            Box(t, Flat(0x2a2420, 0.2f), 0.2f, top / 2, 5.62f, 4.4f, top, 0.08f);
            // the passage to the back
            Box(t, walls, 1.65f, top / 2, 4.95f, 0.1f, top, 1.0f, 0.002f);
            BoxStack(t, new Vector3(2.05f, 1.5f, 5.3f), 7, false);
            Box(t, Flat(0x9a9da4, 0.7f, 0.85f), 2.05f, 0.82f, 5.25f, 0.5f, 0.05f, 0.4f);
            Box(t, Flat(0xd8ccac, 0.5f), 1.57f, 1.45f, 4.43f, 0.09f, 0.24f, 0.07f, 0.02f);        // the wall phone
            SalsCounter(t, -0.05f, 4.2f, 2.9f);
            Photo(t, new Vector3(-2.28f, 1.75f, 2.6f), -90f, 0.85f, 0.65f, "nino_opening_day");
            Photo(t, new Vector3(-2.28f, 1.65f, 3.5f), -90f, 0.4f, 0.45f, "nino_press_1982");
            Photo(t, new Vector3(-2.28f, 1.6f, 4.3f), -90f, 0.3f, 0.3f, "nino_friday_night");
            Photo(t, new Vector3(2.28f, 1.7f, 2.9f), 90f, 0.4f, 0.55f, "nino_readers_choice_1994");
            foreach (var (x, z) in new[] { (-0.95f, 1.45f), (-1.2f, 3.0f) })
            {
                Laminate(t, new Vector3(x, 0f, z));
                Plastic(t, new Vector3(x - 0.63f, 0f, z), 90f);
                Plastic(t, new Vector3(x + 0.62f, 0f, z + 0.05f), -90f);
                Plastic(t, new Vector3(x + 0.05f, 0f, z - 0.48f), 0f);
                Plastic(t, new Vector3(x - 0.05f, 0f, z + 0.52f), 180f);
            }
            Box(t, Flat(0x3a6ea8, 0.1f), -0.72f, 0.79f, 1.3f, 0.24f, 0.035f, 0.17f, 0.015f);       // the rag for table four
            foreach (float x in new[] { -0.55f, 1.15f })
                foreach (float z in new[] { 2.2f, 3.7f }) Fluorescent(t, new Vector3(x, top - 0.04f, z), 0.85f);
            // late sun through the front window
            Lamp(t, new Vector3(-1.5f, 2.0f, 0.6f), 1.5f, 3.6f, 0xffc070);
            Lamp(t, new Vector3(-0.4f, 2.35f, 2.6f), 1.3f, 4f, 0xffe2b0);
            Lamp(t, new Vector3(1.0f, 2.35f, 3.4f), 1.2f, 4f, 0xffe2b0);
            Lamp(t, new Vector3(0.2f, 1.9f, 4.65f), 0.8f, 2.4f, 0xffb060);
            return t;
        }

        public static Transform SalsFront(Transform parent)
        {
            var t = Root(parent, "sals front");
            var brick = Brick;
            var black = Flat(0x121214, 0.6f, 0.6f);
            var stone = Flat(0x9a8e7c, 0.15f);
            var chrome = Flat(0xb8bcc2, 0.75f, 0.9f);
            var paint = Flat(0x6a1210, 0.45f);
            const float left = -2.95f, split = 1.3f;

            Box(t, Glow(0x8aa6c8, 0.7f), 0f, 4f, 7f, 30f, 14f, 0.1f);
            Box(t, Keep("drywalk", () => Look.Painted(512, (u, v) =>
            {
                var c = Color.Lerp(Look.Hex(0x8a8074), Look.Hex(0xa89c8c), Look.Fbm(u * 24f, v * 24f));
                return Mathf.Repeat(u * 3f, 1f) < 0.012f || Mathf.Repeat(v * 3f, 1f) < 0.012f ? c * 0.6f : c;
            }, (u, v) => 0f, 0f, 0.1f, 0f, Vector2.one * 0.5f)), 0f, -0.06f, -0.9f, 16f, 0.12f, 3.2f, 0.002f);
            Box(t, stone, 0f, -0.09f, -2.55f, 16f, 0.1f, 0.16f, 0.02f);
            Box(t, Flat(0x25232a, 0.3f), 0f, -0.19f, -5f, 18f, 0.1f, 5f, 0.002f);

            Box(t, brick, 0f, 3.95f, 0.2f, 9f, 1.8f, 0.3f, 0.005f);
            Box(t, brick, -3.85f, 1.5f, 0.2f, 1.6f, 3.1f, 0.3f, 0.005f);
            Box(t, brick, 3.75f, 1.5f, 0.2f, 1.7f, 3.1f, 0.3f, 0.005f);
            foreach (float x in new[] { -3.85f, 3.7f })                     // the neighbours' windows and door
            {
                Box(t, stone, x, 1.02f, 0.02f, 1.0f, 0.09f, 0.1f);
                Box(t, black, x, x < 0 ? 1.65f : 1.25f, 0.03f, 0.8f, x < 0 ? 1.15f : 1.9f, 0.05f);
                Box(t, x < 0 ? Glow(0x3a4452, 1f) : Wood(0x2a120a, 0x4a2414), x, x < 0 ? 1.65f : 1.25f, 0f, 0.68f, x < 0 ? 1.03f : 1.8f, 0.02f);
                Box(t, Flat(0xd8d0c0, 0.05f), x, x < 0 ? 1.45f : 1.72f, -0.012f, x < 0 ? 0.68f : 0.4f, x < 0 ? 0.6f : 0.55f, 0.004f, 0.001f);
            }
            for (int i = 0; i < 3; i++) Box(t, stone, 3.7f, 0.06f + i * 0.11f, -0.36f + i * 0.14f, 1.0f, 0.12f, 0.16f);

            // the painted board with its chequers, two lamps over it
            Box(t, chrome, -0.1f, 2.86f, 0f, 5.95f, 0.66f, 0.1f, 0.015f);
            Box(t, Flat(0xf0e2bc, 0.4f), -0.1f, 2.86f, -0.045f, 5.85f, 0.56f, 0.04f);
            Words(t, "NINO'S PIZZA", new Vector3(-0.1f, 2.86f, -0.072f), 0.42f, 4.2f, Look.Hex(0xa01a12));
            Checker(t, -2.9f, -2.42f, 2.86f, -0.07f);
            Checker(t, 2.22f, 2.7f, 2.86f, -0.07f);
            foreach (float x in new[] { -1.2f, 1.6f })
            {
                Bar(t, black, new Vector3(x, 3.42f, 0.05f), new Vector3(x, 3.36f, -0.25f), 0.03f);
                Turned(t, Flat(0x5a4632, 0.5f, 0.7f), new Vector3(x, 3.2f, -0.27f), new(0.17f, 0f), new(0.12f, 0.1f), new(0.04f, 0.16f), new(0.001f, 0.17f));
                Ball(t, Glow(0xffd890, 2f), new Vector3(x, 3.2f, -0.27f), 0.045f);
            }

            // the plain red awning
            var cloth = Flat(0x931613, 0.12f);
            Box(t, cloth, -0.1f, 2.33f, -0.24f, 6.0f, 0.03f, 0.62f, 0.008f).transform.localRotation = Quaternion.Euler(-36f, 0f, 0f);
            Box(t, cloth, -0.1f, 2.1f, -0.485f, 6.0f, 0.1f, 0.01f, 0.001f);
            for (int i = 0; i < 24; i++)
            {
                float x = -3.1f + (i + 0.5f) * 0.25f;
                var hem = new Vector2[8];
                for (int k = 0; k < 8; k++) { float a = Mathf.PI + Mathf.PI * (7 - k) / 7f; hem[k] = new Vector2(x + Mathf.Cos(a) * 0.126f, 2.055f + Mathf.Sin(a) * 0.035f); }
                Cut(t, cloth, -0.489f, hem);
            }

            // inside, seen through the glass
            Box(t, Panelling, -0.3f, 1.25f, 2.0f, 5.6f, 2.5f, 0.1f, 0.002f);
            Box(t, Panelling, -3.0f, 1.25f, 1.05f, 0.1f, 2.5f, 1.9f, 0.002f);
            Box(t, Lino, -0.3f, -0.01f, 1.05f, 5.6f, 0.03f, 1.9f, 0.002f);
            Box(t, CeilingTile, -0.3f, 2.42f, 1.05f, 5.6f, 0.05f, 1.9f, 0.002f);
            var counter = Group(t, new Vector3(0.2f, 0f, 1.35f));
            counter.localScale = new Vector3(0.82f, 0.92f, 0.55f);
            SalsCounter(counter, 0f, 0f, 2.7f);
            Photo(t, new Vector3(-2.3f, 1.65f, 1.93f), 0f, 0.56f, 0.44f, "nino_opening_day");
            foreach (float x in new[] { -1.55f, 0.45f })
            {
                Laminate(t, new Vector3(x, 0f, 0.6f));
                Plastic(t, new Vector3(x - 0.58f, 0f, 0.6f), 90f);
                Plastic(t, new Vector3(x + 0.58f, 0f, 0.6f), -90f);
            }
            foreach (float x in new[] { -1.6f, 0.4f }) Fluorescent(t, new Vector3(x, 2.3f, 0.7f), 0.8f);

            // the window, its chequered band and the slice stuck to the glass
            foreach (float x in new[] { left, -0.82f, split }) Box(t, chrome, x, 1.45f, 0f, 0.05f, 1.45f, 0.08f);
            foreach (float y in new[] { 0.73f, 2.17f }) Box(t, chrome, (left + split) / 2, y, 0f, split - left, 0.055f, 0.09f);
            Checker(t, left + 0.03f, split - 0.03f, 0.84f, -0.02f);
            Slice(t, -0.06f, new Vector2(-2.45f, 1.22f), 0.55f);
            Box(t, paint, (left + split) / 2, 0.36f, 0.04f, split - left + 0.06f, 0.72f, 0.12f);
            for (float x = left + 0.08f; x < split; x += 0.1f) Box(t, paint, x, 0.36f, -0.028f, 0.028f, 0.7f, 0.02f, 0.008f);
            foreach (float x in new[] { -3.02f, 2.62f }) Box(t, paint, x, 1.1f, 0.02f, 0.14f, 2.2f, 0.14f);

            // the door and its OPEN sign
            foreach (float x in new[] { 1.42f, 2.48f }) Box(t, chrome, x, 1.06f, -0.01f, 0.09f, 2.12f, 0.08f);
            foreach (float y in new[] { 0.1f, 2.14f }) Box(t, chrome, 1.95f, y, -0.01f, 1.15f, y < 1f ? 0.18f : 0.07f, 0.08f);
            Box(t, chrome, 1.95f, 1.0f, -0.05f, 1.0f, 0.035f, 0.03f);
            Box(t, chrome, 1.53f, 1.0f, -0.08f, 0.05f, 0.34f, 0.035f, 0.012f);
            Checker(t, 1.47f, 2.43f, 0.84f, -0.02f);
            Box(t, black, 1.95f, 1.72f, -0.03f, 0.55f, 0.25f, 0.03f);
            Words(t, "OPEN", new Vector3(1.95f, 1.72f, -0.05f), 0.16f, 0.5f, new Color(1f, 0.25f, 0.18f));

            // the bus stop, the basil pot and a child's bicycle
            Bar(t, chrome, new Vector3(-3.35f, 0f, -1.1f), new Vector3(-3.35f, 2.7f, -1.1f), 0.06f);
            Box(t, Flat(0x1f4a8a, 0.5f), -3.18f, 2.5f, -1.12f, 0.32f, 0.44f, 0.03f);
            Box(t, Flat(0xe8e8e8, 0.4f), -3.18f, 2.52f, -1.14f, 0.2f, 0.2f, 0.01f, 0.02f);
            Turned(t, Flat(0xa4522a, 0.15f), new Vector3(1.05f, 0f, -0.35f), new(0.001f, 0f), new(0.12f, 0f), new(0.17f, 0.28f), new(0.19f, 0.3f), new(0.19f, 0.34f), new(0.001f, 0.33f));
            var rng = new System.Random(4);
            for (int i = 0; i < 90; i++)
            {
                float a = (float)rng.NextDouble() * Mathf.PI * 2f, r = Mathf.Sqrt((float)rng.NextDouble()) * 0.2f;
                var leaf = Box(t, Flat(i % 3 == 0 ? 0x4f8a24 : 0x35651a, 0.45f), 1.05f + Mathf.Cos(a) * r, 0.36f + (float)rng.NextDouble() * 0.22f + (0.2f - r) * 0.5f, -0.35f + Mathf.Sin(a) * r, 0.09f, 0.012f, 0.06f, 0.004f);
                leaf.transform.localRotation = Quaternion.Euler(rng.Next(-50, 50), rng.Next(360), rng.Next(-50, 50));
            }
            var bike = Group(t, new Vector3(-2.2f, 0f, -0.7f));
            bike.localScale = Vector3.one * 0.82f;
            Bicycle(bike, Vector3.zero);

            // leaves hanging into the corner
            for (int i = 0; i < 300; i++)
            {
                var q = new Vector3(-4.4f + (float)rng.NextDouble() * 2.0f, 3.25f + (float)rng.NextDouble() * 0.9f, -0.9f + (float)rng.NextDouble() * 0.5f);
                var leaf = Box(t, Flat(i % 3 == 0 ? 0x9ab02c : 0x5c7a1e, 0.25f), q.x, q.y, q.z, 0.11f, 0.008f, 0.08f, 0.002f);
                leaf.transform.localRotation = Quaternion.Euler(rng.Next(-70, 70), rng.Next(360), rng.Next(-60, 60));
            }

            Lamp(t, new Vector3(-1.6f, 2.0f, 0.5f), 1.2f, 2.6f, 0xffd890);
            Lamp(t, new Vector3(0.5f, 2.0f, 0.5f), 1.2f, 2.6f, 0xffd890);
            Lamp(t, new Vector3(-1.5f, 3.0f, -2.2f), 1.6f, 5f, 0xffc478);
            Lamp(t, new Vector3(2.2f, 2.6f, -2.0f), 1.3f, 5f, 0xffc478);
            return t;
        }

        // ---- the street front ----

        public static Transform Storefront(Transform parent, SaveData s, string shopName)
        {
            var t = Root(parent, "storefront");
            const float wall = 0f;
            var brick = Brick;
            var wood = Wood(0x5a300f, 0x8e5422);
            var black = Flat(0x121214, 0.6f, 0.6f);
            var stone = Flat(0x8c8276, 0.15f);

            // evening sky, pavement, kerb and road
            Box(t, Glow(0x34476e, 0.8f), 0f, 4f, 7f, 30f, 14f, 0.1f);
            Box(t, Wet, 0f, -0.06f, -0.9f, 16f, 0.12f, 3.2f, 0.002f);
            Box(t, stone, 0f, -0.09f, -2.55f, 16f, 0.1f, 0.14f, 0.02f);
            Box(t, Flat(0x17161a, 0.82f), 0f, -0.19f, -5f, 18f, 0.1f, 5f, 0.002f);
            for (int i = 0; i < 6; i++) Box(t, Flat(0xb8b0a0, 0.5f), 0.9f + i * 0.34f, -0.137f, -3.35f, 0.17f, 0.006f, 1.3f, 0.001f);

            // the building: brick above and at both ends, three upstairs windows
            Box(t, brick, -0.4f, 3.95f, wall + 0.2f, 6.6f, 1.9f, 0.3f, 0.005f);
            Box(t, brick, -3.55f, 1.5f, wall + 0.2f, 0.3f, 3.0f, 0.3f, 0.005f);
            Box(t, brick, 2.72f, 1.5f, wall + 0.2f, 0.36f, 3.0f, 0.3f, 0.005f);
            var rng = new System.Random(8);
            foreach (float x in new[] { -2.2f, -0.35f, 1.6f })
            {
                Box(t, stone, x, 3.57f, wall + 0.03f, 0.86f, 0.08f, 0.1f);
                Box(t, black, x, 4.1f, wall + 0.04f, 0.74f, 0.98f, 0.04f);
                Box(t, x > 1f ? Glow(0xffb050, 1.1f) : Glow(0x1a2436, 1f), x, 4.1f, wall + 0.015f, 0.64f, 0.88f, 0.02f);
                Box(t, black, x, 4.1f, wall - 0.002f, 0.66f, 0.045f, 0.02f);
                if (x < 1f) for (int i = 0; i < 6; i++) Box(t, Flat(0x6a665e, 0.1f), x, 4.14f + i * 0.065f, wall + 0.002f, 0.64f, 0.02f, 0.005f, 0.001f);
            }
            // the side street wall, turned toward us, with the painted slice
            var side = Group(t, new Vector3(2.9f, 0f, wall + 0.05f), 38f);
            Box(side, brick, 1.5f, 2.45f, 0.1f, 3.0f, 4.9f, 0.2f, 0.005f);
            Box(side, Flat(0xb9a98a, 0.05f), 1.45f, 1.75f, -0.006f, 1.7f, 2.2f, 0.004f, 0.02f);
            Slice(side, -0.015f, new Vector2(1.45f, 1.75f), 1.55f);
            Box(side, black, 0.12f, 2.4f, -0.04f, 0.06f, 4.6f, 0.06f, 0.02f);

            // the sign board, gilt edged, under three goosenecks
            Box(t, Flat(0x6e0e0e, 0.55f), -0.4f, 2.78f, wall - 0.01f, 6.1f, 0.58f, 0.14f, 0.02f);
            var gilt = Flat(0xd9a94a, 0.65f, 0.8f);
            foreach (float y in new[] { 2.55f, 3.01f }) Box(t, gilt, -0.4f, y, wall - 0.082f, 5.9f, 0.018f, 0.008f, 0.003f);
            foreach (float x in new[] { -3.34f, 2.54f }) Box(t, gilt, x, 2.78f, wall - 0.082f, 0.018f, 0.46f, 0.008f, 0.003f);
            Words(t, shopName.ToUpperInvariant(), new Vector3(-0.4f, 2.78f, wall - 0.095f), 0.36f, 5.5f, Look.Hex(0xf6dfaa));
            foreach (float x in new[] { -2.4f, -0.4f, 1.6f })
            {
                Bar(t, black, new Vector3(x + 0.16f, 3.16f, wall), new Vector3(x + 0.12f, 3.36f, wall - 0.2f), 0.03f);
                Bar(t, black, new Vector3(x + 0.12f, 3.36f, wall - 0.2f), new Vector3(x, 3.22f, wall - 0.4f), 0.03f);
                Turned(t, black, new Vector3(x, 3.1f, wall - 0.4f), new(0.15f, 0f), new(0.11f, 0.08f), new(0.03f, 0.13f), new(0.001f, 0.14f));
                Ball(t, Glow(0xffd890, 2.6f), new Vector3(x, 3.1f, wall - 0.4f), 0.05f);
            }

            // the dining room behind the glass
            const float left = -3.4f, split = 0.95f, room = 1.55f;
            Box(t, Walls(s), -0.45f, 1.3f, room, 6.3f, 2.6f, 0.1f, 0.002f);
            Box(t, wood, -0.45f, 0.55f, room - 0.07f, 6.3f, 1.1f, 0.04f);
            Box(t, Floor(s), -0.45f, -0.01f, 0.85f, 6.3f, 0.03f, 1.4f, 0.002f);
            Box(t, Tin, -0.45f, 2.55f, 0.85f, 6.3f, 0.05f, 1.4f, 0.002f);
            Photo(t, new Vector3(-2.95f, 1.75f, room - 0.07f), 0f, 0.56f, 0.44f, "nino_opening_day");
            Picture(t, new Vector3(-1.45f, 1.7f, room - 0.07f), 0f, 0.3f, 0.36f, 6);
            foreach (float x in new[] { -2.55f, -1.2f })
            {
                if (s.decor.Contains("booths")) Booth(t, new Vector3(x, 0.1f, 1.0f), 180f, 1.05f);
                else Chair(t, new Vector3(x, 0.1f, 1.0f), 180f);
                Table(t, new Vector3(x + 0.12f, 0.1f, 0.55f), 0.62f, 0.34f);
            }
            Box(t, Tile, 0.25f, 0.55f, 1.0f, 1.3f, 1.1f, 0.3f);
            Box(t, Wood(0xb07c3c, 0xd9a55a), 0.25f, 1.13f, 0.97f, 1.36f, 0.07f, 0.36f, 0.02f);
            Box(t, Flat(0x9a9da4, 0.7f, 0.85f), 0.1f, 1.4f, 1.35f, 0.7f, 0.46f, 0.2f, 0.02f);
            Box(t, Glow(0xff8a24, 1.6f), 0.05f, 1.42f, 1.24f, 0.4f, 0.08f, 0.01f);
            BoxStack(t, new Vector3(0.1f, 1.72f, 1.3f), 5, s.decor.Contains("boxes"));
            BoxStack(t, new Vector3(0.55f, 1.72f, 1.3f), 4, s.decor.Contains("boxes"));
            Box(t, Flat(0x9a9da4, 0.7f, 0.85f), 0.3f, 1.69f, 1.35f, 1.1f, 0.03f, 0.3f);
            foreach (float x in new[] { -1.55f, -0.55f }) Hanging(t, new Vector3(x, 1.78f, 0.7f), 2.55f, s.decor.Contains("lampCopper"));
            if (s.decor.Contains("neon"))
            {
                NeonSlice(t, new Vector3(-2.45f, 1.85f, wall + 0.14f), 0.5f);
                Bar(t, black, new Vector3(-2.62f, 2.45f, wall + 0.14f), new Vector3(-2.62f, 2.02f, wall + 0.14f), 0.008f);
                Bar(t, black, new Vector3(-2.28f, 2.45f, wall + 0.14f), new Vector3(-2.28f, 2.02f, wall + 0.14f), 0.008f);
            }

            // the big window: mullions, sill and panelled wood below
            foreach (float x in new[] { left, -1.95f, -0.5f, split }) Box(t, black, x, 1.6f, wall + 0.02f, 0.055f, 1.55f, 0.08f);
            foreach (float y in new[] { 0.84f, 2.36f }) Box(t, black, (left + split) / 2, y, wall + 0.02f, split - left, 0.055f, 0.08f);
            Box(t, wood, (left + split) / 2, 0.41f, wall + 0.04f, split - left + 0.06f, 0.82f, 0.14f);
            for (int i = 0; i < 3; i++) Box(t, Wood(0x44220a, 0x6e3e18), left + 0.72f + i * 1.45f, 0.42f, wall - 0.04f, 1.18f, 0.5f, 0.02f);
            Box(t, wood, (left + split) / 2, 2.43f, wall + 0.04f, split - left + 0.06f, 0.14f, 0.12f);

            // the door, with glass to see through and a brass pull
            Box(t, wood, 1.18f, 1.25f, wall + 0.04f, 0.42f, 2.5f, 0.14f);
            Box(t, wood, 2.46f, 1.25f, wall + 0.04f, 0.18f, 2.5f, 0.14f);
            var steelDoor = Flat(0xb8bcc2, 0.75f, 0.9f);
            foreach (float x in new[] { 1.43f, 2.33f }) Box(t, steelDoor, x, 1.05f, wall, 0.07f, 2.1f, 0.06f);
            foreach (float y in new[] { 0.14f, 2.1f }) Box(t, steelDoor, 1.88f, y, wall, 0.9f, y < 1f ? 0.24f : 0.07f, 0.06f);
            Box(t, black, 1.88f, 1.06f, wall - 0.04f, 0.86f, 0.035f, 0.03f);
            Box(t, gilt, 1.55f, 1.06f, wall - 0.07f, 0.035f, 0.3f, 0.035f, 0.012f);
            Box(t, Glow(0xffb45a, 0.55f), 1.88f, 2.32f, wall + 0.1f, 0.9f, 0.3f, 0.02f);
            Box(t, steelDoor, 1.88f, 2.15f, wall, 0.9f, 0.05f, 0.06f);
            Box(t, wood, 1.88f, 2.52f, wall + 0.04f, 1.1f, 0.08f, 0.12f);

            Awning(t, left - 0.1f, split + 0.05f, 2.5f, wall);
            Awning(t, 1.3f, 2.5f, 2.52f, wall);

            Barrel(t, new Vector3(1.08f, 0f, -0.42f), 0x9a1018, 1);
            Barrel(t, new Vector3(2.68f, 0f, -0.42f), 0xe0a812, 2);
            Bicycle(t, new Vector3(-2.75f, 0f, -0.75f));
            Tree(t, new Vector3(-3.85f, 0f, -0.55f));

            Lamp(t, new Vector3(-2.2f, 1.9f, 0.7f), 1.6f, 2.8f);
            Lamp(t, new Vector3(0f, 2.1f, 0.6f), 1.5f, 2.8f);
            Lamp(t, new Vector3(1.9f, 1.9f, 0.8f), 1.0f, 2.2f);
            Lamp(t, new Vector3(-2.1f, 2.95f, -0.75f), 1.1f, 2.4f, 0xffd090);
            Lamp(t, new Vector3(0.9f, 2.95f, -0.75f), 1.1f, 2.4f, 0xffd090);
            return t;
        }
    }
}

using UnityEngine;

namespace PizzaHustle
{
    /// <summary>
    /// The prep counter seen from the cook's side, after the user's reference photo: steel, floured wood board,
    /// rows of pans, copper heat lamps, boxes on the pass shelf, brick behind, a steel deck oven. The counter top is y = 0.
    /// </summary>
    public class Kitchen
    {
        public Transform root, saucePot, cheesePan, splash, ring;
        public readonly (Vector3 at, string name)[] labels = new (Vector3, string)[7];
        public readonly Transform[] toppingPans = new Transform[5];
        public readonly Transform[] balls = new Transform[3];
        public readonly Vector3[] trayFront = new Vector3[3];         // under each dough tray
        public readonly Vector2[] traySize = new Vector2[3];
        public const float BoardTop = 0.012f;

        Material _steel, _wood, _dark, _copper, _card;

        public Kitchen(Transform parent)
        {
            root = new GameObject("Kitchen").transform;
            root.SetParent(parent, false);
            _steel = Look.Scanned("steel", new Color(0.93f, 0.9f, 0.86f), 0.72f, new Vector2(1.4f, 1.4f));
            _wood = Wood(new Color(0.62f, 0.40f, 0.20f), 0.34f);
            _dark = Look.Plain(0x17171a, 0.45f, 0.4f);
            _copper = Look.Plain(0xc4562c, 0.78f, 0.9f);
            _card = Look.Painted(256, (u, v) => Color.Lerp(Look.Hex(0xd9bd8e), Look.Hex(0xe3caa0), Look.Fbm(u * 6f, v * 6f)), (u, v) => Look.Noise(u * 60f, v * 60f), 0.08f, 0.1f);

            Counter();
            Board();
            Pans();
            Shelf();
            Splash();
            Wall();
            Lamps();
            Props();
        }

        Material Wood(Color tone, float smooth) => Look.Painted(512, (u, v) =>
        {
            float warp = Look.Fbm(u * 3f, v * 3f) * 0.12f;
            float grain = Look.Noise(u * 3f, (v + warp) * 70f), fine = Look.Noise(u * 30f, (v + warp) * 260f), wear = Look.Fbm(u * 9f, v * 9f);
            var c = tone * (0.86f + grain * 0.22f + (fine - 0.5f) * 0.1f);
            return Color.Lerp(c, new Color(0.83f, 0.70f, 0.52f), Mathf.Clamp01(wear - 0.55f) * 0.9f);
        }, (u, v) => Look.Noise(u * 20f, v * 200f), 0.3f, smooth, 0f, new Vector2(1.8f, 1.8f));

        void Counter()
        {
            Shapes.Box(root, _steel, new Vector3(0f, -0.025f, 0.05f), new Vector3(2.4f, 0.05f, 0.86f), 0.008f);
            Shapes.Box(root, Look.Plain(0x2b2b2e, 0.55f, 0.7f), new Vector3(0f, -0.45f, 0.08f), new Vector3(2.4f, 0.8f, 0.76f));
            for (int i = -2; i <= 2; i++) Shapes.Box(root, _dark, new Vector3(i * 0.46f, -0.14f, -0.305f), new Vector3(0.2f, 0.02f, 0.02f));
            Shapes.Box(root, _steel, new Vector3(0f, 0.045f, 0.49f), new Vector3(2.4f, 0.14f, 0.02f));
        }

        void Board()
        {
            var block = Look.Painted(1024, (u, v) =>
            {
                float row = v * 20f; int r = (int)row;
                float col = u * 3f + Look.Hash(r, 7); int c = (int)col;
                float tone = Look.Hash(r * 5 + c, r), grain = Look.Noise(u * 4f + r * 9f, v * 190f), fine = Look.Noise(u * 90f, v * 500f);
                var wood = Color.Lerp(Look.Hex(0xa9622a), Look.Hex(0xd3924d), tone) * (0.86f + grain * 0.24f + (fine - 0.5f) * 0.14f);
                if (row - r < 0.05f || col - c < 0.004f) wood *= 0.8f;
                return Color.Lerp(wood, Look.Hex(0xe0b888), Mathf.Clamp01(Look.Fbm(u * 7f, v * 7f) - 0.55f) * 0.8f);
            }, (u, v) => (v * 20f) % 1f < 0.05f ? 0f : 0.5f + Look.Noise(u * 40f, v * 400f) * 0.25f, 0.6f, 0.34f);
            block.SetTextureScale("_BaseMap", new Vector2(1f / 0.74f, 1f / 0.47f));
            block.SetTextureOffset("_BaseMap", new Vector2(0.5f, 0.5f));
            Shapes.Box(root, block, new Vector3(0f, BoardTop * 0.5f, 0f), new Vector3(0.74f, BoardTop, 0.47f), 0.006f);
            // flour thrown about the board and counter
            var flour = Look.Plain(0xf3ead6, 0.05f);
            var dot = Shapes.Lathe(new[] { new Vector2(0.0001f, 0f), new Vector2(0.001f, 0.0002f), new Vector2(0.0001f, 0.0005f) }, 5);
            var rng = new System.Random(5);
            dusting = new GameObject("dusting").transform;
            dusting.SetParent(root, false);
            for (int i = 0; i < 1900; i++)
            {
                double a = rng.NextDouble() * Mathf.PI * 2, d = 0.185 + (rng.NextDouble() - rng.NextDouble()) * 0.05 + (i % 7 == 0 ? (rng.NextDouble() - 0.5) * 0.2 : 0);
                var p = new Vector3((float)(System.Math.Cos(a) * d * 1.45), 0f, (float)(System.Math.Sin(a) * d * 0.98));
                p.y = Mathf.Abs(p.x) < 0.365f && Mathf.Abs(p.z) < 0.23f ? BoardTop : 0f;
                var f = Shapes.Spawn("flour", dot, flour, dusting, p, false);
                f.transform.localScale = Vector3.one * (0.4f + (float)rng.NextDouble() * (float)rng.NextDouble() * 2.6f);
            }
        }

        void Pans()
        {
            // the row from the mockup, with sausage on the end
            string[] names = { "MUSHROOMS", "SAUCE", "MOZZARELLA", "PEPPERONI", "GREEN PEPPERS", "RED ONIONS", "SAUSAGE" };
            int[] kinds = { 4, 0, 1, 2, 6, 5, 3 };
            for (int i = 0; i < 7; i++)
            {
                var at = new Vector3(-0.378f + i * 0.168f, 0f, 0.335f);
                var pan = Pan(at, kinds[i] == 0 ? 0x9d1a10 : kinds[i] == 1 ? 0xf6e7b4 : 0x3a2a20, 0.35f, kinds[i]);
                if (kinds[i] == 0) saucePot = pan;
                else if (kinds[i] == 1) cheesePan = pan;
                else toppingPans[kinds[i] - 2] = pan;
                labels[i] = (at + new Vector3(0f, 0.05f, -0.082f), names[i]);
            }
        }

        /// <summary>A steel pan heaped with its food: 0 sauce, 1 shreds, 2 discs, 3 strips, 4 rings.</summary>
        Transform Pan(Vector3 at, int color, float smooth, int kind)
        {
            var pan = new GameObject("pan").transform;
            pan.SetParent(root, false);
            pan.localPosition = at;
            float w = 0.16f, d = 0.15f, h = 0.07f, lip = 0.008f;
            Shapes.Box(pan, _steel, new Vector3(0, 0.006f, 0), new Vector3(w, 0.012f, d));
            foreach (int s in new[] { -1, 1 })
            {
                Shapes.Box(pan, _steel, new Vector3(s * (w - lip) / 2, h / 2, 0), new Vector3(lip, h, d));
                Shapes.Box(pan, _steel, new Vector3(0, h / 2, s * (d - lip) / 2), new Vector3(w, h, lip));
            }
            if (kind == 0)
            {
                Shapes.Box(pan, Look.Painted(128, (u, v) => Color.Lerp(Look.Hex(0x7d0f08), Look.Hex(0xc2321a), Look.Fbm(u * 14f, v * 14f)),
                    (u, v) => Look.Fbm(u * 16f, v * 16f) + Mathf.Sin(new Vector2(u * 9f % 1f - 0.5f, v).magnitude * 40f) * 0.1f, 3f, 0.72f), new Vector3(0, h - 0.018f, 0), new Vector3(w - 0.014f, 0.012f, d - 0.014f));
                return pan;
            }
            if (kind == 1)
            {
                var cheese = Look.Plain(color, smooth);
                Shapes.Box(pan, cheese, new Vector3(0, h - 0.03f, 0), new Vector3(w - 0.014f, 0.02f, d - 0.014f));
                Scatter(pan, Shapes.RoundedBox(new Vector3(0.022f, 0.003f, 0.004f), 0.0012f), cheese, 520, color, w, d, h);
                return pan;
            }
            var topping = (Topping)(kind - 2);
            Shapes.Box(pan, Look.Plain(color, smooth), new Vector3(0, h - 0.034f, 0), new Vector3(w - 0.014f, 0.016f, d - 0.014f));
            Scatter(pan, Food.Mesh(topping), Food.Skin(topping), 100, kind, w, d, h);
            return pan;
        }

        static void Scatter(Transform pan, Mesh bit, Material food, int count, int seed, float w, float d, float h)
        {
            var rng = new System.Random(seed);
            float R(float a) => ((float)rng.NextDouble() * 2f - 1f) * a;
            for (int i = 0; i < count; i++)
            {
                var p = new Vector3(R(w / 2 - 0.022f), 0, R(d / 2 - 0.022f));
                p.y = h - 0.026f + (float)rng.NextDouble() * 0.018f * (1f - Mathf.Abs(p.x) / w);
                Shapes.Spawn("bit", bit, food, pan, p).transform.localRotation = Quaternion.Euler(R(24), R(180), R(24));
            }
        }

        public void Choose(int tray)
        {
            ring.gameObject.SetActive(tray >= 0);
            if (tray < 0) return;
            if (ring.childCount == 0)
                for (int i = 0; i < 4; i++) Shapes.Box(ring, Look.Emit(new Color(1f, 0.7f, 0.18f), 1.7f), Vector3.zero, Vector3.one * 0.006f, 0.001f);
            var size = traySize[tray] + Vector2.one * 0.014f;
            ring.localPosition = new Vector3(balls[tray].localPosition.x, 0.022f, balls[tray].localPosition.z);
            for (int i = 0; i < 4; i++)
            {
                var side = ring.GetChild(i);
                bool across = i < 2;
                float way = i % 2 == 0 ? -0.5f : 0.5f;
                side.localPosition = across ? new Vector3(0, 0, way * size.y) : new Vector3(way * size.x, 0, 0);
                side.localScale = across ? new Vector3(size.x / 0.006f, 0.5f, 0.8f) : new Vector3(0.8f, 0.5f, size.y / 0.006f);
            }
        }

        /// <summary>A flat blade with rounded corners.</summary>
        public static Transform dusting;        // the flour ring, hidden while the board is being wiped
        public static Mesh Shovel(float halfWidth, float halfDeep)
        {
            var m = Shapes.Lathe(new[] { new Vector2(0.001f, 0f), new Vector2(1f, 0f), new Vector2(0.985f, 0.004f), new Vector2(0.001f, 0.004f) }, 64);
            var v = m.vertices;
            for (int i = 0; i < v.Length; i++)
            {
                float r = new Vector2(v[i].x, v[i].z).magnitude;
                if (r < 0.0001f) continue;
                float c = v[i].x / r, s = v[i].z / r;
                v[i] = new Vector3(Mathf.Sign(c) * Mathf.Pow(Mathf.Abs(c), 0.35f) * r * halfWidth, v[i].y, Mathf.Sign(s) * Mathf.Pow(Mathf.Abs(s), 0.35f) * r * halfDeep);
            }
            m.vertices = v;
            var uv = new Vector2[v.Length];                  // laid flat, so the brushing runs one way
            for (int i = 0; i < v.Length; i++) uv[i] = new Vector2(v[i].x, v[i].z);
            m.uv = uv;
            m.RecalculateTangents();
            m.RecalculateBounds();
            return m;
        }

        void Splash()
        {
            var tile = RedTile(new Vector2(1.2f, 1.6f));
            splash = Shapes.Box(root, tile, new Vector3(0f, 0.14f, 0.462f), new Vector3(2.4f, 0.28f, 0.02f)).transform;
        }

        void Shelf()
        {
            Shapes.Box(root, _steel, new Vector3(0f, 0.30f, 0.56f), new Vector3(2.4f, 0.025f, 0.28f), 0.008f);
            foreach (int s in new[] { -1, 1 }) Shapes.Box(root, _steel, new Vector3(s * 0.74f, 0.16f, 0.53f), new Vector3(0.03f, 0.28f, 0.03f));
            var rng = new System.Random(3);
            for (int i = 0; i < 7; i++)
            {
                var b = Shapes.Box(root, _card, new Vector3(-0.30f + (float)rng.NextDouble() * 0.012f, 0.331f + i * 0.037f, 0.54f), new Vector3(0.34f, 0.035f, 0.21f), 0.003f);
                b.transform.localRotation = Quaternion.Euler(0, (float)rng.NextDouble() * 6f - 3f, 0);
                Shapes.Box(b.transform, _dark, new Vector3(0, 0.004f, -0.1055f), new Vector3(0.07f, 0.005f, 0.001f), 0.0004f);
            }
        }

        void Wall()
        {
            Shapes.Box(root, RedTile(new Vector2(0.75f, 1.1f)), new Vector3(0f, 0.35f, 1.15f), new Vector3(3.4f, 1.6f, 0.05f));
            var floor = Look.Painted(256, (u, v) => (((int)(u * 8f) + (int)(v * 8f)) % 2 == 0 ? Look.Hex(0x161513) : Look.Hex(0xd8d2c4)) * (0.9f + Look.Fbm(u * 30f, v * 30f) * 0.2f),
                (u, v) => 0f, 0f, 0.6f, 0f, new Vector2(0.7f, 0.7f));
            Shapes.Box(root, floor, new Vector3(0f, -0.9f, 0.2f), new Vector3(5f, 0.05f, 4f));
        }

        /// <summary>Glossy red subway tile. The box UVs are in metres, so the tiling is per metre.</summary>
        public static Material RedTile(Vector2 tiling) => Look.Photograph("tile_red", 0.72f, tiling * 2f) ?? Look.Painted(1024, (u, v) =>
        {
            float row = v * 12f; int r = (int)row;
            float col = u * 8f + (r % 2) * 0.5f; int c = (int)col;
            if (row - r < 0.07f || col - c < 0.035f) return Look.Hex(0x3b1512);
            return Color.Lerp(Look.Hex(0x75100c), Look.Hex(0xa42117), Look.Hash(c % 8, r)) * (0.9f + Look.Fbm(u * 30f, v * 30f) * 0.2f);
        }, (u, v) =>
        {
            float row = v * 12f; int r = (int)row; float col = u * 8f + (r % 2) * 0.5f;
            return Mathf.Clamp01((row - r) / 0.16f) * Mathf.Clamp01((col - (int)col) / 0.08f);
        }, 2.5f, 0.82f, 0f, tiling);

        void Lamps()
        {
            var shade = Shapes.Lathe(new[] { new Vector2(0.082f, 0f), new Vector2(0.078f, 0.012f), new Vector2(0.052f, 0.07f), new Vector2(0.03f, 0.095f), new Vector2(0.014f, 0.105f), new Vector2(0.0001f, 0.108f) });
            var bulb = Shapes.Lathe(new[] { new Vector2(0.0001f, -0.014f), new Vector2(0.034f, -0.008f), new Vector2(0.045f, 0.006f), new Vector2(0.0001f, 0.02f) }, 24);
            var glow = Look.Emit(new Color(1f, 0.78f, 0.48f), 3.2f);
            foreach (float x in new[] { -0.75f, -0.30f, 0.12f, 1.14f })
            {
                var at = new Vector3(x, 0.60f, 0.52f);
                Shapes.Spawn("shade", shade, _copper, root, at, false);
                Shapes.Spawn("bulb", bulb, glow, root, at + Vector3.down * 0.002f, false);
                Shapes.Box(root, _dark, at + Vector3.up * 0.3f, new Vector3(0.006f, 0.4f, 0.006f), 0.002f);
                Light(root, at + new Vector3(0, -0.06f, -0.04f), new Color(1f, 0.68f, 0.38f), 0.22f, 0.9f);
            }
        }

        static void Light(Transform parent, Vector3 at, Color color, float intensity, float range)
        {
            var l = new GameObject("light").AddComponent<Light>();
            l.transform.SetParent(parent, false);
            l.transform.localPosition = at;
            l.type = LightType.Point;
            l.color = color;
            l.intensity = intensity;
            l.range = range;
        }

        void Props()
        {
            // three dough portions, each on its own tray
            var dough = Look.Painted(256, (u, v) => Color.Lerp(Look.Hex(0xf0dfb8), Look.Hex(0xfcf2d8), Look.Fbm(u * 20f, v * 20f)), (u, v) => Look.Fbm(u * 24f, v * 24f), 0.7f, 0.3f);
            var ball = Shapes.Lathe(new[] { new Vector2(0.040f, 0f), new Vector2(0.052f, 0.008f), new Vector2(0.053f, 0.019f), new Vector2(0.046f, 0.031f), new Vector2(0.032f, 0.040f), new Vector2(0.016f, 0.045f), new Vector2(0.0001f, 0.046f) });
            float[] z = { 0.112f, -0.012f, -0.162f }, size = { 0.78f, 1.06f, 1.42f };
            var gold = Look.Emit(new Color(1f, 0.72f, 0.2f), 1.6f);
            ring = new GameObject("chosen").transform;
            ring.SetParent(root, false);
            for (int i = 0; i < 3; i++)
            {
                float w = 0.19f, d = 0.098f + i * 0.026f;
                var at = new Vector3(-0.50f, 0f, z[i]);
                Shapes.Box(root, _steel, at + Vector3.up * 0.005f, new Vector3(w, 0.01f, d), 0.005f);
                foreach (int s in new[] { -1, 1 })
                {
                    Shapes.Box(root, _steel, at + new Vector3(s * w / 2, 0.011f, 0), new Vector3(0.008f, 0.016f, d), 0.004f);
                    Shapes.Box(root, _steel, at + new Vector3(0, 0.011f, s * d / 2), new Vector3(w, 0.016f, 0.008f), 0.004f);
                }
                balls[i] = Shapes.Spawn("ball" + i, ball, dough, root, at + Vector3.up * 0.01f).transform;
                balls[i].localScale = Vector3.one * size[i];
                trayFront[i] = at + new Vector3(0f, 0.02f, -d / 2);
                traySize[i] = new Vector2(w, d);
            }

            // bowl of flour
            var bowl = Shapes.Lathe(new[] { new Vector2(0.045f, 0f), new Vector2(0.092f, 0.035f), new Vector2(0.108f, 0.066f), new Vector2(0.103f, 0.068f), new Vector2(0.085f, 0.038f), new Vector2(0.0001f, 0.016f) });
            var spot = new Vector3(0.52f, 0f, 0.12f);
            Shapes.Spawn("flour bowl", bowl, Look.Plain(0xc9ccd0, 0.7f, 0.9f), root, spot);
            var heap = Shapes.Lathe(new[] { new Vector2(0.087f, 0.042f), new Vector2(0.066f, 0.052f), new Vector2(0.038f, 0.066f), new Vector2(0.014f, 0.078f), new Vector2(0.0001f, 0.08f) });
            Shapes.Spawn("flour", heap, Look.Painted(128, (u, v) => Look.Hex(0xf6eeda), (u, v) => Look.Fbm(u * 8f, v * 8f), 0.8f, 0.02f), root, spot);

            // a steel peel lying ready
            var peel = new GameObject("spare peel").transform;
            peel.SetParent(root, false);
            peel.localPosition = new Vector3(0.53f, 0f, -0.085f);
            peel.localRotation = Quaternion.Euler(0, -22f, 0);
            PizzaHustle.Props.Peel(peel, 0.095f, 0.09f, 0.22f, 0.006f);
        }
    }
}

using UnityEngine;

namespace PizzaHustle
{
    /// <summary>
    /// The oven station, after the user's mockup: a wide deck oven with room for two, a drawer with a handle and
    /// thermometer under it, knobs down the right, a steel table with the peel, red tile behind.
    /// </summary>
    public class Oven
    {
        public const float X = 4f, Floor = 0.33f, Front = 0.56f, PeelOut = 0.30f, DeckStep = 0.215f;
        const float Wide = 0.98f, Deep = 0.46f, High = 0.17f, Table = 0.06f;

        public readonly int slots;
        public readonly bool brick;
        public bool Double => slots > 2;
        public Vector3 Slot(int i) => new(X + (slots == 1 ? 0f : i % 2 == 0 ? -0.235f : 0.235f), Floor + (i >= 2 ? DeckStep : 0f), Front + Deep * 0.5f);
        public void Destroy()
        {
            Object.Destroy(_root.gameObject);
            Object.Destroy(peel.gameObject);
        }

        public readonly Transform peel;
        public int Heat { get; private set; } = 1;
        public float Rate => Heat == 0 ? 0.75f : Heat == 1 ? 1f : 1.35f;
        public static string HeatName(int h) => h == 0 ? "LOW" : h == 1 ? "MEDIUM" : "HIGH";
        public readonly Vector3 knob = new(X + 0.565f, Floor + 0.07f, Front - 0.03f);

        readonly Transform _root, _dial, _needle;
        Material _steel, _black, _chrome;

        public Oven(Transform parent, int slotCount, bool brickFront)
        {
            slots = slotCount; brick = brickFront;
            float up = slotCount > 2 ? DeckStep : 0f;
            _root = new GameObject("oven station").transform;
            _root.SetParent(parent, false);
            _steel = Look.Scanned("steel", new Color(0.9f, 0.87f, 0.83f), 0.78f, new Vector2(1.7f, 1.7f), 1.3f);
            _black = Look.Plain(0x141212, 0.5f, 0.3f);
            _chrome = Look.Plain(0xd9dce0, 0.85f, 0.95f);
            var inside = Look.Painted(512, (u, v) =>
            {
                var c = Color.Lerp(Look.Hex(0x3a2413), Look.Hex(0x7a5026), Look.Fbm(u * 7f, v * 7f));
                c = Color.Lerp(c, Look.Hex(0x120b06), Mathf.Clamp01((Look.Fbm(u * 3f + 4f, v * 5f) - 0.45f) * 3f));          // soot
                return Look.Hash((int)(u * 300), (int)(v * 300)) > 0.993f ? Look.Hex(0x1a0f08) : c;
            }, (u, v) => Look.Fbm(u * 20f, v * 20f), 1f, 0.3f, 0.4f);
            var stone = Look.Painted(1024, (u, v) =>
            {
                var c = Color.Lerp(Look.Hex(0x6b533d), Look.Hex(0x9a7d5e), Look.Fbm(u * 11f, v * 11f));
                c *= 0.9f + Look.Noise(u * 90f, v * 90f) * 0.2f;
                float scorch = Mathf.Clamp01((Look.Fbm(u * 5f + 9f, v * 5f) - 0.52f) * 4f);             // where pizzas have sat for years
                c = Color.Lerp(c, Look.Hex(0x24160d), scorch * 0.85f);
                c = Color.Lerp(c, Look.Hex(0x2b1a0e), Mathf.Clamp01((Look.Noise(u * 40f, v * 40f) - 0.74f) * 8f));   // burnt cheese
                float meal = Look.Hash((int)(u * 340), (int)(v * 340));
                return meal > 0.985f ? Color.Lerp(c, Look.Hex(0xe8cf98), 0.75f) : c;                    // cornmeal
            }, (u, v) => Look.Fbm(u * 40f, v * 40f) + (Look.Hash((int)(u * 340), (int)(v * 340)) > 0.985f ? 0.8f : 0f), 1.5f, 0.2f);

            float half = Wide / 2, mid = Front + Deep / 2;
            // the chambers: one, or two stacked
            var grille = Look.Emit(new Color(1f, 0.62f, 0.22f), 2.4f);
            for (int deck = 0; deck < (slotCount > 2 ? 2 : 1); deck++)
            {
                float y = deck * DeckStep;
                Box(stone, 0, y - 0.008f, mid, Wide, 0.016f, Deep);
                Box(inside, 0, y + High / 2, Front + Deep + 0.01f, Wide + 0.04f, High, 0.02f);
                Box(inside, 0, y + High + 0.008f, mid, Wide + 0.04f, 0.016f, Deep);
                foreach (int s in new[] { -1, 1 })
                {
                    Box(inside, s * (half + 0.012f), y + High / 2, mid, 0.024f, High, Deep);
                    // the lamp behind its bars, high in each side wall
                    Box(grille, s * (half - 0.002f), y + 0.115f, Front + 0.20f, 0.004f, 0.06f, 0.12f);
                    for (int i = -2; i <= 2; i++) Box(_black, s * (half - 0.006f), y + 0.115f + i * 0.013f, Front + 0.20f, 0.004f, 0.0035f, 0.13f);
                    Glow(new Vector3(s * (half - 0.09f), y + 0.12f, Front + 0.16f), 0.12f, 0.6f);
                }
                if (deck == 1) Box(_steel, 0, y - 0.026f, Front - 0.02f, Wide + 0.05f, 0.03f, 0.06f);
            }
            // hood with its vent slots
            Box(_steel, 0.02f, up + High + 0.065f, mid - 0.01f, Wide + 0.20f, 0.10f, Deep + 0.04f);
            Box(_black, 0, up + High + 0.012f, Front - 0.012f, Wide + 0.04f, 0.018f, 0.012f);
            foreach (float x in new[] { -0.45f, -0.38f, 0.38f, 0.45f }) Box(_black, x, up + High + 0.035f, Front - 0.032f, 0.05f, 0.014f, 0.006f);
            if (slotCount > 2)
            {
                Box(_steel, -half - 0.05f, 0.30f, Front, 0.06f, 0.20f, 0.04f);
                Box(_steel, half + 0.075f, 0.30f, Front, 0.11f, 0.20f, 0.04f);
            }
            if (brickFront)
            {
                var face = Look.Photograph("brick", 0.15f, new Vector2(4.5f, 4.5f)) ?? Look.Painted(512, (u, v) =>
                {
                    float row = v * 14f; int r = (int)row; float col = u * 9f + (r % 2) * 0.5f; int c = (int)col;
                    if (row - r < 0.12f || col - c < 0.06f) return Look.Hex(0xb8a88c);
                    return Color.Lerp(Look.Hex(0x7a2c18), Look.Hex(0xb05432), Look.Hash(c, r)) * (0.85f + Look.Fbm(u * 40f, v * 40f) * 0.3f);
                }, (u, v) => Look.Fbm(u * 60f, v * 60f), 1.5f, 0.15f, 0f, new Vector2(2.2f, 2.2f));
                Box(face, 0.02f, up + High + 0.068f, Front - 0.036f, Wide + 0.22f, 0.11f, 0.012f);
                Box(face, -half - 0.05f, -0.03f + up * 0.5f, Front - 0.026f, 0.064f, 0.56f + up, 0.012f);
            }

            // side columns
            Box(_steel, -half - 0.05f, -0.05f, Front, 0.06f, 0.66f, 0.04f);
            Box(_steel, half + 0.075f, -0.05f, Front, 0.11f, 0.66f, 0.04f);
            foreach (float y in new[] { 0.19f, 0.01f, -0.22f })
            {
                Screw(-half - 0.05f, y);
                Screw(half + 0.04f, y);
            }
            // the lip under the mouth, and the drawer front below it
            Box(_steel, 0, -0.03f, Front - 0.02f, Wide + 0.05f, 0.034f, 0.07f);
            Box(_steel, -0.01f, -0.135f, Front - 0.008f, Wide - 0.02f, 0.14f, 0.02f);
            Box(_black, 0, -0.215f, Front, Wide, 0.02f, 0.02f);
            var bar = Look.Plain(0x4a423c, 0.6f, 0.85f);
            Box(bar, -0.09f, -0.11f, Front - 0.05f, 0.44f, 0.022f, 0.022f, 0.011f);
            foreach (float x in new[] { -0.30f, 0.12f }) Box(bar, x, -0.11f, Front - 0.03f, 0.022f, 0.022f, 0.045f, 0.008f);

            // thermometer on the drawer
            var cream = Look.Plain(0xe9e2cd, 0.6f);
            var ink = Look.Plain(0x1b1b1d, 0.3f);
            var scale_ = new Color(0.08f, 0.08f, 0.09f);
            float tx = 0.33f, ty = -0.135f, tz = Front - 0.02f;
            Turned(Shapes.Lathe(new[] { new Vector2(0.055f, 0f), new Vector2(0.055f, 0.012f), new Vector2(0.047f, 0.014f), new Vector2(0.047f, 0.007f), new Vector2(0.0001f, 0.007f) }, 40), _chrome, At(tx, ty, tz));
            Turned(Shapes.Lathe(new[] { new Vector2(0.047f, 0f), new Vector2(0.0001f, 0.0002f) }, 40), cream, At(tx, ty, tz - 0.009f));
            Ticks(ink, At(tx, ty, tz - 0.0095f), 0.038f, 13, 0.008f);
            foreach (var (words, nx, ny) in new[] { ("300", -0.022f, -0.004f), ("400", -0.012f, 0.020f), ("500", 0.014f, 0.020f), ("600", 0.023f, -0.004f), ("\u00b0F", 0f, -0.024f) })
                Props.Print(_root, words, At(tx + nx, ty + ny, tz - 0.0105f), 0.0019f, scale_);
            _needle = new GameObject("needle").transform;
            _needle.SetParent(_root, false);
            _needle.localPosition = At(tx, ty, tz - 0.011f);
            Shapes.Box(_needle, Look.Plain(0xa81e12, 0.6f), new Vector3(0, 0.014f, 0), new Vector3(0.004f, 0.042f, 0.001f), 0.0004f);
            Turned(Shapes.Lathe(new[] { new Vector2(0.006f, 0f), new Vector2(0.0001f, 0.004f) }, 16), ink, At(tx, ty, tz - 0.011f));

            // two knobs on the right, each on its own screwed plate with a temperature scale
            var scale = new Color(0.07f, 0.06f, 0.05f);
            for (int i = 0; i < 2; i++)
            {
                float y = i == 0 ? 0.07f : -0.135f, x = half + 0.075f;
                Box(_steel, x, y, Front - 0.024f, 0.104f, 0.14f, 0.008f);
                Turned(Shapes.Lathe(new[] { new Vector2(0.056f, 0f), new Vector2(0.0001f, 0.0005f) }, 40), cream, At(x, y, Front - 0.0285f));
                for (int a = 0; a < 6; a++)
                {
                    var turn = Quaternion.Euler(0, 0, 100f - a * 40f);
                    var out_ = turn * Vector3.up;
                    Shapes.Box(_root, ink, At(x, y, Front - 0.0295f) + out_ * 0.036f, new Vector3(0.0018f, 0.007f, 0.001f), 0.0004f).transform.localRotation = turn;
                    Props.Print(_root, (250 + a * 50).ToString(), At(x, y, Front - 0.0295f) + out_ * 0.046f, 0.0013f, scale);
                }
                foreach (var corner in new[] { new Vector2(-1, -1), new Vector2(1, -1), new Vector2(-1, 1), new Vector2(1, 1) })
                    Screw(x + corner.x * 0.042f, y + corner.y * 0.06f);
                var grip = Props.Knob(_root, At(x, y, Front - 0.028f), 0.026f);
                if (i == 0) _dial = grip;
            }

            Surroundings();

            peel = new GameObject("peel").transform;
            peel.SetParent(parent, false);
            Props.Peel(peel, 0.20f, 0.21f, 0.36f, -0.008f);
            Rest();
            Turn(1);

            var fill = new GameObject("oven fill").AddComponent<Light>();
            fill.transform.SetParent(_root, false);
            fill.transform.localPosition = new Vector3(X - 0.2f, 0.75f, 0.05f);
            fill.type = LightType.Point;
            fill.color = new Color(1f, 0.82f, 0.62f);
            fill.intensity = 0.35f;
            fill.range = 2f;
        }

        void Surroundings()
        {
            Shapes.Box(_root, Kitchen.RedTile(new Vector2(1.6f, 2.4f)), new Vector3(X, 0.3f, Front + Deep + 0.05f), new Vector3(3f, 1.4f, 0.03f));
            // the steel table in front
            Box(_steel, 0, Table - Floor - 0.02f, Front - 0.22f, Wide + 0.10f, 0.04f, 0.42f);
            // side counter with the oil and the shakers
            Box(_steel, -0.73f, Table - Floor - 0.035f, Front - 0.08f, 0.32f, 0.04f, 0.36f);
            Props.OilBottle(_root, new Vector3(X - 0.70f, Table - 0.015f, Front));
            var flakes = Look.Painted(128, (u, v) => Look.Hash((int)(u * 40), (int)(v * 40)) > 0.75f ? Look.Hex(0xd9a441) : Color.Lerp(Look.Hex(0x7a1408), Look.Hex(0xc23a1c), Look.Noise(u * 30, v * 30)), (u, v) => Look.Fbm(u * 30f, v * 30f), 3f, 0.7f);
            var parmesan = Look.Painted(128, (u, v) => Color.Lerp(Look.Hex(0xd8c48c), Look.Hex(0xf2e4b4), Look.Noise(u * 40, v * 40)), (u, v) => Look.Fbm(u * 30f, v * 30f), 3f, 0.7f);
            Props.Shaker(_root, new Vector3(X - 0.675f, Table - 0.015f, Front - 0.15f), flakes, true);
            Props.Shaker(_root, new Vector3(X - 0.603f, Table - 0.015f, Front - 0.12f), parmesan, false);
            // wire rack of pans
            foreach (float x in new[] { 0.67f, 0.93f }) Box(_chrome, x, -0.12f, Front, 0.012f, 0.5f, 0.012f, 0.005f);
            var tray = Shapes.Lathe(new[] { new Vector2(0.09f, 0f), new Vector2(0.11f, 0.016f), new Vector2(0.115f, 0.018f), new Vector2(0.105f, 0.02f), new Vector2(0.0001f, 0.02f) });
            foreach (float shelf in new[] { -0.26f, -0.07f })
            {
                Box(_chrome, 0.80f, shelf, Front + 0.01f, 0.28f, 0.008f, 0.2f);
                for (int i = 0; i < 4; i++) Put("pan", tray, _steel, 0.80f, Floor + shelf + 0.005f + i * 0.019f, Front + 0.01f);
            }
            // checked towel over the column
            var check = Look.Painted(256, (u, v) =>
            {
                int a = (int)(u * 8) % 2, b = (int)(v * 16) % 2;
                return a + b == 2 ? Look.Hex(0x9c1c18) : a + b == 1 ? Look.Hex(0xc9736b) : Look.Hex(0xefe4d0);
            }, (u, v) => Look.Fbm(u * 60f, v * 60f), 1f, 0.05f, 0f, new Vector2(9f, 5f));
            var towel = Shapes.Box(_root, check, At(0.665f, -0.03f, Front - 0.14f), new Vector3(0.085f, 0.22f, 0.012f), 0.006f);
            towel.transform.localRotation = Quaternion.Euler(0, 0, -4f);
            Box(_chrome, 0.665f, 0.085f, Front - 0.13f, 0.10f, 0.008f, 0.008f);
            Box(_chrome, 0.67f, 0.085f, Front - 0.065f, 0.008f, 0.008f, 0.13f);      // its arm, back to the rack post
            // an old photograph of a main street
            var photo = Look.Painted(256, (u, v) =>
            {
                Color c = Look.Hex(0xd8c6a2);
                if (v < 0.28f) c = Look.Hex(0x8d7a5c);
                foreach (var (x0, x1, top, tone) in new[] { (0.04f, 0.32f, 0.78f, 0x9c8660), (0.34f, 0.66f, 0.68f, 0x7b684a), (0.68f, 0.97f, 0.84f, 0x8a7554) })
                    if (u > x0 && u < x1 && v > 0.28f && v < top)
                    {
                        c = Look.Hex(tone);
                        if ((u * 16f) % 1f > 0.45f && (v * 10f) % 1f > 0.45f) c *= 0.55f;
                        if (v > 0.40f && v < 0.46f) c = Look.Hex(0xe6d8b8);
                    }
                if (new Vector2((u - 0.45f) * 1.0f, (v - 0.22f) * 2.4f).magnitude < 0.14f) c = Look.Hex(0x3d3225);
                return c * (0.85f + Look.Fbm(u * 25f, v * 25f) * 0.3f);
            }, (u, v) => 0f, 0f, 0.4f);
            photo.SetTextureScale("_BaseMap", new Vector2(1f / 0.17f, 1f / 0.19f));
            photo.SetTextureOffset("_BaseMap", new Vector2(0.5f, 0.5f));
            var walnut = Look.Plain(0x4a2a14, 0.5f);
            Box(walnut, -0.70f, 0.075f, Front + Deep + 0.02f, 0.21f, 0.23f, 0.02f);
            Box(photo, -0.70f, 0.075f, Front + Deep + 0.005f, 0.17f, 0.19f, 0.006f, 0.001f);
        }

        Vector3 At(float dx, float dy, float z) => new(X + dx, Floor + dy, z);

        void Box(Material m, float dx, float dy, float z, float w, float h, float d, float bevel = 0.004f) =>
            Shapes.Box(_root, m, At(dx, dy, z), new Vector3(w, h, d), bevel);

        void Put(string name, Mesh mesh, Material m, float dx, float y, float z) => Shapes.Spawn(name, mesh, m, _root, new Vector3(X + dx, y, z));

        Transform Turned(Mesh mesh, Material m, Vector3 at)
        {
            var t = Shapes.Spawn("round", mesh, m, _root, at).transform;
            t.localRotation = Quaternion.Euler(-90, 0, 0);
            return t;
        }

        void Screw(float dx, float dy) =>
            Turned(Shapes.Lathe(new[] { new Vector2(0.008f, 0f), new Vector2(0.0001f, 0.005f) }, 14), _chrome, At(dx, dy, Front - 0.02f));

        void Ticks(Material m, Vector3 centre, float radius, int count, float length)
        {
            for (int i = 0; i < count; i++)
            {
                var turn = Quaternion.Euler(0, 0, Mathf.Lerp(135f, -135f, (float)i / (count - 1)));
                Shapes.Box(_root, m, centre + turn * new Vector3(0, radius, 0), new Vector3(0.002f, length, 0.001f), 0.0004f).transform.localRotation = turn;
            }
        }

        void Glow(Vector3 local, float power, float range)
        {
            var l = new GameObject("oven light").AddComponent<Light>();
            l.transform.SetParent(_root, false);
            l.transform.localPosition = At(local.x, local.y, local.z);
            l.type = LightType.Point;
            l.color = new Color(1f, 0.6f, 0.25f);
            l.intensity = power;
            l.range = range;
        }

        /// <summary>The peel lying on the table, waiting.</summary>
        public void Rest()
        {
            peel.SetPositionAndRotation(new Vector3(X + 0.17f, Table + 0.014f, 0.42f), Quaternion.Euler(0, -68f, 0));
            peel.localScale = Vector3.one * 0.68f;
        }

        /// <summary>Held out in front of a slot, full size, ready to take a pizza.</summary>
        public void Hold(int slot, float y)
        {
            peel.SetPositionAndRotation(new Vector3(Slot(slot).x, y + (slot >= 2 ? DeckStep : 0f), PeelOut), Quaternion.identity);
            peel.localScale = Vector3.one;
        }

        public void Turn(int heat)
        {
            Heat = (heat + 3) % 3;
            _dial.localRotation = Quaternion.Euler(0, 60f - Heat * 60f, 0);
            _needle.localRotation = Quaternion.Euler(0, 0, 60f - Heat * 65f);
        }
    }
}

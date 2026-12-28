using UnityEngine;

namespace PizzaHustle
{
    /// <summary>The small things that are more than a box: peel, shakers, oil bottle, knob.</summary>
    public static class Props
    {
        static Material _steel, _wood, _rivet;
        static Material Steel => _steel ? _steel : _steel = Look.Scanned("steel", new Color(0.95f, 0.93f, 0.9f), 0.8f, new Vector2(3.5f, 3.5f), 1.2f);
        static Material Wood => _wood ? _wood : _wood = Look.Scanned("wood", new Color(0.62f, 0.38f, 0.22f), 0.75f, new Vector2(1f, 1f));
        static Material Rivet => _rivet ? _rivet : _rivet = Look.Plain(0x8d8a84, 0.6f, 0.95f);

        /// <summary>A round thing lying along the ground, from z = 0 back toward the cook.</summary>
        static Transform Rod(Transform parent, Material m, Vector2[] profile, Vector3 at, float flat)
        {
            var t = Shapes.Spawn("rod", Shapes.Lathe(profile, 24), m, parent, at).transform;
            t.localRotation = Quaternion.Euler(-90, 0, 0);
            t.localScale = new Vector3(1f, 1f, flat);      // after the turn, z is the way up: squash it
            return t;
        }

        /// <summary>A pizza peel with its blade centred on the parent and the handle running back.</summary>
        public static void Peel(Transform parent, float halfWidth, float halfDeep, float handle, float y)
        {
            var blade = Shapes.Spawn("blade", Kitchen.Shovel(halfWidth, halfDeep), Steel, parent, new Vector3(0, y - 0.004f, 0));
            blade.transform.localScale = new Vector3(1f, 0.6f, 1f);
            float back = -halfDeep * 0.92f, neck = halfWidth * 0.55f, grip = handle;
            Shapes.Box(parent, Steel, new Vector3(0, y, back - neck * 0.35f), new Vector3(halfWidth * 0.34f, 0.006f, neck), 0.003f);
            float start = back - neck * 0.75f, r = Mathf.Max(0.012f, halfWidth * 0.11f);
            Rod(parent, Wood, new[] { new Vector2(0.0001f, -0.004f), new Vector2(r * 0.8f, 0f), new Vector2(r, grip * 0.12f), new Vector2(r * 0.86f, grip * 0.5f), new Vector2(r * 1.14f, grip * 0.9f), new Vector2(r * 0.85f, grip), new Vector2(0.0001f, grip + 0.006f) }, new Vector3(0, y + r * 0.35f, start), 0.75f);
            Rod(parent, Rivet, new[] { new Vector2(r * 1.04f, 0f), new Vector2(r * 1.04f, 0.022f), new Vector2(0.0001f, 0.0225f) }, new Vector3(0, y + r * 0.35f, start + 0.004f), 0.8f);
            foreach (float d in new[] { 0.01f, 0.05f })
                Shapes.Spawn("rivet", Shapes.Lathe(new[] { new Vector2(r * 0.34f, 0f), new Vector2(r * 0.2f, 0.003f), new Vector2(0.0001f, 0.0035f) }, 12), Rivet, parent,
                    new Vector3(0, y + r * 1.12f, start - d));
        }

        /// <summary>A ribbed glass shaker with a perforated steel lid. Its foot stands on the given point.</summary>
        public static void Shaker(Transform parent, Vector3 foot, Material filling, bool flakes)
        {
            var root = new GameObject("shaker").transform;
            root.SetParent(parent, false);
            root.localPosition = foot;
            Shapes.Spawn("filling", Shapes.Lathe(new[] { new Vector2(0.0001f, 0.006f), new Vector2(0.026f, 0.007f), new Vector2(0.028f, 0.046f), new Vector2(0.016f, 0.051f), new Vector2(0.0001f, 0.055f) }, 28), filling, root, Vector3.zero);
            var rng = new System.Random(flakes ? 3 : 4);
            for (int i = 0; i < 90; i++)         // grains pressed against the glass, so it is not a smooth plug
            {
                float a = (float)rng.NextDouble() * Mathf.PI * 2f, h = 0.008f + (float)rng.NextDouble() * 0.044f;
                var bit = Shapes.Box(root, filling, new Vector3(Mathf.Cos(a) * 0.028f, h, Mathf.Sin(a) * 0.028f), new Vector3(0.0045f, flakes ? 0.002f : 0.0035f, 0.0045f), 0.0008f);
                bit.transform.localRotation = Quaternion.Euler((float)rng.NextDouble() * 360f, (float)rng.NextDouble() * 360f, 0);
            }
            var mesh = Shapes.Lathe(new[] { new Vector2(0.026f, 0f), new Vector2(0.033f, 0.006f), new Vector2(0.0335f, 0.058f), new Vector2(0.027f, 0.07f), new Vector2(0.027f, 0.076f) }, 64);
            var v = mesh.vertices;
            for (int i = 0; i < v.Length; i++)          // flutes down the sides
            {
                float a = Mathf.Atan2(v[i].z, v[i].x), rib = 1f + Mathf.Abs(Mathf.Sin(a * 8f)) * 0.07f - 0.035f;
                if (v[i].y > 0.004f && v[i].y < 0.064f) { v[i].x *= rib; v[i].z *= rib; }
            }
            mesh.vertices = v;
            mesh.RecalculateNormals();
            Shapes.Spawn("glass", mesh, Look.Clear(new Color(0.75f, 0.82f, 0.82f, 0.16f), 0.96f), root, Vector3.zero, false);
            Shapes.Spawn("lid", Shapes.Lathe(new[] { new Vector2(0.03f, 0f), new Vector2(0.0305f, 0.016f), new Vector2(0.027f, 0.019f), new Vector2(0.024f, 0.028f), new Vector2(0.012f, 0.033f), new Vector2(0.0001f, 0.034f) }, 40), Steel, root, new Vector3(0, 0.074f, 0));
            var hole = Look.Plain(0x14100c, 0.2f);
            for (int i = 0; i < 11; i++)
            {
                float a = i * 2.39996f, d = 0.016f * Mathf.Sqrt((i + 0.4f) / 11f);
                float high = 0.074f + 0.034f - d * d * 14f;
                Shapes.Box(root, hole, new Vector3(Mathf.Cos(a) * d, high, Mathf.Sin(a) * d), new Vector3(0.0034f, 0.001f, 0.0034f), 0.0004f);
            }
        }

        /// <summary>A kitchen squeeze bottle of olive oil.</summary>
        public static void OilBottle(Transform parent, Vector3 foot)
        {
            var oil = Look.Plain(0xb8920f, 0.9f, 0.25f);
            Shapes.Spawn("oil", Shapes.Lathe(new[] { new Vector2(0.0001f, 0.003f), new Vector2(0.033f, 0.004f), new Vector2(0.034f, 0.128f), new Vector2(0.0001f, 0.13f) }, 32), oil, parent, foot);
            var plastic = Look.Clear(new Color(0.9f, 0.88f, 0.78f, 0.22f), 0.82f);
            Shapes.Spawn("bottle", Shapes.Lathe(new[] { new Vector2(0.032f, 0f), new Vector2(0.038f, 0.007f), new Vector2(0.0385f, 0.15f), new Vector2(0.027f, 0.178f), new Vector2(0.017f, 0.186f) }, 40), plastic, parent, foot, false);
            var cap = Look.Plain(0xe9e4d4, 0.55f);
            Shapes.Spawn("cap", Shapes.Lathe(new[] { new Vector2(0.019f, 0.184f), new Vector2(0.019f, 0.202f), new Vector2(0.01f, 0.206f), new Vector2(0.0042f, 0.245f), new Vector2(0.003f, 0.246f), new Vector2(0.0001f, 0.246f) }, 24), cap, parent, foot);
        }

        /// <summary>A black knurled knob facing the cook (-z). Turn the returned transform about its own y.</summary>
        public static Transform Knob(Transform parent, Vector3 at, float radius)
        {
            var black = Look.Plain(0x1a1716, 0.45f, 0.25f);
            var mesh = Shapes.Lathe(new[] { new Vector2(radius * 1.12f, 0f), new Vector2(radius * 1.05f, radius * 0.18f), new Vector2(radius * 0.92f, radius * 0.22f), new Vector2(radius * 0.84f, radius * 0.95f), new Vector2(radius * 0.66f, radius * 1.04f), new Vector2(0.0001f, radius * 1.04f) }, 96);
            var v = mesh.vertices;
            for (int i = 0; i < v.Length; i++)         // knurling round the grip
            {
                if (v[i].y < radius * 0.2f || v[i].y > radius) continue;
                float ridge = 1f + Mathf.Abs(Mathf.Sin(Mathf.Atan2(v[i].z, v[i].x) * 11f)) * 0.11f - 0.05f;
                v[i].x *= ridge; v[i].z *= ridge;
            }
            mesh.vertices = v;
            mesh.RecalculateNormals();
            var turn = Shapes.Spawn("knob", mesh, black, parent, at).transform;
            turn.localRotation = Quaternion.Euler(-90, 0, 0);
            var grip = new GameObject("grip").transform;
            grip.SetParent(turn, false);
            Shapes.Box(grip, black, new Vector3(0, radius * 1.1f, 0), new Vector3(radius * 0.34f, radius * 0.3f, radius * 1.5f), radius * 0.12f);
            Shapes.Box(grip, Look.Plain(0xb3200f, 0.6f), new Vector3(0, radius * 1.27f, radius * 0.45f), new Vector3(radius * 0.09f, 0.001f, radius * 0.5f), 0.0004f);
            return grip;
        }

        /// <summary>Lettering on a surface that faces the cook.</summary>
        public static void Print(Transform parent, string words, Vector3 at, float size, Color color)
        {
            var type = Font.CreateDynamicFontFromOSFont(new[] { "Arial", "Helvetica" }, 48);
            var text = new GameObject(words).AddComponent<TextMesh>();
            text.transform.SetParent(parent, false);
            text.transform.localPosition = at;
            text.font = type;
            text.GetComponent<MeshRenderer>().sharedMaterial = type.material;
            text.text = words;
            text.fontSize = 48;
            text.fontStyle = FontStyle.Bold;
            text.characterSize = size;
            text.anchor = TextAnchor.MiddleCenter;
            text.color = color;
        }
    }
}

using UnityEngine;

namespace PizzaHustle
{
    /// <summary>
    /// The dough on the board: an outline that is pulled about by the fingers, with its volume kept, and a texture
    /// the sauce is painted into. Positions are in large-pizza radii ("units"); one unit is 20 cm.
    /// </summary>
    public class Dough
    {
        public const float Metre = 0.2f;
        const int Spokes = 96, Sides = 192, Rings = 44, Tex = 512;       // Sides: the mesh is finer than the outline
        const float Span = 1.25f, StartRadius = 0.33f;

        public readonly Pizza pizza = new();
        public float stretch = 1f;          // a dough roller helps
        public bool sturdy;                 // commercial mixer dough does not tear
        public float Natural { get; private set; }          // the size this portion is meant to reach
        public float Mean { get; private set; }
        public bool Rolled => _rolled > _pulled;
        public readonly GameObject body;

        readonly float[] _radius = new float[Spokes];
        readonly Mesh _mesh = new();
        readonly Vector3[] _verts = new Vector3[1 + Sides * Rings];
        readonly Texture2D _albedo, _normal;
        readonly Color32[] _color = new Color32[Tex * Tex], _bump = new Color32[Tex * Tex], _base = new Color32[Tex * Tex];
        readonly float[] _grain = new float[Tex * Tex], _height = new float[Tex * Tex];
        float _pulled, _rolled, _strain, _tornAt;
        public float Bake { get; private set; }
        float _rise, _melt;
        public float Rise => _rise;
        public float Melt => _melt;

        public Dough(Transform parent, Vector3 at)
        {
            _albedo = new Texture2D(Tex, Tex, TextureFormat.RGBA32, true) { anisoLevel = 8, wrapMode = TextureWrapMode.Clamp };
            _normal = new Texture2D(Tex, Tex, TextureFormat.RGBA32, true, true) { wrapMode = TextureWrapMode.Clamp };
            var pale = Look.Hex(0xead3a2); var light = Look.Hex(0xf8e9c6);
            for (int y = 0; y < Tex; y++)
                for (int x = 0; x < Tex; x++)
                {
                    int i = y * Tex + x;
                    float u = (float)x / Tex, v = (float)y / Tex;
                    var c = Color.Lerp(pale, light, Look.Fbm(u * 14f, v * 14f));
                    float dusting = Mathf.Clamp01(Look.Fbm(u * 42f, v * 42f) - 0.55f) * 2.6f + (Look.Hash(x, y) > 0.985f ? 0.6f : 0f);
                    c = Color.Lerp(c, new Color(0.99f, 0.97f, 0.91f), dusting);
                    c.a = 0.26f - Mathf.Clamp01(dusting) * 0.2f;
                    _base[i] = c;
                    _grain[i] = Look.Fbm(u * 70f, v * 70f);
                }

            var material = new Material(Look.Gloss);
            material.SetTexture("_BaseMap", _albedo);
            material.SetTexture("_BumpMap", _normal);
            material.SetColor("_BaseColor", Color.white);
            material.SetFloat("_Smoothness", 1f);

            var uv = new Vector2[_verts.Length];
            var tris = new int[(Sides + (Rings - 1) * Sides * 2) * 3];
            int t = 0;
            for (int s = 0; s < Sides; s++)
            {
                int next = (s + 1) % Sides;
                tris[t++] = 0; tris[t++] = 1 + next; tris[t++] = 1 + s;
                for (int r = 0; r < Rings - 1; r++)
                {
                    int a = 1 + r * Sides + s, b = 1 + r * Sides + next;
                    tris[t++] = a; tris[t++] = b + Sides; tris[t++] = a + Sides;
                    tris[t++] = a; tris[t++] = b; tris[t++] = b + Sides;
                }
            }
            _mesh.MarkDynamic();
            _mesh.vertices = _verts;
            _mesh.uv = uv;
            _mesh.triangles = tris;
            body = Shapes.Spawn("dough", _mesh, material, parent, at);
        }

        public void Dispose()
        {
            Object.Destroy(body.GetComponent<MeshRenderer>().sharedMaterial);
            Object.Destroy(body);
            Object.Destroy(_mesh); Object.Destroy(_albedo); Object.Destroy(_normal);
        }

        /// <summary>Somebody else's hands: the dough arrives stretched, a touch off round.</summary>
        public void Fit(float radius)
        {
            for (int s = 0; s < Spokes; s++) _radius[s] = radius * (1f + Mathf.Sin(s * Mathf.PI * 6f / Spokes) * 0.025f);
            Settle(0f);
            Shape();
            Paint(-Span, -Span, Span, Span);
        }

        public void Reset(float natural)
        {
            Natural = natural;
            var rng = new System.Random();
            float phase = (float)rng.NextDouble() * 6f;
            for (int s = 0; s < Spokes; s++)
            {
                float a = s * Mathf.PI * 2f / Spokes;
                _radius[s] = StartRadius * (1f + Mathf.Sin(a * 3f + phase) * 0.03f);
            }
            pizza.tears = 0; pizza.pieces.Clear(); pizza.cuts.Clear();
            System.Array.Clear(pizza.sauce.depth, 0, pizza.sauce.depth.Length);
            System.Array.Clear(pizza.cheese.depth, 0, pizza.cheese.depth.Length);
            _pulled = _rolled = _strain = _tornAt = 0f;
            Bake = _rise = _melt = pizza.bake = 0f;
            Shape();
            Paint(-Span, -Span, Span, Span);
        }

        /// <summary>Seconds in the oven at normal heat: the rim puffs, the cheese melts, everything browns.</summary>
        public void Cook(float bake)
        {
            Bake = pizza.bake = bake;
            _rise = Mathf.SmoothStep(0, 1, (bake - 3f) / 20f);
            _melt = Mathf.SmoothStep(0, 1, (bake - 5f) / 16f);
            Shape();
            Paint(-Span, -Span, Span, Span);
        }

        public float RadiusAt(float angle)
        {
            float f = Mathf.Repeat(angle / (Mathf.PI * 2f), 1f) * Spokes;
            int i = (int)f % Spokes;
            return Mathf.Lerp(_radius[i], _radius[(i + 1) % Spokes], f - (int)f);
        }

        public bool Holds(Vector2 p) => p.magnitude < RadiusAt(Mathf.Atan2(p.y, p.x));

        /// <summary>Hands pull the dough outward under the finger. Returns true if it tore.</summary>
        public bool Pull(Vector2 from, Vector2 to)
        {
            float d = from.magnitude;
            if (d < 0.04f || d > RadiusAt(Mathf.Atan2(from.y, from.x)) + 0.16f) return false;
            float outward = Vector2.Dot(to - from, from / d);
            if (outward <= 0f) return false;
            outward = Mathf.Min(outward, 0.08f);
            float angle = Mathf.Atan2(from.y, from.x), give = Give();
            for (int s = 0; s < Spokes; s++)
            {
                float off = Mathf.DeltaAngle(s * 360f / Spokes, angle * Mathf.Rad2Deg) * Mathf.Deg2Rad;
                _radius[s] += outward * stretch * give * Follows(s) * (0.55f * Mathf.Exp(-off * off / 0.55f) + 0.1f);
            }
            _pulled += outward;
            Relax(0.18f);
            return Settle(outward);
        }

        /// <summary>A rolling pin stretches along its own line, both ways, and flattens the rim.</summary>
        public bool Roll(Vector2 from, Vector2 to)
        {
            var move = to - from;
            float length = Mathf.Min(move.magnitude, 0.08f);
            if (length < 0.002f || from.magnitude > Mean + 0.2f) return false;
            var dir = move.normalized;
            float give = Give();
            for (int s = 0; s < Spokes; s++)
            {
                float a = s * Mathf.PI * 2f / Spokes;
                float along = Mathf.Abs(Mathf.Cos(a) * dir.x + Mathf.Sin(a) * dir.y);
                _radius[s] += length * stretch * give * Follows(s) * 0.2f * (0.25f + along * along);
            }
            _rolled += length;
            Relax(0.3f);
            return Settle(length * 0.5f);
        }

        /// <summary>A tap presses it out a little and rounds it up.</summary>
        public bool Press()
        {
            float give = Give();
            for (int s = 0; s < Spokes; s++) _radius[s] = Mathf.Lerp(_radius[s], Mean, 0.3f) + 0.028f * give;
            _pulled += 0.02f;
            return Settle(0.02f);
        }

        // dough past its size fights back
        float Give() => Mean < Natural ? 1f : Mathf.Lerp(0.25f, 0.08f, (Mean - Natural) / 0.15f);

        // a side that has run ahead of the rest stops following, so working one spot makes it lopsided, never torn
        float Follows(int s) => Mathf.Clamp01(1f - (_radius[s] - Mean - 0.03f) / 0.11f);

        /// <summary>Wider than it should be: carry on and it will give way.</summary>
        public bool Thinning => !sturdy && Mean > Natural * 1.11f;

        void Relax(float k)
        {
            var copy = (float[])_radius.Clone();
            for (int s = 0; s < Spokes; s++)
                _radius[s] = Mathf.Lerp(copy[s], (copy[(s + Spokes - 2) % Spokes] + copy[(s + 2) % Spokes]) * 0.5f, k);
        }

        bool Settle(float effort)
        {
            float max = 0f;
            for (int s = 0; s < Spokes; s++)
            {
                _radius[s] = Mathf.Min(_radius[s], 1.12f);
                max = Mathf.Max(max, _radius[s]);
            }
            Shape();
            // only dough worked well past its size tears, and only after a good deal more pulling
            bool stretched = Mean > Natural * 1.2f;
            _strain = stretched ? _strain + effort : Mathf.Max(0f, _strain - effort);
            if (sturdy || _strain < 1f || pizza.tears >= 3 || max < _tornAt + 0.08f) return false;
            _strain = 0f;
            _tornAt = max;
            pizza.tears++;
            Tear();
            return true;
        }

        void Shape()
        {
            float sum = 0f, sq = 0f;
            foreach (float r in _radius) { sum += r; sq += r * r; }
            Mean = sum / Spokes;
            pizza.radius = Mean;
            pizza.roundness = Mathf.Clamp01(1f - 2f * Mathf.Sqrt(Mathf.Max(0f, sq / Spokes - Mean * Mean)) / Mean);
            pizza.crust = Rolled ? Crust.Thin : Crust.HandTossed;

            _verts[0] = new Vector3(0f, Profile(0f), 0f);
            var uv = new Vector2[_verts.Length];
            uv[0] = new Vector2(0.5f, 0.5f);
            for (int r = 0; r < Rings; r++)
            {
                // more rings toward the edge, where the rim curves
                float u = 1f - Mathf.Pow(1f - (r + 1f) / Rings, 1.6f), h = Profile(u);
                for (int s = 0; s < Sides; s++)
                {
                    float a = s * Mathf.PI * 2f / Sides;
                    // no hand-made crust is a true circle
                    float wobble = 1f + (Look.Noise(Mathf.Cos(a) * 3f, Mathf.Sin(a) * 3f) - 0.5f) * 0.045f * u * u * u * u;
                    float d = RadiusAt(a) * u * wobble, x = Mathf.Cos(a) * d, z = Mathf.Sin(a) * d;
                    float lump = (Look.Noise(x * 7f, z * 7f) - 0.5f) * 0.0028f * (1f - u * u);
                    // the rim rises unevenly, with air bubbles that grow in the heat
                    float onRim = Mathf.Clamp01(1f - Mathf.Abs(u - 0.87f) / 0.17f);
                    float puff = (Look.Noise(x * 3.5f, z * 3.5f) - 0.5f) * 0.32f + (Look.Noise(x * 8f, z * 8f) - 0.5f) * 0.06f;
                    float bubble = Mathf.Max(0f, Look.Noise(x * 8f + 9f, z * 8f) - 0.64f) * (0.003f + _rise * 0.005f);
                    float high = h * (1f + puff * onRim * (0.55f + _rise * 0.35f)) + bubble * onRim * Mathf.Clamp01(Mean * 2f - 0.8f);
                    _verts[1 + r * Sides + s] = new Vector3(x * Metre, r == Rings - 1 ? 0.0004f : high + lump, z * Metre);
                    uv[1 + r * Sides + s] = new Vector2(x, z) / (Span * 2f) + Vector2.one * 0.5f;
                }
            }
            _mesh.vertices = _verts;
            _mesh.uv = uv;
            _mesh.RecalculateNormals();
            _mesh.RecalculateTangents();
            _mesh.RecalculateBounds();
        }

        /// <summary>Height above the board at a share u of the way to the edge. A ball at first, then flat with a rim.</summary>
        float Profile(float u)
        {
            float thick = Mathf.Clamp(0.0075f * Natural * Natural / (Mean * Mean), 0.005f, 0.045f);
            float dome = Mathf.Clamp01((0.62f - Mean) / 0.28f);
            float rim = (Rolled ? 0.25f * _rise : 0.95f + 0.75f * _rise) * Mathf.Clamp01(1f - Mathf.Abs(u - 0.89f) / 0.11f);
            float edge = Mathf.Sqrt(Mathf.Clamp01((1.001f - u) / 0.07f));
            float flat = thick * (0.9f + rim * (0.35f + 0.65f * Mathf.Clamp01(rim))) * edge * (1f + 0.15f * _rise);
            float ball = thick * 1.25f * Mathf.Sqrt(Mathf.Clamp01(1f - u * u));
            return Mathf.Lerp(flat, ball, dome);
        }

        public float HeightAt(Vector2 p)
        {
            float edge = RadiusAt(Mathf.Atan2(p.y, p.x));
            return p.magnitude < edge ? Profile(p.magnitude / edge) : 0f;
        }

        void Tear()
        {
            float a = Random.value * Mathf.PI * 2f;
            var at = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * Mean * 0.62f;
            for (int y = 0; y < Tex; y++)
                for (int x = 0; x < Tex; x++)
                {
                    var d = Point(x, y) - at;
                    float ragged = 0.05f + Look.Noise(x * 0.09f, y * 0.09f) * 0.07f;
                    if (d.x * d.x * 0.4f + d.y * d.y < ragged * ragged * 0.6f) _base[y * Tex + x] = new Color32(112, 72, 40, 40);
                }
            Paint(at.x - 0.3f, at.y - 0.3f, at.x + 0.3f, at.y + 0.3f);
        }

        static Vector2 Point(int x, int y) => new(((x + 0.5f) / Tex - 0.5f) * Span * 2f, ((y + 0.5f) / Tex - 0.5f) * Span * 2f);

        static float Sample(float[] grid, float x, float y)
        {
            float fx = (x + 1f) * 0.5f * Spread.Size - 0.5f, fy = (y + 1f) * 0.5f * Spread.Size - 0.5f;
            int i = Mathf.Clamp((int)fx, 0, Spread.Size - 2), j = Mathf.Clamp((int)fy, 0, Spread.Size - 2);
            float tx = Mathf.Clamp01(fx - i), ty = Mathf.Clamp01(fy - j);
            return Mathf.Lerp(Mathf.Lerp(grid[j * Spread.Size + i], grid[j * Spread.Size + i + 1], tx),
                              Mathf.Lerp(grid[(j + 1) * Spread.Size + i], grid[(j + 1) * Spread.Size + i + 1], tx), ty);
        }

        // noise that never changes, worked out once: repainting a baking pizza only mixes colours
        static float[] _mottle, _leopard, _blister, _pool, _patch;

        static Picture _cheesePhoto, _crustPhoto, _burntPhoto, _doughPhoto, _saucePhoto;

        static void Fields()
        {
            if (_mottle != null) return;
            _cheesePhoto = Picture.Load("cheese"); _crustPhoto = Picture.Load("crust"); _burntPhoto = Picture.Load("burnt");
            _doughPhoto = Picture.Load("dough"); _saucePhoto = Picture.Load("sauce");
            _mottle = new float[Tex * Tex]; _leopard = new float[Tex * Tex]; _blister = new float[Tex * Tex]; _pool = new float[Tex * Tex]; _patch = new float[Tex * Tex];
            for (int y = 0; y < Tex; y++)
                for (int x = 0; x < Tex; x++)
                {
                    int i = y * Tex + x;
                    float u = (float)x / Tex, v = (float)y / Tex;
                    _mottle[i] = Look.Fbm(u * 17f, v * 17f);
                    _leopard[i] = Look.Noise(u * 38f, v * 38f) * 0.68f + Look.Noise(u * 90f + 5f, v * 90f) * 0.32f;
                    _blister[i] = Look.Noise(u * 26f + 3f, v * 26f + 8f) * 0.65f + Look.Noise(u * 55f, v * 55f) * 0.35f;
                    _pool[i] = Look.Noise(u * 20f + 13f, v * 20f + 2f) * 0.7f + Look.Noise(u * 70f, v * 70f) * 0.3f;
                    _patch[i] = Look.Fbm(u * 8f + 21f, v * 8f + 4f);
                }
        }

        static float Step(float from, float to, float v) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(from, to, v));

        /// <summary>Recomposes dough, sauce and the melt under the cheese inside a box given in units.</summary>
        public void Paint(float x0, float y0, float x1, float y1)
        {
            Fields();
            int ax = Px(x0), bx = Px(x1), ay = Px(y0), by = Px(y1);
            var thin = new Color(0.72f, 0.12f, 0.035f); var deep = new Color(0.40f, 0.03f, 0.012f);
            var golden = new Color(0.86f, 0.56f, 0.21f); var amber = new Color(0.68f, 0.34f, 0.08f); var brown = new Color(0.36f, 0.155f, 0.045f);
            var scorch = new Color(0.20f, 0.085f, 0.028f); var coal = new Color(0.055f, 0.038f, 0.028f);
            var milk = new Color(0.98f, 0.93f, 0.76f); var cream = new Color(0.98f, 0.79f, 0.36f); var orange = new Color(0.86f, 0.46f, 0.09f);
            var toast = new Color(0.55f, 0.22f, 0.035f); var grease = new Color(0.86f, 0.33f, 0.05f); var umber = new Color(0.34f, 0.135f, 0.032f);
            float b = Bake, gold = Step(7f, 22f, b), dark = Step(17f, 36f, b), burnt = Step(32f, 52f, b);
            for (int y = ay; y <= by; y++)
                for (int x = ax; x <= bx; x++)
                {
                    int i = y * Tex + x;
                    var p = Point(x, y);
                    float g = _grain[i], mottle = _mottle[i];
                    Color c = _base[i];
                    if (_doughPhoto != null && c.a > 0.17f)          // tears keep their own dark patch
                    {
                        float shine = c.a;
                        c = _doughPhoto.At(p.x / 1.4f + 0.5f, p.y / 1.4f + 0.5f);
                        c.a = shine;
                    }
                    float rim = 0f, crisp = 0f;
                    if (b > 0f)
                    {
                        float edge = RadiusAt(Mathf.Atan2(p.y, p.x));
                        rim = Step(0.68f, 0.84f, p.magnitude / edge);
                        c = Color.Lerp(c, golden, Mathf.Clamp01(gold * (0.35f + rim * 0.7f) * (0.55f + mottle * 0.9f)));
                        c = Color.Lerp(c, amber, Mathf.Clamp01(gold * rim * Step(0.34f, 0.72f, mottle + dark * 0.2f)));
                        // leopard spots on the crust: few and brown at first, then many and black
                        float spot = Step(0f, 0.09f, _leopard[i] - Mathf.Lerp(0.82f, 0.56f, dark)) * rim * Step(12f, 24f, b);
                        c = Color.Lerp(c, brown, spot * 0.85f);
                        c = Color.Lerp(c, scorch, Step(0.06f, 0.14f, _leopard[i] - Mathf.Lerp(0.84f, 0.58f, dark)) * rim * dark);
                        c = Color.Lerp(c, brown, dark * 0.3f * (0.3f + rim * 0.7f));
                        if (burnt > 0f)
                        {
                            c = Color.Lerp(c, scorch, burnt * (0.5f + rim * 0.45f));
                            float black = Step(0f, 0.16f, _patch[i] + _leopard[i] * 0.55f - Mathf.Lerp(1.05f, 0.62f, burnt) + rim * 0.14f);
                            c = Color.Lerp(c, coal, black * burnt);
                            crisp = black * burnt;
                        }
                        if (_crustPhoto != null)
                        {
                            Color photo = _crustPhoto.At(p.x / 1.15f + 0.5f, p.y / 1.15f + 0.5f);
                            photo = Color.Lerp(photo, scorch, dark * 0.25f);
                            photo.a = c.a;
                            c = Color.Lerp(c, photo, gold * (0.35f + rim * 0.65f) * (1f - burnt));
                        }
                        if (_burntPhoto != null && burnt > 0f)
                        {
                            Color photo = _burntPhoto.At(p.x / 1.15f + 0.5f, p.y / 1.15f + 0.5f);
                            photo.a = c.a;
                            c = Color.Lerp(c, photo, burnt * (0.5f + rim * 0.5f));
                        }
                        c.a = Mathf.Lerp(c.a, 0.36f, gold) * (1f - crisp * 0.6f);
                    }
                    float d = Sample(pizza.sauce.depth, p.x + (g - 0.5f) * 0.09f, p.y + (Look.Noise(x * 0.08f, y * 0.08f) - 0.5f) * 0.05f);
                    float wet = Step(0.05f, 0.35f, d);
                    if (wet > 0f)
                    {
                        var red = Color.Lerp(thin, deep, Mathf.Clamp01((d - 0.6f) / 1.3f + dark * 0.55f)) * (0.78f + g * 0.3f + mottle * 0.18f);
                        if (pizza.sauceKind != SauceKind.Tomato)
                            red = (pizza.sauceKind == SauceKind.Bbq ? new Color(0.27f, 0.09f, 0.025f) : new Color(0.86f, 0.33f, 0.025f)) * (0.85f + g * 0.3f);
                        if (Look.Hash(x, y) > 0.982f) red = new Color(0.22f, 0.21f, 0.04f);      // herbs
                        if (_saucePhoto != null && pizza.sauceKind == SauceKind.Tomato)
                            red = (Color)_saucePhoto.At(p.x / 1.2f + 0.5f, p.y / 1.2f + 0.5f) * (1f - Mathf.Clamp01((d - 0.6f) / 1.3f) * 0.35f);
                        red = Color.Lerp(red, umber, dark * 0.3f);
                        red = Color.Lerp(red, coal, burnt * 0.75f);
                        red.a = 0.55f + g * 0.3f - burnt * 0.4f;
                        c = Color.Lerp(c, red, wet);
                    }
                    float ch = Sample(pizza.cheese.depth, p.x + (g - 0.5f) * 0.08f, p.y + (mottle - 0.5f) * 0.11f);
                    float raw = Mathf.Clamp01((ch - 0.15f) * 0.5f + (g - 0.5f) * 0.5f) * Mathf.Clamp01(ch * 3f) * 0.6f;
                    float molten = Step(0f, 0.34f, ch - 0.12f + (_patch[i] - 0.5f) * 0.75f) * 0.97f;
                    float cover = Mathf.Lerp(raw, molten, _melt), lump = 0f;
                    if (cover > 0f)
                    {
                        var top = Color.Lerp(milk, cream, _melt * (0.55f + mottle * 0.8f));
                        // blisters: an orange ring browning in from the middle
                        float near = _blister[i] - Mathf.Lerp(0.80f, 0.50f, Step(9f, 34f, b));
                        float ring = Step(-0.10f, 0.02f, near) * _melt, core = Step(0.02f, 0.12f, near) * _melt;
                        top = Color.Lerp(top, orange, Mathf.Clamp01(ring * (0.4f + gold * 0.6f) + dark * 0.25f));
                        top = Color.Lerp(top, toast, core * gold * 0.9f);
                        float oil = Step(0.58f, 0.70f, _pool[i]) * gold * (1f - burnt);
                        top = Color.Lerp(top, grease, oil * 0.6f);
                        top = Color.Lerp(top, orange, dark * 0.25f * (1f - core));
                        if (_cheesePhoto != null)
                        {
                            Color photo = _cheesePhoto.At(p.x / 1.5f + 0.5f, p.y / 1.5f + 0.5f);
                            float browned = Mathf.Clamp01((1f - photo.g) * 1.7f - 0.35f);      // its blisters, which also stand up
                            photo = Color.Lerp(photo, toast, dark * (0.25f + browned * 0.5f));
                            float show = _melt * Step(8f, 23f, b);
                            top = Color.Lerp(top, photo, show);
                            ring = Mathf.Lerp(ring, browned, show); core = Mathf.Lerp(core, 0f, show);
                        }
                        if (burnt > 0f)
                        {
                            top = Color.Lerp(top, umber, burnt * 0.85f);
                            top = Color.Lerp(top, coal, Mathf.Clamp01(Step(-0.02f, 0.10f, near + (_patch[i] - 0.55f) * 0.5f) * burnt));
                        }
                        top.a = Mathf.Lerp(0.42f, 0.62f + oil * 0.28f, _melt) * (1f - burnt * 0.6f);
                        c = Color.Lerp(c, top, cover);
                        lump = cover * _melt * (0.9f + mottle * 1.3f + ring * 1.1f - core * 0.5f);
                    }
                    _color[i] = c;
                    _height[i] = g * (0.3f + crisp) + (wet > 0f ? Mathf.Min(d, 2f) * 0.8f + mottle * wet * 0.8f : 0f) + lump
                        + (b > 0f ? rim * _blister[i] * _rise * 2.2f : 0f);
                }
            for (int y = ay; y <= by; y++)
                for (int x = ax; x <= bx; x++)
                    _bump[y * Tex + x] = Look.NormalAt(_height, Tex, x, y, 1.0f);
            _albedo.SetPixels32(_color); _albedo.Apply();
            _normal.SetPixels32(_bump); _normal.Apply();

            static int Px(float v) => Mathf.Clamp((int)((v / (Span * 2f) + 0.5f) * Tex), 0, Tex - 1);
        }
    }
}

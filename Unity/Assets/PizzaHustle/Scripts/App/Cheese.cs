using System.Collections.Generic;
using UnityEngine;

namespace PizzaHustle
{
    /// <summary>Shreds of mozzarella that fall from the hand and stay where they land.</summary>
    public class Shreds
    {
        const int Most = 3200;
        struct Falling { public int first; public float left, speed; }

        readonly List<Vector3> _v = new(), _n = new(), _cooked = new();
        readonly List<float> _floor = new();
        readonly Material _material;
        readonly List<Color32> _c = new();
        readonly List<Vector2> _uv = new();
        readonly List<int> _t = new();
        readonly List<Falling> _falling = new();
        readonly Mesh _mesh = new();
        int _count;
        bool _dirty;

        public Shreds(Transform parent)
        {
            _mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            _mesh.MarkDynamic();
            _material = Look.Plain(0xfff4d6, 0.5f);
            Shapes.Spawn("cheese", _mesh, _material, parent, Vector3.zero);
        }

        public void Dispose()
        {
            Object.Destroy(_material);
            Object.Destroy(_mesh);
        }

        public void Clear()
        {
            _floor.Clear(); _material.SetColor("_BaseColor", Look.Hex(0xfff4d6));
            _v.Clear(); _n.Clear(); _uv.Clear(); _t.Clear(); _falling.Clear();
            _count = 0;
            _mesh.Clear();
        }

        /// <summary>One shred, landing at p (metres) after falling from the hand.</summary>
        public void Drop(Vector3 p, float height)
        {
            if (_count >= Most) return;
            _count++;
            float yaw = Random.value * Mathf.PI * 2f, length = Random.Range(0.012f, 0.021f), width = Random.Range(0.0022f, 0.0036f);
            var along = new Vector3(Mathf.Cos(yaw), 0f, Mathf.Sin(yaw)) * length;
            var side = new Vector3(-Mathf.Sin(yaw), 0f, Mathf.Cos(yaw));
            float curl = Random.Range(-0.004f, 0.004f), arch = Random.Range(0.0005f, 0.0028f), lift = height;
            int first = _v.Count;
            for (int i = 0; i <= 4; i++)
            {
                float s = i / 4f, bend = Mathf.Sin(s * Mathf.PI);
                var c = p + along * (s - 0.5f) + side * (curl * bend) + Vector3.up * (arch * bend + lift);
                float w = width * (0.55f + bend * 0.45f);
                _v.Add(c - side * w * 0.5f); _v.Add(c + side * w * 0.5f);
                _floor.Add(p.y - height); _floor.Add(p.y - height);
                var up = new Vector3(0f, 1f, 0f) - along.normalized * (Mathf.Cos(s * Mathf.PI) * arch * 3f / length);
                _n.Add((up - side * 0.35f).normalized); _n.Add((up + side * 0.35f).normalized);
                _uv.Add(new Vector2(s, 0)); _uv.Add(new Vector2(s, 1));
            }
            for (int i = 0; i < 4; i++)
            {
                int q = first + i * 2;
                _t.Add(q); _t.Add(q + 3); _t.Add(q + 1); _t.Add(q); _t.Add(q + 2); _t.Add(q + 3);
                _t.Add(q); _t.Add(q + 1); _t.Add(q + 3); _t.Add(q); _t.Add(q + 3); _t.Add(q + 2);
            }
            _falling.Add(new Falling { first = first, left = height, speed = 0.1f });
            _dirty = true;
        }

        /// <summary>Shreds sink into the surface as they melt, leaving the pool painted on the dough.</summary>
        public void Melt(float melt, float surfaceRise)
        {
            if (_falling.Count > 0) { foreach (var f in _falling) for (int i = 0; i < 10; i++) _v[f.first + i] += Vector3.down * f.left; _falling.Clear(); }
            _cooked.Clear();
            for (int i = 0; i < _v.Count; i++)
            {
                // each shred gives way in its own time, so a half-baked pizza still shows some whole ones
                float m = Mathf.Clamp01((melt - Look.Hash(i / 10, 3) * 0.55f) / 0.45f);
                var p = _v[i];
                p.y = Mathf.Lerp(p.y + surfaceRise, _floor[i] - 0.0035f, m);
                _cooked.Add(p);
            }
            _material.SetColor("_BaseColor", Color.Lerp(Look.Hex(0xfff4d6), Look.Hex(0xf6cd70), melt));
            _mesh.SetVertices(_cooked);
            _mesh.RecalculateBounds();
        }

        public void Tick(float dt)
        {
            for (int k = _falling.Count - 1; k >= 0; k--)
            {
                var f = _falling[k];
                f.speed += 3f * dt;
                float fall = Mathf.Min(f.left, f.speed * dt);
                f.left -= fall;
                for (int i = 0; i < 10; i++) _v[f.first + i] += Vector3.down * fall;
                if (f.left <= 0f) _falling.RemoveAt(k);
                else _falling[k] = f;
                _dirty = true;
            }
            if (!_dirty) return;
            _dirty = false;
            _mesh.SetVertices(_v); _mesh.SetNormals(_n); _mesh.SetUVs(0, _uv); _mesh.SetTriangles(_t, 0);
            _mesh.RecalculateBounds();
        }
    }
}

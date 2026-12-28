using System.Collections.Generic;
using UnityEngine;

namespace PizzaHustle
{
    /// <summary>The few solids the kitchen is made of. Sizes in metres.</summary>
    public static class Shapes
    {
        public static GameObject Spawn(string name, Mesh mesh, Material material, Transform parent, Vector3 position, bool shadows = true)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = material;
            r.shadowCastingMode = shadows ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off;
            return go;
        }

        public static GameObject Box(Transform parent, Material m, Vector3 center, Vector3 size, float bevel = 0.004f) =>
            Spawn("box", RoundedBox(size, bevel), m, parent, center);

        /// <summary>A box with rounded edges, so they catch the light. UVs are in metres.</summary>
        public static Mesh RoundedBox(Vector3 size, float bevel)
        {
            bevel = Mathf.Min(bevel, Mathf.Min(size.x, Mathf.Min(size.y, size.z)) * 0.45f);
            var v = new List<Vector3>(); var n = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>();
            Vector3 half = size * 0.5f, inner = half - Vector3.one * bevel;
            for (int face = 0; face < 6; face++)
            {
                int axis = face / 2;
                float sign = face % 2 == 0 ? 1f : -1f;
                int a = (axis + 1) % 3, b = (axis + 2) % 3;
                float[] As = Steps(half[a], bevel), Bs = Steps(half[b], bevel);
                int start = v.Count;
                for (int j = 0; j < Bs.Length; j++)
                    for (int i = 0; i < As.Length; i++)
                    {
                        var p = Vector3.zero;
                        p[axis] = sign * half[axis]; p[a] = As[i]; p[b] = Bs[j];
                        var core = new Vector3(Mathf.Clamp(p.x, -inner.x, inner.x), Mathf.Clamp(p.y, -inner.y, inner.y), Mathf.Clamp(p.z, -inner.z, inner.z));
                        var dir = (p - core).normalized;
                        v.Add(core + dir * bevel); n.Add(dir);
                        uv.Add(axis == 0 ? new Vector2(p.z, p.y) : axis == 1 ? new Vector2(p.x, p.z) : new Vector2(p.x, p.y));
                    }
                for (int j = 0; j < Bs.Length - 1; j++)
                    for (int i = 0; i < As.Length - 1; i++)
                    {
                        int q = start + j * As.Length + i, w = q + As.Length;
                        if (sign > 0) t.AddRange(new[] { q, q + 1, w + 1, q, w + 1, w });
                        else t.AddRange(new[] { q, w + 1, q + 1, q, w, w + 1 });
                    }
            }
            return Make(v, n, uv, t);

            static float[] Steps(float h, float r) => new[] { -h, -h + r * 0.4f, -h + r, h - r, h - r * 0.4f, h };
        }

        /// <summary>A shape turned on a wheel: the profile is (radius, height), listed from the bottom up and over.</summary>
        public static Mesh Lathe(Vector2[] profile, int sides = 40)
        {
            var v = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>(); var n = new List<Vector3>();
            for (int k = 0; k < profile.Length - 1; k++)
            {
                Vector2 p0 = profile[k], p1 = profile[k + 1], d = (p1 - p0).normalized;
                var side = new Vector2(d.y, -d.x);
                Vector2 n0 = Soft(side, k - 1), n1 = Soft(side, k + 1);
                int start = v.Count;
                for (int s = 0; s <= sides; s++)
                {
                    float a = s / (float)sides * Mathf.PI * 2f, c = Mathf.Cos(a), sn = Mathf.Sin(a);
                    foreach (var (p, m) in new[] { (p0, n0), (p1, n1) })
                    {
                        v.Add(new Vector3(c * p.x, p.y, sn * p.x));
                        n.Add(new Vector3(c * m.x, m.y, sn * m.x).normalized);
                        uv.Add(new Vector2(s / (float)sides * 4f, p.y * 8f));
                    }
                }
                for (int s = 0; s < sides; s++)
                {
                    int q = start + s * 2;
                    t.AddRange(new[] { q, q + 1, q + 3, q, q + 3, q + 2 });
                }
            }
            return Make(v, n, uv, t);

            Vector2 Soft(Vector2 mine, int other)
            {
                if (other < 0 || other >= profile.Length - 1) return mine;
                var d = (profile[other + 1] - profile[other]).normalized;
                var theirs = new Vector2(d.y, -d.x);
                return Vector2.Dot(mine, theirs) > 0.6f ? (mine + theirs).normalized : mine;
            }
        }

        public static Mesh Make(List<Vector3> v, List<Vector3> n, List<Vector2> uv, List<int> t)
        {
            var mesh = new Mesh { indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            mesh.SetVertices(v); mesh.SetNormals(n); mesh.SetUVs(0, uv); mesh.SetTriangles(t, 0);
            mesh.RecalculateTangents();
            return mesh;
        }
    }
}

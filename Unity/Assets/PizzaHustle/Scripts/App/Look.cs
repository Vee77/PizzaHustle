using System;
using UnityEngine;

namespace PizzaHustle
{
    /// <summary>Every surface is painted in code, so there is nothing to license.</summary>
    public static class Look
    {
        public static Material Lit, Mapped, Gloss, Glow, Photo, Glass;

        /// <summary>A photographed surface (CC0, see docs/LICENSES.md): colour, bumps, metal and shine.</summary>
        public static Material Scanned(string set, Color tint, float smooth, Vector2 tile, float bump = 1f)
        {
            var m = new Material(Photo);
            m.SetTexture("_BaseMap", Resources.Load<Texture2D>($"Textures/{set}_color"));
            m.SetTexture("_BumpMap", Resources.Load<Texture2D>($"Textures/{set}_normal"));
            m.SetTexture("_MetallicGlossMap", Resources.Load<Texture2D>($"Textures/{set}_mask"));
            m.SetColor("_BaseColor", tint);
            m.SetFloat("_Smoothness", smooth);          // scales the shine stored in the mask
            m.SetFloat("_BumpScale", bump);
            m.SetTextureScale("_BaseMap", tile);
            return m;
        }

        /// <summary>Clear stuff: the colour's alpha is how much it hides; reflections stay bright.</summary>
        public static Material Clear(Color color, float smooth)
        {
            var m = new Material(Glass);
            m.SetColor("_BaseColor", color);
            m.SetFloat("_Smoothness", smooth);
            return m;
        }

        public static Color Hex(int v) => new(((v >> 16) & 255) / 255f, ((v >> 8) & 255) / 255f, (v & 255) / 255f);

        public static Material Plain(int color, float smooth, float metal = 0f)
        {
            var m = new Material(Lit);
            m.SetColor("_BaseColor", Hex(color));
            m.SetFloat("_Smoothness", smooth);
            m.SetFloat("_Metallic", metal);
            return m;
        }

        /// <summary>A photographed surface from Resources/Textures/Surfaces; null when there is none.</summary>
        public static Material Photograph(string name, float smooth, Vector2 tile)
        {
            var t = Resources.Load<Texture2D>("Textures/Surfaces/" + name);
            if (!t) return null;
            var m = new Material(Mapped);
            m.SetTexture("_BaseMap", t);
            m.SetTexture("_BumpMap", Texture2D.normalTexture);
            m.SetColor("_BaseColor", Color.white);
            m.SetFloat("_Smoothness", smooth);
            m.SetFloat("_Metallic", 0f);
            m.SetTextureScale("_BaseMap", tile);
            return m;
        }

        public static Material Emit(Color color, float power)
        {
            var m = new Material(Glow);
            m.SetColor("_BaseColor", color);
            m.SetColor("_EmissionColor", color.linear * power);
            return m;
        }

        /// <summary>A surface from two functions of (u, v): its colour and its height for the bumps.</summary>
        public static Material Painted(int size, Func<float, float, Color> color, Func<float, float, float> height, float bump, float smooth, float metal = 0f, Vector2? tile = null)
        {
            var m = new Material(Mapped);
            var albedo = new Texture2D(size, size, TextureFormat.RGBA32, true) { anisoLevel = 8 };
            var normal = new Texture2D(size, size, TextureFormat.RGBA32, true, true) { anisoLevel = 4 };
            var c = new Color32[size * size];
            var h = new float[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float u = (float)x / size, v = (float)y / size;
                    c[y * size + x] = color(u, v);
                    h[y * size + x] = height(u, v);
                }
            var n = new Color32[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                    n[y * size + x] = NormalAt(h, size, x, y, bump);
            albedo.SetPixels32(c); albedo.Apply();
            normal.SetPixels32(n); normal.Apply();
            m.SetTexture("_BaseMap", albedo);
            m.SetTexture("_BumpMap", normal);
            m.SetColor("_BaseColor", Color.white);
            m.SetFloat("_Smoothness", smooth);
            m.SetFloat("_Metallic", metal);
            if (tile.HasValue) m.SetTextureScale("_BaseMap", tile.Value);
            return m;
        }

        public static Color32 NormalAt(float[] h, int size, int x, int y, float bump)
        {
            float dx = (h[y * size + Math.Min(size - 1, x + 1)] - h[y * size + Math.Max(0, x - 1)]) * bump;
            float dy = (h[Math.Min(size - 1, y + 1) * size + x] - h[Math.Max(0, y - 1) * size + x]) * bump;
            float len = Mathf.Sqrt(dx * dx + dy * dy + 1f);
            // written to alpha and green as well, which is where URP looks on desktop and phone
            byte r = (byte)((-dx / len * 0.5f + 0.5f) * 255f), g = (byte)((-dy / len * 0.5f + 0.5f) * 255f);
            return new Color32(r, g, (byte)((1f / len * 0.5f + 0.5f) * 255f), 255);
        }

        /// <summary>Smooth noise, 0 to 1.</summary>
        public static float Noise(float x, float y) => Mathf.Clamp01(Mathf.PerlinNoise(x + 37.1f, y + 11.7f));

        public static float Fbm(float x, float y) => Noise(x, y) * 0.55f + Noise(x * 2.3f, y * 2.3f) * 0.3f + Noise(x * 5.1f, y * 5.1f) * 0.15f;

        public static float Hash(int x, int y)
        {
            uint h = (uint)(x * 374761393 + y * 668265263);
            h = (h ^ (h >> 13)) * 1274126177;
            return (h & 0xffff) / 65535f;
        }
    }
}

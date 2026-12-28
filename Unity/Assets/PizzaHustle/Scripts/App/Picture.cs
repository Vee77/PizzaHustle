using UnityEngine;

namespace PizzaHustle
{
    /// <summary>A food photograph read on the processor, mirrored at its edges so it never shows a seam.</summary>
    public class Picture
    {
        readonly Color32[] _c;
        readonly int _n;

        Picture(Texture2D t) { _c = t.GetPixels32(); _n = t.width; }

        /// <summary>Null when that picture has not been made yet: the code then paints its own.</summary>
        public static Picture Load(string name)
        {
            var t = Resources.Load<Texture2D>("Textures/Food/" + name);
            return t ? new Picture(t) : null;
        }

        public Color32 At(float u, float v)
        {
            int x = (int)(Mathf.PingPong(u, 1f) * (_n - 1)), y = (int)(Mathf.PingPong(v, 1f) * (_n - 1));
            return _c[y * _n + x];
        }
    }
}

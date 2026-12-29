using System.Collections.Generic;
using UnityEngine;

namespace PizzaHustle
{
    /// <summary>Simple drawn faces: the same customer always looks the same, the mood changes the expression.</summary>
    public static class Portraits
    {
        static readonly Dictionary<(string, Mood), Sprite> Made = new();

        // the order of the portrait sheet
        static readonly string[] Cast = { "Mrs. Alvarez", "Big Dave", "Tammy", "Coach Briggs", "The Nguyens", "Old Walt", "Keisha", "Skater Kyle", "Mr. Patel", "Brenda", "Officer Reyes", "Jimmy", "Aunt Rosa", "Trevor", "Dana", "Luis" };

        public static Sprite Face(string who, Mood mood)
        {
            if (who.StartsWith("Nino")) return Art.Get("sal");
            int i = System.Array.IndexOf(Cast, who);
            if (i >= 0) return Art.Customer(i, mood) ?? Art.Customer(i, Mood.Delighted);
            if (Made.TryGetValue((who, mood), out var s)) return s;
            int seed = 0;
            foreach (char c in who) seed = seed * 31 + c;
            var rng = new System.Random(seed);
            int[] skins = { 0xf1c9a5, 0xd9a06f, 0xa86b45, 0x7a4a2e, 0xf5d7bb }, hairs = { 0x2b1a10, 0x6b3f1a, 0xc9963a, 0x8c8c8c, 0x1a1a1c, 0x9a3b1e }, shirts = { 0x2d5d8a, 0x8e1b1b, 0x3c6e47, 0x5a4a7a, 0xb8913d };
            Color skin = Look.Hex(skins[rng.Next(skins.Length)]), hair = Look.Hex(hairs[rng.Next(hairs.Length)]), shirt = Look.Hex(shirts[rng.Next(shirts.Length)]);
            int style = rng.Next(3);
            const int n = 160;
            var t = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var ink = Look.Hex(0x1c1410);
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float u = (x + 0.5f) / n * 2f - 1f, v = (y + 0.5f) / n * 2f - 1f;
                    var c = mood == Mood.Delighted ? Look.Hex(0xf6d77e) : mood == Mood.Satisfied ? Look.Hex(0xcfe0b0) : mood == Mood.Disappointed ? Look.Hex(0xc9c3b4) : Look.Hex(0xe0a090);
                    if (new Vector2(u / 0.78f, (v + 1.02f) / 0.42f).magnitude < 1f) c = shirt;
                    if (style == 2 && new Vector2(u / 0.66f, (v - 0.02f) / 0.72f).magnitude < 1f && v > -0.55f) c = hair;
                    float head = new Vector2(u / 0.50f, (v - 0.02f) / 0.62f).magnitude;
                    if (head < 1f) c = skin;
                    if (head < 1.06f && v > 0.36f + (style == 1 ? Mathf.Abs(u) * 0.3f : Mathf.Sin(u * 7f) * 0.05f)) c = hair;
                    float ex = Mathf.Abs(u) - 0.19f;
                    if (new Vector2(ex, (v - 0.10f) * (mood == Mood.Delighted ? 2.2f : 1f)).magnitude < 0.06f) c = ink;
                    // brows tilt in as the temper rises
                    float tilt = mood >= Mood.Angry ? 0.55f : mood == Mood.Disappointed ? -0.3f : 0f;
                    if (Mathf.Abs(ex) < 0.11f && Mathf.Abs(v - 0.24f - ex * tilt) < 0.022f) c = hair * 0.7f + ink * 0.3f;
                    float curve = mood == Mood.Delighted ? 1.3f : mood == Mood.Satisfied ? 0.8f : mood == Mood.Disappointed ? -0.4f : -1.1f;
                    float mouth = -0.26f + curve * (u * u - 0.03f);
                    if (Mathf.Abs(u) < 0.22f && (Mathf.Abs(v - mouth) < 0.028f || (mood == Mood.Delighted && v > mouth && v < -0.24f))) c = ink;
                    c.a = Mathf.Clamp01((1f - new Vector2(u, v).magnitude) * 60f);
                    t.SetPixel(x, y, c);
                }
            t.Apply();
            return Made[(who, mood)] = Sprite.Create(t, new Rect(0, 0, n, n), Vector2.one * 0.5f);
        }
    }
}

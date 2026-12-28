using UnityEngine;

namespace PizzaHustle
{
    /// <summary>Steam off a baking pizza, turning to dark smoke when it burns.</summary>
    public partial class App
    {
        const int Puffs = 6;
        Transform[] _puffs;
        Material[] _puffSkins;
        float _puffTime;

        void Steam(float dt)
        {
            _puffTime += dt;
            bool looking = Stage == Stage.Oven;
            if (_puffs == null)
            {
                if (!looking || !Baking) return;
                var soft = new Texture2D(64, 64, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
                for (int y = 0; y < 64; y++)
                    for (int x = 0; x < 64; x++)
                    {
                        float d = new Vector2(x - 31.5f, y - 31.5f).magnitude / 31.5f;
                        float a = Mathf.Clamp01(1f - d) * Mathf.Clamp01(0.4f + Look.Fbm(x * 0.12f, y * 0.12f));
                        soft.SetPixel(x, y, new Color(1, 1, 1, a * a));
                    }
                soft.Apply();
                var quad = new Mesh
                {
                    vertices = new[] { new Vector3(-0.5f, -0.5f), new Vector3(0.5f, -0.5f), new Vector3(0.5f, 0.5f), new Vector3(-0.5f, 0.5f) },
                    uv = new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1) },
                    triangles = new[] { 0, 2, 1, 0, 3, 2 }
                };
                quad.RecalculateNormals();
                _puffs = new Transform[4 * Puffs];
                _puffSkins = new Material[4 * Puffs];
                for (int i = 0; i < _puffs.Length; i++)
                {
                    _puffSkins[i] = Look.Clear(Color.clear, 0f);
                    _puffSkins[i].SetTexture("_BaseMap", soft);
                    _puffs[i] = Shapes.Spawn("steam", quad, _puffSkins[i], transform, Vector3.zero, false).transform;
                }
            }
            for (int s = 0; s < 4; s++)
            {
                var pie = looking ? _slots[s] : null;
                for (int k = 0; k < Puffs; k++)
                {
                    int i = s * Puffs + k;
                    bool on = pie != null && pie.cooked > 7f;
                    _puffs[i].gameObject.SetActive(on);
                    if (!on) continue;
                    float life = (_puffTime * 0.45f + (float)k / Puffs + s * 0.13f) % 1f;
                    float burnt = Mathf.InverseLerp(36f, 48f, pie.cooked);
                    var at = _oven.Slot(s) + new Vector3(Mathf.Sin(k * 2.4f) * 0.08f + Mathf.Sin(life * 6f + k) * 0.012f, 0.02f + life * 0.09f, Mathf.Cos(k * 1.7f) * 0.07f - 0.02f);
                    _puffs[i].position = at;
                    _puffs[i].rotation = Eye.transform.rotation;
                    _puffs[i].localScale = Vector3.one * (0.04f + life * 0.07f);
                    float alpha = Mathf.Sin(life * Mathf.PI) * (0.10f + burnt * 0.4f);
                    var tone = Color.Lerp(new Color(0.9f, 0.88f, 0.85f), new Color(0.08f, 0.07f, 0.07f), burnt);
                    _puffSkins[i].SetColor("_BaseColor", new Color(tone.r, tone.g, tone.b, alpha));
                }
            }
        }
    }
}

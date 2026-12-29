using System.Collections.Generic;
using UnityEngine;

namespace PizzaHustle
{
    /// <summary>The jobs that are not pizza: wiping down, folding boxes and learning where things are.</summary>
    public partial class App
    {
        Mission _chore;
        Transform _choreRoot, _rag;
        readonly Transform[] _flaps = new Transform[4];
        GameObject _glow;
        int _count, _flap, _wants = -1;
        float _fold, _doneIn;

        bool ChoreShowsLabels => _chore != null && _chore.task == Task.Stock;
        public int ChoreProgress => _count;

        static readonly string[] StockNames = { "Mushrooms", "Sauce", "Mozzarella", "Pepperoni", "Green peppers", "Red onions", "Sausage", "Small dough", "Medium dough", "Large dough" };

        public void StartChore(Mission m)
        {
            ClearKitchen();
            _screens.Close();
            _shift = null;
            _chore = m;
            Stage = Stage.Chore;
            Bare();
            Counter();
            _choreRoot = new GameObject("chore").transform;
            _choreRoot.SetParent(transform, false);
            _count = 0; _doneIn = 0f;
            if (m.task == Task.Wipe) WipeSetup();
            else if (m.task == Task.Fold) FoldSetup();
            else NextCall();
        }

        void EndChore()
        {
            _chore = null;
            if (_choreRoot) Destroy(_choreRoot.gameObject);
            _choreRoot = null;
            if (_mess) Destroy(_mess);
            _mess = null;
            if (Kitchen.dusting) Kitchen.dusting.gameObject.SetActive(true);
            _wants = -1;
        }

        // the spills, painted onto one clear sheet over the board; the cloth rubs them out of it
        const int MessW = 768, MessH = 488;
        const float BoardW = 0.74f, BoardD = 0.47f;
        Texture2D _mess;
        Color32[] _paint;
        float _messAtStart, _messLeft;
        bool _messChanged;

        void WipeSetup()
        {
            _paint = new Color32[MessW * MessH];
            // where each one lies, measured on the approved picture of the board: kind, x, y, width, turn, strength
            (string kind, float x, float y, float w, float turn, float strength)[] spills =
            {
                ("flour", 737, 432, 380, -.13f, 1f), ("sauce", 1110, 400, 282, .19f, 1f), ("oil", 962, 545, 203, -.33f, .93f), ("sauce", 682, 640, 214, -.52f, 1f),
                ("flour", 1076, 647, 186, .48f, .84f), ("oil", 838, 691, 117, .21f, .95f), ("sauce", 1242, 521, 116, 1.24f, .96f)
            };
            foreach (var spill in spills) PaintSpill(spill.kind, spill.x, spill.y, spill.w, spill.turn, spill.strength);
            _messAtStart = 0f;
            foreach (var c in _paint) _messAtStart += c.a;
            _messLeft = _messAtStart;
            _mess = new Texture2D(MessW, MessH, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            _mess.SetPixels32(_paint);
            _mess.Apply();
            Sheet_("mess", _mess, _choreRoot, new Vector3(0f, Kitchen.BoardTop + 0.0012f, 0f), BoardW, BoardD, Color.white);

            _rag = new GameObject("rag").transform;
            _rag.SetParent(_choreRoot, false);
            var cloth = Resources.Load<Texture2D>("Textures/Wipe/cloth");
            Sheet_("shadow", cloth, _rag, new Vector3(0.007f, -0.006f, -0.009f), 0.165f, 0.124f, new Color(0f, 0f, 0f, 0.35f));
            Sheet_("cloth", cloth, _rag, Vector3.zero, 0.165f, 0.124f, Color.white).material.renderQueue += 2;
            _rag.localPosition = new Vector3(0.26f, Kitchen.BoardTop + 0.01f, -0.13f);
            Kitchen.dusting.gameObject.SetActive(false);
            _hud.Stage("Wipe it down", "Drag the cloth over every spill.");
        }

        MeshRenderer Sheet_(string name, Texture2D picture, Transform parent, Vector3 at, float wide, float deep, Color tint)
        {
            float w = wide * 0.5f, d = deep * 0.5f;
            var quad = Shapes.Make(new List<Vector3> { new(-w, 0, -d), new(w, 0, -d), new(w, 0, d), new(-w, 0, d) },
                new List<Vector3> { Vector3.up, Vector3.up, Vector3.up, Vector3.up },
                new List<Vector2> { new(0, 0), new(1, 0), new(1, 1), new(0, 1) }, new List<int> { 0, 2, 1, 0, 3, 2 });
            var skin = Look.Clear(tint, 0.05f);
            skin.SetTexture("_BaseMap", picture);
            return Shapes.Spawn(name, quad, skin, parent, at, false).GetComponent<MeshRenderer>();
        }

        void PaintSpill(string kind, float x, float y, float w, float turn, float strength)
        {
            var art = Resources.Load<Texture2D>("Textures/Wipe/" + kind);
            float cos = Mathf.Cos(turn), sin = Mathf.Sin(turn), h = w * 0.75f;
            for (int j = 0; j < MessH; j++)
                for (int i = 0; i < MessW; i++)
                {
                    // the picture was 943 by 527 across the board, with its middle at 922, 537
                    float dx = 922f + ((i + 0.5f) / MessW - 0.5f) * 943f - x, dy = 537f - ((j + 0.5f) / MessH - 0.5f) * 527f - y;
                    float u = (dx * cos + dy * sin) / w + 0.5f, v = 0.5f - (-dx * sin + dy * cos) / h;
                    if (u <= 0f || u >= 1f || v <= 0f || v >= 1f) continue;
                    Color top = art.GetPixelBilinear(u, v);
                    top.a *= strength;
                    if (top.a < 0.02f) continue;
                    Color under = _paint[j * MessW + i];
                    float a = top.a + under.a * (1f - top.a);
                    var mixed = (top * top.a + under * under.a * (1f - top.a)) / a;
                    mixed.a = a;
                    _paint[j * MessW + i] = mixed;
                }
        }

        // rubs out everything within the cloth's reach of the stroke from a to b
        void Scrub(Vector3 a, Vector3 b)
        {
            const float reach = 0.055f;
            var from = new Vector2((a.x / BoardW + 0.5f) * MessW, (a.z / BoardD + 0.5f) * MessH);
            var to = new Vector2((b.x / BoardW + 0.5f) * MessW, (b.z / BoardD + 0.5f) * MessH);
            float r = reach / BoardW * MessW;
            var line = to - from;
            int x0 = Mathf.Max(0, (int)(Mathf.Min(from.x, to.x) - r)), x1 = Mathf.Min(MessW - 1, (int)(Mathf.Max(from.x, to.x) + r) + 1);
            int y0 = Mathf.Max(0, (int)(Mathf.Min(from.y, to.y) - r)), y1 = Mathf.Min(MessH - 1, (int)(Mathf.Max(from.y, to.y) + r) + 1);
            for (int j = y0; j <= y1; j++)
                for (int i = x0; i <= x1; i++)
                {
                    int n = j * MessW + i;
                    if (_paint[n].a == 0) continue;
                    var p = new Vector2(i + 0.5f, j + 0.5f);
                    float k = line.sqrMagnitude < 0.01f ? 0f : Mathf.Clamp01(Vector2.Dot(p - from, line) / line.sqrMagnitude);
                    if ((p - from - line * k).sqrMagnitude > r * r) continue;
                    _messLeft -= _paint[n].a;
                    _paint[n].a = 0;
                    _messChanged = true;
                }
        }

        // the last few faint specks do not have to be hunted down
        int Cleaned => _messLeft <= _messAtStart * 0.015f ? 100 : (int)((1f - _messLeft / _messAtStart) * 100f);

        void FoldSetup()
        {
            Materials();
            BlankBox();
            _hud.Stage("Fold boxes", "Tap the box to fold up the glowing side.");
        }

        void BlankBox()
        {
            foreach (var f in _flaps) if (f) Destroy(f.parent.gameObject);
            var root = new GameObject("blank").transform;
            root.SetParent(_choreRoot, false);
            root.localPosition = new Vector3(0f, Kitchen.BoardTop + 0.001f, -0.01f);
            const float h = 0.10f, tall = 0.04f;
            Shapes.Box(root, _cardboard, Vector3.zero, new Vector3(h * 2f, 0.002f, h * 2f), 0.0008f);
            // left, right, front, then the back with the lid on it
            Vector3[] hinge = { new(-h, 0, 0), new(h, 0, 0), new(0, 0, -h), new(0, 0, h) };
            for (int i = 0; i < 4; i++)
            {
                var pivot = new GameObject("flap").transform;
                pivot.SetParent(root, false);
                pivot.localPosition = hinge[i];
                float deep = i == 3 ? h * 2f : tall;
                var size = i < 2 ? new Vector3(deep, 0.002f, h * 2f) : new Vector3(h * 2f, 0.002f, deep);
                var away = i == 0 ? Vector3.left : i == 1 ? Vector3.right : i == 2 ? Vector3.back : Vector3.forward;
                Shapes.Box(pivot, _cardboard, away * deep * 0.5f, size, 0.0008f);
                _flaps[i] = pivot;
            }
            _flap = 0; _fold = 0f;
            Highlight();
        }

        void Highlight()
        {
            if (_glow) Destroy(_glow);
            if (_flap > 3) return;
            var away = _flap == 0 ? Vector3.left : _flap == 1 ? Vector3.right : _flap == 2 ? Vector3.back : Vector3.forward;
            float deep = _flap == 3 ? 0.20f : 0.04f;
            var size = _flap < 2 ? new Vector3(0.006f, 0.003f, 0.2f) : new Vector3(0.2f, 0.003f, 0.006f);
            _glow = Shapes.Box(_flaps[_flap], Look.Emit(new Color(1f, 0.75f, 0.2f), 1.8f), away * deep, size, 0.001f);
        }

        /// <summary>Folds the next side of the box.</summary>
        public void FoldNext()
        {
            if (_chore == null || _chore.task != Task.Fold || _flap > 3 || _doneIn > 0f) return;
            var turn = _flap == 0 ? Quaternion.Euler(0, 0, -90) : _flap == 1 ? Quaternion.Euler(0, 0, 90) : _flap == 2 ? Quaternion.Euler(90, 0, 0) : Quaternion.Euler(-90, 0, 0);
            _flaps[_flap].localRotation = turn;
            _sound.Play(Sfx.Cardboard);
            _flap++;
            Highlight();
            if (_flap < 4) return;
            // finished: onto the stack at the side
            var done = Shapes.Box(_choreRoot, _cardboard, new Vector3(0.27f, Kitchen.BoardTop + 0.02f + _count * 0.026f, 0.05f), new Vector3(0.16f, 0.024f, 0.16f), 0.002f);
            done.transform.localRotation = Quaternion.Euler(0, Random.Range(-6f, 6f), 0);
            _count++;
            _fold = 0.6f;
        }

        void NextCall()
        {
            int next = _rng.Next(StockNames.Length);
            if (next == _wants) next = (next + 1) % StockNames.Length;
            _wants = next;
            _hud.Stage("Learn the station", $"Nino: \"{StockNames[_wants]}!\"  Tap it.");
        }

        public int Wanted => _wants;

        /// <summary>The player points at a pan (0-6) or a dough tray (7-9).</summary>
        public void PointAt(int which)
        {
            if (_chore == null || _chore.task != Task.Stock || _doneIn > 0f) return;
            if (which != _wants) { _sound.Play(Sfx.Bad); _hud.Hint($"That's {StockNames[which].ToLowerInvariant()}. Nino wants {StockNames[_wants].ToLowerInvariant()}."); return; }
            _sound.Play(Sfx.Ding);
            _count++;
            if (_count < _chore.target) NextCall();
        }

        void ChorePress(Ray ray)
        {
            if (_chore == null) return;
            if (_chore.task == Task.Fold) { if (Near(ray, new Vector3(0f, Kitchen.BoardTop, -0.01f), 0.2f)) FoldNext(); }
            else if (_chore.task == Task.Stock)
            {
                for (int i = 0; i < 7; i++)
                    if (Near(ray, Kitchen.labels[i].at + new Vector3(0, 0.01f, 0.08f), 0.085f)) { PointAt(i); return; }
                for (int i = 0; i < 3; i++)
                    if (Near(ray, Kitchen.balls[i].position + Vector3.up * 0.02f, 0.045f + i * 0.015f)) { PointAt(7 + i); return; }
            }
        }

        void ChoreDrag(Vector2 from, Vector2 to)
        {
            if (_chore == null || _chore.task != Task.Wipe) return;
            var a = new Vector3(from.x, 0, from.y) * Dough.Metre;
            var b = new Vector3(to.x, 0, to.y) * Dough.Metre;
            Scrub(a, b);
            _sound.Wet = Mathf.Clamp01((b - a).magnitude * 60f);
        }

        void ChoreFrame(float dt, bool down, Vector3 hit)
        {
            if (Stage != Stage.Chore || _chore == null) return;
            if (_chore.task == Task.Wipe)
            {
                if (down) _rag.position = new Vector3(hit.x, Kitchen.BoardTop + 0.012f, hit.z);
                if (_messChanged) { _messChanged = false; _mess.SetPixels32(_paint); _mess.Apply(); }
                _count = Cleaned;
                _hud.Size($"{_count}% clean");
            }
            else if (_chore.task == Task.Fold)
            {
                _hud.Size($"{_count} of {_chore.target} folded");
                if (_fold > 0f) { _fold -= dt; if (_fold <= 0f && _count < _chore.target) BlankBox(); }
            }
            else _hud.Size($"{_count} of {_chore.target}");

            bool finished = _chore.task == Task.Wipe ? _count >= 100 : _count >= _chore.target;
            if (!finished) return;
            if (_doneIn == 0f) { _sound.Play(Sfx.Good); _hud.Stage("Nice work", ""); }
            _doneIn += dt;
            if (_doneIn < 1.1f) return;
            var m = _chore;
            EndChore();
            CompleteJob(m);
        }
    }
}

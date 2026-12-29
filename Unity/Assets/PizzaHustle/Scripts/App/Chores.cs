using System.Collections.Generic;
using UnityEngine;

namespace PizzaHustle
{
    /// <summary>The jobs that are not pizza: wiping down, folding boxes and learning where things are.</summary>
    public partial class App
    {
        Mission _chore;
        Transform _choreRoot, _rag;
        readonly List<Transform> _spots = new();
        readonly Transform[] _flaps = new Transform[4];
        GameObject _glow;
        int _count, _flap, _wants = -1, _spotsAtStart;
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
            _spots.Clear();
            _wants = -1;
        }

        void WipeSetup()
        {
            var rng = new System.Random(9);
            float R(float a) => ((float)rng.NextDouble() * 2f - 1f) * a;
            var sauce = Look.Plain(0x8a1a0c, 0.85f);
            var flour = Look.Plain(0xf5efdd, 0.1f);
            var grease = Look.Plain(0x7a5a16, 0.9f);
            var disc = Shapes.Lathe(new[] { new Vector2(1f, 0f), new Vector2(0.8f, 0.0016f), new Vector2(0.0001f, 0.002f) }, 14);
            for (int i = 0; i < 46; i++)
            {
                var t = Shapes.Spawn("spot", disc, i % 3 == 0 ? flour : i % 3 == 1 ? sauce : grease, _choreRoot, new Vector3(R(0.34f), Kitchen.BoardTop + 0.0004f, R(0.19f)), false).transform;
                float size = 0.008f + (float)rng.NextDouble() * 0.022f;
                t.localScale = new Vector3(size, 1f, size * (0.6f + (float)rng.NextDouble() * 0.6f));
                t.localRotation = Quaternion.Euler(0, R(180f), 0);
                _spots.Add(t);
            }
            _spotsAtStart = _spots.Count;
            _rag = new GameObject("rag").transform;
            _rag.SetParent(_choreRoot, false);
            var cloth = Look.Plain(0xdfe6ea, 0.1f);
            Shapes.Box(_rag, cloth, Vector3.zero, new Vector3(0.10f, 0.012f, 0.08f), 0.005f);
            Shapes.Box(_rag, Look.Plain(0x2d5d8a, 0.1f), new Vector3(0, 0.0065f, 0), new Vector3(0.102f, 0.002f, 0.014f), 0.0006f);
            _rag.localPosition = new Vector3(0.30f, Kitchen.BoardTop + 0.01f, -0.16f);
            _hud.Stage("Wipe it down", "Drag the cloth over every spill.");
        }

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
            for (int i = _spots.Count - 1; i >= 0; i--)
            {
                var p = new Vector3(_spots[i].localPosition.x, 0, _spots[i].localPosition.z);
                var line = b - a;
                float k = line.sqrMagnitude < 1e-6f ? 0f : Mathf.Clamp01(Vector3.Dot(p - a, line) / line.sqrMagnitude);
                if ((p - a - line * k).magnitude > 0.055f) continue;
                Destroy(_spots[i].gameObject);
                _spots.RemoveAt(i);
                _count++;
            }
            _sound.Wet = Mathf.Clamp01((b - a).magnitude * 60f);
        }

        void ChoreFrame(float dt, bool down, Vector3 hit)
        {
            if (Stage != Stage.Chore || _chore == null) return;
            if (_chore.task == Task.Wipe)
            {
                if (down) _rag.position = new Vector3(hit.x, Kitchen.BoardTop + 0.012f, hit.z);
                _hud.Size($"{(_spotsAtStart - _spots.Count) * 100 / _spotsAtStart}% clean");
            }
            else if (_chore.task == Task.Fold)
            {
                _hud.Size($"{_count} of {_chore.target} folded");
                if (_fold > 0f) { _fold -= dt; if (_fold <= 0f && _count < _chore.target) BlankBox(); }
            }
            else _hud.Size($"{_count} of {_chore.target}");

            bool finished = _chore.task == Task.Wipe ? _spots.Count == 0 : _count >= _chore.target;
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

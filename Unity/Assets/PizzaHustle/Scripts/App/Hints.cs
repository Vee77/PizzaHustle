using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PizzaHustle
{
    /// <summary>A hand over the pizza showing what to do, for someone new. It goes the moment the pizza is touched.</summary>
    public partial class App
    {
        const int HintPizzas = 5;            // after this many served, the hands have done their job
        const float HintFps = 12f, HintGap = 0.5f;

        readonly Dictionary<string, Texture2D[]> _hintArt = new();
        RawImage _hand;
        object _handFor;
        Stage _handStage;
        float _handTime;
        bool _handTouched;

        public bool HintShowing => _hand != null && _hand.gameObject.activeSelf;

        Texture2D[] Frames(string name)
        {
            if (_hintArt.TryGetValue(name, out var found)) return found;
            var list = new List<Texture2D>();
            for (int i = 1; ; i++)
            {
                var t = Resources.Load<Texture2D>($"UI/Hints/{name}_{i:00}");
                if (t == null) break;
                list.Add(t);
            }
            return _hintArt[name] = list.ToArray();
        }

        void HintFrame(float dt, bool touching)
        {
            var pie = Stage == Stage.Cut ? _shown : _current;
            if (pie != _handFor || Stage != _handStage) { _handFor = pie; _handStage = Stage; _handTouched = false; _handTime = 0f; }
            if (touching) _handTouched = true;
            bool wanted = pie != null && !_screens.Open && !_moving && !_handTouched && _save.orders < HintPizzas
                && (Stage == Stage.Stretch && !_pinMode || Stage == Stage.Sauce || Stage == Stage.Cheese || Stage == Stage.Cut);
            if (!wanted) { if (_hand != null) _hand.gameObject.SetActive(false); return; }

            _handTime += dt;
            string name = Stage == Stage.Sauce ? "sauce" : Stage == Stage.Cheese ? "cheese" : Stage == Stage.Cut ? "cut" : "stretch";
            var frames = Frames(name);
            if (frames.Length == 0) return;
            float loop = frames.Length / HintFps + HintGap;
            // dough can be pulled or tapped, so the two take turns
            if (Stage == Stage.Stretch && (int)(_handTime / loop) % 2 == 1) { name = "tap"; frames = Frames(name); }
            int frame = (int)(_handTime % loop * HintFps);

            if (_hand == null)
            {
                var canvas = new GameObject("hints").AddComponent<Canvas>();
                canvas.transform.SetParent(transform, false);
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                canvas.sortingOrder = 5;
                _hand = new GameObject("hand").AddComponent<RawImage>();
                _hand.transform.SetParent(canvas.transform, false);
                _hand.raycastTarget = false;
                _hand.rectTransform.anchorMin = _hand.rectTransform.anchorMax = Vector2.zero;
            }
            _hand.gameObject.SetActive(frame < frames.Length);
            if (frame >= frames.Length) return;
            _hand.texture = frames[frame];

            var centre = new Vector3(0f, Kitchen.BoardTop + 0.01f, 0f);
            Vector2 at = Eye.WorldToScreenPoint(centre);
            float across = 2f * Vector2.Distance(at, Eye.WorldToScreenPoint(centre + Vector3.right * (Mathf.Max(pie.dough.pizza.radius, Menu.Radius(pie.order.size)) * Dough.Metre)));
            float size = across * (name == "cut" ? 1.33f : 1f);
            // the pictures are not all centred on their own starting point
            if (name == "stretch") at += new Vector2(25f, 22f) * size / 512f;
            if (name == "tap") at += new Vector2(0f, -42f) * size / 512f;
            _hand.rectTransform.sizeDelta = new Vector2(size, size);
            _hand.rectTransform.anchoredPosition = at;
        }
    }
}

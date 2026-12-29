using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PizzaHustle
{
    /// <summary>After the oven: takeout goes in its box and is cut there, dine-in is cut on the board and trayed; then handing over and what the customer says.</summary>
    public partial class App
    {
        Transform _cutter, _aim, _box, _lid, _cup, _label;
        readonly List<GameObject> _grooves = new();
        Material _groove, _cardboard, _inkRed;
        bool _closing;
        Vector2 _cutFrom, _cutTo;
        bool _cutting;

        Pizza Out => _shown.dough.pizza;

        /// <summary>A baked pizza is out, waiting for its box or the wheel.</summary>
        public bool OffTheOven => Stage == Stage.Cut || Stage == Stage.Box;

        void FinishStage()
        {
            if (_shown == null) return;
            bool takeout = !_shown.order.dineIn;
            if (!Out.boxed) { if (takeout) BoxStage(); else CutStage(); }
            else if (takeout && !Out.plated) CutStage();
            else BoxStage();
        }

        void Finish(Stage stage)
        {
            Stage = stage;
            Counter();
            Half(false);
            _hud.Card(null);
            _hud.Strip();
            _hud.Size("");
            _hud.Ticket(_shown.order.Ticket());
            if (_current != null) _current.dough.body.SetActive(false);
            _shown.dough.body.SetActive(true);
            _shown.At.position = new Vector3(0f, Kitchen.BoardTop, 0f);
        }

        public void CutStage()
        {
            Finish(Stage.Cut);
            var o = _shown.order;
            string how = o.cut == CutStyle.Squares ? "Drag straight across: two cuts each way makes nine squares." : "Drag straight across the pizza, through the middle.";
            _hud.Stage("Slice the pizza", _squeezed ? "That box is too small. Change it before you cut." : Out.boxed ? "Slice it, add a sauce cup if asked, stick the ticket on." : how);
            CutButtons();
            SliceWords();
        }

        // a takeout box is sliced, finished and handed over from this one screen.
        // Nothing to undo until there is a cut, and no changing boxes once there is one.
        void CutButtons()
        {
            var list = new List<(string, System.Action)>();
            if (Out.cuts.Count > 0) list.Add(("Undo cut", UndoCut));
            else if (Out.boxed) list.Add(("Change box", ChangeBox));
            if (!Out.boxed) list.Add(("Plate it", BoxStage));
            else
            {
                list.Add((Out.sauceCup ? "Remove sauce cup" : "Add sauce cup", AddCup));
                list.Add((Out.ticketOn ? "Ticket is on" : "Stick ticket on", StickTicket));
                list.Add(("Hand it over", HandOver));
            }
            // red means go: not until the pizza has been cut
            bool cut = Out.cuts.Count > 0;
            _hud.Buttons(cut, list.ToArray());
            if (!_squeezed) _hud.Hint(!cut ? (_shown.order.cut == CutStyle.Squares ? "Drag across to slice it: two cuts each way makes nine squares." : "Drag across the pizza, through the middle, to slice it.") : Out.boxed ? "Add a sauce cup if asked, stick the ticket on, hand it over." : "Keep slicing, then plate it.");
        }

        bool BoxInHand => Stage == Stage.Box || Stage == Stage.Cut;

        void SliceWords()
        {
            int made = Out.cuts.Count == 0 ? 1 : Quality.Slices(Out);
            _hud.Size($"{(made == 1 ? "Uncut" : made + " pieces")}  ·  ticket wants {_shown.order.slices}");
        }

        void CutDrag(Vector2 from, Vector2 to)
        {
            _cutting = true;
            _cutFrom = from; _cutTo = to;
        }

        void CutRelease(Vector2 from, Vector2 to)
        {
            _cutting = false;
            AddCut(from, to);
        }

        // a crammed pizza is drawn smaller than it is, and so are its cuts
        float Fitted => _squeezed ? _squeezed.localScale.x : 1f;

        void ChangeBox()
        {
            Unpack();
            BoxStage();
        }

        /// <summary>A straight cut along the stroke, if it went far enough across the pizza.</summary>
        public void AddCut(Vector2 from, Vector2 to)
        {
            if (Stage != Stage.Cut || _closing || _shown == null || Out.cuts.Count >= 10) return;
            from /= Fitted; to /= Fitted;
            var dir = to - from;
            float r = Out.radius;
            if (dir.magnitude < r * 0.9f) { if (dir.magnitude > 0.1f) _hud.Hint("Longer stroke: cut all the way across."); return; }
            dir.Normalize();
            var n = new Vector2(-dir.y, dir.x);
            float offset = Vector2.Dot(n, from);
            if (Mathf.Abs(offset) > r * 0.8f) return;
            if (Mathf.Abs(offset) < (_perks.snapCuts ? 0.14f : 0.035f) * r) offset = 0f;
            Out.cuts.Add(new Cut { nx = n.x, ny = n.y, offset = offset });
            Score(n, dir, offset);
            _sound.Play(Sfx.Cut);
            CutButtons();
            SliceWords();
        }

        // the groove the wheel leaves, following the hills of the cheese
        void Score(Vector2 n, Vector2 dir, float offset)
        {
            if (!_groove) _groove = Look.Plain(0x4a1c06, 0.5f);
            var root = new GameObject("cut");
            root.transform.SetParent(_shown.At, false);
            root.transform.localScale = new Vector3(Fitted, 1f, Fitted);
            var mid = n * offset;
            float half = Mathf.Sqrt(Mathf.Max(0f, Out.radius * Out.radius * 1.04f - offset * offset));
            const int parts = 34;
            for (int i = 0; i < parts; i++)
            {
                var p = mid + dir * Mathf.Lerp(-half, half, (i + 0.5f) / parts);
                if (!_shown.dough.Holds(p)) continue;
                var piece = Shapes.Box(root.transform, _groove, new Vector3(p.x * Dough.Metre, _shown.dough.HeightAt(p) + 0.0065f, p.y * Dough.Metre),
                    new Vector3(half * 2f * Dough.Metre / parts * 1.15f, 0.0014f, 0.0028f), 0.0005f);
                piece.transform.localRotation = Quaternion.Euler(0, -Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg, 0);
            }
            _grooves.Add(root);
        }

        public void UndoCut()
        {
            if (Stage != Stage.Cut || Out.cuts.Count == 0) return;
            Out.cuts.RemoveAt(Out.cuts.Count - 1);
            Destroy(_grooves[_grooves.Count - 1]);
            _grooves.RemoveAt(_grooves.Count - 1);
            CutButtons();
            SliceWords();
        }

        // ---- the box ----

        public void BoxStage()
        {
            // a boxed takeout has no second screen
            if (_shown != null && Out.boxed && !Out.plated && !_shown.order.dineIn) { CutStage(); return; }
            Finish(Stage.Box);
            _cutting = false;
            BoxButtons();
        }

        void BoxButtons()
        {
            var pizza = Out;
            if (!pizza.boxed)
            {
                string size = _shown.order.size.ToString().ToLowerInvariant();
                _hud.Stage(_shown.order.dineIn ? "Plate it up" : $"Box the {size}", _shown.order.dineIn ? "Dine-in goes on a tray." : $"This one is a {size}: pick a {size} box, then slice it.");
                _hud.Size($"Order #{_shown.order.number}  ·  {_shown.order.customer}");
                var choices = new List<(string, System.Action)> { ("Serving tray", () => Package(PizzaSize.Large, true)), ("Large box", () => Package(PizzaSize.Large, false)),
                    ("Medium box", () => Package(PizzaSize.Medium, false)), ("Small box", () => Package(PizzaSize.Small, false)) };
                if (_shown.order.dineIn) choices.Insert(0, ("Back to slicing", CutStage));
                _hud.Buttons(choices.ToArray());
                return;
            }
            _hud.Stage("Finish the order", pizza.plated ? "Add anything extra, then take it out to the table."
                : pizza.box < _shown.order.size ? $"That box is too small for a {_shown.order.size.ToString().ToLowerInvariant()}. It's squashed in!"
                : "Sauce cup if asked, stick the ticket on, hand it over.");
            var list = new List<(string, System.Action)> { ("Change packaging", Unpack), (pizza.sauceCup ? "Remove sauce cup" : "Add sauce cup", AddCup) };
            if (!pizza.plated) list.Add((pizza.ticketOn ? "Ticket is on" : "Stick ticket on", StickTicket));
            list.Add((pizza.plated ? "Serve it" : "Hand it over", HandOver));
            _hud.Buttons(list.ToArray());
        }

        void Materials()
        {
            if (_cardboard) return;
            _cardboard = Look.Painted(256, (u, v) => Color.Lerp(Look.Hex(0xb98e58), Look.Hex(0xc9a06c), Look.Fbm(u * 10f, v * 10f)), (u, v) => Look.Noise(u * 80f, v * 80f), 0.15f, 0.08f);
            _inkRed = Look.Plain(0x9a1c14, 0.3f);
        }

        /// <summary>Puts the pizza in a box of the given size, or on a tray.</summary>
        public void Package(PizzaSize size, bool tray)
        {
            if (Stage != Stage.Box || _shown == null) return;
            Materials();
            Unpacked();
            var pizza = Out;
            pizza.boxed = true; pizza.box = size; pizza.plated = tray;
            float half = Menu.Radius(size) * Dough.Metre + 0.012f;
            _box = new GameObject("box").transform;
            _box.SetParent(transform, false);
            _box.localPosition = new Vector3(0f, Kitchen.BoardTop, 0f);
            if (tray)
            {
                var steel = Look.Plain(0xc4c7cc, 0.7f, 0.9f);
                float r = pizza.radius * Dough.Metre + 0.025f;
                Shapes.Spawn("tray", Shapes.Lathe(new[] { new Vector2(r, 0f), new Vector2(r + 0.012f, 0.008f), new Vector2(r + 0.006f, 0.009f), new Vector2(r - 0.004f, 0.002f), new Vector2(0.0001f, 0.002f) }, 64), steel, _box, Vector3.zero);
            }
            else
            {
                // too small a box crams the pizza in
                float fit = Menu.Radius(size) / pizza.radius;
                if (size < _shown.order.size && fit < 0.98f)
                {
                    _squeezed = _shown.dough.body.transform;
                    _squeezed.localScale = new Vector3(fit, 1f, fit);
                    _sound.Slap();
                }
                Shapes.Box(_box, _cardboard, new Vector3(0, 0.0005f, 0), new Vector3(half * 2f, 0.002f, half * 2f), 0.0008f);
                foreach (int s in new[] { -1, 1 })
                {
                    Shapes.Box(_box, _cardboard, new Vector3(s * half, 0.012f, 0), new Vector3(0.004f, 0.024f, half * 2f), 0.0012f);
                    Shapes.Box(_box, _cardboard, new Vector3(0, 0.012f, s * half), new Vector3(half * 2f, 0.024f, 0.004f), 0.0012f);
                }
                _lid = new GameObject("lid").transform;
                _lid.SetParent(_box, false);
                _lid.localPosition = new Vector3(0f, 0.026f, half);
                Shapes.Box(_lid, _cardboard, new Vector3(0, 0, -half), new Vector3(half * 2f, 0.003f, half * 2f), 0.001f);
                LidPrint(half);
                string name = _save.ownsShop && _save.decor.Contains("boxes") ? _save.shopName.ToUpperInvariant() : "";
                var print = new GameObject("print").transform;
                print.SetParent(_lid, false);
                print.localPosition = new Vector3(0, -0.0022f, -half);      // the underside shows while the lid stands open
                print.localRotation = Quaternion.Euler(-90, 0, 0);
                Props.Print(print, name, Vector3.zero, half * 0.028f, new Color(0.6f, 0.1f, 0.07f));
                _lid.localRotation = Quaternion.Euler(108f, 0, 0);          // standing open behind
            }
            _sound.Play(Sfx.Cardboard);
            if (!_shown.order.dineIn && pizza.cuts.Count == 0) CutStage(); else BoxButtons();
        }

        // the printed face of the lid, seen once it is shut: the far side of the picture at the far side of the box
        void LidPrint(float half)
        {
            var ink = Look.Photograph("boxlid", 0.08f, Vector2.one);
            if (!ink) return;
            float r = half - 0.001f;
            var v = new List<Vector3> { new(-r, 0, -r), new(r, 0, -r), new(r, 0, r), new(-r, 0, r) };
            var n = new List<Vector3> { Vector3.up, Vector3.up, Vector3.up, Vector3.up };
            var uv = new List<Vector2> { new(0, 0), new(1, 0), new(1, 1), new(0, 1) };
            var quad = Shapes.Make(v, n, uv, new List<int> { 0, 2, 1, 0, 3, 2 });
            quad.RecalculateTangents();
            Shapes.Spawn("lid print", quad, ink, _lid, new Vector3(0, 0.0019f, -half));
        }

        void Unpack()
        {
            var pizza = Out;
            pizza.boxed = pizza.plated = pizza.ticketOn = pizza.sauceCup = false;
            Unpacked();
            BoxButtons();
        }

        Transform _squeezed;

        void Unpacked()
        {
            if (_squeezed) _squeezed.localScale = Vector3.one;
            _squeezed = null;
            if (_box) Destroy(_box.gameObject);
            if (_cup) Destroy(_cup.gameObject);
            if (_label) Destroy(_label.gameObject);
            _box = _lid = _cup = _label = null;
        }

        public void AddCup()
        {
            if (!BoxInHand || _closing || !Out.boxed) return;
            Out.sauceCup = !Out.sauceCup;
            if (_cup) Destroy(_cup.gameObject);
            if (Out.sauceCup)
            {
                _cup = new GameObject("cup").transform;
                _cup.SetParent(transform, false);
                _cup.localPosition = new Vector3(0.25f, Kitchen.BoardTop, -0.11f);
                Shapes.Spawn("cup", Shapes.Lathe(new[] { new Vector2(0.018f, 0f), new Vector2(0.027f, 0.03f), new Vector2(0.025f, 0.031f), new Vector2(0.0001f, 0.02f) }, 28), Look.Plain(0xf2efe6, 0.6f), _cup, Vector3.zero);
                Shapes.Spawn("sauce", Shapes.Lathe(new[] { new Vector2(0.023f, 0.022f), new Vector2(0.0001f, 0.026f) }, 28), Look.Plain(0xa31d0f, 0.8f), _cup, Vector3.zero);
                _sound.Thumps++;
            }
            if (Stage == Stage.Cut) CutButtons(); else BoxButtons();
        }

        public void StickTicket()
        {
            if (!BoxInHand || _closing || !Out.boxed || Out.plated || Out.ticketOn) return;
            Out.ticketOn = true;
            float half = Menu.Radius(Out.box) * Dough.Metre + 0.012f;
            _label = new GameObject("ticket slip").transform;
            _label.SetParent(transform, false);
            _label.localPosition = new Vector3(0f, Kitchen.BoardTop + 0.026f, -half - 0.004f);
            Shapes.Box(_label, Look.Plain(0xf4e7c8, 0.2f), Vector3.zero, new Vector3(0.07f, 0.004f, 0.03f), 0.001f);
            var words = new GameObject("words").transform;
            words.SetParent(_label, false);
            words.localPosition = new Vector3(0, 0.0026f, 0);
            words.localRotation = Quaternion.Euler(90, 0, 0);
            Props.Print(words, "#" + _shown.order.number, Vector3.zero, 0.0022f, Color.black);
            _sound.Play(Sfx.Print);
            if (Stage == Stage.Cut) CutButtons(); else BoxButtons();
        }

        public void HandOver()
        {
            if (BoxInHand && Out.boxed && !_closing) StartCoroutine(Hand());
        }

        IEnumerator Hand()
        {
            _closing = true;
            _moving = true;
            _hud.Buttons();
            if (_lid)
            {
                _sound.Play(Sfx.Cardboard);
                for (float t = 0; t < 1f; t += Time.deltaTime * 2.5f)
                {
                    _lid.localRotation = Quaternion.Euler(Mathf.Lerp(108f, 0f, t * t), 0, 0);
                    yield return null;
                }
                _lid.localRotation = Quaternion.identity;
                _shown.dough.body.SetActive(false);
                yield return new WaitForSeconds(0.35f);
            }
            _closing = false;
            _moving = false;
            Report();
        }

        /// <summary>Judges, pays and shows what the customer thought of it.</summary>
        void Report()
        {
            var pie = _shown;
            var served = _shift.Serve(_save, pie.ticket, pie.dough.pizza, new Forgive { bake = _perks.bakeForgive, slice = _perks.sliceForgive }, _perks.tips);
            pie.served = true;
            var earned = Achievements.Check(_save);
            Keep();
            Stage = Stage.Report;
            var o = pie.order;
            var slip = new Hud.Slip
            {
                name = o.customer, order = $"Order #{o.number}", line = served.line, mood = served.mood.ToString().ToUpperInvariant(),
                face = Portraits.Face(o.customer, served.mood), score = served.score.total, grade = served.score.rating.ToString().ToUpperInvariant(),
                feedback = served.score.feedback.Count > 0 ? served.score.feedback[0] : "",
                refused = served.mood == Mood.Refused,
                sale = Career.Money(served.price), tip = Career.Money(served.tip), xp = served.xp,
            };
            foreach (var row in served.score.rows) slip.rows.Add((row.part, row.percent));
            if (served.extra > 0) slip.bonuses.Add($"Sauce cup and ticket  +{Career.Money(served.extra)} tip");
            foreach (var a in earned) slip.bonuses.Add($"★ {a.name}  +{Career.Money(a.rewardCents)}");
            _hud.Size("");
            _hud.Stage("", "");
            _sound.Play(served.mood <= Mood.Satisfied ? Sfx.Register : Sfx.Bad);
            if (served.score.rating == Rating.Perfect) _sound.Play(Sfx.Good);
            var next = _rack.Count > 0 ? ("Slice the next one", (System.Action)(() => { ClearFinishing(); Resume(); }))
                : _current != null ? ("Back to prep", () => { ClearFinishing(); Resume(); })
                : _shift.Next() != null ? ("Next order", () => { ClearFinishing(); NewOrder(); })
                : Baking ? ("To the oven", () => { ClearFinishing(); ShowOven(); })
                : ("Clock out", ClockOut);
            _hud.Buttons();
            _hud.Card(slip, next.Item1, next.Item2);
        }

        void ClearFinishing()
        {
            Unpacked();
            foreach (var g in _grooves) if (g) Destroy(g);
            _grooves.Clear();
            _closing = false;
            _cutting = false;
            if (_cutter) _cutter.gameObject.SetActive(false);
            if (_aim) _aim.gameObject.SetActive(false);
            if (_shown != null && _shown.served) Drop(ref _shown);
        }

        // the wheel rides under the finger, with a faint line showing where the cut will fall
        void FinishingFrame(bool down, Vector3 hit)
        {
            bool cutting = Stage == Stage.Cut && down && _cutting;
            if (!_cutter)
            {
                if (!cutting) return;
                _cutter = new GameObject("cutter").transform;
                _cutter.SetParent(transform, false);
                var steel = Look.Plain(0xd0d3d8, 0.8f, 0.95f);
                var wheel = Shapes.Spawn("wheel", Shapes.Lathe(new[] { new Vector2(0.0001f, -0.002f), new Vector2(0.038f, 0f), new Vector2(0.0001f, 0.002f) }, 40), steel, _cutter, new Vector3(0, 0.038f, 0));
                wheel.transform.localRotation = Quaternion.Euler(90, 0, 0);
                var wood = Look.Plain(0x3a1c10, 0.5f);
                var grip = Shapes.Box(_cutter, wood, new Vector3(-0.062f, 0.085f, 0), new Vector3(0.10f, 0.022f, 0.022f), 0.01f);
                grip.transform.localRotation = Quaternion.Euler(0, 0, -30f);
                Shapes.Box(_cutter, steel, new Vector3(-0.012f, 0.052f, 0), new Vector3(0.044f, 0.008f, 0.008f), 0.003f).transform.localRotation = Quaternion.Euler(0, 0, -30f);
                _aim = Shapes.Box(transform, Look.Emit(new Color(1f, 0.9f, 0.6f), 0.8f), Vector3.zero, new Vector3(1f, 0.0008f, 0.0018f), 0.0003f).transform;
            }
            _cutter.gameObject.SetActive(cutting);
            _aim.gameObject.SetActive(cutting);
            if (!cutting) return;
            _cutter.position = new Vector3(hit.x, Kitchen.BoardTop + 0.014f, hit.z);
            var d = _cutTo - _cutFrom;
            if (d.magnitude > 0.05f) _cutter.rotation = Quaternion.Euler(0, -Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg, 0);
            var a = new Vector3(_cutFrom.x * Dough.Metre, Kitchen.BoardTop + 0.026f, _cutFrom.y * Dough.Metre);
            var b = new Vector3(_cutTo.x * Dough.Metre, Kitchen.BoardTop + 0.026f, _cutTo.y * Dough.Metre);
            _aim.position = (a + b) / 2;
            _aim.localScale = new Vector3(Mathf.Max(0.001f, (b - a).magnitude), 1f, 1f);
            if (d.magnitude > 0.05f) _aim.rotation = _cutter.rotation;
        }
    }
}

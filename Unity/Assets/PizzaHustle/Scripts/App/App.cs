using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace PizzaHustle
{
    public enum Stage { Door, Portion, Stretch, Sauce, Cheese, Toppings, Oven, Report }

    /// <summary>One pizza, from picking the dough to taking it out of the oven.</summary>
    public class App : MonoBehaviour
    {
        public Material lit, mapped, gloss, glow, photo, glass;
        public VolumeProfile profile;

        /// <summary>The automated test puts its own finger here.</summary>
        public static (bool down, Vector2 at)? Finger;

        public Stage Stage { get; private set; }
        public Kitchen Kitchen { get; private set; }
        public Camera Eye { get; private set; }
        public float Scooped { get; private set; }

        Pie _current;               // being prepared, or waiting on the peel
        Pie _shown;                 // out of the oven, being checked
        readonly Pie[] _slots = new Pie[2];

        public Order Order => (_current ?? _shown)?.order;
        public Dough Dough => (_current ?? _shown)?.dough;
        public Pie InOven(int slot) => _slots[slot];

        public const float Scoop = 0.8f;               // half of what a medium takes
        const float BrushRadius = 0.17f;

        Hud _hud;
        Oven _oven;
        Sound _sound;
        Transform _ladle, _ladleSauce, _pin, _guide;
        Material _guideMaterial;
        readonly System.Random _rng = new();
        int _index, _loaded = -1;          // _loaded: the slot the peel is held out to
        bool _down, _onUI, _pinMode, _moving, _work;
        Topping _topping;
        Vector2 _from, _start, _laid, _screenWas;
        float _moved, _held, _spill, _repaint;
        Rect _dirty;
        bool _isDirty;

        public Oven Stove => _oven;
        public bool Busy => _moving;
        public int OrderIndex { get => _index; set => _index = value; }

        void Awake()
        {
            Application.targetFrameRate = 60;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            Look.Lit = lit; Look.Photo = photo; Look.Glass = glass; Look.Mapped = mapped; Look.Gloss = gloss; Look.Glow = glow;
            Room();
            Kitchen = new Kitchen(transform);
            _oven = new Oven(transform);
            Tools();
            _hud = new Hud();
            _hud.MakeLabels(Kitchen);
            Eye.gameObject.AddComponent<AudioListener>();
            var speaker = new GameObject("sound", typeof(AudioSource));
            _sound = speaker.AddComponent<Sound>();
            Door();
            if (AutoTest.Folder != null)
            {
                AudioListener.volume = 0f;          // nobody has to hear a test run
                gameObject.AddComponent<AutoTest>();
            }
        }

        void Room()
        {
            Eye = new GameObject("eye").AddComponent<Camera>();
            Eye.clearFlags = CameraClearFlags.SolidColor;
            Eye.backgroundColor = new Color(0.035f, 0.025f, 0.02f);
            Eye.nearClipPlane = 0.05f;
            Eye.farClipPlane = 20f;
            Eye.allowHDR = true;
            var data = Eye.GetUniversalAdditionalCameraData();
            data.renderPostProcessing = true;
            var volume = new GameObject("volume").AddComponent<Volume>();
            volume.sharedProfile = profile;

            var key = new GameObject("key").AddComponent<Light>();
            key.type = LightType.Directional;
            key.color = new Color(1f, 0.9f, 0.78f);
            key.intensity = 1.2f;
            key.shadows = LightShadows.Soft;
            key.shadowStrength = 0.75f;
            key.transform.rotation = Quaternion.Euler(52f, -38f, 0f);

            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.30f, 0.25f, 0.20f);
            RenderSettings.ambientEquatorColor = new Color(0.22f, 0.17f, 0.13f);
            RenderSettings.ambientGroundColor = new Color(0.10f, 0.07f, 0.05f);
            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom;
            RenderSettings.customReflectionTexture = Reflections();
        }

        /// <summary>What the steel and copper see: a dim warm room with a few bright lamps in it.</summary>
        static Cubemap Reflections()
        {
            const int size = 64;
            var cube = new Cubemap(size, TextureFormat.RGBAHalf, true);
            var lamps = new[] { new Vector3(0.1f, 0.8f, 0.6f), new Vector3(-0.6f, 0.7f, 0.3f), new Vector3(0.7f, 0.6f, -0.2f), new Vector3(-0.2f, 0.75f, -0.65f) };
            var pixels = new Color[size * size];
            for (int f = 0; f < 6; f++)
            {
                for (int y = 0; y < size; y++)
                    for (int x = 0; x < size; x++)
                    {
                        float u = (x + 0.5f) / size * 2f - 1f, v = (y + 0.5f) / size * 2f - 1f;
                        var d = (f switch
                        {
                            0 => new Vector3(1, -v, -u), 1 => new Vector3(-1, -v, u), 2 => new Vector3(u, 1, v),
                            3 => new Vector3(u, -1, -v), 4 => new Vector3(u, -v, 1), _ => new Vector3(-u, -v, -1)
                        }).normalized;
                        var c = Color.Lerp(new Color(0.07f, 0.045f, 0.03f), new Color(0.55f, 0.46f, 0.36f), Mathf.Clamp01(d.y * 0.6f + 0.55f));
                        foreach (var l in lamps) c += new Color(2.6f, 1.9f, 1.2f) * Mathf.Pow(Mathf.Clamp01(Vector3.Dot(d, l.normalized)), 40f);
                        pixels[y * size + x] = c;
                    }
                cube.SetPixels(pixels, (CubemapFace)f);
            }
            cube.Apply(true);
            return cube;
        }

        void Tools()
        {
            _ladle = new GameObject("ladle").transform;
            _ladle.SetParent(transform, false);
            var steel = Look.Plain(0xb9bcc0, 0.75f, 0.9f);
            var bowl = Shapes.Lathe(new[] { new Vector2(0.0001f, 0f), new Vector2(0.022f, 0.005f), new Vector2(0.033f, 0.019f), new Vector2(0.030f, 0.019f), new Vector2(0.020f, 0.007f), new Vector2(0.0001f, 0.004f) }, 28);
            Shapes.Spawn("bowl", bowl, steel, _ladle, Vector3.zero);
            var handle = Shapes.Box(_ladle, steel, new Vector3(0.07f, 0.065f, -0.02f), new Vector3(0.15f, 0.007f, 0.011f), 0.003f);
            handle.transform.localRotation = Quaternion.Euler(0, 16, 36);
            _ladleSauce = Shapes.Spawn("sauce", Shapes.Lathe(new[] { new Vector2(0.027f, 0.014f), new Vector2(0.0001f, 0.017f) }, 28), Look.Plain(0xa31d0f, 0.8f), _ladle, Vector3.zero).transform;

            _pin = new GameObject("pin").transform;
            _pin.SetParent(transform, false);
            var wood = Look.Plain(0xb98a52, 0.4f);
            var roller = Shapes.Lathe(new[] { new Vector2(0.0001f, -0.11f), new Vector2(0.022f, -0.108f), new Vector2(0.024f, -0.10f), new Vector2(0.024f, 0.10f), new Vector2(0.022f, 0.108f),
                new Vector2(0.009f, 0.11f), new Vector2(0.009f, 0.16f), new Vector2(0.0001f, 0.162f) }, 28);
            Shapes.Spawn("roller", roller, wood, _pin, Vector3.zero).transform.localRotation = Quaternion.Euler(0, 0, 90);
            Shapes.Box(_pin, wood, new Vector3(0.135f, 0, 0), new Vector3(0.055f, 0.018f, 0.018f), 0.008f);

            // a ring of flour showing how big this one should be
            _guideMaterial = Look.Emit(new Color(1f, 0.9f, 0.7f), 0.55f);
            var ring = Shapes.Lathe(new[] { new Vector2(0.988f, 0f), new Vector2(1.0f, 0.006f), new Vector2(1.012f, 0f) }, 96);
            _guide = Shapes.Spawn("guide", ring, _guideMaterial, transform, new Vector3(0f, Kitchen.BoardTop, 0f), false).transform;
        }

        // ---- the steps of one order ----

        Vector3 _viewAt;
        Quaternion _viewTo;
        float _viewFov;

        void Look_(Vector3 at, Vector3 to, float fov, bool cut)
        {
            _viewAt = at; _viewTo = Quaternion.LookRotation(to - at); _viewFov = fov;
            if (!cut) return;
            // a different station: jump there behind a quick blink
            Eye.transform.SetPositionAndRotation(_viewAt, _viewTo);
            Eye.fieldOfView = Framed(_viewFov);
            _hud?.Blink();
        }

        /// <summary>Views are composed for an iPhone's wide screen; a squarer screen sees as much from side to side.</summary>
        float Framed(float fov)
        {
            float squeeze = Mathf.Max(1f, 2.164f / Mathf.Max(1f, Eye.aspect));
            return 2f * Mathf.Atan(Mathf.Tan(fov * 0.5f * Mathf.Deg2Rad) * squeeze) * Mathf.Rad2Deg;
        }

        void Counter()
        {
            bool from = !_work;
            _work = true;
            Kitchen.splash.gameObject.SetActive(true);
            Look_(new Vector3(0f, 1.262f, -0.476f), new Vector3(0f, 0f, 0.085f), 30f, from);
        }

        public void Door()
        {
            Stage = Stage.Door;
            _work = false;
            Kitchen.splash.gameObject.SetActive(false);
            Look_(new Vector3(0f, 0.66f, -1.02f), new Vector3(0f, 0.17f, 0.30f), 45f, true);
            _hud.Ticket(null);
            _hud.Card(null);
            _hud.Size("");
            _hud.Stage("PIZZA HUSTLE", "Your first shift. The dough is waiting.");
            _hud.Buttons(("Clock in", NewOrder));
        }

        public void NewOrder()
        {
            Drop(ref _shown);
            Drop(ref _current);
            var order = Order.Make(_index++, _rng);
            order.sauceCup = false;
            _current = new Pie(order, transform);
            PortionStage();
        }

        static void Drop(ref Pie pie)
        {
            pie?.Throw();
            pie = null;
        }

        /// <summary>Picks up the pizza in hand where it was left.</summary>
        public void Resume()
        {
            Drop(ref _shown);
            _hud.Card(null);
            if (_current == null) { NewOrder(); return; }
            _current.dough.body.SetActive(_current.step != Stage.Portion);
            if (_current.step == Stage.Portion) PortionStage();
            else if (_current.step == Stage.Stretch) StretchStage();
            else if (_current.step == Stage.Sauce) SauceStage();
            else if (_current.step == Stage.Cheese) CheeseStage();
            else if (_current.step == Stage.Toppings) ToppingStage();
            else OvenStage();
        }

        // every prep step starts here
        void Step(Stage stage)
        {
            Flush();
            Stage = stage;
            _current.step = stage;
            Counter();
            _hud.Card(null);
            _hud.Ticket(_current.order.Ticket());
            _hud.Size("");
        }

        void PortionStage()
        {
            Step(Stage.Portion);
            _current.dough.body.SetActive(false);
            Scooped = 0f;
            _pinMode = false;
            _hud.Stage("Choose your dough", "Tap the dough that matches the ticket.");
            _hud.Buttons();
        }

        public void Portion(PizzaSize size)
        {
            _current.dough.body.SetActive(true);
            _current.shreds.Clear();
            _current.toppings.Clear();
            _current.dough.Reset(Menu.Radius(size));
            _sound.Thumps++;
            StretchStage();
        }

        void StretchStage()
        {
            Step(Stage.Stretch);
            _hud.Stage("Stretch the dough", _pinMode ? "Rolling pin: drag back and forth across the dough, turning your strokes. This makes thin crust."
                : "Drag outward from inside the dough, all the way round. Tap to press it flat.");
            _hud.Buttons(("New dough", PortionStage), (_pinMode ? "Use hands" : "Rolling pin", () => { _pinMode = !_pinMode; StretchStage(); }), ("Sauce it", SauceStage));
        }

        public void UsePin(bool on) { _pinMode = on; StretchStage(); }

        public void SauceStage()
        {
            Step(Stage.Sauce);
            _hud.Stage("Sauce", "Tap the sauce pan for a ladleful, then spread it in circles. Stay off the crust.");
            _hud.Buttons(("Scoop sauce", TakeScoop), ("Cheese it", CheeseStage));
        }

        public void TakeScoop()
        {
            Scooped = Scoop;
            _sound.Thumps++;
            _hud.Hint("Ladle full. Drag over the dough in circles.");
        }

        public void CheeseStage()
        {
            Step(Stage.Cheese);
            _hud.Stage("Cheese", "Hold and move over the dough to sprinkle mozzarella. Cover it evenly.");
            _hud.Buttons(("Start sauce over", Restart), _current.order.toppings.Count > 0 ? ("Toppings", ToppingStage) : ("To the oven", OvenStage));
        }

        void Restart()
        {
            var pizza = _current.dough.pizza;
            System.Array.Clear(pizza.sauce.depth, 0, pizza.sauce.depth.Length);
            System.Array.Clear(pizza.cheese.depth, 0, pizza.cheese.depth.Length);
            _current.shreds.Clear();
            _current.toppings.Clear();
            Scooped = 0f;
            _current.dough.Paint(-1.25f, -1.25f, 1.25f, 1.25f);
            SauceStage();
        }

        public void ToppingStage()
        {
            Step(Stage.Toppings);
            _topping = _current.order.toppings.Count > 0 ? _current.order.toppings[0] : Topping.Pepperoni;
            _hud.Stage("Toppings", "Tap a pan to pick a topping, then tap the pizza, or drag to lay a trail.");
            _hud.Buttons(("Take one off", () => _current.toppings.Undo()), ("Clear toppings", () => _current.toppings.Clear()), ("To the oven", OvenStage));
        }

        public void Pick(Topping t)
        {
            _topping = t;
            _sound.Thumps++;
        }

        public void Lay(Vector2 p)
        {
            if (!_current.dough.Holds(p)) return;
            _current.toppings.Add(_topping, p, _current.dough.HeightAt(p), 0.0025f + Mathf.Min(Depth(p), 2.5f) * 0.002f);
            _laid = p;
        }

        // ---- the oven ----

        /// <summary>Sends the pizza in hand to the oven.</summary>
        public void OvenStage()
        {
            Flush();
            _current.step = Stage.Oven;
            ShowOven();
        }

        public void ShowOven()
        {
            Flush();
            Drop(ref _shown);
            bool from = Stage != Stage.Oven;
            Stage = Stage.Oven;
            _work = false;
            Kitchen.splash.gameObject.SetActive(false);
            Look_(new Vector3(Oven.X, 0.77f, -0.66f), new Vector3(Oven.X, 0.228f, 0.66f), 32f, from);
            _hud.Card(null);
            _hud.Size("");
            foreach (var pie in _slots) pie?.Repaint();

            // load the peel if there is somewhere for this pizza to go
            _loaded = -1;
            _oven.Rest();
            if (_current != null)
            {
                bool waiting = _current.step == Stage.Oven;
                _current.dough.body.SetActive(false);
                if (waiting && (_slots[0] == null || _slots[1] == null))
                {
                    _loaded = _slots[0] == null ? 0 : 1;
                    _oven.Hold(_loaded, Oven.Floor + 0.014f);
                    _current.dough.body.SetActive(true);
                    Carry();
                }
            }
            var shown = _loaded >= 0 ? _current : _slots[0] ?? _slots[1] ?? _current;
            _hud.Ticket(shown?.order.Ticket());
            OvenButtons();
        }

        // the pizza rides on the peel
        void Carry() => _current.At.position = _oven.peel.position + Vector3.down * 0.001f;

        void OvenButtons()
        {
            if (_loaded >= 0)
            {
                _hud.Stage("Bake your pizza", "Drag upward to push the peel in, or press Slide it in.");
                _hud.Buttons(("Slide it in", SlideIn));
                return;
            }
            bool full = _current != null && _current.step == Stage.Oven;
            _hud.Stage("Bake your pizza", full ? "The oven is full. Tap a pizza to take it out." : "Tap a pizza to remove it when ready.");
            if (full) _hud.Buttons();
            else _hud.Buttons((_current != null ? "Back to prep" : "Next order", Resume));
        }

        public void SlideIn()
        {
            if (!_moving && _loaded >= 0) StartCoroutine(Put());
        }

        System.Collections.IEnumerator Put()
        {
            _moving = true;
            _hud.Buttons();
            _sound.Thumps++;
            var pie = _current;
            var slot = Oven.Slot(_loaded);
            yield return Travel(slot.z, true);
            pie.At.position = slot;
            _slots[_loaded] = pie;
            _current = null;
            _loaded = -1;
            yield return Travel(Oven.PeelOut, false);
            _oven.Rest();
            _moving = false;
            OvenButtons();
        }

        System.Collections.IEnumerator Travel(float z, bool carrying)
        {
            var peel = _oven.peel;
            while (Mathf.Abs(peel.position.z - z) > 0.001f)
            {
                var p = peel.position;
                p.z = Mathf.MoveTowards(p.z, z, Time.deltaTime * 1.2f);
                peel.position = p;
                if (carrying) Carry();
                yield return null;
            }
        }

        public void PullOut(int slot)
        {
            if (!_moving && _slots[slot] != null) StartCoroutine(Take(slot));
        }

        System.Collections.IEnumerator Take(int slot)
        {
            _moving = true;
            _hud.Buttons();
            var pie = _slots[slot];
            if (_current != null) _current.dough.body.SetActive(false);       // set the waiting one aside
            _loaded = -1;
            _oven.Hold(slot, Oven.Floor - 0.001f);
            _sound.Thumps++;
            yield return Travel(Oven.Slot(slot).z, false);
            _slots[slot] = null;
            _oven.peel.position += Vector3.up * 0.012f;
            while (_oven.peel.position.z > Oven.PeelOut)
            {
                _oven.peel.position += Vector3.back * Time.deltaTime * 1.2f;
                pie.At.position = _oven.peel.position;
                yield return null;
            }
            pie.Repaint();
            yield return new WaitForSeconds(0.8f);
            _oven.Rest();
            pie.At.position = new Vector3(0f, Kitchen.BoardTop, 0f);
            _shown = pie;
            _moving = false;
            Report();
        }

        void Bake(float dt)
        {
            float sizzle = 0f;
            foreach (var pie in _slots)
            {
                if (pie == null) continue;
                pie.cooked += dt * _oven.Rate;
                sizzle = Mathf.Max(sizzle, Mathf.Clamp01(pie.cooked / 10f));
                // only worth repainting while somebody is looking
                if (Stage == Stage.Oven && pie.cooked - pie.painted > 0.8f) pie.Repaint();
            }
            _sound.Sizzle = sizzle * (Stage == Stage.Oven ? 0.6f : 0.18f);
        }

        static (string word, Hud.Tone tone, float share) State(Pie pie)
        {
            float t = pie.cooked, need = pie.Need;
            if (t < need - 3f) return ("BAKING", Hud.Tone.Baking, t / (need - 3f));
            if (t <= need + 3.5f) return ("READY", Hud.Tone.Ready, 1f);
            return (t > 48f ? "BURNT" : "OVERDONE", Hud.Tone.Spoiled, 1f);
        }

        /// <summary>The tags under the pizzas, and the oven's reminder while the cook is at the counter.</summary>
        void OvenSigns()
        {
            for (int i = 0; i < 2; i++)
            {
                var pie = _slots[i];
                if (pie == null || Stage != Stage.Oven) { _hud.Pill(i, false, default, "", Hud.Tone.Baking, 0f); continue; }
                var (word, tone, share) = State(pie);
                var at = Eye.WorldToScreenPoint(new Vector3(Oven.Slot(i).x, Oven.Floor - 0.025f, Oven.Front - 0.06f));
                _hud.Pill(i, true, at, $"{pie.Name} \u2022 {word}", tone, share);
            }
            Pie first = null;
            foreach (var pie in _slots)
                if (pie != null && (first == null || pie.cooked / pie.Need > first.cooked / first.Need)) first = pie;
            bool counter = _work && Stage != Stage.Report && Stage != Stage.Door;
            if (first == null || !counter) _hud.Chip(null, Hud.Tone.Baking, null);
            else
            {
                var (word, tone, _) = State(first);
                _hud.Chip($"OVEN \u25B8 {first.Name} {word}", tone, ShowOven);
            }
        }

        public void Report()
        {
            var pie = _shown;
            Stage = Stage.Report;
            Counter();
            pie.dough.body.SetActive(true);
            var rows = Quality.Prep(pie.order, pie.dough.pizza);
            var text = new System.Text.StringBuilder($"ORDER #{pie.order.number}  KITCHEN CHECK\n-----------------------------\n");
            int total = 0;
            foreach (var (part, percent, fix) in rows)
            {
                text.Append($"\n{part.ToUpperInvariant(),-9}{percent,4}%\n{fix}\n");
                total += percent;
            }
            text.Append($"\n-----------------------------\nSCORE {total / rows.Length}%");
            _hud.Ticket(pie.order.Ticket());
            _hud.Card(text.ToString());
            _hud.Size("");
            _hud.Stage("", "Slicing and boxing come next.");
            if (_current != null) _current.dough.body.SetActive(false);
            _hud.Buttons((_current != null ? "Back to prep" : "Next order", Resume));
        }

        // ---- the finger ----

        void Update()
        {
            float dt = Time.deltaTime;
            float ease = 1f - Mathf.Exp(-dt * 5f);
            Eye.transform.SetPositionAndRotation(Vector3.Lerp(Eye.transform.position, _viewAt, ease), Quaternion.Slerp(Eye.transform.rotation, _viewTo, ease));
            // wider or narrower screens keep the same width of counter in view
            float aspect = Mathf.Max(1f, Eye.aspect);
            Eye.fieldOfView = Mathf.Lerp(Eye.fieldOfView, Framed(_viewFov), ease);

            bool down; Vector2 screen;
            if (Finger.HasValue) (down, screen) = Finger.Value;
            else
            {
                var p = Pointer.current;
                down = p != null && p.press.isPressed;
                screen = p != null ? p.position.ReadValue() : Vector2.zero;
            }

            _hud.Fade(dt);
            _sound.Wet = _sound.Rustle = _sound.Sizzle = 0f;
            Bake(dt);
            var ray = Eye.ScreenPointToRay(screen);
            float t = (Kitchen.BoardTop + 0.008f - ray.origin.y) / ray.direction.y;
            var hit = ray.GetPoint(Mathf.Max(0f, t));
            var units = new Vector2(hit.x, hit.z) / Dough.Metre;

            if (down && !_down)
            {
                _onUI = !Finger.HasValue && OverUI(screen);
                _from = _start = units;
                _screenWas = screen;
                _moved = _held = 0f;
                if (!_onUI) Pressed(ray);
            }
            if (down && !_onUI)
            {
                float step = (units - _from).magnitude;
                _moved += step;
                _held += dt;
                if (Stage == Stage.Oven) Push((screen.y - _screenWas.y) / Screen.height);
                else if (_current != null) Dragged(_from, units, step, dt);
                _from = units;
                _screenWas = screen;
            }
            if (!down && _down && !_onUI && Stage == Stage.Oven && _loaded >= 0 && _oven.peel.position.z > Oven.PeelOut + 0.18f) SlideIn();
            if (!down && _down && !_onUI && Stage == Stage.Stretch && !_pinMode && _moved < 0.05f && _held < 0.35f && _current.dough.Holds(_start))
            {
                _sound.Thumps++;
                if (_current.dough.Press()) Torn();
            }
            _down = down;

            _current?.shreds.Tick(dt);
            _repaint -= dt;
            if (_repaint <= 0f) Flush();
            Follow(down && !_onUI, hit);
            // the first three orders point at the right tray
            int chosen = Stage == Stage.Portion && _current != null && _index <= 3 ? (int)_current.order.size : -1;
            Kitchen.Choose(chosen);
            _hud.Labels(Eye, _work, chosen);
            OvenSigns();
            Readout();
        }

        /// <summary>Dragging up feeds the loaded peel in.</summary>
        void Push(float share)
        {
            if (_moving || _loaded < 0) return;
            var p = _oven.peel.position;
            p.z = Mathf.Clamp(p.z + share * 1.5f, Oven.PeelOut, Oven.Slot(_loaded).z - 0.15f);
            _oven.peel.position = p;
            Carry();
        }

        static bool OverUI(Vector2 screen)
        {
            var found = new List<RaycastResult>();
            EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current) { position = screen }, found);
            return found.Count > 0;
        }

        /// <summary>Taps on things in the kitchen itself.</summary>
        void Pressed(Ray ray)
        {
            if (Stage == Stage.Oven)
            {
                if (_moving) return;
                if (Near(ray, _oven.knob, 0.06f)) { _oven.Turn(_oven.Heat + 1); _sound.Thumps++; _hud.Hint($"Heat: {Oven.HeatName(_oven.Heat)}"); return; }
                for (int i = 0; i < 2; i++)
                    if (_slots[i] != null && Near(ray, Oven.Slot(i) + Vector3.up * 0.02f, 0.17f)) { PullOut(i); return; }
                return;
            }
            if (_current == null) return;
            if (Stage == Stage.Portion)
                for (int i = 0; i < 3; i++)
                    if (Near(ray, Kitchen.balls[i].position + Vector3.up * 0.02f, 0.045f + i * 0.015f)) { Portion((PizzaSize)i); return; }
            if (Stage == Stage.Sauce && Near(ray, Kitchen.saucePot.position + Vector3.up * 0.06f, 0.09f)) TakeScoop();
            if (Stage == Stage.Toppings)
            {
                for (int i = 0; i < 5; i++)
                    if (Near(ray, Kitchen.toppingPans[i].position + Vector3.up * 0.06f, 0.085f)) { Pick((Topping)i); return; }
                Lay(_start);
            }

            static bool Near(Ray r, Vector3 p, float radius) => Vector3.Cross(r.direction, p - r.origin).magnitude < radius;
        }

        void Dragged(Vector2 from, Vector2 to, float step, float dt)
        {
            if (Stage == Stage.Stretch && step > 0.001f)
            {
                bool torn = _pinMode ? _current.dough.Roll(from, to) : _current.dough.Pull(from, to);
                _sound.Rustle = Mathf.Clamp01(step * 8f) * 0.25f;
                if (torn) Torn();
            }
            else if (Stage == Stage.Sauce && _current.dough.Holds(to))
            {
                // pieces of a long stroke are laid close together, so fast circles leave no gaps
                int parts = Mathf.Max(1, Mathf.CeilToInt(step / (BrushRadius * 0.4f)));
                float pour = Mathf.Min(Scooped, Mathf.Min(step, 0.25f) * 0.13f + dt * 0.12f);
                Scooped -= pour;
                for (int i = 1; i <= parts; i++)
                {
                    var p = Vector2.Lerp(from, to, (float)i / parts);
                    _current.dough.pizza.sauce.Add(p.x, p.y, BrushRadius, pour / parts / (Mathf.PI * BrushRadius * BrushRadius * 0.5f));
                    Dirty(p, BrushRadius + 0.08f);
                }
                _sound.Wet = Mathf.Clamp01(step * 14f + (pour > 0f ? 0.2f : 0f));
                if (Scooped <= 0.001f) _hud.Hint("Ladle empty. Tap the sauce pan for more.");
            }
            else if (Stage == Stage.Toppings && _moved > 0.08f && (to - _laid).magnitude > 0.19f) Lay(to);
            else if (Stage == Stage.Cheese && _current.dough.Holds(to))
            {
                _spill += dt * 330f;
                while (_spill >= 1f)
                {
                    _spill--;
                    var p = Vector2.Lerp(from, to, Random.value) + Random.insideUnitCircle * 0.16f;
                    float depth = Depth(p);
                    float floor = _current.dough.HeightAt(p);
                    var world = new Vector3(p.x * Dough.Metre, floor + 0.0015f + Mathf.Min(depth, 2.5f) * 0.0022f + Random.value * 0.001f, p.y * Dough.Metre);
                    _current.shreds.Drop(world, 0.06f);
                    if (!_current.dough.Holds(p)) continue;
                    _current.dough.pizza.cheese.Add(p.x, p.y, 0.11f, 0.076f);
                    Dirty(p, 0.2f);
                }
                _sound.Rustle = 0.8f;
            }
        }

        float Depth(Vector2 p)
        {
            int i = Mathf.Clamp((int)((p.x + 1f) * 0.5f * Spread.Size), 0, Spread.Size - 1);
            int j = Mathf.Clamp((int)((p.y + 1f) * 0.5f * Spread.Size), 0, Spread.Size - 1);
            return _current.dough.pizza.cheese.depth[j * Spread.Size + i];
        }

        void Torn()
        {
            _sound.Rips++;
            _hud.Hint("It tore! Go easier, or take a new ball.");
        }

        void Dirty(Vector2 p, float r)
        {
            var box = Rect.MinMaxRect(p.x - r, p.y - r, p.x + r, p.y + r);
            _dirty = _isDirty ? Rect.MinMaxRect(Mathf.Min(_dirty.xMin, box.xMin), Mathf.Min(_dirty.yMin, box.yMin), Mathf.Max(_dirty.xMax, box.xMax), Mathf.Max(_dirty.yMax, box.yMax)) : box;
            _isDirty = true;
        }

        // the texture is re-sent at most 20 times a second, which a phone can keep up with
        void Flush()
        {
            if (!_isDirty) return;
            _isDirty = false;
            _repaint = 0.05f;
            _current.dough.Paint(_dirty.xMin, _dirty.yMin, _dirty.xMax, _dirty.yMax);
        }

        void Follow(bool working, Vector3 hit)
        {
            bool sauce = Stage == Stage.Sauce, rolling = Stage == Stage.Stretch && _pinMode;
            _ladle.gameObject.SetActive(sauce);
            if (sauce)
            {
                var rest = Kitchen.saucePot.position + new Vector3(0, 0.09f, 0);
                var want = working && _current.dough.Holds(new Vector2(hit.x, hit.z) / Dough.Metre) ? hit + Vector3.up * 0.016f : rest;
                _ladle.position = Vector3.Lerp(_ladle.position, want, 1f - Mathf.Exp(-Time.deltaTime * 25f));
                _ladleSauce.gameObject.SetActive(Scooped > 0.01f);
                _ladleSauce.localPosition = Vector3.down * (1f - Mathf.Clamp01(Scooped / Scoop)) * 0.008f;
            }
            _pin.gameObject.SetActive(rolling && working);
            if (rolling && working)
            {
                _pin.position = new Vector3(hit.x, Kitchen.BoardTop + 0.04f, hit.z);
                var dir = _from - _start;
                if (dir.sqrMagnitude > 0.01f) _pin.rotation = Quaternion.Euler(0, Mathf.Atan2(dir.x, dir.y) * Mathf.Rad2Deg, 0);
            }
        }

        void Readout()
        {
            if (Stage == Stage.Toppings)
            {
                int need = Mathf.RoundToInt(Menu.Pieces(_topping) * Menu.Radius(_current.order.size) * Menu.Radius(_current.order.size));
                bool asked = _current.order.toppings.Contains(_topping);
                _hud.Size($"{Food.Name(_topping)}: {_current.toppings.Count(_topping)} on" + (_index <= 3 && asked ? $"  ·  about {need}" : ""));
            }
            bool stretching = Stage == Stage.Stretch;
            // the ring is help for the first three orders only
            _guide.gameObject.SetActive(stretching && _index <= 3);
            if (!stretching) return;
            float want = Menu.Radius(_current.order.size), now = _current.dough.Mean;
            _guide.localScale = new Vector3(want * Dough.Metre, 0.2f, want * Dough.Metre);
            string word = now < want - 0.04f ? "keep going" : now > want + 0.04f ? "too big" : _current.dough.pizza.roundness < 0.93f ? "round it out" : "that's the size";
            _hud.Size($"{now * 40f:0} cm of {want * 40f:0} cm  ·  {word}");
        }
    }
}

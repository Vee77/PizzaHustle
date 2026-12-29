using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace PizzaHustle
{
    public enum Stage { Door, Portion, Stretch, Sauce, Cheese, Toppings, Oven, Cut, Box, Report, Chore }

    /// <summary>The kitchen at work: each pizza from the dough to the customer's hands. Menus, finishing and chores are beside it.</summary>
    public partial class App : MonoBehaviour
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
        readonly Pie[] _slots = new Pie[4];
        readonly List<Pie> _rack = new();          // baked, waiting for the board
        public int Resting => _rack.Count;
        Shift _shift;
        Perks _perks;
        SaveData _save;
        string _savePath;
        Screens _screens;
        public SaveData Save => _save;
        public Shift Running => _shift;
        public Perks Perks => _perks;

        public Order Order => (_current ?? _shown)?.order;
        public Dough Dough => (_current ?? _shown)?.dough;
        public Pie InOven(int slot) => _slots[slot];

        public const float Scoop = 0.8f;               // half of what a medium takes
        float FullScoop => Scoop * _perks.scoop * Career.LadleSize(_save.rank);
        bool Helps => _save.orders < 4;                // training marks for the first few pizzas
        const float BrushRadius = 0.17f;

        Hud _hud;
        Oven _oven;
        Sound _sound;
        Transform _ladle, _ladleSauce, _pin, _guide;
        Material _guideMaterial;
        readonly System.Random _rng = new();
        int _loaded = -1;                  // the slot the peel is held out to
        bool _down, _onUI, _pinMode, _moving, _work;
        Topping _topping;
        Vector2 _from, _start, _laid, _screenWas;
        float _moved, _held, _spill, _repaint;
        Rect _dirty;
        bool _isDirty;

        public Oven Stove => _oven;
        public bool Busy => _moving;
        
        void Awake()
        {
            Application.targetFrameRate = 60;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            Look.Lit = lit; Look.Photo = photo; Look.Glass = glass; Look.Mapped = mapped; Look.Gloss = gloss; Look.Glow = glow;
            _savePath = System.IO.Path.Combine(AutoFolder ?? Application.persistentDataPath, "career.json");
            _save = SaveStore.Load(_savePath);
            Room();
            Kitchen = new Kitchen(transform);
            Tools();
            _hud = new Hud();
            _hud.MakeLabels(Kitchen);
            _screens = new Screens();
            Eye.gameObject.AddComponent<AudioListener>();
            var speaker = new GameObject("sound", typeof(AudioSource));
            _sound = speaker.AddComponent<Sound>();
            ApplyPerks();
            ApplyVolume();
            Door();
            StartHarness();
        }

        string AutoFolder
        {
            get
            {
                string folder = null;
                TestFolder(ref folder);
                return folder;
            }
        }

        // the self-test and the developer tools only exist in development builds
        partial void TestFolder(ref string folder);
        partial void StartHarness();

        void ApplyVolume() => AudioListener.volume = _save.muted ? 0f : _save.volume;

        public void Keep()
        {
            if (_shift != null && _shift.Begun) _save.live = _shift.Snapshot();
            SaveStore.Save(_save, _savePath);
        }

        void OnApplicationPause(bool away) { if (away && _save != null) Keep(); }
        void OnApplicationQuit() { if (_save != null) Keep(); }

        /// <summary>Equipment bought or lost: rebuild what can be seen.</summary>
        void ApplyPerks()
        {
            _perks = Shop.PerksOf(_save);
            _oven?.Destroy();
            _oven = new Oven(transform, _perks.ovenSlots, _perks.brick);
            Dress();
        }

        void Room()
        {
            Eye = new GameObject("eye").AddComponent<Camera>();
            Eye.clearFlags = CameraClearFlags.SolidColor;
            Eye.backgroundColor = new Color(0.035f, 0.025f, 0.02f);
            Eye.nearClipPlane = 0.05f;
            Eye.farClipPlane = 40f;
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
            var ring = Shapes.Lathe(new[] { new Vector2(1.085f, 0f), new Vector2(1.06f, 0.012f), new Vector2(1.035f, 0f) }, 96);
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

        void FrontView()
        {
            LeavePlace();
            _work = false;
            Kitchen.splash.gameObject.SetActive(false);
            Look_(new Vector3(0f, 0.66f, -1.02f), new Vector3(0f, 0.17f, 0.30f), 45f, true);
        }

        void ClearKitchen()
        {
            StopAllCoroutines();
            _moving = false;
            Drop(ref _shown);
            Drop(ref _current);
            for (int i = 0; i < 4; i++) Drop(ref _slots[i]);
            foreach (var pie in _rack) pie.Throw();
            _rack.Clear();
            _loaded = -1;
            _oven.Rest();
            EndChore();
            ClearFinishing();
        }

        void Bare()
        {
            _hud.Ticket(null);
            _hud.Card(null);
            _hud.Size("");
            _hud.Stage("", "");
            _hud.Strip();
            _hud.Queue(null, 0f);
            _hud.Buttons();
        }

        /// <summary>The front door: the main menu.</summary>
        public void Door()
        {
            ClearKitchen();
            _shift = null;
            Stage = Stage.Door;
            FrontView();
            Bare();
            MainMenu();
        }

        /// <summary>Starts a mission, or an open shift when there is none.</summary>
        public void StartShift(Mission m)
        {
            ClearKitchen();
            var ev = m == null ? Events.Roll(_rng, _save.rank) : null;
            _perks = Shop.PerksOf(_save);
            _shift = new Shift(_save, m, _rng, _perks, ev);
            _greens = 0; BackToBacks = 0;
            _save.live = new ShiftState();
            Stage = Stage.Door;
            FrontView();
            Bare();
            Briefing(NewOrder);
        }

        public void NewOrder()
        {
            _screens.Close();
            if (_shift == null) { StartShift(null); _screens.Close(); }
            if (_shown != null && _shown.served) Drop(ref _shown);
            if (_current != null) { Resume(); return; }
            if (_shown == null && _rack.Count > 0) { FromRack(); return; }
            var ticket = _shift.Next();
            if (ticket == null)
            {
                if (Baking) ShowOven();
                else if (_shown != null) FinishStage();
                else ClockOut();
                return;
            }
            ticket.started = true;
            ticket.began = ticket.waited;
            _current = new Pie(ticket.order, transform) { ticket = ticket };
            _current.dough.stretch = _perks.stretch;
            _current.dough.sturdy = _perks.noTear || Helps;       // nobody tears their first few
            _sound.Play(Sfx.Print);
            PortionStage();
        }

        bool Baking => _slots[0] != null || _slots[1] != null || _slots[2] != null || _slots[3] != null;

        static void Drop(ref Pie pie)
        {
            pie?.Throw();
            pie = null;
        }

        /// <summary>Picks up where the cook left off: the pizza on the board, then the one in hand, then the next ticket.</summary>
        public void Resume()
        {
            _hud.Card(null);
            if (_shown != null && _shown.served) Drop(ref _shown);
            if (_shown != null) { FinishStage(); return; }
            if (_rack.Count > 0) { FromRack(); return; }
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
            _hud.Strip();
            Half(false);
            if (_shown != null) _shown.dough.body.SetActive(false);
            _current.dough.body.SetActive(true);
            _current.At.position = new Vector3(0f, Kitchen.BoardTop, 0f);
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
            _sound.Slap();
            StretchStage();
        }

        // the ticket picks the tool: thin crust is rolled, hand tossed is stretched
        void StretchStage()
        {
            _pinMode = _current.order.crust == Crust.Thin;
            ShowStretch();
        }

        void ShowStretch()
        {
            Step(Stage.Stretch);
            _hud.Stage(_pinMode ? "Thin crust: roll it out" : "Hand tossed: stretch it", _pinMode ? "Drag the rolling pin back and forth across the dough, turning as you go."
                : "Drag outward, all the way round. Tap to press it flat.");
            var buttons = new List<(string, System.Action)> { ("New dough", PortionStage) };
            if (Restaurant.Skill(_save, "helper") > 0 && !(_shift?.ev?.noHelp ?? false)) buttons.Add((Restaurant.Skill(_save, "helper") switch { 1 => "Helper: stretch", 2 => "Helper: sauce it", _ => "Helper: full base" }, Helper));
            buttons.Add(("Sauce it", SauceStage));
            _hud.Buttons(buttons.ToArray());
        }

        void Helper()
        {
            var order = _current.order;
            float want = Menu.Radius(order.size);
            int skill = Restaurant.Skill(_save, "helper");
            _current.dough.Fit(want);
            _sound.Slap();
            SauceStage();
            if (skill < 2) return;
            // a better trained hand leaves you further along
            ChooseSauce(order.sauceKind);
            if (order.sauce != Amount.None) Spill(_current.dough.pizza.sauce, want, Menu.Depth(order.sauce), 0.05f);
            if (skill >= 3)
            {
                CheeseStage();
                if (order.cheese != Amount.None) Spill(_current.dough.pizza.cheese, want, Menu.Depth(order.cheese), 0.05f);
                Strew(want);
            }
            _current.dough.Paint(-1.25f, -1.25f, 1.25f, 1.25f);
        }

        // the shreds you see on a raw pizza, thicker where more cheese was laid
        void Strew(float radius)
        {
            int n = Mathf.RoundToInt(1200f * radius * radius / 0.69f);
            for (int i = 0; i < n; i++)
            {
                float d = radius * 0.87f * Mathf.Sqrt((i + 0.5f) / n), a = i * 2.39996f;
                var p = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * d + UnityEngine.Random.insideUnitCircle * 0.05f;
                float depth = Depth(p);
                if (UnityEngine.Random.value > depth || !_current.dough.Holds(p)) continue;
                var world = new Vector3(p.x * Dough.Metre, _current.dough.HeightAt(p) + 0.0015f + Mathf.Min(depth, 2.5f) * 0.0022f * UnityEngine.Random.value + UnityEngine.Random.value * 0.001f, p.y * Dough.Metre);
                _current.shreds.Drop(world, 0.01f);
            }
        }

        // sauce or cheese laid in one go, patchier the sloppier the cook
        static void Spill(Spread s, float radius, float depth, float off)
        {
            float x0 = UnityEngine.Random.value * 9f, y0 = UnityEngine.Random.value * 9f;
            for (int j = 0; j < Spread.Size; j++)
                for (int i = 0; i < Spread.Size; i++)
                {
                    float x = Spread.Coord(i), y = Spread.Coord(j);
                    if (x * x + y * y < radius * radius * 0.76f) s.depth[j * Spread.Size + i] = depth * (1f + (Look.Fbm(x0 + x * 3f, y0 + y * 3f) - 0.5f) * off * 2.5f);
                }
        }

        public void UsePin(bool on) { _pinMode = on; ShowStretch(); }

        public void SauceStage()
        {
            Step(Stage.Sauce);
            // the first ladleful is waiting, like the cheese is; after that it is yours to refill
            if (System.Array.TrueForAll(_current.dough.pizza.sauce.depth, d => d <= 0f)) Scooped = FullScoop;
            _hud.Stage("Sauce", "Spread it in circles and stay off the crust. Refill from the sauce pan.");
            _hud.Buttons(("Scoop sauce", TakeScoop), ("Cheese it", CheeseStage));
            SauceChoices();
        }

        // other sauces come with promotions
        void SauceChoices()
        {
            var open = new List<(string, bool, System.Action)>();
            foreach (SauceKind kind in System.Enum.GetValues(typeof(SauceKind)))
            {
                if (kind != SauceKind.Tomato && _current.order.sauceKind != kind && !Recipes.Unlocked(_save.rank).Exists(r => r.sauce == kind)) continue;
                var k = kind;
                open.Add((Menu.Name(k), _current.dough.pizza.sauceKind == k, () => ChooseSauce(k)));
            }
            _hud.Strip(open.Count > 1 ? open.ToArray() : new (string, bool, System.Action)[0]);
        }

        public void ChooseSauce(SauceKind kind)
        {
            var pizza = _current.dough.pizza;
            if (pizza.sauceKind == kind) return;
            pizza.sauceKind = kind;
            System.Array.Clear(pizza.sauce.depth, 0, pizza.sauce.depth.Length);
            _current.dough.Paint(-1.25f, -1.25f, 1.25f, 1.25f);
            Scooped = 0f;
            SauceChoices();
        }

        public void TakeScoop()
        {
            Scooped = FullScoop;
            _sound.Thumps++;
            _hud.Hint("Ladle full. Drag over the dough in circles.");
        }

        public void CheeseStage()
        {
            Step(Stage.Cheese);
            _hud.Stage("Cheese", "Hold and move over the dough to sprinkle mozzarella. Cover it evenly.");
            _hud.Buttons(("Start sauce over", Restart), ("Toppings", ToppingStage), ("To the oven", OvenStage));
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
            _hud.Stage("Toppings", "Choose a topping, then tap or drag on the pizza.");
            _hud.Buttons(("Take one off", () => _current.toppings.Undo()), ("Clear toppings", () => _current.toppings.Clear()), ("To the oven", OvenStage));
            Half(_current.order.otherHalf != null);
            ToppingChoices();
        }

        void ToppingChoices()
        {
            var open = new List<(string, bool, System.Action)>();
            foreach (Topping t in System.Enum.GetValues(typeof(Topping)))
            {
                bool gone = t == Topping.GreenPepper && (_shift?.ev?.shortage ?? false);
                if (gone || !(Recipes.ToppingUnlocked(t, _save.rank) || _current.order.Wants(t))) continue;
                var kind = t;
                open.Add((Menu.Name(kind), _topping == kind, () => Pick(kind)));
            }
            _hud.Strip(open.ToArray());
        }

        public void Pick(Topping t)
        {
            if (t == Topping.GreenPepper && (_shift?.ev?.shortage ?? false)) { _hud.Hint("Out of green pepper tonight."); return; }
            _topping = t;
            _sound.Thumps++;
            if (Stage == Stage.Toppings) ToppingChoices();
        }

        // the line a half-and-half is built to
        Transform _half;
        void Half(bool on)
        {
            if (_half == null)
            {
                if (!on) return;
                _half = Shapes.Box(transform, Look.Emit(new Color(1f, 0.85f, 0.4f), 0.9f), new Vector3(0f, Kitchen.BoardTop + 0.022f, 0f), new Vector3(0.0025f, 0.001f, 0.44f), 0.0004f).transform;
            }
            _half.gameObject.SetActive(on);
        }

        public void Lay(Vector2 p)
        {
            if (!_current.dough.Holds(p)) return;
            _current.toppings.Add(_topping, p, _current.dough.HeightAt(p), 0.0025f + Mathf.Min(Depth(p), 2.5f) * 0.002f);
            _laid = p;
            _sound.Place();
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
            if (_shown != null && _shown.served) Drop(ref _shown);
            if (_shown != null) _shown.dough.body.SetActive(false);
            bool from = Stage != Stage.Oven;
            Stage = Stage.Oven;
            _work = false;
            Kitchen.splash.gameObject.SetActive(false);
            // the double deck stands taller, so step back and look a little higher
            if (_oven.Double) Look_(new Vector3(Oven.X, 0.90f, -0.76f), new Vector3(Oven.X, 0.318f, 0.66f), 33f, from);
            else Look_(new Vector3(Oven.X, 0.77f, -0.66f), new Vector3(Oven.X, 0.228f, 0.66f), 32f, from);
            _hud.Card(null);
            _hud.Strip();
            _hud.Size("");
            Half(false);
            foreach (var pie in _slots) pie?.Repaint();

            // load the peel if there is somewhere for this pizza to go
            _loaded = -1;
            _oven.Rest();
            if (_current != null)
            {
                bool waiting = _current.step == Stage.Oven;
                _current.dough.body.SetActive(false);
                if (waiting && Free() >= 0)
                {
                    _loaded = Free();
                    _oven.Hold(_loaded, Oven.Floor + 0.014f);
                    _current.dough.body.SetActive(true);
                    Carry();
                }
            }
            var shown = _loaded >= 0 ? _current : _slots[0] ?? _slots[1] ?? _slots[2] ?? _slots[3] ?? _current;
            _hud.Ticket(shown?.order.Ticket());
            OvenButtons();
        }

        int Free()
        {
            for (int i = 0; i < _oven.slots; i++)
                if (_slots[i] == null) return i;
            return -1;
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
            if (_shown != null) _hud.Buttons(("Back to the board", Resume));
            else if (_rack.Count > 0) _hud.Buttons(("Slice the next one", Resume));
            else if (full) _hud.Buttons();
            else if (_current != null) _hud.Buttons(("Back to prep", Resume));
            else if (_shift?.Next() != null) _hud.Buttons(("Next order", NewOrder));
            else if (Baking) _hud.Buttons();
            else _hud.Buttons(("Clock out", ClockOut));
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
            var slot = _oven.Slot(_loaded);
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
                p.z = Mathf.MoveTowards(p.z, z, Time.deltaTime * 1.2f * _perks.peelSpeed);
                peel.position = p;
                if (carrying) Carry();
                yield return null;
            }
        }

        int _greens;        // pizzas in a row taken out by hand while perfect

        public void PullOut(int slot)
        {
            if (_moving || _slots[slot] == null) return;
            CountPull(_slots[slot]);
            StartCoroutine(Take(slot));
        }

        void CountPull(Pie pie)
        {
            if (Helped) return;
            var (low, high) = Window(pie);
            _greens = pie.cooked >= low && pie.cooked <= high ? _greens + 1 : 0;
            if (_greens < 2) return;
            _greens = 0;
            BackToBacks++;
            StartCoroutine(BackToBack());
        }

        public int BackToBacks { get; private set; }

        // said after the peel has finished, so the stage's own hint does not talk over it
        System.Collections.IEnumerator BackToBack()
        {
            _sound.Play(Sfx.Ding);
            yield return new WaitForSeconds(0.22f);
            _sound.Play(Sfx.Ding);
            while (_moving) yield return null;
            _hud.Hint("Back to back! Nino: \"You heard the second one before I did.\"");
        }

        // out of the oven while the board is busy: it sits on the steel beside the oven, done cooking
        void Rest_(Pie pie)
        {
            _rack.Add(pie);
            pie.At.localScale = Vector3.one * 0.55f;
            pie.At.position = new Vector3(Oven.X - 0.32f + (_rack.Count - 1) % 3 * 0.05f, _oven.peel.position.y + 0.004f + (_rack.Count - 1) * 0.02f, 0.34f);
        }

        void FromRack()
        {
            _shown = _rack[0];
            _rack.RemoveAt(0);
            _shown.At.localScale = Vector3.one;
            FinishStage();
        }

        System.Collections.IEnumerator Take(int slot)
        {
            _moving = true;
            _hud.Buttons();
            var pie = _slots[slot];
            if (_shown != null && _shown.served) Drop(ref _shown);
            bool busy = _shown != null;
            if (_current != null) _current.dough.body.SetActive(false);       // set the waiting one aside
            _loaded = -1;
            _oven.Hold(slot, Oven.Floor - 0.001f);
            _sound.Thumps++;
            yield return Travel(_oven.Slot(slot).z, false);
            _slots[slot] = null;
            _oven.peel.position += Vector3.up * 0.012f;
            while (_oven.peel.position.z > Oven.PeelOut)
            {
                _oven.peel.position += Vector3.back * Time.deltaTime * 1.2f * _perks.peelSpeed;
                pie.At.position = _oven.peel.position;
                yield return null;
            }
            pie.Repaint();
            yield return new WaitForSeconds(0.8f);
            _oven.Rest();
            _moving = false;
            if (busy)
            {
                Rest_(pie);
                _hud.Hint($"The {pie.Name.ToLowerInvariant()} is resting. Finish the one on the board.");
                ShowOven();
                yield break;
            }
            pie.At.position = new Vector3(0f, Kitchen.BoardTop, 0f);
            _shown = pie;
            FinishStage();
        }

        float _fault;

        void Bake(float dt)
        {
            float sizzle = 0f;
            for (int i = 0; i < 4; i++)
            {
                var pie = _slots[i];
                if (pie == null) continue;
                float before = pie.cooked;
                // it keeps cooking until somebody takes it out; helpers never let it pass
                float next = before + dt * _oven.Rate * _perks.ovenSpeed;
                pie.cooked = Helped ? Mathf.Max(before, Mathf.Min(next, pie.Need)) : next;
                sizzle = Mathf.Max(sizzle, Mathf.Clamp01(pie.cooked / 10f));
                Alert(pie);
                // only worth repainting while somebody is looking
                if (Stage == Stage.Oven && (pie.cooked - pie.painted > 0.8f || pie.cooked >= pie.Need && pie.painted < pie.Need)) pie.Repaint();
            }
            if (_perks.conveyor || OvenHand > 0) Unload();
            _sound.Sizzle = sizzle * (Stage == Stage.Oven ? 0.6f : 0.18f);
            if (_shift?.ev == null || !_shift.ev.ovenFault || !Baking) return;
            _fault += dt;
            if (_fault < 11f) return;
            _fault = 0f;
            _oven.Turn(_oven.Heat + 1 + _rng.Next(2));
            _sound.Play(Sfx.Warn);
            _hud.Hint($"The thermostat jumped! Heat is now {Oven.HeatName(_oven.Heat)}. Tap the top knob.");
        }

        public const int RackSpaces = 3;
        // the hired hand works your shifts, not the practice kitchen
        int OvenHand => _shift == null || (_shift.ev?.noHelp ?? false) ? 0 : Restaurant.Skill(_save, "oven");

        /// <summary>The conveyor, or the oven hand, moves finished pizzas to the holding rack while it has room.</summary>
        void Unload()
        {
            if (_moving) return;
            for (int i = 0; i < 4 && _rack.Count < RackSpaces; i++)
            {
                var pie = _slots[i];
                if (pie == null || pie.cooked < pie.Need) continue;
                _slots[i] = null;
                pie.Repaint();
                Rest_(pie);
                if (Stage == Stage.Oven && _loaded < 0)
                {
                    // the freed space takes whatever is waiting on the peel
                    if (_current != null && _current.step == Stage.Oven) ShowOven();
                    else OvenButtons();
                }
            }
        }

        // a conveyor or a hired hand minds the oven; on your own it is yours to watch
        bool Helped => _perks.conveyor || OvenHand > 0;
        static bool Ready(Pie pie) => pie.cooked >= pie.Need;
        (float low, float high) Window(Pie pie) => (pie.Need - 3f - _perks.bakeForgive, pie.Need + 3f + _perks.bakeForgive);

        /// <summary>On your own: a chime when it is ready, a warning before it passes, another when it burns.</summary>
        void Alert(Pie pie)
        {
            var name = pie.Name.ToLowerInvariant();
            if (Helped)
            {
                if (pie.alert != 0 || !Ready(pie)) return;
                pie.alert = 1;
                _sound.Play(Sfx.Ding);
                // the conveyor never gets it wrong; a green oven hand sometimes does
                if (!_perks.conveyor && UnityEngine.Random.value < Restaurant.OverbakeChance(OvenHand))
                {
                    pie.cooked = Mathf.Max(pie.cooked, Mathf.Min(pie.Need + 9f, 46f));
                    pie.Repaint();
                    _sound.Play(Sfx.Warn);
                    _hud.Hint("Your oven hand left one in too long. Train them to stop that.");
                }
                else _hud.Hint($"The {name} is ready.");
                return;
            }
            var (low, high) = Window(pie);
            if (pie.alert == 0 && pie.cooked >= low) { pie.alert = 1; _sound.Play(Sfx.Ding); _hud.Hint($"PULL NOW: the {name} is perfect!"); }
            else if (pie.alert == 1 && pie.cooked >= high - 1f) { pie.alert = 2; _sound.Play(Sfx.Warn); _hud.Hint($"The {name} is about to overcook!"); }
            else if (pie.alert == 2 && pie.cooked >= 45f) { pie.alert = 3; _sound.Play(Sfx.Warn); _hud.Hint($"Burning! Get the {name} out!"); }
        }

        (string word, Hud.Tone tone) State(Pie pie)
        {
            float t = pie.cooked;
            var (low, high) = Window(pie);
            if (t < 8f) return ("RAW", Hud.Tone.Baking);
            if (t < low) return ("BAKING", Hud.Tone.Baking);
            if (Helped && t <= pie.Need) return Ready(pie) ? ("READY", Hud.Tone.Ready) : ("BAKING", Hud.Tone.Baking);
            if (t <= high) return ("PULL NOW!", Hud.Tone.Ready);
            return (t > 48f ? "BURNT" : "OVERDONE", Hud.Tone.Spoiled);
        }

        // lowest first: one that can still be saved (least time left), then late ones, then the next to be ready
        float Urgency(Pie pie)
        {
            var (low, high) = Window(pie);
            if (pie.cooked >= low && pie.cooked <= high) return high - pie.cooked;
            return pie.cooked > high ? 1000f - pie.cooked : 2000f + low - pie.cooked;
        }

        /// <summary>The meters under the pizzas, and the oven's reminder while the cook is elsewhere.</summary>
        void OvenSigns()
        {
            Pie first = null;
            int late = 0;
            for (int i = 0; i < 4; i++)
            {
                var pie = _slots[i];
                if (pie != null)
                {
                    if (pie.cooked > Window(pie).high) late++;
                    if (first == null || Urgency(pie) < Urgency(first)) first = pie;
                }
                if (pie == null || Stage != Stage.Oven) { _hud.Pill(i, false, default, "", Hud.Tone.Baking, 0f, 0f, 0f); continue; }
                var (word, tone) = State(pie);
                var (low, high) = Window(pie);
                var at = Eye.WorldToScreenPoint(_oven.Slot(i) + new Vector3(0f, -0.042f, -0.30f));
                _hud.Pill(i, true, at, $"{pie.Name} • {word}", tone, pie.cooked, low, high);
            }
            bool counter = _work && Stage != Stage.Report && Stage != Stage.Door && Stage != Stage.Chore && Stage != Stage.Oven;
            var next = first == null ? ("", Hud.Tone.Baking) : State(first);
            // something waiting on the rack matters more than a pizza still baking
            if (!counter || first == null && _rack.Count == 0) _hud.Chip(null, Hud.Tone.Baking, null);
            else if (_rack.Count > 0 && (first == null || next.Item2 == Hud.Tone.Baking)) _hud.Chip(_rack.Count > 1 ? $"OVEN ▸ {_rack.Count} pizzas ready" : "OVEN ▸ 1 pizza ready", Hud.Tone.Ready, ShowOven);
            else _hud.Chip($"OVEN ▸ {first.Name} {next.Item1}" + (late > (first.cooked > Window(first).high ? 1 : 0) ? "  · 1 late" : ""), next.Item2, ShowOven);
        }

        /// <summary>The line of customers: their clocks run while the kitchen does.</summary>
        void Customers_(float dt)
        {
            if (_shift == null || Stage == Stage.Door) { _hud.Queue(null, 0f); return; }
            // reading what the customer said costs no time
            var left = Stage == Stage.Report ? null : _shift.Tick(dt);
            if (left != null)
            {
                _sound.Play(Sfx.Bad);
                _hud.Hint($"{left.order.customer} got tired of waiting and left.");
                if (Stage == Stage.Oven && _loaded < 0) OvenButtons();
            }
            var pie = Stage == Stage.Report ? null : Stage == Stage.Cut || Stage == Stage.Box ? _shown : _current;
            int waiting = _shift.tickets.FindAll(t => !t.gone && !t.started).Count;
            int done = _shift.served + _shift.refused + _shift.walked;
            var next = _shift.Next();
            string words = $"Order {Mathf.Min(done + 1, _shift.tickets.Count)} of {_shift.tickets.Count}  ·  {waiting} waiting";
            // where you are in the story, and how the job's goal is coming along
            var m = _shift.mission;
            if (m != null) words = $"Ch {m.chapter} · Job {Missions.All.FindAll(x => x.chapter == m.chapter).IndexOf(m) + 1}  ·  {words}\n{Progress(m)}";
            else if (next != null && Stage != Stage.Cut && Stage != Stage.Box) words += $"\nNext: {next.order.size} {next.order.title.ToLowerInvariant()}";
            _hud.Queue(words, pie?.ticket == null || pie.ticket.patience <= 0f ? -1f : pie.ticket.Share);
        }

        string Progress(Mission m) => m.goal switch
        {
            Goal.Average => $"Goal: average {m.target}+  (now {(_shift.served + _shift.refused == 0 ? "-" : _shift.Average.ToString())})",
            Goal.Perfects => $"Goal: score {m.Bar}+  {_shift.perfects} of {m.target}",
            Goal.Streak => $"Goal: {m.Bar}+ in a row  {_shift.bestRun} of {m.target}",
            Goal.Tips => $"Goal: tips {Career.Money(_shift.tipCents)} of {Career.Money(m.target)}",
            Goal.Time => $"Goal: done in {m.target / 60}:{m.target % 60:00}  (now {(int)_shift.seconds / 60}:{(int)_shift.seconds % 60:00})",
            Goal.NoRefusals => "Goal: no refusals or walkouts",
            _ => $"Goal: serve {_shift.served} of {m.target}"
        };

        partial void TestKit();

        // ---- the finger ----

        void Update()
        {
            float dt = Time.deltaTime;
            TestKit();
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
            _sound.Wet = _sound.Rustle = _sound.Sizzle = _sound.Sauce = _sound.Cheese = 0f;
            _sound.OvenNear = _screens.Open ? 0f : Stage == Stage.Oven ? 1f : Baking ? 0.25f : 0f;
            _hud.Visible(!_screens.Open);
            HintFrame(dt, down && !OverUI(screen));
            _sound.Room = Stage == Stage.Door ? 0.25f : 0.55f;
            Steam(dt);
            if (_screens.Open) { _down = down; _onUI = true; return; }          // menus pause the kitchen
            _hud.Pause(Stage != Stage.Door, PauseMenu);
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame && Stage != Stage.Door) { PauseMenu(); return; }
            if (Stage != Stage.Report) Bake(dt);    // the oven waits while the report is up
            Customers_(dt);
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
                else if (Stage == Stage.Chore) ChoreDrag(_from, units);
                else if (Stage == Stage.Cut) CutDrag(_start, units);
                else if (_current != null) Dragged(_from, units, step, dt);
                _from = units;
                _screenWas = screen;
            }
            if (!down && _down && !_onUI && Stage == Stage.Oven && _loaded >= 0 && _oven.peel.position.z > Oven.PeelOut + 0.18f) SlideIn();
            if (!down && _down && !_onUI && Stage == Stage.Stretch && !_pinMode && _moved < 0.05f && _held < 0.35f && _current.dough.Holds(_start))
            {
                _sound.Slap();
                if (_current.dough.Press()) Torn();
            }
            if (!down && _down && !_onUI && Stage == Stage.Cut) CutRelease(_start, _from);
            _down = down;
            FinishingFrame(down && !_onUI, hit);
            ChoreFrame(dt, down && !_onUI, hit);

            _current?.shreds.Tick(dt);
            _repaint -= dt;
            if (_repaint <= 0f) Flush();
            Follow(down && !_onUI, hit);
            // the first few orders point at the right tray
            int chosen = Stage == Stage.Portion && _current != null && Helps ? (int)_current.order.size : -1;
            Kitchen.Choose(chosen);
            _hud.Labels(Eye, _work && Stage != Stage.Cut && Stage != Stage.Box && (Stage != Stage.Chore || ChoreShowsLabels), chosen);
            OvenSigns();
            Readout();
        }

        /// <summary>Dragging up feeds the loaded peel in.</summary>
        void Push(float share)
        {
            if (_moving || _loaded < 0) return;
            var p = _oven.peel.position;
            p.z = Mathf.Clamp(p.z + share * 1.5f, Oven.PeelOut, _oven.Slot(_loaded).z - 0.15f);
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
                for (int i = 0; i < 4; i++)
                    if (_slots[i] != null && Near(ray, _oven.Slot(i) + Vector3.up * 0.02f, _oven.Double ? 0.10f : 0.17f)) { PullOut(i); return; }
                return;
            }
            if (Stage == Stage.Chore) { ChorePress(ray); return; }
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

        }

        static bool Near(Ray r, Vector3 p, float radius) => Vector3.Cross(r.direction, p - r.origin).magnitude < radius;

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
                float wet = Mathf.Clamp01(step * 14f + (pour > 0f ? 0.2f : 0f));
                if (_sound.HasSauce) _sound.Sauce = wet; else _sound.Wet = wet;
                if (Scooped <= 0.001f) _hud.Hint("Ladle empty. Tap the sauce pan or Scoop sauce for more.");
            }
            else if (Stage == Stage.Toppings && _moved > 0.08f && (to - _laid).magnitude > 0.19f) Lay(to);
            else if (Stage == Stage.Cheese && _current.dough.Holds(to))
            {
                _spill += dt * 330f * _perks.cheeseRate;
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
                if (_sound.HasCheese) _sound.Cheese = 0.8f; else _sound.Rustle = 0.8f;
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
            _hud.Hint("It tore from being stretched too wide. Patch on, or take a new ball.");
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
            _ladle.localScale = Vector3.one * Mathf.Pow(FullScoop / Scoop, 0.35f);      // a bigger ladle looks it
            if (sauce)
            {
                var rest = Kitchen.saucePot.position + new Vector3(0, 0.09f, 0);
                var want = working && _current.dough.Holds(new Vector2(hit.x, hit.z) / Dough.Metre) ? hit + Vector3.up * 0.016f : rest;
                _ladle.position = Vector3.Lerp(_ladle.position, want, 1f - Mathf.Exp(-Time.deltaTime * 25f));
                _ladleSauce.gameObject.SetActive(Scooped > 0.01f);
                _ladleSauce.localPosition = Vector3.down * (1f - Mathf.Clamp01(Scooped / FullScoop)) * 0.008f;
            }
            _pin.gameObject.SetActive(rolling && working);
            if (rolling && working)
            {
                _pin.position = new Vector3(hit.x, Kitchen.BoardTop + 0.04f, hit.z);
                var dir = _from - _start;
                if (dir.sqrMagnitude > 0.01f) _pin.rotation = Quaternion.Euler(0, Mathf.Atan2(dir.x, dir.y) * Mathf.Rad2Deg, 0);
            }
        }

        // how a layer is doing against what the ticket wants, on the same limits the score uses
        string LayerWords(Spread layer, Amount amount, string what, string undo)
        {
            layer.Measure(_current.dough.pizza.radius, out float coverage, out float mean, out _, out float spill);
            if (amount == Amount.None) return mean < 0.05f ? $"No {what} on this one" : $"No {what} on this one: {undo}";
            float much = mean / Menu.Depth(amount);
            string word = spill > 0.12f ? "it's on the crust" : much > 1.18f ? "too much, stop" : much < 0.82f ? "keep going" : coverage < 0.92f ? "cover the bare spots" : "that's enough";
            string wants = amount == Amount.Extra ? "extra " : amount == Amount.Light ? "light " : "";
            return $"{Mathf.RoundToInt(much * 100f)}% of the {wants}{what}  ·  {word}";
        }

        // the same kind of guide for the topping in hand, on the same limits the score uses
        string ToppingWords()
        {
            var order = _current.order;
            var mine = _current.dough.pizza.pieces.FindAll(p => p.kind == _topping);
            if (!order.Wants(_topping)) return mine.Count == 0 ? $"No {Menu.Name(_topping).ToLowerInvariant()} on this one" : $"{Menu.Name(_topping)} isn't on the ticket: take it off";
            bool left = order.toppings.Contains(_topping), halved = order.otherHalf != null && !(left && order.otherHalf.Contains(_topping));
            int need = order.Need(_topping);
            float much = (float)mine.Count / need;
            string word = much > 1.2f ? "too many, take some off"
                : halved && mine.Count > 0 && mine.FindAll(p => (p.x < 0f) == left).Count < 0.8f * mine.Count ? "wrong half"
                : much < 0.8f ? "keep going"
                : order.otherHalf == null && Quality.Balance(mine, _current.dough.pizza.radius) < 0.92f ? "spread them out"
                : "that's enough";
            string side = order.otherHalf == null ? "" : !halved ? " (both halves)" : left ? " (left half)" : " (right half)";
            return $"{Mathf.RoundToInt(much * 100f)}% {Menu.Name(_topping).ToLowerInvariant()}{side}, {mine.Count} of {need}  ·  {word}";
        }

        void Readout()
        {
            if (Stage == Stage.Toppings)
            {
                _hud.Size(ToppingWords());
            }
            if (Stage == Stage.Sauce) _hud.Size(LayerWords(_current.dough.pizza.sauce, _current.order.sauce, "sauce", "start over"));
            if (Stage == Stage.Cheese) _hud.Size(LayerWords(_current.dough.pizza.cheese, _current.order.cheese, "cheese", "start sauce over"));
            bool stretching = Stage == Stage.Stretch;
            // the ring stays for every order: it is the only mark of the size on the board
            _guide.gameObject.SetActive(stretching);
            if (!stretching) return;
            float want = Menu.Radius(_current.order.size), now = _current.dough.Mean;
            _guide.localScale = new Vector3(want * Dough.Metre, 0.2f, want * Dough.Metre);
            string word = _current.dough.Natural < want - 0.05f ? "that ball is too small, take new dough" : _current.dough.Thinning ? "STOP, it's about to tear" : now < want - 0.04f ? "keep going" : now > want + 0.04f ? "too big, stop" : _current.dough.pizza.roundness < 0.93f ? "round it out" : "that's the size";
            // gold while there is work to do, green when it is the right size and round
            var tone = word == "that's the size" ? new Color(0.35f, 1f, 0.3f) : new Color(1f, 0.9f, 0.7f);
            _guideMaterial.SetColor("_BaseColor", tone);
            _guideMaterial.SetColor("_EmissionColor", tone.linear * 0.55f);
            _hud.Size($"{now * 40f:0} cm of {want * 40f:0} cm  ·  {word}");
        }
    }
}

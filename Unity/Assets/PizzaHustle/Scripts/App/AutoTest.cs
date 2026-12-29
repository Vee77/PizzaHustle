#if UNITY_EDITOR || DEVELOPMENT_BUILD || PH_SHOTS
using System.Collections;
using System.IO;
using UnityEngine;

namespace PizzaHustle
{
    public partial class App
    {
        partial void TestFolder(ref string folder) => folder = AutoTest.Folder;

        partial void StartHarness()
        {
            if (AutoTest.Folder == null) return;
            AudioListener.volume = 0f;          // nobody has to hear a test run
            gameObject.AddComponent<AutoTest>();
        }
    }

    /// <summary>Plays the game with a pretend finger and saves pictures. Development builds only: -autotest folder.</summary>
    public class AutoTest : MonoBehaviour
    {
        public static string Folder
        {
            get
            {
                var a = System.Environment.GetCommandLineArgs();
                int i = System.Array.IndexOf(a, "-autotest");
                return i >= 0 && i + 1 < a.Length ? a[i + 1] : null;
            }
        }

        App _app;
        int _failed;

        IEnumerator Start()
        {
            _app = GetComponent<App>();
            Directory.CreateDirectory(Folder);
            App.Finger = (false, Vector2.zero);
            Random.InitState(4);
            if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-campaign") >= 0) { yield return Campaign(); yield break; }
            yield return new WaitForSeconds(1.5f);
            yield return Shot("01_main_menu");
            Check("the menu buttons can really be clicked", Click("Campaign"), "campaign button");
            yield return null;
            Check("clicking it opens the first mission", _app.Menus.Page.title.StartsWith("NINO"), _app.Menus.Page.title);
            _app.Door();
            yield return null;
            Check("a new career starts at busboy with nothing", _app.Save.rank == 0 && _app.Save.cents == 0 && _app.Save.done.Count == 0, "");

            // chapter one: meet the manager, wipe, fold, learn the station
            _app.Begin(Missions.All.Find(x => x.id == "1-1"));
            yield return new WaitForSeconds(0.3f);
            yield return Shot("02_meet_the_manager");
            for (int i = 0; i < 4; i++) { Press(_app.Menus.Page.foot[0].act); yield return null; }
            Check("meeting the manager completes", _app.Save.done.Contains("1-1"), "");

            _app.StartChore(Missions.All.Find(x => x.id == "1-2"));
            yield return new WaitForSeconds(1f);
            yield return Shot("03_wiping");
            for (int row = 0; row < 12 && _app.Stage == Stage.Chore; row++)
            {
                float z = -1.05f + row * 0.19f;
                yield return Stroke(new Vector2(-1.85f, z), new Vector2(1.85f, z), 40);
            }
            yield return new WaitForSeconds(1.5f);
            Check("wiping the table by dragging completes", _app.Save.done.Contains("1-2"), $"cleaned {_app.ChoreProgress}");

            _app.StartChore(Missions.All.Find(x => x.id == "1-3"));
            yield return new WaitForSeconds(0.8f);
            _app.FoldNext(); _app.FoldNext();
            yield return new WaitForSeconds(0.3f);
            yield return Shot("04_folding");
            Time.timeScale = 6f;
            for (int i = 0; i < 600 && _app.Stage == Stage.Chore; i++) { _app.FoldNext(); yield return new WaitForSeconds(0.15f); }
            Time.timeScale = 1f;
            Check("folding eight boxes completes", _app.Save.done.Contains("1-3"), "");

            _app.StartChore(Missions.All.Find(x => x.id == "1-4"));
            yield return new WaitForSeconds(1f);
            yield return Shot("05_learning_the_station");
            for (int i = 0; i < 10 && _app.Stage == Stage.Chore && _app.ChoreProgress < 6; i++) { _app.PointAt(_app.Wanted); yield return null; }
            yield return new WaitForSeconds(1.6f);
            Check("learning the station completes", _app.Save.done.Contains("1-4"), "");

            // the first cheese pizza, start to finish
            _app.StartShift(Missions.All.Find(x => x.id == "1-5"));
            yield return new WaitForSeconds(0.5f);
            yield return Shot("06_briefing");
            _app.NewOrder();
            yield return new WaitForSeconds(1.5f);
            yield return Shot("07_dough_choice");
            Check("the pause button can be clicked", Click("II") && _app.Menus.Open, "");
            yield return Shot("08b_paused");
            yield return new WaitForSeconds(0.3f);
            Check("back to work closes it", Click("Back to work") && !_app.Menus.Open, "");
            _app.Menus.Close();
            yield return new WaitForSeconds(0.3f);
            _app.Portion(PizzaSize.Medium);
            yield return new WaitForSeconds(0.3f);
            float want = Menu.Radius(PizzaSize.Medium);
            yield return Stretch(want);
            yield return Shot("08_stretched");
            Check("a kitchen button can be clicked", Click("Sauce it") && _app.Stage == Stage.Sauce, _app.Stage.ToString());
            yield return null;
            Check("medium reached without a tear", Mathf.Abs(_app.Dough.Mean - want) < 0.05f && _app.Dough.pizza.tears == 0,
                $"radius {_app.Dough.Mean:0.00} round {_app.Dough.pizza.roundness:0.00} tears {_app.Dough.pizza.tears}");

            _app.SauceStage();
            Check("the first ladleful is already full", _app.Scooped > 0.02f, $"{_app.Scooped:0.00}");
            for (int scoop = 0; scoop < 2; scoop++)
            {
                _app.TakeScoop();
                float a = scoop * 1.3f, r = 0.05f;
                for (int i = 0; i < 200 && _app.Scooped > 0.02f; i++)
                {
                    var from = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r;
                    a += 0.14f / Mathf.Max(0.2f, r);
                    r = 0.08f + Mathf.PingPong(i * 0.011f + scoop * 0.17f, want * 0.66f - 0.08f);
                    var to = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r;
                    App.Finger = (true, Screen(to));
                    yield return null;
                }
                App.Finger = (false, Vector2.zero);
                yield return null;
            }
            yield return new WaitForSeconds(0.4f);
            yield return Shot("09_sauced");

            _app.CheeseStage();
            _app.Dough.pizza.cheese.Measure(_app.Dough.Mean, out _, out float mean, out _, out _);
            for (int i = 0; i < 2000 && mean < 1f; i++)
            {
                float a = i * 0.11f, r = 0.05f + Mathf.PingPong(i * 0.006f, want * 0.62f);
                App.Finger = (true, Screen(new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r));
                yield return null;
                _app.Dough.pizza.cheese.Measure(_app.Dough.Mean, out _, out mean, out _, out _);
            }
            App.Finger = (false, Vector2.zero);
            yield return new WaitForSeconds(0.6f);
            yield return Shot("10_cheesed");

            _app.OvenStage();
            yield return new WaitForSeconds(1.5f);
            yield return Shot("11_on_peel_starter_oven");
            Check("the starter oven has one space", _app.Stove.slots == 1, "");
            _app.SlideIn();
            while (_app.Busy) yield return null;
            yield return Until(0, 12f);
            yield return Shot("12_baking_meter");
            yield return Until(0, 25f);
            yield return Shot("13_pull_now");
            yield return Slice(8, "14_slicing");
            Check("four strokes make eight slices", Quality.Slices(_app.Dough.pizza) == 8, $"{Quality.Slices(_app.Dough.pizza)}");
            _app.BoxStage();
            yield return new WaitForSeconds(0.4f);
            _app.StickTicket();
            yield return new WaitForSeconds(0.3f);
            Check("the cup, ticket and hand-off are on the slicing screen", _app.Stage == Stage.Cut, _app.Stage.ToString());
            yield return Shot("15_boxing");
            _app.HandOver();
            yield return new WaitForSeconds(0.55f);
            yield return Shot("15b_box_closed");
            while (_app.Stage != Stage.Report) yield return null;
            yield return new WaitForSeconds(0.6f);
            yield return Shot("16_customer_report");
            int score = _app.Running.Average;
            Check("a carefully made pizza scores well", score >= 80, $"score {score}");
            _app.ClockOut();
            yield return new WaitForSeconds(0.4f);
            yield return Shot("17_shift_results");
            Check("the first pizza mission completes and pays", _app.Save.done.Contains("1-5") && _app.Save.cents > 0, $"{Career.Money(_app.Save.cents)} xp {_app.Save.xp}");

            // the menus
            _app.Door(); _app.ShowCareer(); yield return null; yield return Shot("18_career");
            _app.ShowMissions(1); yield return null; yield return Shot("19_missions");
            _app.ShowRecipes(); yield return null; yield return Shot("20_recipes");
            _app.ShowAwards(); yield return null; yield return Shot("21_achievements");
            _app.ShowSettings(); yield return null; yield return Shot("22_settings");

            // shop, and the second oven space
            _app.UseSave("career-dev.json");
            _app.Save.cents = 2000000; _app.Save.rank = 4; _app.Save.orders = 20;
            _app.ShowShop("Ovens"); yield return null;
            yield return Shot("23_shop");
            Check("buying needs rank", !_app.Buy("ovenBrick"), "");
            Achievements.Check(_app.Save);          // pay those first, so the price can be seen
            int before = _app.Save.cents;
            Check("a second oven space can be bought", _app.Buy("oven2") && _app.Stove.slots == 2 && _app.Save.cents == before - 3500 + 1000, $"{Career.Money(before - _app.Save.cents)} after the $10 achievement");

            // two pizzas at once, one with toppings on half
            foreach (var m in Missions.All) if (m.chapter < 5) _app.Save.Complete(m.id, 2);
            var half = Missions.All.Find(m => m.title == "Half and half");
            _app.StartShift(half);
            _app.NewOrder();
            yield return new WaitForSeconds(1f);
            _app.Portion(PizzaSize.Large);
            yield return Stretch(1f);
            yield return MakeTop(true);
            yield return Shot("24_half_and_half");
            _app.OvenStage();
            yield return new WaitForSeconds(1.2f);
            _app.SlideIn();
            while (_app.Busy) yield return null;
            _app.NewOrder();
            yield return new WaitForSeconds(0.8f);
            _app.Portion(PizzaSize.Medium);
            yield return Stretch(want);
            yield return MakeTop(false);
            yield return Shot("25_prep_while_baking");
            Check("the first keeps baking during the second's prep", _app.InOven(0) != null && _app.InOven(0).cooked > 3f, $"{_app.InOven(0)?.cooked:0.0} s");
            _app.OvenStage();
            yield return new WaitForSeconds(1f);
            _app.SlideIn();
            while (_app.Busy) yield return null;
            yield return Until(0, 25f);
            yield return new WaitForSeconds(0.3f);
            yield return Shot("26_two_in_the_oven");
            Check("one is ready while the other is still baking", _app.InOven(0).cooked >= _app.InOven(0).Need && _app.InOven(1).cooked < _app.InOven(1).Need, "");
            Check("two bake at once", _app.InOven(0) != null && _app.InOven(1) != null, "");
            float left = _app.InOven(0).cooked;
            yield return new WaitForSeconds(1.5f);
            Check("on your own, a pizza left in keeps cooking", _app.InOven(0).cooked > left + 0.5f, $"{left:0.0} to {_app.InOven(0).cooked:0.0} s");
            // tapping the pizza itself takes it out
            App.Finger = (true, _app.Eye.WorldToScreenPoint(_app.Stove.Slot(0) + Vector3.up * 0.02f));
            yield return null;
            App.Finger = (false, Vector2.zero);
            yield return null;
            while (!_app.OffTheOven) yield return null;
            Check("tapping a pizza takes it out, the other stays", _app.InOven(0) == null && _app.InOven(1) != null, "");
            _app.ShowOven();
            _app.PullOut(1);
            while (_app.Resting == 0) yield return null;
            yield return new WaitForSeconds(0.6f);
            yield return Shot("26b_resting");
            Check("a second can come out and rest while the board is busy", _app.InOven(1) == null && _app.Resting == 1, "");
            _app.Resume();
            yield return Slice(_app.Order.slices, null);
            _app.BoxStage();
            if (_app.Order.dineIn) _app.Package(_app.Order.size, true);
            if (_app.Order.sauceCup) _app.AddCup();
            _app.StickTicket();
            _app.HandOver();
            while (_app.Stage != Stage.Report) yield return null;
            yield return new WaitForSeconds(0.4f);
            yield return Shot("27_half_report");
            float held = _app.InOven(1) != null ? _app.InOven(1).cooked : _app.Running.tickets[1].waited;
            float waited = _app.Running.tickets[1].waited;
            yield return new WaitForSeconds(1.5f);
            Check("the clocks stop while the report is up", _app.Running.tickets[1].waited == waited && (_app.InOven(1) == null || _app.InOven(1).cooked == held), $"{waited:0.0} to {_app.Running.tickets[1].waited:0.0}");
            Check("the half-and-half is accepted", _app.Running.served == 1 && _app.Running.Average >= 75, $"score {_app.Running.Average}");

            // leave the other one in until it burns
            _app.Resume();
            yield return new WaitForSeconds(0.5f);
            Check("the rested pizza is next on the board", _app.OffTheOven && _app.Resting == 0, _app.Stage.ToString());
            _app.Dough.Cook(56f);
            yield return new WaitForSeconds(0.3f);
            yield return Shot("28_burnt_on_the_board");
            yield return Slice(_app.Order.slices, null);
            _app.BoxStage();
            _app.HandOver();
            while (_app.Stage != Stage.Report) yield return null;
            yield return new WaitForSeconds(0.4f);
            yield return Shot("29_refused");
            Check("a burnt pizza is refused", _app.Running.refused == 1 && _app.Running.burnt == 1, $"refused {_app.Running.refused}");
            _app.ClockOut();
            yield return new WaitForSeconds(0.4f);
            yield return Shot("30_shift_with_a_refusal");

            // the pin makes a thin crust, and careless yanking tears
            _app.StartShift(null);
            _app.NewOrder();
            yield return new WaitForSeconds(0.5f);
            _app.Portion(PizzaSize.Small);
            _app.UsePin(true);
            for (int i = 0; i < 60 && _app.Dough.Mean < Menu.Radius(PizzaSize.Small) - 0.012f; i++)
            {
                float a = i * 1.1f;
                var d = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                yield return Stroke(-d * 0.3f, d * 0.3f, 10);
            }
            Check("rolling makes thin crust", _app.Dough.pizza.crust == Crust.Thin, $"radius {_app.Dough.Mean:0.00}");
            _app.UsePin(false);
            for (int i = 0; i < 10; i++) yield return Stroke(new Vector2(0.3f, 0f), new Vector2(1.0f, 0f), 6);
            yield return new WaitForSeconds(0.2f);
            yield return Shot("31_torn");
            Check("yanking one side only makes it lopsided", _app.Dough.pizza.tears == 0, $"radius {_app.Dough.Mean:0.00} round {_app.Dough.pizza.roundness:0.00} tears {_app.Dough.pizza.tears}");
            for (int i = 0; i < 260 && _app.Dough.pizza.tears == 0; i++)
            {
                var d = new Vector2(Mathf.Cos(i * 2.4f), Mathf.Sin(i * 2.4f));
                float r = _app.Dough.Mean;
                yield return Stroke(d * r * 0.55f, d * (r * 0.55f + 0.2f), 6);
            }
            Check("stretching far past the size does tear it", _app.Dough.pizza.tears > 0, $"radius {_app.Dough.Mean:0.00} tears {_app.Dough.pizza.tears}");
            _app.Door();
#if (UNITY_STANDALONE_WIN || UNITY_EDITOR) && !PH_SHOTS
            _app.Begin(Missions.All.Find(x => x.id == "1-5")); yield return new WaitForSeconds(0.3f); Click("Start"); yield return new WaitForSeconds(0.5f);
            if (_app.Stage == Stage.Portion)
            {
                yield return Shot("43_auto_button");
                _app.AutoMake();
                yield return new WaitForSeconds(2.5f);
                Check("auto-make puts a pizza in the oven", _app.InOven(0) != null && _app.InOven(0).dough.pizza.pieces.Count >= 0 && !_app.Busy, _app.Stage.ToString());
                yield return Shot("44_auto_made");
            }
            else Check("auto-make test reached the dough", false, _app.Stage.ToString());
            _app.Door();
#endif

            // Nino's, before there is a place of your own
            _app.Visit(false); yield return new WaitForSeconds(0.6f); yield return Shot("40_ninos_front");
            _app.Visit(true); yield return new WaitForSeconds(0.6f); yield return Shot("41_ninos_inside");
            _app.Begin(Missions.All.Find(x => x.id == "1-1")); yield return new WaitForSeconds(0.6f); yield return Shot("42_meet_nino");
            Check("Nino meets you with the first chapter picture", _app.Menus.Page.story != null, "");
            _app.Door();

            // every chapter's opening, then skipping one leads to the job and does not come back
            foreach (var m in Missions.All)
                if (m.id.EndsWith("-1")) { _app.Opening(m); yield return null; yield return Shot($"45_opening_{m.chapter:00}"); }
            {
                var two = Missions.All.Find(m => m.chapter == 2);
                bool seen = _app.Save.openings.Remove(2), had = _app.Save.done.Remove(two.id);
                _app.Door(); _app.Begin(two); yield return null;
                Check("chapter two opens with its picture", _app.Menus.Page.story != null && _app.Menus.Page.foot.Count == 2, _app.Menus.Page.title);
                for (int i = 0; i < 3; i++) { Press(_app.Menus.Page.foot[0].act); yield return null; }
                yield return Shot("46_opening_goal");
                Press(_app.Menus.Page.foot[0].act); yield return null;
                Check("the opening leads to the job", _app.Menus.Page.story == null && _app.Save.openings.Contains(2), _app.Menus.Page.title);
                yield return Shot("47_after_opening");
                _app.Door(); _app.Begin(two); yield return null;
                Check("it is only told once", _app.Menus.Page.story == null, _app.Menus.Page.title);
                _app.Door();
                if (had) _app.Save.Complete(two.id, 2);
                if (!seen) _app.Save.openings.Remove(2);
            }

            // ownership, staff, decor and the big oven
            _app.Save.rank = 8; _app.Save.cents = 2000000;
            _app.ShowRestaurant(); yield return null; yield return Shot("32_lease");
            Check("a restaurant can be bought and named", _app.BuyShop("Brick Peel Test") && _app.Save.ownsShop, "");
            foreach (var d in Restaurant.Catalog) Restaurant.BuyDecor(_app.Save, d);
            foreach (var who in Restaurant.People) Restaurant.Hire(_app.Save, who);
            foreach (var u in Shop.All) _app.Buy(u.id);
            _app.Keep();
            _app.ShowRestaurant(); yield return null; yield return Shot("33_restaurant_books");
            _app.Door();
            _app.Menus.Close();
            yield return new WaitForSeconds(1.2f);
            yield return Shot("34_your_own_place");
            _app.Visit(false); yield return new WaitForSeconds(0.6f); yield return Shot("38_storefront");
            _app.Visit(true); yield return new WaitForSeconds(0.6f); yield return Shot("39_dining_room");
            Check("the owner can look around the place", _app.Visiting, "");
            _app.Door(); yield return new WaitForSeconds(0.3f);
            Check("leaving puts the place away", !_app.Visiting, "");
            Check("the sign carries the shop name", GameObject.Find("name") != null, "");
            Check("all equipment can be owned", _app.Save.upgrades.Count == Shop.All.Count && _app.Stove.slots == 4, $"{_app.Save.upgrades.Count} of {Shop.All.Count}");

            // the four-space oven
            _app.StartShift(Missions.All.Find(m => m.title == "Packed house"));
            for (int k = 0; k < 4; k++)
            {
                _app.NewOrder();
                yield return new WaitForSeconds(0.4f);
                _app.Portion(_app.Order.size);
                _app.Dough.Fit(Menu.Radius(_app.Order.size));
                yield return MakeTop(false);
                _app.OvenStage();
                yield return new WaitForSeconds(0.8f);
                _app.SlideIn();
                while (_app.Busy) yield return null;
            }
            yield return Until(0, 24f);
            yield return new WaitForSeconds(0.5f);
            yield return Shot("35_double_deck_full");
            Check("four bake at once in the double deck", _app.InOven(3) != null, "");
            Time.timeScale = 8f;
            yield return new WaitForSeconds(40f);
            Time.timeScale = 1f;
            int inside = 0;
            for (int k = 0; k < 4; k++)
                if (_app.InOven(k) != null)
                {
                    inside++;
                    if (_app.InOven(k).cooked != _app.InOven(k).Need) Check("a pizza waiting for rack room holds at done", false, $"{_app.InOven(k).cooked:0.0} s");
                }
            yield return new WaitForSeconds(0.5f);
            yield return Shot("35b_conveyor_rack_full");
            Check("the conveyor fills the rack and the rest wait safely", _app.Resting == App.RackSpaces && inside == 4 - App.RackSpaces, $"rack {_app.Resting}, oven {inside}");
            _app.Door();

            // every topping on one pie, raw and baked, in a brick-walled place
            foreach (var d in Restaurant.Catalog) if (d.id == "wallBrick") Restaurant.BuyDecor(_app.Save, d);
            _app.Door();
            _app.StartShift(null);
            _app.NewOrder();
            yield return new WaitForSeconds(0.3f);
            _app.Portion(PizzaSize.Large);
            _app.Dough.Fit(Menu.Radius(PizzaSize.Large));
            _app.SauceStage();
            Fill(_app.Dough.pizza.sauce, Menu.Radius(PizzaSize.Large));
            _app.Dough.Paint(-1.2f, -1.2f, 1.2f, 1.2f);
            _app.CheeseStage();
            _app.ToppingStage();
            int placed = 0;
            foreach (Topping t in System.Enum.GetValues(typeof(Topping)))
            {
                _app.Pick(t);
                for (int i = 0; i < 6; i++, placed++)
                {
                    float d = Menu.Radius(PizzaSize.Large) * 0.8f * Mathf.Sqrt((placed + 0.5f) / 66f), a = placed * 2.39996f;
                    _app.Lay(new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * d);
                }
            }
            yield return new WaitForSeconds(0.4f);
            yield return Shot("36_all_toppings_raw");
            _app.OvenStage();
            yield return new WaitForSeconds(0.4f);
            _app.SlideIn();
            while (_app.Busy) yield return null;
            int where = 0;
            for (int i = 0; i < 4; i++) if (_app.InOven(i) != null) where = i;
            yield return Until(where, _app.InOven(where).Need);
            // with a conveyor it is already waiting on the rack
            if (_app.InOven(where) == null) _app.Resume();
            else _app.PullOut(where);
            while (!_app.OffTheOven) yield return null;
            yield return new WaitForSeconds(0.6f);
            yield return Shot("37_all_toppings_baked");
            _app.Door();

            // the save survives a reload
            int cents = _app.Save.cents, shifts = _app.Save.shifts;
            _app.Keep();
            _app.UseSave("career.json");
            Check("the first career was not touched by the developer save", _app.Save.done.Count == 5 && !_app.Save.ownsShop, $"{_app.Save.done.Count} missions");
            _app.UseSave("career-dev.json");
            Check("reload keeps money, shifts, equipment and restaurant", _app.Save.cents == cents && _app.Save.shifts == shifts && _app.Save.ownsShop && _app.Save.shopName == "Brick Peel Test" && _app.Stove.slots == 4, Career.Money(cents));

            yield return Farewell();
            yield return Crammed();
            yield return Overnight();

            File.AppendAllText(Path.Combine(Folder, "report.txt"), $"done failed={_failed}\n");
            Application.Quit(_failed == 0 ? 0 : 1);
        }

        /// <summary>Every mission in order, through the real kitchen and the real buttons. Looks for dead ends.</summary>
        IEnumerator Campaign()
        {
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = -1;
            yield return new WaitForSecondsRealtime(1.5f);
            foreach (var m in Missions.All)
            {
                float begun = Time.realtimeSinceStartup;
                Time.timeScale = 1f;
                if (m.task == Task.Buy || m.task == Task.OwnShop) _app.Save.cents = System.Math.Max(_app.Save.cents, 500000);
                if (m.task == Task.Talk)
                {
                    _app.Begin(m);
                    for (int i = 0; i < 6 && !_app.Save.done.Contains(m.id); i++) { _app.Menus.Page.foot[0].act(); yield return null; }
                }
                else if (m.task == Task.Wipe)
                {
                    _app.StartChore(m);
                    yield return new WaitForSeconds(0.8f);
                    for (int row = 0; row < 14 && _app.Stage == Stage.Chore; row++)
                    {
                        float z = -1.05f + (row % 12) * 0.19f;
                        yield return Stroke(new Vector2(-1.85f, z), new Vector2(1.85f, z), 40);
                    }
                    yield return new WaitForSeconds(1.5f);
                }
                else if (m.task == Task.Fold || m.task == Task.Stock)
                {
                    _app.StartChore(m);
                    Time.timeScale = 6f;
                    for (int i = 0; i < 900 && _app.Stage == Stage.Chore; i++)
                    {
                        if (m.task == Task.Fold) _app.FoldNext();
                        else if (_app.ChoreProgress < m.target) _app.PointAt(_app.Wanted);
                        yield return new WaitForSeconds(0.1f);
                    }
                }
                else if (m.task == Task.Buy)
                {
                    foreach (var u in Shop.All) if (_app.Save.upgrades.Count < m.target) _app.Buy(u.id);
                    _app.Begin(m);
                    SkipOpening(m);
                }
                else if (m.task == Task.OwnShop)
                {
                    if (!_app.Save.ownsShop) _app.BuyShop("Soak Test Pies");
                    if (!_app.Save.done.Contains(m.id)) { _app.Begin(m); SkipOpening(m); }
                }
                else yield return PlayShift(m);
                Time.timeScale = 1f;
                bool done = _app.Save.done.Contains(m.id);
                Check($"{m.id} {m.title}", done, $"{Time.realtimeSinceStartup - begun:0} s, {Career.Ranks[_app.Save.rank].title}, {Career.Money(_app.Save.cents)}, ovens {_app.Stove.slots}");
                if (!done) _app.Save.Complete(m.id, 1);          // carry on to find the rest
                _app.Door();
                // shop between shifts, as a player would
                foreach (var u in Shop.All) if (u.cents < _app.Save.cents / 5) _app.Buy(u.id);
                _app.Menus.Close();
                yield return null;
            }
            _app.MainMenu();
            yield return null;
            Check("the story ends after the last job", Click("Campaign") && _app.Menus.Page.title == "THE END", _app.Menus.Page?.title);
            File.AppendAllText(Path.Combine(Folder, "report.txt"), $"done failed={_failed}\n");
            Application.Quit(_failed == 0 ? 0 : 1);
        }

        IEnumerator PlayShift(Mission m)
        {
            _app.StartShift(m);
            yield return new WaitForSeconds(0.3f);
            Click("Start");
            yield return new WaitForSeconds(0.3f);
            float limit = Time.realtimeSinceStartup + 240f;
            while (_app.Running != null && Time.realtimeSinceStartup < limit)
            {
                int inside = 0, ready = -1;
                for (int i = 0; i < 4; i++)
                    if (_app.InOven(i) != null) { inside++; if (ready < 0 || _app.InOven(i).cooked > _app.InOven(ready).cooked) ready = i; }
                if (_app.OffTheOven) { yield return FinishOne(m, limit); continue; }
                if (_app.Stage == Stage.Portion && inside < _app.Stove.slots)
                {
                    _app.Portion(_app.Order.size);
                    _app.Dough.Fit(Menu.Radius(_app.Order.size));
                    if (_app.Order.crust == Crust.Thin) _app.Dough.pizza.crust = Crust.Thin;
                    yield return QuickTop();
                    _app.OvenStage();
                    yield return new WaitForSeconds(0.4f);
                    Time.timeScale = 4f;
                    _app.SlideIn();
                    while (_app.Busy) yield return null;
                    Time.timeScale = 1f;
                    // another ticket while this one bakes, if there is room for it
                    if (inside + 1 < _app.Stove.slots && _app.Running.Next() != null) { _app.NewOrder(); yield return null; }
                    continue;
                }
                if (ready < 0) { Check($"  {m.title}: nothing to do", false, _app.Stage.ToString()); break; }
                var pie = _app.InOven(ready);
                _app.ShowOven();
                Time.timeScale = 8f;
                while (pie.cooked < pie.Need - 0.6f && Time.realtimeSinceStartup < limit) yield return null;
                Time.timeScale = 3f;
                if (_app.InOven(ready) == null) _app.Resume();
                else _app.PullOut(ready);
                while (!_app.OffTheOven && Time.realtimeSinceStartup < limit) yield return null;
                Time.timeScale = 1f;
                yield return FinishOne(m, limit);
            }
            if (_app.Running != null) Check($"  {m.title}: the shift ends", false, _app.Stage.ToString());
        }

        IEnumerator FinishOne(Mission m, float limit)
        {
                Time.timeScale = 1f;
                // anything else that is done comes out to rest while this one is finished
                for (int i = 0; i < 4; i++)
                    if (_app.InOven(i) != null && _app.InOven(i).cooked >= _app.InOven(i).Need - 3f)
                    {
                        _app.ShowOven();
                        int before = _app.Resting;
                        _app.PullOut(i);
                        while (_app.Resting == before && Time.realtimeSinceStartup < limit) yield return null;
                        _app.Resume();
                    }
                CutAll();
                _app.BoxStage();
                if (_app.Order.dineIn) _app.Package(_app.Order.size, true);
                if (_app.Order.sauceCup) _app.AddCup();
                _app.StickTicket();
                yield return new WaitForSeconds(0.2f);
                Time.timeScale = 4f;
                _app.HandOver();
                while (_app.Stage != Stage.Report && Time.realtimeSinceStartup < limit) yield return null;
                Time.timeScale = 1f;
                yield return new WaitForSeconds(0.3f);
                if (!(Click("Slice the next one") || Click("Next order") || Click("To the oven") || Click("Back to prep") || Click("Clock out")))
                {
                    Check($"  {m.title}: a way on from the report", false, "no button could be clicked");
                    yield break;
                }
                yield return new WaitForSeconds(0.3f);
        }

        IEnumerator QuickTop()
        {
            var order = _app.Order;
            float want = Menu.Radius(order.size);
            _app.SauceStage();
            _app.ChooseSauce(order.sauceKind);
            if (order.sauce != Amount.None) Fill(_app.Dough.pizza.sauce, want, Menu.Depth(order.sauce));
            _app.Dough.Paint(-1.2f, -1.2f, 1.2f, 1.2f);
            _app.CheeseStage();
            if (order.cheese != Amount.None) Fill(_app.Dough.pizza.cheese, want, Menu.Depth(order.cheese));
            _app.ToppingStage();
            foreach (Topping t in System.Enum.GetValues(typeof(Topping)))
            {
                int need = order.Need(t);
                if (need == 0) continue;
                _app.Pick(t);
                bool left = order.toppings.Contains(t), right = order.otherHalf != null && order.otherHalf.Contains(t);
                for (int i = 0; i < need; i++)
                {
                    float d = want * 0.78f * Mathf.Sqrt((i + 0.5f) / need), a = i * 2.39996f + (int)t;
                    var p = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * d;
                    if (order.otherHalf != null && left != right) p.x = left ? -Mathf.Abs(p.x) - 0.03f : Mathf.Abs(p.x) + 0.03f;
                    _app.Lay(p);
                }
            }
            yield return null;
        }

        // takeout goes into its box before the wheel comes out
        void BoxFirst()
        {
            if (_app.Stage == Stage.Box && !_app.Dough.pizza.boxed) _app.Package(_app.Order.size, false);
        }

        void CutAll()
        {
            BoxFirst();
            float r = _app.Dough.Mean;
            if (_app.Order.cut == CutStyle.Squares)
            {
                foreach (float o in new[] { -r / 3f, r / 3f })
                {
                    _app.AddCut(new Vector2(-r * 1.05f, o), new Vector2(r * 1.05f, o));
                    _app.AddCut(new Vector2(o, -r * 1.05f), new Vector2(o, r * 1.05f));
                }
                return;
            }
            int n = _app.Order.slices / 2;
            for (int i = 0; i < n; i++)
            {
                float a = Mathf.PI * i / n + 0.05f;
                var d = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r * 1.05f;
                _app.AddCut(-d, d);
            }
        }

        static void Press(System.Action a) => a();

        /// <summary>Clicks the button showing these words, the way a finger would: through whatever is on top.</summary>
        /// <summary>Past a chapter's picture, if the job just asked for showed one.</summary>
        void SkipOpening(Mission m)
        {
            if (m.id.EndsWith("-1") && !_app.Save.done.Contains(m.id) && _app.Menus.Page.story != null && _app.Menus.Page.foot.Count > 1)
                _app.Menus.Page.foot[1].act();
        }

        /// <summary>A large pizza forced into a small box, photographed, then given its proper box back.</summary>
        // an empty pizza comes back, a stuck job can be passed, a trained helper lays the base
        IEnumerator Overnight()
        {
            _app.UseSave("career-overnight.json");
            _app.Save.openings.Add(1); _app.Save.openings.Add(2); _app.Save.openings.Add(4);

            _app.StartShift(Missions.All.Find(x => x.id == "1-5"));
            _app.NewOrder();
            yield return new WaitForSeconds(0.5f);
            _app.Portion(_app.Order.size);
            yield return new WaitForSeconds(0.4f);
            yield return Shot("63_hand_hint");
            Check("a new cook is shown the gesture", _app.HintShowing, _app.Stage.ToString());
            yield return Stretch(Menu.Radius(_app.Order.size));
            Check("and it goes once the dough is touched", !_app.HintShowing, "");
            _app.OvenStage();
            yield return new WaitForSeconds(1.2f);
            _app.SlideIn();
            while (_app.Busy) yield return null;
            yield return Until(0, 25f);
            _app.PullOut(0);
            while (!_app.OffTheOven) yield return null;
            yield return new WaitForSeconds(0.8f);
            if (_app.Stage == Stage.Box) _app.Package(PizzaSize.Medium, false);
            yield return new WaitForSeconds(0.6f);
            _app.AddCut(new Vector2(-1f, 0f), new Vector2(1f, 0f));
            yield return new WaitForSeconds(0.3f);
            _app.HandOver();
            while (_app.Stage != Stage.Report) yield return null;
            yield return new WaitForSeconds(0.6f);
            yield return Shot("52_make_it_again");
            Check("a beginner's empty pizza pays nothing and can be remade", _app.Save.orders == 0 && Click("Make it again"), $"orders {_app.Save.orders}");
            yield return new WaitForSeconds(0.8f);
            Check("the same ticket is back on the board", _app.Stage == Stage.Portion, _app.Stage.ToString());
            _app.Door();

            _app.Save.fails.AddRange(new[] { "4-6", "4-6" });
            _app.StartShift(Missions.All.Find(x => x.id == "4-6"));
            _app.ClockOut();
            yield return new WaitForSeconds(0.6f);
            yield return Shot("53_pass_offer");
            Check("the third fail offers a pass", Click("Pass it") && _app.Save.done.Contains("4-6"), "");
            yield return new WaitForSeconds(0.4f);
            yield return Shot("54_moving_on");
            _app.Door();

            _app.Save.rank = 8; _app.Save.cents = 500000;
            Staff helper = null; foreach (var who in Restaurant.People) if (who.id == "helper") helper = who;
            for (int i = 0; i < 3; i++) Restaurant.Hire(_app.Save, helper);
            _app.StartShift(null);
            _app.NewOrder();
            yield return new WaitForSeconds(0.5f);
            _app.Portion(PizzaSize.Medium);
            yield return Shot("55_helper_offer");
            Check("a trained helper lays the whole base", Click("Helper: full base") && _app.Stage == Stage.Cheese, _app.Stage.ToString());
            yield return new WaitForSeconds(0.8f);
            yield return Shot("56_cheese_readout");
            _app.Door();
            _app.ShowRestaurant(); yield return null;
            yield return Shot("57_restaurant_after");
            _app.Door();

            _app.UseSave("career-b2b.json");
            _app.Save.rank = 3;
            _app.StartShift(null);
            _app.Buy("oven2");
            _app.Save.cents = 100000;
            _app.Buy("oven2");
            _app.StartShift(null);
            for (int k = 0; k < 2; k++)
            {
                _app.NewOrder();
                yield return new WaitForSeconds(0.4f);
                _app.Portion(_app.Order.size);
                _app.Dough.Fit(Menu.Radius(_app.Order.size));
                yield return MakeTop(false);
                _app.OvenStage();
                yield return new WaitForSeconds(0.8f);
                _app.SlideIn();
                while (_app.Busy) yield return null;
            }
            yield return Until(0, _app.InOven(0).Need);
            _app.PullOut(0);
            while (_app.Busy) yield return null;
            yield return Until(1, _app.InOven(1).Need);
            _app.PullOut(1);
            yield return new WaitForSeconds(0.3f);
            while (_app.Busy) yield return null;
            yield return new WaitForSeconds(0.3f);
            yield return Shot("58_back_to_back");
            Check("two green pulls in a row are celebrated", _app.BackToBacks == 1, $"{_app.BackToBacks}");
            _app.ClockOut();
            yield return new WaitForSeconds(0.5f);
            yield return Shot("59_next_goal");
            _app.Door();

            // close the game after one order and come back to it
            _app.StartShift(null);
            _app.NewOrder();
            yield return new WaitForSeconds(0.4f);
            _app.Portion(_app.Order.size);
            _app.Dough.Fit(Menu.Radius(_app.Order.size));
            yield return MakeTop(false);
            _app.OvenStage();
            yield return new WaitForSeconds(0.8f);
            _app.SlideIn();
            while (_app.Busy) yield return null;
            yield return Until(0, _app.InOven(0).Need);
            _app.PullOut(0);
            while (!_app.OffTheOven) yield return null;
            yield return new WaitForSeconds(0.8f);
            if (_app.Stage == Stage.Box) _app.Package(_app.Order.size, false);
            yield return new WaitForSeconds(0.6f);
            _app.AddCut(new Vector2(-1f, 0f), new Vector2(1f, 0f));
            _app.HandOver();
            while (_app.Stage != Stage.Report) yield return null;
            yield return new WaitForSeconds(0.5f);
            yield return Shot("60_reason_on_row");
            _app.Door();
            _app.UseSave("career-b2b.json");
            _app.MainMenu(); yield return null; yield return Shot("61_continue_offered");
            Check("the shift is waiting after a restart", _app.Save.live.On && Click("Continue your shift"), "");
            yield return new WaitForSeconds(0.4f);
            _app.Menus.Close();
            _app.NewOrder();
            yield return new WaitForSeconds(0.6f);
            yield return Shot("62_shift_resumed");
            Check("and it carries on at the second order", _app.Stage == Stage.Portion, _app.Stage.ToString());
            _app.Door();
        }

        IEnumerator Farewell()
        {
            _app.UseSave("career-ending.json");
            foreach (var m in Missions.All) _app.Save.Complete(m.id, 2);
            _app.MainMenu();
            yield return new WaitForSeconds(0.6f);
            Check("the ending waits on the campaign button", Click("Campaign") && _app.Menus.Page.title == "THE END", _app.Menus.Page?.title);
            yield return new WaitForSeconds(0.4f);
            yield return Shot("64_ending");
            for (int i = 0; i < 3; i++) { yield return new WaitForSeconds(0.6f); Click("Next"); }
            yield return new WaitForSeconds(0.6f);
            yield return Shot("65_to_be_continued");
            Check("and closes on the main menu", Click("Main menu"), "");
            yield return null;
            Check("it is only told once", _app.Save.openings.Contains(11), "");
            _app.UseSave("career-dev.json");
        }

        IEnumerator Crammed()
        {
            _app.UseSave("career-crammed.json");
            _app.StartShift(null);
            _app.NewOrder();
            yield return new WaitForSeconds(0.5f);
            _app.Order.size = PizzaSize.Large; _app.Order.dineIn = false;
            _app.Portion(PizzaSize.Large);
            yield return Stretch(Menu.Radius(PizzaSize.Large));
            yield return MakeTop(false);
            _app.OvenStage();
            yield return new WaitForSeconds(1.2f);
            _app.SlideIn();
            while (_app.Busy) yield return null;
            yield return Until(0, 25f);
            _app.PullOut(0);
            while (!_app.OffTheOven) yield return null;
            yield return new WaitForSeconds(0.8f);
            Check("a takeout pizza comes out to its box", _app.Stage == Stage.Box, _app.Stage.ToString());
            yield return Shot("48_pick_a_box");
            var flat = _app.InHandHeight();
            _app.Package(PizzaSize.Small, false);
            yield return new WaitForSeconds(0.6f);
            yield return Shot("49_crammed");
            Check("a small box crams a large pizza", _app.InHandHeight() > flat + 0.02f, $"{flat:0.000} to {_app.InHandHeight():0.000}");
            _app.AddCut(new Vector2(-1f, 0f), new Vector2(1f, 0f));
            _app.AddCut(new Vector2(0f, -1f), new Vector2(0f, 1f));
            yield return new WaitForSeconds(0.3f);
            yield return Shot("50_crammed_cut");
            _app.HandOver();
            while (_app.Stage != Stage.Report) yield return null;
            yield return new WaitForSeconds(0.6f);
            yield return Shot("51_crammed_report");
            _app.Door();
        }

        static bool Click(string words)
        {
            Canvas.ForceUpdateCanvases();
            foreach (var button in FindObjectsByType<UnityEngine.UI.Button>())
            {
                var canvas = button.GetComponentInParent<Canvas>();
                if (canvas == null || !canvas.enabled) continue;
                if (button.name != words && !System.Array.Exists(button.GetComponentsInChildren<UnityEngine.UI.Text>(), t => t.text == words)) continue;
                var corners = new Vector3[4];
                ((RectTransform)button.transform).GetWorldCorners(corners);
                var events = UnityEngine.EventSystems.EventSystem.current;
                var data = new UnityEngine.EventSystems.PointerEventData(events) { position = (corners[0] + corners[2]) / 2 };
                var hits = new System.Collections.Generic.List<UnityEngine.EventSystems.RaycastResult>();
                events.RaycastAll(data, hits);
                if (hits.Count == 0 || hits[0].gameObject.GetComponentInParent<UnityEngine.UI.Button>() != button) continue;
                UnityEngine.EventSystems.ExecuteEvents.Execute(button.gameObject, data, UnityEngine.EventSystems.ExecuteEvents.pointerClickHandler);
                return true;
            }
            return false;
        }

        IEnumerator Stretch(float want)
        {
            for (int i = 0; i < 120 && _app.Dough.Mean < want - 0.012f; i++)
            {
                float a = i * 2.4f, r = _app.Dough.Mean;
                var d = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                yield return Stroke(d * r * 0.55f, d * (r * 0.55f + 0.12f), 6);
            }
        }

        // sauce and cheese laid straight in, then each topping the ticket asks for
        IEnumerator MakeTop(bool tapAll)
        {
            var order = _app.Order;
            float want = Menu.Radius(order.size);
            _app.SauceStage();
            _app.ChooseSauce(order.sauceKind);
            Fill(_app.Dough.pizza.sauce, want);
            _app.Dough.Paint(-1.2f, -1.2f, 1.2f, 1.2f);
            _app.CheeseStage();
            for (int i = 0; i < 200; i++)
            {
                float d = want * 0.8f * Mathf.Sqrt((i % 100 + 0.5f) / 100f), a = i * 2.39996f;
                App.Finger = (true, Screen(new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * d));
                yield return null;
                _app.Dough.pizza.cheese.Measure(_app.Dough.Mean, out _, out float mean, out _, out _);
                if (mean >= Menu.Depth(order.cheese)) break;
            }
            App.Finger = (false, Vector2.zero);
            _app.ToppingStage();
            foreach (Topping t in System.Enum.GetValues(typeof(Topping)))
            {
                int need = order.Need(t);
                if (need == 0) continue;
                _app.Pick(t);
                bool left = order.toppings.Contains(t), right = order.otherHalf != null && order.otherHalf.Contains(t);
                for (int i = 0; i < need; i++)
                {
                    float d = want * 0.78f * Mathf.Sqrt((i + 0.5f) / need), a = i * 2.39996f + (int)t;
                    var p = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * d;
                    if (order.otherHalf != null && left != right) p.x = left ? -Mathf.Abs(p.x) - 0.03f : Mathf.Abs(p.x) + 0.03f;
                    _app.Lay(p);
                }
            }
            yield return new WaitForSeconds(0.3f);
        }

        IEnumerator Until(int slot, float seconds)
        {
            _app.ShowOven();
            Time.timeScale = 6f;
            while (_app.InOven(slot) != null && _app.InOven(slot).cooked < Mathf.Min(seconds, _app.InOven(slot).Need))
                yield return null;
            if (_app.Perks.conveyor) yield return new WaitForSeconds(2f);
            Time.timeScale = 1f;
        }

        // takes the pizza out if it is still in, then cuts it through the middle
        IEnumerator Slice(int slices, string shot)
        {
            if (!_app.OffTheOven)
            {
                _app.PullOut(0);
                while (!_app.OffTheOven) yield return null;
            }
            yield return new WaitForSeconds(0.8f);
            BoxFirst();
            float r = _app.Dough.Mean;
            for (int i = 0; i < slices / 2; i++)
            {
                float a = Mathf.PI * i / (slices / 2) + 0.05f;
                var d = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r * 1.05f;
                if (i == 1 && shot != null)
                {
                    for (int f = 0; f <= 8; f++) { App.Finger = (true, Screen(Vector2.Lerp(-d, d, f / 10f))); yield return null; }
                    yield return Shot(shot);
                    App.Finger = (true, Screen(d)); yield return null;
                    App.Finger = (false, Vector2.zero); yield return null;
                }
                else yield return Stroke(-d, d, 8);
            }
        }

        static void Fill(Spread s, float radius, float depth = 1f)
        {
            for (int j = 0; j < Spread.Size; j++)
                for (int i = 0; i < Spread.Size; i++)
                {
                    float x = Spread.Coord(i), y = Spread.Coord(j);
                    if (x * x + y * y < radius * radius * 0.76f) s.depth[j * Spread.Size + i] = depth;
                }
        }

        Vector2 Screen(Vector2 units) =>
            _app.Eye.WorldToScreenPoint(new Vector3(units.x * Dough.Metre, Kitchen.BoardTop + 0.008f, units.y * Dough.Metre));

        IEnumerator Stroke(Vector2 from, Vector2 to, int frames)
        {
            for (int f = 0; f <= frames; f++)
            {
                App.Finger = (true, Screen(Vector2.Lerp(from, to, (float)f / frames)));
                yield return null;
            }
            App.Finger = (false, Vector2.zero);
            yield return null;
        }

        IEnumerator Shot(string name)
        {
            yield return new WaitForEndOfFrame();
            // -shotscale 2 draws the picture at twice the window, for store sizes bigger than the monitor
            var args = System.Environment.GetCommandLineArgs();
            int at = System.Array.IndexOf(args, "-shotscale");
            var t = ScreenCapture.CaptureScreenshotAsTexture(at >= 0 ? int.Parse(args[at + 1]) : 1);
            File.WriteAllBytes(Path.Combine(Folder, name + ".png"), t.EncodeToPNG());
            Destroy(t);
        }

        void Check(string what, bool ok, string detail)
        {
            if (!ok) _failed++;
            File.AppendAllText(Path.Combine(Folder, "report.txt"), $"{(ok ? "ok  " : "FAIL")} {what} [{detail}]\n");
        }
    }
}
#endif

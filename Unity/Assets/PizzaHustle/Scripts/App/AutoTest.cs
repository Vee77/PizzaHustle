using System.Collections;
using System.IO;
using UnityEngine;

namespace PizzaHustle
{
    /// <summary>Plays two orders with a pretend finger and saves pictures. Run with -autotest folder.</summary>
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
            yield return new WaitForSeconds(1.5f);
            yield return Shot("1_door");

            _app.NewOrder();
            yield return new WaitForSeconds(1.5f);
            yield return Shot("2_dough_choice");
            _app.Portion(PizzaSize.Medium);
            yield return new WaitForSeconds(0.3f);
            yield return Shot("3_ball");

            float want = Menu.Radius(PizzaSize.Medium);
            for (int i = 0; i < 90 && _app.Dough.Mean < want - 0.012f; i++)
            {
                float a = i * 2.4f, r = _app.Dough.Mean;
                var d = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                yield return Stroke(d * r * 0.55f, d * (r * 0.55f + 0.12f), 6);
            }
            yield return Shot("4_stretched");
            Check("medium reached without a tear", Mathf.Abs(_app.Dough.Mean - want) < 0.05f && _app.Dough.pizza.tears == 0,
                $"radius {_app.Dough.Mean:0.00} round {_app.Dough.pizza.roundness:0.00} tears {_app.Dough.pizza.tears}");

            _app.SauceStage();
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
            yield return Shot("5_sauced");

            _app.CheeseStage();
            _app.Dough.pizza.cheese.Measure(_app.Dough.Mean, out _, out float mean, out _, out _);
            for (int i = 0; i < 2000 && mean < 1f; i++)
            {
                float a = i * 0.11f, r = 0.05f + Mathf.PingPong(i * 0.006f, want * 0.62f);
                App.Finger = (true, Screen(new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r));
                yield return null;
                if (i == 60) yield return Shot("6_sprinkling");
                _app.Dough.pizza.cheese.Measure(_app.Dough.Mean, out _, out mean, out _, out _);
            }
            App.Finger = (false, Vector2.zero);
            yield return new WaitForSeconds(0.6f);
            yield return Shot("7_cheesed");

            _app.OvenStage();
            yield return new WaitForSeconds(1.5f);
            _app.SlideIn();
            while (_app.Busy) yield return null;
            Time.timeScale = 6f;
            while (_app.InOven(0).cooked < 25f) yield return null;
            Time.timeScale = 1f;
            _app.PullOut(0);
            while (_app.Stage != Stage.Report) yield return null;
            yield return new WaitForSeconds(1.2f);
            yield return Shot("8_report");
            foreach (var (part, percent, fix) in Quality.Prep(_app.Order, _app.Dough.pizza))
                Check($"{part} scores well when made carefully", percent >= 70, $"{percent}% {fix}");

            // a topped pizza, watched through the bake
            _app.OrderIndex = 1;
            _app.NewOrder();
            _app.Portion(PizzaSize.Medium);
            for (int i = 0; i < 90 && _app.Dough.Mean < want - 0.012f; i++)
            {
                float a = i * 2.4f, r = _app.Dough.Mean;
                var d = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                yield return Stroke(d * r * 0.55f, d * (r * 0.55f + 0.12f), 6);
            }
            _app.SauceStage();
            Fill(_app.Dough.pizza.sauce, want);
            _app.Dough.Paint(-1.2f, -1.2f, 1.2f, 1.2f);
            _app.CheeseStage();
            for (int i = 0; i < 330; i++)
            {
                float d = want * 0.8f * Mathf.Sqrt((i % 110 + 0.5f) / 110f), a = i * 2.39996f;
                App.Finger = (true, Screen(new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * d));
                yield return null;
            }
            App.Finger = (false, Vector2.zero);
            yield return new WaitForSeconds(0.4f);
            _app.ToppingStage();
            int pieces = Mathf.RoundToInt(Menu.Pieces(Topping.Pepperoni) * want * want);
            for (int i = 0; i < pieces; i++)
            {
                float d = want * 0.8f * Mathf.Sqrt((i + 0.5f) / pieces), a = i * 2.39996f;
                App.Finger = (true, Screen(new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * d));
                yield return null;
                App.Finger = (false, Vector2.zero);
                yield return null;
            }
            Check("tapping lays the pepperoni", _app.Dough.pizza.pieces.Count >= pieces - 2, $"{_app.Dough.pizza.pieces.Count} of {pieces}");
            yield return Shot("11_toppings");
            for (int k = 1; k < 5; k++)
            {
                _app.Pick((Topping)k);
                for (int i = 0; i < 3; i++) _app.Lay(new Vector2(-0.3f + i * 0.28f, -0.45f + k * 0.18f));
            }
            yield return Shot("12_every_topping");
            for (int i = 0; i < 12; i++) _app.Stove.Turn(1);
            _app.OvenStage();
            yield return new WaitForSeconds(1.8f);
            yield return Shot("13_on_peel");
            _app.SlideIn();
            while (_app.Busy) yield return null;
            yield return new WaitForSeconds(0.5f);
            yield return Shot("14_in_oven");

            // a second order is prepared while the first one bakes
            _app.Resume();
            _app.Portion(PizzaSize.Medium);
            for (int i = 0; i < 90 && _app.Dough.Mean < want - 0.012f; i++)
            {
                float a = i * 2.4f, r = _app.Dough.Mean;
                var d = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                yield return Stroke(d * r * 0.55f, d * (r * 0.55f + 0.12f), 6);
            }
            _app.SauceStage();
            Fill(_app.Dough.pizza.sauce, want);
            _app.Dough.Paint(-1.2f, -1.2f, 1.2f, 1.2f);
            _app.CheeseStage();
            for (int i = 0; i < 200; i++)
            {
                float d = want * 0.8f * Mathf.Sqrt((i % 100 + 0.5f) / 100f), a = i * 2.39996f;
                App.Finger = (true, Screen(new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * d));
                yield return null;
            }
            App.Finger = (false, Vector2.zero);
            yield return new WaitForSeconds(0.3f);
            yield return Shot("15_prep_while_baking");
            Check("the first keeps baking during the second's prep", _app.InOven(0) != null && _app.InOven(0).cooked > 5f, $"{_app.InOven(0)?.cooked:0} s");
            _app.OvenStage();
            _app.SlideIn();
            while (_app.Busy) yield return null;
            Time.timeScale = 4f;
            while (_app.InOven(0).cooked < 25f) yield return null;
            Time.timeScale = 1f;
            yield return new WaitForSeconds(0.3f);
            yield return Shot("16_two_in_the_oven");
            Check("two bake at once", _app.InOven(0) != null && _app.InOven(1) != null, "");
            // tapping the pizza itself takes it out
            App.Finger = (true, _app.Eye.WorldToScreenPoint(Oven.Slot(0) + Vector3.up * 0.02f));
            yield return null;
            App.Finger = (false, Vector2.zero);
            yield return null;
            while (_app.Stage != Stage.Report) yield return null;
            yield return new WaitForSeconds(0.6f);
            yield return Shot("17_report");
            Check("tapping a pizza takes it out, the other stays", _app.InOven(0) == null && _app.InOven(1) != null, "");
            _app.Dough.Cook(56f);
            yield return new WaitForSeconds(0.2f);
            yield return Shot("18_burnt");
            _app.Resume();

            // the pin makes a thin crust, and careless yanking tears
            _app.NewOrder();
            _app.Portion(PizzaSize.Small);
            _app.UsePin(true);
            for (int i = 0; i < 60 && _app.Dough.Mean < Menu.Radius(PizzaSize.Small) - 0.012f; i++)
            {
                float a = i * 1.1f;
                var d = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                yield return Stroke(-d * 0.3f, d * 0.3f, 10);
            }
            App.Finger = (true, Screen(new Vector2(-0.2f, -0.1f))); yield return null;
            App.Finger = (true, Screen(new Vector2(0.2f, 0.1f))); yield return null;
            yield return Shot("9_rolled");
            App.Finger = (false, Vector2.zero);
            Check("rolling makes thin crust", _app.Dough.pizza.crust == Crust.Thin, $"radius {_app.Dough.Mean:0.00}");

            _app.UsePin(false);
            for (int i = 0; i < 40; i++) yield return Stroke(new Vector2(0.3f, 0f), new Vector2(1.0f, 0f), 6);
            yield return new WaitForSeconds(0.2f);
            yield return Shot("10_torn");
            Check("yanking one side tears it", _app.Dough.pizza.tears > 0, $"tears {_app.Dough.pizza.tears}");

            File.AppendAllText(Path.Combine(Folder, "report.txt"), $"done failed={_failed}\n");
            Application.Quit(_failed == 0 ? 0 : 1);
        }

        static void Fill(Spread s, float radius)
        {
            for (int j = 0; j < Spread.Size; j++)
                for (int i = 0; i < Spread.Size; i++)
                {
                    float x = Spread.Coord(i), y = Spread.Coord(j);
                    if (x * x + y * y < radius * radius * 0.76f) s.depth[j * Spread.Size + i] = 1f;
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
            var t = ScreenCapture.CaptureScreenshotAsTexture();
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

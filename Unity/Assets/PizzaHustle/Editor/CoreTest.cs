using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace PizzaHustle.EditorTools
{
    /// <summary>Makes pizzas in code and checks the scores, pay and save. Run by test.ps1.</summary>
    public static class CoreTest
    {
        static int _failed;

        public static void Run()
        {
            _failed = 0;
            var order = Order.Make(1, new System.Random(1));       // medium pepperoni
            var good = Quality.Judge(order, Make(order), 90f);
            Check("a careful pizza is Perfect", good.rating == Rating.Perfect, good);

            var p = Make(order); p.bake = 60f;
            Score s = Quality.Judge(order, p, 90f);
            Check("burnt is Poor", s.rating == Rating.Poor && s.feedback.Contains("It's burnt."), s);

            p = Make(order); p.pieces.Clear();
            s = Quality.Judge(order, p, 90f);
            Check("missing topping is noticed", s.total < 70 && s.feedback.Contains("The pepperoni was missing."), s);

            p = Make(order); p.cuts.RemoveAt(0);
            s = Quality.Judge(order, p, 90f);
            Check("six slices instead of eight costs a little", s.total < good.total && s.total >= 85, s);

            p = Make(order); Array.Clear(p.sauce.depth, 0, p.sauce.depth.Length);
            s = Quality.Judge(order, p, 90f);
            Check("no sauce is noticed", s.total < good.total && s.feedback.Contains("There was no sauce."), s);

            s = Quality.Judge(order, new Pizza(), 500f);
            Check("an empty board is Poor", s.rating == Rating.Poor, s);

            var rng = new System.Random(7);
            for (int i = 0; i < 200; i++)
            {
                var o = Order.Make(i, rng);
                var x = Quality.Judge(o, Make(o), 100f);
                if (x.total < 95) { Check($"every order can be made Perfect (failed: {o.Ticket().Replace('\n', ' ')})", false, x); break; }
            }

            var save = new SaveData();
            var shift = new Shift();
            shift.Serve(save, good); shift.Serve(save, good); shift.ClockOut(save);
            Check("two perfects pay tips, streak and wage", save.cents == 600 + 700 + 700, good);

            string path = Path.Combine(Path.GetTempPath(), "pizzahustle-test.json");
            SaveStore.Save(save, path);
            var back = SaveStore.Load(path);
            Check("save round trip", back.cents == save.cents && back.xp == save.xp, good);
            File.Delete(path);

            Debug.Log($"PHTEST done failed={_failed}");
            EditorApplication.Exit(_failed == 0 ? 0 : 1);
        }

        static void Check(string what, bool ok, Score s)
        {
            if (!ok) _failed++;
            Debug.Log($"PHTEST {(ok ? "ok  " : "FAIL")} {what} [{s.total} {s.rating}: {string.Join(" ", s.feedback)}]");
        }

        /// <summary>A pizza made exactly to the ticket.</summary>
        static Pizza Make(Order o)
        {
            float r = Menu.Radius(o.size);
            var p = new Pizza { radius = r, crust = o.crust, bake = Menu.BakeSeconds(o.doneness), boxed = true, box = o.size, sauceCup = o.sauceCup, ticketOn = true };
            for (int j = 0; j < Spread.Size; j++)
                for (int i = 0; i < Spread.Size; i++)
                {
                    float x = Spread.Coord(i), y = Spread.Coord(j);
                    if (x * x + y * y > r * r * 0.81f) continue;
                    p.sauce.depth[j * Spread.Size + i] = Menu.Depth(o.sauce);
                    p.cheese.depth[j * Spread.Size + i] = Menu.Depth(o.cheese);
                }
            foreach (var t in o.toppings)
            {
                int n = (int)Math.Round(Menu.Pieces(t) * r * r);
                for (int i = 0; i < n; i++)
                {
                    // a sunflower pattern fills a disc evenly
                    double a = i * 2.39996, d = r * 0.82 * Math.Sqrt((i + 0.5) / n);
                    p.pieces.Add(new Piece { kind = t, x = (float)(d * Math.Cos(a)), y = (float)(d * Math.Sin(a)) });
                }
            }
            for (int i = 0; i < o.slices / 2; i++)
            {
                double a = Math.PI * i / (o.slices / 2) + 0.01;
                p.cuts.Add(new Cut { nx = (float)Math.Cos(a), ny = (float)Math.Sin(a) });
            }
            return p;
        }
    }
}

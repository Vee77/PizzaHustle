using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace PizzaHustle.EditorTools
{
    /// <summary>Measurements for the gameplay audit. Reads the game's rules, changes nothing. Writes docs/audit/probe.txt.</summary>
    public static class AuditProbe
    {
        public static void Run()
        {
            var o = new StringBuilder();
            Mistakes(o, "pepperoni@medium");
            Mistakes(o, "supreme@large");
            Exploits(o);
            Replays(o);
            Staff(o);
            Decor(o);
            var folder = Path.Combine(Application.dataPath, "../../docs/audit");
            Directory.CreateDirectory(folder);
            File.WriteAllText(Path.Combine(folder, "probe.txt"), o.ToString());
            Debug.Log("PHINFO probe written");
            EditorApplication.Exit(0);
        }

        static void Mistakes(StringBuilder o, string spec)
        {
            var order = Order.From(spec, 101, new System.Random(1), 9);
            o.AppendLine($"\n== one mistake at a time: {spec} (price {order.priceCents}) ==");
            void Try(string what, Action<Pizza> spoil, float seconds = 90f)
            {
                var p = CoreTest.Make(order);
                spoil(p);
                var s = Quality.Judge(order, p, seconds);
                var mood = Customers.React(order, p, s, 0f, false, new System.Random(2)).mood;
                o.AppendLine($"{what,-34} score {s.total,3} {s.rating,-10} {mood,-12} tip {Customers.Tip(mood, order.priceCents) * (s.squished ? 0 : 1),4}  | {string.Join(" / ", s.feedback)}");
            }
            static void Scale(Spread s, float by) { for (int i = 0; i < s.depth.Length; i++) s.depth[i] *= by; }
            static void Half(Spread s) { for (int j = 0; j < Spread.Size; j++) for (int i = 0; i < Spread.Size / 2; i++) s.depth[j * Spread.Size + i] = 0f; }
            static void Shrink(Spread s, float inner) { for (int j = 0; j < Spread.Size; j++) for (int i = 0; i < Spread.Size; i++) { float x = Spread.Coord(i), y = Spread.Coord(j); if (MathF.Sqrt(x * x + y * y) > inner) s.depth[j * Spread.Size + i] = 0f; } }
            Try("nothing wrong", p => { });
            foreach (var k in new[] { 0.95f, 0.9f, 0.85f, 1.1f }) Try($"dough size x{k}", p => p.radius *= k);
            Try("roundness 0.90", p => p.roundness = 0.9f);
            Try("one tear", p => p.tears = 1);
            foreach (var k in new[] { 0.5f, 0.75f, 1.25f, 1.5f, 2f }) Try($"sauce x{k}", p => Scale(p.sauce, k));
            Try("sauce only to 85% of the radius", p => Shrink(p.sauce, order.size == PizzaSize.Large ? 0.70f : 0.60f));
            Try("sauce half the pizza", p => Half(p.sauce));
            Try("no sauce", p => Scale(p.sauce, 0f));
            foreach (var k in new[] { 0.5f, 0.75f, 1.5f, 2f }) Try($"cheese x{k}", p => Scale(p.cheese, k));
            Try("no cheese", p => Scale(p.cheese, 0f));
            Try("a quarter of toppings missing", p => p.pieces.RemoveAll(x => p.pieces.IndexOf(x) % 4 == 0));
            Try("half the toppings missing", p => p.pieces.RemoveAll(x => p.pieces.IndexOf(x) % 2 == 0));
            Try("no toppings", p => p.pieces.Clear());
            foreach (var d in new[] { -12f, -8f, -5f, -3f, 3f, 5f, 8f, 12f, 25f }) Try($"bake {d:+0;-0} s from perfect", p => p.bake += d);
            Try("not cut at all", p => p.cuts.Clear());
            Try("one cut short", p => p.cuts.RemoveAt(0));
            Try("tray instead of box", p => p.plated = true);
            Try("box one size up", p => p.box = PizzaSize.Large);
            Try("box one size down", p => p.box = PizzaSize.Small);
            Try("ticket not stuck on", p => p.ticketOn = false);
            Try("took twice the par time", p => { }, order.parSeconds * 2f);
        }

        static void Exploits(StringBuilder o)
        {
            o.AppendLine("\n== doing nothing ==");
            foreach (var id in new[] { "1-5", "1-6", "2-2", "3-1", "4-1", "6-1", "7-3", "10-3" })
            {
                var m = Missions.All.Find(x => x.id == id);
                foreach (var raw in new[] { true })
                {
                    var save = new SaveData();
                    var shift = new Shift(save, m, new System.Random(3), Shop.PerksOf(save));
                    int tips = 0, sales = 0, refused = 0;
                    foreach (var t in shift.tickets) { t.started = true; var s = shift.Serve(save, t, new Pizza(), default, 1f); tips += s.tip; sales += s.price; if (s.mood == Mood.Refused) refused++; }
                    var r = shift.ClockOut(save);
                    o.AppendLine($"{id,-5} {m.title,-28} empty board handed over: passed={r.passed} refused={refused}/{shift.tickets.Count} take-home {r.total}c xp {r.xp}");
                }
            }
        }

        static void Replays(StringBuilder o)
        {
            o.AppendLine("\n== replaying a finished shift, played well (second time round) ==");
            var rows = new List<(string what, double perOrder, int total)>();
            foreach (var m in Missions.All.Where(m => m.task == Task.Shift))
            {
                var save = new SaveData { rank = 9 };
                save.Complete(m.id, 3);
                var shift = new Shift(save, m, new System.Random(3), Shop.PerksOf(save));
                foreach (var t in shift.tickets) { t.started = true; shift.Serve(save, t, CoreTest.Make(t.order), default, 1f); }
                int before = save.cents;
                var r = shift.ClockOut(save);
                int pay = r.reward + r.bonus + shift.tipCents;
                rows.Add(($"{m.id} {m.title}", (double)pay / shift.tickets.Count, pay));
            }
            foreach (var x in rows.OrderByDescending(x => x.perOrder).Take(6)) o.AppendLine($"{x.what,-34} reward+bonus+tips {x.total}c = {x.perOrder:0}c an order (wage not counted)");
        }

        static int Profit(Action<SaveData> change, float quality = 0.9f)
        {
            var s = new SaveData { rank = 8, ownsShop = true, days = 1 };
            change(s);
            return Restaurant.Day(s, 6000, quality).Profit;
        }

        static void Staff(StringBuilder o)
        {
            o.AppendLine("\n== staff: change in a day's profit (bare shop, $60 of own sales, quality 0.9) ==");
            foreach (var p in Restaurant.People)
                for (int skill = 1; skill <= 3; skill++)
                {
                    int with = Profit(s => { for (int i = 0; i < skill; i++) s.staff.Add(p.id); });
                    o.AppendLine($"{p.role,-18} skill {skill}: {with - Profit(s => { })}c a day (wage {p.wageCents * skill}c)");
                }
        }

        static void Decor(StringBuilder o)
        {
            o.AppendLine("\n== decor: extra profit a day bought on its own, and days to pay back ==");
            foreach (var d in Restaurant.Catalog)
            {
                int gain = Profit(s => s.decor.Add(d.id)) - Profit(s => { });
                o.AppendLine($"{d.name,-28} cost {d.cents}c  +{gain}c a day  pays back in {(gain <= 0 ? "never" : (d.cents / (double)gain).ToString("0"))}");
            }
        }
    }
}

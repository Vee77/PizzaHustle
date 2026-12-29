using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace PizzaHustle.EditorTools
{
    /// <summary>
    /// Plays the whole career many times with the game's own money, scoring, mission and promotion rules.
    /// Only the player is made up: how sloppy and how slow. Changes tried here never reach the game.
    /// Run by sim.ps1, writes docs/sim/career.txt.
    /// </summary>
    public static class CareerSim
    {
        class Player
        {
            public string name;
            public float size, round, tear, amount, patch, gap, count, place, bakeLate, bake, angle, offset, slip, box, cup, ticket, seconds;
        }

        static readonly Player[] Players =
        {
            new() { name = "weak", size = .08f, round = .08f, tear = .06f, amount = .30f, patch = .55f, gap = .12f, count = .25f, place = .12f, bakeLate = 1f, bake = 7f, angle = 14f, offset = .08f, slip = .10f, box = .06f, cup = .20f, ticket = .25f, seconds = 190f },
            new() { name = "average", size = .045f, round = .045f, tear = .02f, amount = .18f, patch = .35f, gap = .05f, count = .15f, place = .08f, bakeLate = .5f, bake = 4f, angle = 8f, offset = .045f, slip = .03f, box = .02f, cup = .08f, ticket = .10f, seconds = 135f },
            new() { name = "strong", size = .02f, round = .025f, amount = .08f, patch = .18f, count = .08f, place = .04f, bake = 2f, angle = 4f, offset = .02f, cup = .01f, ticket = .02f, seconds = 95f },
        };

        class Result
        {
            public int shifts, extra, lossDays, days;
            public int lowestAsOwner = int.MaxValue, cash, earned, rank;
            public long score, orders, refused, walked, wage, tips, reward, bonus, books;
            public readonly Dictionary<string, int> bought = new();
            public readonly int[] chapterShifts = new int[11], chapterCash = new int[11];
            public readonly Dictionary<string, int> fails = new();
            public readonly List<string> stuck = new();
        }

        const int Runs = 40, Tries = 12;
        static System.Random _rng;

        public static void Run()
        {
            var o = new StringBuilder();
            o.AppendLine($"Pizza Hustle career simulation, {Runs} careers per row. A job is given up as STUCK after {Tries} tries.");
            o.AppendLine("The money, scoring, missions and promotions are the game's own. The players' sloppiness and speed are guesses.");
            Block(o, "THE GAME AS IT IS NOW", detail: true);
            // tried here only: the live missions are put back afterwards
            var live = Missions.All.Select(m => m.target).ToArray();
            foreach (var m in Missions.All)
            {
                if (m.goal == Goal.Average && m.task == Task.Shift) m.target = Math.Min(m.target, m.chapter <= 3 ? 70 : m.chapter <= 7 ? 75 : m.chapter <= 9 ? 78 : 80);
                if (m.goal == Goal.Tips) m.target = m.target * 6 / 10;
                if (m.goal == Goal.Perfects && m.chapter == 10) m.target = 2;
            }
            Block(o, "TRIAL ONLY: average goals capped at 70 early, 75 middle, 78-80 late; tip goals 40% lower; county fair needs 2", detail: false);
            for (int i = 0; i < live.Length; i++) Missions.All[i].target = live[i];
            var folder = Path.Combine(Application.dataPath, "../../docs/sim");
            Directory.CreateDirectory(folder);
            File.WriteAllText(Path.Combine(folder, "career.txt"), o.ToString());
            Debug.Log("PHINFO simulation written");
            EditorApplication.Exit(0);
        }

        static void Block(StringBuilder o, string title, bool detail)
        {
            o.AppendLine().AppendLine("=== " + title + " ===");
            foreach (var player in Players)
                foreach (bool all in new[] { false, true })
                {
                    var runs = new List<Result>();
                    for (int i = 0; i < Runs; i++) { _rng = new System.Random(1000 + i); runs.Add(Career_(player, all)); }
                    double M(Func<Result, double> f) => runs.Average(f);
                    o.AppendLine().AppendLine($"-- {player.name} player, buys {(all ? "everything it can" : "only what jobs require")}");
                    o.AppendLine($"   average score {runs.Sum(r => r.score) / (double)runs.Sum(r => r.orders):0}  ·  shifts to finish {M(r => r.shifts):0} (of them extra open shifts for money or rank {M(r => r.extra):0.0})");
                    o.AppendLine($"   money at the end ${M(r => r.cash) / 100:0}  ·  earned in all ${M(r => r.earned) / 100:0}  ·  refused {M(r => r.refused):0.0}  walkouts {M(r => r.walked):0.0}");
                    o.AppendLine($"   owner days that lost money {M(r => r.lossDays):0.0} of {M(r => r.days):0}  ·  lowest cash as owner ${(runs.Average(r => r.lowestAsOwner == int.MaxValue ? 0 : r.lowestAsOwner)) / 100:0}");
                    var fails = runs.SelectMany(r => r.fails).GroupBy(f => f.Key).Select(g => (id: g.Key, per: g.Sum(f => f.Value) / (double)Runs)).Where(f => f.per >= 1).OrderByDescending(f => f.per).Take(6);
                    o.AppendLine("   most failed (average failed tries): " + string.Join("; ", fails.Select(f => $"{f.id} {Missions.All.Find(m => m.id == f.id).title} {f.per:0.0}")));
                    var stuck = runs.SelectMany(r => r.stuck.Distinct()).GroupBy(s => s).OrderByDescending(g => g.Count()).Take(6);
                    o.AppendLine("   stuck (careers out of " + Runs + "): " + (stuck.Any() ? string.Join("; ", stuck.Select(g => $"{g.Key} x{g.Count()}")) : "none"));
                    if (!detail) continue;
                    o.AppendLine($"   income: wage ${M(r => r.wage) / 100:0}  tips ${M(r => r.tips) / 100:0}  mission ${M(r => r.reward) / 100:0}  bonus ${M(r => r.bonus) / 100:0}  restaurant profit ${M(r => r.books) / 100:0}  ·  per shift ${M(r => r.earned / (double)r.shifts) / 100:0.0}  per order ${M(r => r.earned / (double)r.orders) / 100:0.0}");
                    if (all) o.AppendLine("   bought at shift: " + string.Join(", ", Shop.All.Select(u => $"{u.id} {(runs.Any(r => r.bought.ContainsKey(u.id)) ? runs.Where(r => r.bought.ContainsKey(u.id)).Average(r => r.bought[u.id]).ToString("0") : "never")}")));
                    o.AppendLine("   shifts per chapter: " + string.Join(" ", Enumerable.Range(1, 10).Select(c => $"{c}:{M(r => r.chapterShifts[c]):0}")));
                    o.AppendLine("   money after chapter: " + string.Join(" ", Enumerable.Range(1, 10).Select(c => $"{c}:${M(r => r.chapterCash[c]) / 100:0}")));
                }
        }

        static Result Career_(Player who, bool buyAll)
        {
            var save = new SaveData();
            var got = new Result();
            foreach (var m in Missions.All)
            {
                if (m.task == Task.OwnShop || m.task == Task.Buy)
                {
                    // open shifts until the money and the rank are there
                    for (int n = 0; n < 80 && !TryJob(save, m); n++) { Play(save, null, who, got); got.extra++; got.chapterShifts[m.chapter]++; Spend(save, buyAll); }
                    if (!TryJob(save, m)) got.stuck.Add($"{m.id} {m.title} (rank {save.rank}, ${save.cents / 100})");
                }
                if (m.task != Task.Shift) { save.Complete(m.id, 3); save.xp += m.rewardXp; save.Earn(m.rewardCents); Career.Promote(save); Achievements.Check(save); }
                else
                {
                    int tries = 0;
                    bool passed = false;
                    while (!passed && tries < Tries)
                    {
                        passed = Play(save, m, who, got);
                        if (!passed && save.CanPass(m.id)) { save.Complete(m.id, 1); save.xp += m.rewardXp; Career.Promote(save); passed = true; }
                        tries++;
                        got.chapterShifts[m.chapter]++;
                        Spend(save, buyAll);
                        foreach (var id in save.upgrades) if (!got.bought.ContainsKey(id)) got.bought[id] = got.shifts;
                    }
                    if (tries > 1 || !passed) got.fails[m.id] = passed ? tries - 1 : tries;
                    if (!passed) { got.stuck.Add($"{m.id} {m.title}"); save.Complete(m.id, 1); }
                }
                got.chapterCash[m.chapter] = save.cents;
            }
            got.cash = save.cents; got.earned = save.earnedTotal; got.rank = save.rank;
            return got;
        }

        static bool TryJob(SaveData s, Mission m)
        {
            if (m.task == Task.OwnShop) { if (!s.ownsShop && Restaurant.BuyShop(s, "Sim Pies")) Career.Promote(s); return s.ownsShop; }
            foreach (var u in Shop.All.OrderBy(u => u.cents)) if (s.upgrades.Count < m.target) Shop.Buy(s, u, s.discount);
            return Missions.Satisfied(s, m);
        }

        static void Spend(SaveData s, bool buyAll)
        {
            if (!buyAll) return;
            foreach (var u in Shop.All.OrderBy(u => u.cents)) Shop.Buy(s, u, s.discount);
            if (!s.ownsShop) return;
            foreach (var d in Restaurant.Catalog) Restaurant.BuyDecor(s, d);
            foreach (var p in Restaurant.People) Restaurant.Hire(s, p);
        }

        static bool Play(SaveData save, Mission m, Player who, Result got)
        {
            var perks = Shop.PerksOf(save);
            var shift = new Shift(save, m, _rng, perks, m == null ? Events.Roll(_rng, save.rank) : null);
            // one cook: each order is made in turn while everybody's clock runs
            for (var t = shift.Next(); t != null; t = shift.Next())
            {
                t.started = true; t.began = t.waited;
                float took = who.seconds * (1f + 0.2f * Normal()) * (perks.ovenSlots > 1 ? 0.85f : 1f);
                for (float left = took; left > 0f; left -= 5f) shift.Tick(MathF.Min(5f, left));
                var served = shift.Serve(save, t, Sloppy(t.order, who), new Forgive { bake = perks.bakeForgive, slice = perks.sliceForgive }, perks.tips);
                got.score += served.score.total; got.orders++;
                Achievements.Check(save);
            }
            var r = shift.ClockOut(save);
            got.wage += r.wage; got.tips += shift.tipCents; got.reward += r.reward; got.bonus += r.bonus; got.books += r.books?.Profit ?? 0;
            got.shifts++; got.refused += shift.refused; got.walked += shift.walked;
            if (r.books is Restaurant.Books b) { got.days++; if (b.Profit < 0) got.lossDays++; got.lowestAsOwner = Math.Min(got.lowestAsOwner, save.cents); }
            return r.passed;
        }

        static float Normal() => (float)(Math.Sqrt(-2 * Math.Log(1 - _rng.NextDouble())) * Math.Cos(2 * Math.PI * _rng.NextDouble()));
        static bool Roll(float chance) => _rng.NextDouble() < chance;

        static Pizza Sloppy(Order o, Player who)
        {
            var p = CoreTest.Make(o);
            p.radius *= 1f + who.size * Normal();
            p.roundness = 1f - Math.Abs(who.round * Normal());
            if (Roll(who.tear)) p.tears = 1;
            foreach (var layer in new[] { p.sauce, p.cheese })
            {
                float much = Math.Max(0.2f, 1f + who.amount * Normal()), from = (float)_rng.NextDouble() * 6.28f, wide = Math.Abs(who.gap * Normal()) * 6.28f;
                for (int j = 0; j < Spread.Size; j++)
                    for (int i = 0; i < Spread.Size; i++)
                    {
                        int k = j * Spread.Size + i;
                        if (layer.depth[k] <= 0f) continue;
                        float a = MathF.Atan2(Spread.Coord(j), Spread.Coord(i)) + 3.1416f;
                        layer.depth[k] = (a - from + 6.28f) % 6.28f < wide ? 0f : layer.depth[k] * much * Math.Max(0f, 1f + who.patch * Normal());
                    }
            }
            for (int i = p.pieces.Count - 1; i >= 0; i--)
            {
                if (Roll(who.count * 0.5f)) { p.pieces.RemoveAt(i); continue; }
                var piece = p.pieces[i];
                piece.x += who.place * Normal(); piece.y += who.place * Normal();
                p.pieces[i] = piece;
            }
            p.bake += who.bakeLate + who.bake * Normal();
            for (int i = 0; i < p.cuts.Count; i++)
            {
                var c = p.cuts[i];
                float a = MathF.Atan2(c.ny, c.nx) + who.angle * 0.01745f * Normal();
                p.cuts[i] = new Cut { nx = MathF.Cos(a), ny = MathF.Sin(a), offset = c.offset + who.offset * Normal() };
            }
            if (p.cuts.Count > 1 && Roll(who.slip)) p.cuts.RemoveAt(0);
            if (Roll(who.box)) p.box = o.size == PizzaSize.Large ? PizzaSize.Medium : PizzaSize.Large;
            if (Roll(who.cup)) p.sauceCup = false;
            if (Roll(who.ticket)) p.ticketOn = false;
            return p;
        }
    }
}

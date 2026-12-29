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
            var order = Order.From("pepperoni@medium", 101, new System.Random(1), 0);
            var good = Quality.Judge(order, Make(order), 90f);
            Check("a careful pizza is Perfect", good.rating == Rating.Perfect, good);

            var p = Make(order); p.bake = 60f;
            Score s = Quality.Judge(order, p, 90f);
            Check("burnt is Poor", s.rating == Rating.Poor && s.feedback.Contains("It's burnt."), s);

            Check("only an untrained oven hand overbakes", Restaurant.OverbakeChance(1) > Restaurant.OverbakeChance(2) && Restaurant.OverbakeChance(3) == 0f && Restaurant.OverbakeChance(0) == 0f, s);

            p = Make(order); p.box = PizzaSize.Small;
            s = Quality.Judge(order, p, 90f);
            Check("a medium crammed in a small box is squeezed", s.squished && s.total <= 54 && s.feedback[0].Contains("didn't fit"), s);

            p = Make(order); p.box = PizzaSize.Large;
            s = Quality.Judge(order, p, 90f);
            Check("too big a box costs less", !s.squished && s.total <= 84 && s.total >= 70 && s.feedback[0].Contains("too big"), s);

            p = Make(order); p.pieces.Clear();
            s = Quality.Judge(order, p, 90f);
            Check("missing topping is noticed", s.total < 70 && s.feedback.Contains("The pepperoni was missing."), s);

            p = Make(order); p.cuts.RemoveAt(0);
            s = Quality.Judge(order, p, 90f);
            Check("six slices instead of eight is noticed", s.total <= 80 && s.total >= 60 && s.gripe.Contains("got 6") && s.feedback[0] == s.gripe, s);
            p.cuts.Clear();
            s = Quality.Judge(order, p, 90f);
            Check("an uncut pizza costs more", s.total <= 64 && s.gripe.Contains("didn't even slice"), s);

            p = Make(order); Array.Clear(p.sauce.depth, 0, p.sauce.depth.Length);
            s = Quality.Judge(order, p, 90f);
            Check("no sauce is noticed", s.total < good.total && s.feedback.Contains("There was no sauce."), s);

            s = Quality.Judge(order, new Pizza(), 500f);
            Check("an empty board is Poor", s.rating == Rating.Poor, s);

            var rng = new System.Random(7);
            for (int i = 0; i < 300; i++)
            {
                var o = Order.From(i % 3 == 0 ? "half:pepperoni+mushroom@large" : "*", i, rng, 9);
                var x = Quality.Judge(o, Make(o), 60f);
                if (x.total < 95) { Check($"every order can be made Perfect (failed: {o.Ticket().Replace('\n', ' ')})", false, x); break; }
            }
            var half = Order.From("half:pepperoni+mushroom@large", 1, rng, 9);
            var swapped = Make(half);
            for (int i = 0; i < swapped.pieces.Count; i++) { var pc = swapped.pieces[i]; pc.x = -pc.x; swapped.pieces[i] = pc; }
            s = Quality.Judge(half, swapped, 60f);
            Check("toppings on the wrong half cost points", s.total < 90, s);
            var bbq = Order.From("bbq@medium", 1, rng, 9);
            p = Make(bbq); p.sauceKind = SauceKind.Tomato;
            s = Quality.Judge(bbq, p, 60f);
            Check("wrong sauce is noticed", s.total <= 65, s);

            var ids = new System.Collections.Generic.HashSet<string>();
            foreach (var m in Missions.All) { ids.Add(m.id); foreach (var spec in m.orders) Order.From(spec, 1, rng, 9); }
            Say($"campaign has {Missions.All.Count} missions with unique ids", ids.Count == Missions.All.Count && Missions.All.Count >= 50);

            Say("goal scores are gentle early and hard late", Missions.All.Find(x => x.id == "2-6").Bar == 80 && Missions.All.Find(x => x.id == "5-6").Bar == 85 && Missions.All.Find(x => x.id == "10-4").Bar == 90);

            var doubled = Make(order); for (int i = 0; i < doubled.sauce.depth.Length; i++) doubled.sauce.depth[i] *= 2f;
            Check("double sauce is not Perfect", Quality.Judge(order, doubled, 90f).total < 90, Quality.Judge(order, doubled, 90f));
            var tray = Make(order); tray.plated = true;
            Check("takeout on a tray is marked down", Quality.Judge(order, tray, 90f).total <= 80, Quality.Judge(order, tray, 90f));
            var plain = Make(order); Array.Clear(plain.cheese.depth, 0, plain.cheese.depth.Length);
            Check("no cheese at all is at best acceptable", Quality.Judge(order, plain, 90f).total <= 69, Quality.Judge(order, plain, 90f));
            var thrice = new SaveData(); thrice.fails.AddRange(new[] { "4-6", "4-6" });
            bool early = thrice.CanPass("4-6"); thrice.fails.Add("4-6");
            Say("a job can be passed after three fails, not before", !early && thrice.CanPass("4-6"));

            var hot = new SaveData { clean = 19 };
            var burner = new Shift(hot, null, rng, Shop.PerksOf(hot));
            var browned = Make(burner.tickets[0].order); browned.bake = 41f;
            burner.Serve(hot, burner.tickets[0], browned, default, 1f);
            Say("an overdone pie is not counted as burnt", hot.burnt == 0 && hot.clean == 20);

            var keeper = new SaveData { rank = 6 };
            var midway = new Shift(keeper, Missions.All.Find(x => x.id == "4-6"), rng, Shop.PerksOf(keeper));
            midway.Serve(keeper, midway.tickets[0], Make(midway.tickets[0].order), default, 1f);
            midway.tickets[1].started = true;
            keeper.live = midway.Snapshot();
            var loaded = JsonUtility.FromJson<SaveData>(JsonUtility.ToJson(keeper));
            var resumed = Shift.Restore(loaded, loaded.live, rng, Shop.PerksOf(loaded));
            Say("a shift comes back where it was left", resumed.served == 1 && resumed.tipCents == midway.tipCents && resumed.tickets.Count == midway.tickets.Count && resumed.mission.id == "4-6"
                && resumed.Next() != null && resumed.tickets.IndexOf(resumed.Next()) == 1 && resumed.Next().order.Ticket() == midway.tickets[1].order.Ticket());
            var untied = Make(order); untied.ticketOn = false;
            var said = Quality.Judge(order, untied, 90f);
            Check("a missing ticket is named", said.rows.Exists(x => x.part == "Box (no ticket)") && said.feedback.Contains("The ticket wasn't on the box."), said);

            foreach (var (share, most, what) in new[] { (0.35f, 65, "sauce scooped into the middle"), (0.75f, 79, "sauce stopping short of the edge") })
            {
                var blob = Make(order);
                float reach = blob.radius * 0.86f * share;
                var grid = blob.sauce.depth;
                for (int j = 0; j < Spread.Size; j++)
                    for (int i = 0; i < Spread.Size; i++)
                    {
                        float x = Spread.Coord(i), y = Spread.Coord(j);
                        grid[j * Spread.Size + i] = x * x + y * y < reach * reach ? Menu.Depth(order.sauce) / (share * share) : 0f;
                    }
                var judged = Quality.Judge(order, blob, 90f);
                Check(what + " costs real points", judged.total <= most, judged);
            }

            // a whole career, playing every mission well
            var save = new SaveData();
            foreach (var m in Missions.All)
            {
                if (m.task == Task.OwnShop) { Say("can afford the restaurant when asked", Restaurant.BuyShop(save, "Test Pies")); Say($"  money then {save.cents / 100} rank {save.rank}", true); }
                if (m.task == Task.Buy)
                    foreach (var u in Shop.All) if (save.upgrades.Count < m.target) Shop.Buy(save, u);
                if (m.task != Task.Shift)
                {
                    if ((m.task == Task.Buy || m.task == Task.OwnShop) && !Missions.Satisfied(save, m)) Say($"mission {m.id} {m.title} can be satisfied (rank {save.rank}, ${save.cents / 100})", false);
                    save.Complete(m.id, 3); save.xp += m.rewardXp; save.Earn(m.rewardCents); Career.Promote(save); continue;
                }
                var shift = new Shift(save, m, rng, Shop.PerksOf(save));
                foreach (var t in shift.tickets) { t.started = true; t.waited = 60f; shift.Serve(save, t, Make(t.order), default, 1f); }
                shift.seconds = 60f * shift.tickets.Count;
                var rec = shift.ClockOut(save);
                if (!rec.passed) Say($"mission {m.id} {m.title} passes when played well (goal {m.goal} {m.target}, got avg {shift.Average} tips {shift.tipCents} perfects {shift.perfects})", false);
                // spend like a player who buys the cheap things as they appear
                if (save.cents > 40000 && !save.ownsShop && save.rank >= Restaurant.NeedsRank) continue;
                foreach (var u in Shop.All) if (u.cents < save.cents / 3) Shop.Buy(save, u);
            }
            Say($"a perfect career finishes: rank {Career.Ranks[save.rank].title}, ${save.cents / 100}, {save.done.Count} done, {save.achievements.Count} achievements", save.done.Count == Missions.All.Count && save.rank >= 8);

            Careful(rng);

            var c = new SaveData { orders = 10 };
            Achievements.Check(c);
            Say("a challenge pays, then asks for more", c.cents >= 1500 && Challenges.All[0].Target(c) == 20 && Challenges.All[0].Done(c) == 0);

            var fresh = new SaveData();
            var first = new Shift(fresh, Missions.All.Find(x => x.id == "1-5"), rng, Shop.PerksOf(fresh));
            var redo = first.Serve(fresh, first.tickets[0], new Pizza(), default, 1f);
            Say("a beginner's empty pizza is made again, unpaid", redo.redo && first.refused == 0 && first.served == 0 && first.Next() == first.tickets[0] && fresh.cents == 0);
            Say("the first pizza is the third job, ids unchanged", Missions.All[2].id == "1-5" && Missions.All.Count == 57);
            var late = new Shift(fresh, Missions.All[13], rng, Shop.PerksOf(fresh));
            late.Tick(100000f);
            Say("customers give up after their patience", late.walked == 1);

            string path = Path.Combine(Path.GetTempPath(), "pizzahustle-test.json");
            SaveStore.Save(save, path);
            SaveStore.Save(save, path);          // the second write keeps the first as a backup
            var back = SaveStore.Load(path);
            Say("save round trip", back.cents == save.cents && back.xp == save.xp && back.done.Count == save.done.Count && back.upgrades.Count == save.upgrades.Count && back.ownsShop);
            File.WriteAllText(path, "{\"version\":1,\"cents\":700,\"xp\":50,\"orders\":2}");
            back = SaveStore.Load(path);
            Say("a version 1 save still loads", back.cents == 700 && back.orders == 2 && back.done.Count == 0 && back.version == SaveData.Version);
            File.WriteAllText(path, "not json");
            back = SaveStore.Load(path);
            Say("a damaged save falls back to the backup", back.done.Count == Missions.All.Count);
            foreach (var f in new[] { "", ".bak", ".bad", ".tmp" }) if (File.Exists(path + f)) File.Delete(path + f);

            Debug.Log($"PHTEST done failed={_failed}");
            EditorApplication.Exit(_failed == 0 ? 0 : 1);
        }

        /// <summary>A decent but imperfect player: how long the campaign takes and what money they have. Information only.</summary>
        static void Careful(System.Random rng)
        {
            var save = new SaveData();
            int extra = 0, played = 0, chapter = 0;
            for (int i = 0; i < Missions.All.Count && played < 400;)
            {
                var m = Missions.All[i];
                if (m.chapter != chapter) { chapter = m.chapter; Debug.Log($"PHINFO ch{chapter} starts: ${save.cents / 100} rank {Career.Ranks[save.rank].title} xp {save.xp} shifts {save.shifts} upgrades {save.upgrades.Count}"); }
                if (m.task == Task.OwnShop && !save.ownsShop && !Restaurant.BuyShop(save, "Sim Pies")) { Open(save, rng); extra++; continue; }
                if (m.task == Task.Buy)
                {
                    foreach (var u in Shop.All) if (save.upgrades.Count < m.target) Shop.Buy(save, u);
                    if (!Missions.Satisfied(save, m)) { Open(save, rng); extra++; played++; continue; }
                }
                if (m.task != Task.Shift) { save.Complete(m.id, 2); save.xp += m.rewardXp; save.Earn(m.rewardCents); Career.Promote(save); i++; continue; }
                var shift = new Shift(save, m, rng, Shop.PerksOf(save));
                foreach (var t in shift.tickets) { t.started = true; t.waited = 90f; var p = Make(t.order); p.bake += 2f; shift.Serve(save, t, p, default, Shop.PerksOf(save).tips); }
                shift.seconds = 100f * shift.tickets.Count;
                var r = shift.ClockOut(save);
                played++;
                if (r.passed) i++; else { Debug.Log($"PHINFO stuck on {m.id} {m.title}: avg {shift.Average} tips {shift.tipCents}"); i++; save.Complete(m.id, 1); }
                // keeps back enough for the lease once it is in sight
                foreach (var u in Shop.All) if (u.cents < save.cents / (save.rank >= 5 && !save.ownsShop ? 8 : 3)) Shop.Buy(save, u);
            }
            Debug.Log($"PHINFO end: ${save.cents / 100} rank {Career.Ranks[save.rank].title} xp {save.xp} shifts {save.shifts} extra open shifts {extra} upgrades {save.upgrades.Count} earned ${save.earnedTotal / 100}");
        }

        static void Open(SaveData save, System.Random rng)
        {
            var shift = new Shift(save, null, rng, Shop.PerksOf(save));
            foreach (var t in shift.tickets) { t.started = true; var p = Make(t.order); p.bake += 2f; shift.Serve(save, t, p, default, Shop.PerksOf(save).tips); }
            shift.ClockOut(save);
        }

        static void Say(string what, bool ok)
        {
            if (!ok) _failed++;
            Debug.Log($"PHTEST {(ok ? "ok  " : "FAIL")} {what}");
        }

        static void Check(string what, bool ok, Score s)
        {
            if (!ok) _failed++;
            Debug.Log($"PHTEST {(ok ? "ok  " : "FAIL")} {what} [{s.total} {s.rating}: {string.Join(" ", s.feedback)}]");
        }

        /// <summary>A pizza made exactly to the ticket.</summary>
        internal static Pizza Make(Order o)
        {
            float r = Menu.Radius(o.size);
            var p = new Pizza { radius = r, sauceKind = o.sauceKind, plated = o.dineIn, crust = o.crust, bake = Menu.BakeSeconds(o.doneness), boxed = true, box = o.size, sauceCup = o.sauceCup, ticketOn = true };
            for (int j = 0; j < Spread.Size; j++)
                for (int i = 0; i < Spread.Size; i++)
                {
                    float x = Spread.Coord(i), y = Spread.Coord(j);
                    if (x * x + y * y > r * r * 0.81f) continue;
                    p.sauce.depth[j * Spread.Size + i] = Menu.Depth(o.sauce);
                    p.cheese.depth[j * Spread.Size + i] = Menu.Depth(o.cheese);
                }
            foreach (Topping t in Enum.GetValues(typeof(Topping)))
            {
                int n = o.Need(t);
                bool left = o.toppings.Contains(t), right = o.otherHalf != null && o.otherHalf.Contains(t);
                for (int i = 0; i < n; i++)
                {
                    // a sunflower pattern fills a disc evenly
                    double a = i * 2.39996, d = r * 0.82 * Math.Sqrt((i + 0.5) / n);
                    float x = (float)(d * Math.Cos(a)), y = (float)(d * Math.Sin(a));
                    if (o.otherHalf != null && left != right) x = left ? -Math.Abs(x) - 0.01f : Math.Abs(x) + 0.01f;
                    p.pieces.Add(new Piece { kind = t, x = x, y = y });
                }
            }
            if (o.cut == CutStyle.Squares)
                foreach (float at in new[] { -r / 3f, r / 3f })
                {
                    p.cuts.Add(new Cut { nx = 1f, offset = at });
                    p.cuts.Add(new Cut { ny = 1f, offset = at });
                }
            else
                for (int i = 0; i < o.slices / 2; i++)
                {
                    double a = Math.PI * i / (o.slices / 2) + 0.01;
                    p.cuts.Add(new Cut { nx = (float)Math.Cos(a), ny = (float)Math.Sin(a) });
                }
            return p;
        }
    }
}

using System;
using System.Collections.Generic;

namespace PizzaHustle
{
    public class Ticket
    {
        public Order order;
        public float waited, patience, began;    // patience 0: they will wait forever
        public bool started, gone;
        public float Share => patience <= 0f ? 0f : waited / patience;
    }

    /// <summary>A shift set down half way, as it goes into the save.</summary>
    [Serializable]
    public class ShiftState
    {
        public string mission = "", ev = "";
        public List<TicketState> tickets = new();
        public int served, refused, walked, perfects, burnt, scoreSum, tipCents, salesCents, xp, run, bestRun;
        public float seconds;
        public bool On => tickets != null && tickets.Count > 0;
    }

    [Serializable]
    public class TicketState
    {
        public Order order;
        public bool half, gone;          // half: an empty list would otherwise come back as half-and-half
        public float waited, patience;
    }

    /// <summary>One shift: the tickets, what happened to each, and the closing receipt.</summary>
    public class Shift
    {
        public Mission mission;                  // null for an open shift
        public ShiftEvent ev;
        public readonly List<Ticket> tickets = new();
        public int served, refused, walked, perfects, burnt, scoreSum, tipCents, salesCents, xp, run, bestRun;
        public float seconds;
        public readonly bool beginner;
        readonly Random _rng;

        public int Average => served + refused == 0 ? 0 : scoreSum / (served + refused);
        public bool Over => tickets.TrueForAll(t => t.gone);

        public Shift(SaveData s, Mission m, Random rng, Perks perks, ShiftEvent forced = null)
        {
            _rng = rng;
            mission = m;
            ev = m != null ? Events.Find(m.ev) : forced;
            if (ev != null && ev.shortage && s.Has("cooler")) ev = null;
            beginner = m != null && m.chapter <= 2;
            var specs = new List<string>(m?.orders ?? Array.Empty<string>());
            if (specs.Count == 0)
            {
                int count = Math.Min(3 + s.rank / 2, 7) + (ev?.extraOrders ?? 0);
                for (int i = 0; i < count; i++) specs.Add("*");
            }
            float patience = m != null ? m.patience : s.rank < 2 ? 0f : 260f;
            float scale = perks.patience * (ev?.patience ?? 1f) * (1f + 0.1f * Restaurant.Skill(s, "busboy"));
            for (int i = 0; i < specs.Count; i++)
            {
                var o = Order.From(specs[i], 101 + (s.orders + i) % 900, rng, s.rank, s.ownsShop ? s.offMenu : null);
                if (ev != null && ev.shortage)
                {
                    o.toppings.Remove(Topping.GreenPepper);
                    o.otherHalf?.Remove(Topping.GreenPepper);
                }
                // later tickets arrive with more grace, since they queue behind the first
                tickets.Add(new Ticket { order = o, patience = patience <= 0f ? 0f : patience * scale * (1f + i * 0.55f) });
            }
        }

        /// <summary>Runs the clocks; returns a customer who just gave up, if one did.</summary>
        public Ticket Tick(float dt)
        {
            seconds += dt;
            foreach (var t in tickets)
            {
                if (t.gone) continue;
                t.waited += dt;
                if (t.started || t.patience <= 0f || beginner || t.waited < t.patience) continue;
                t.gone = true; walked++; run = 0;
                return t;
            }
            return null;
        }

        public Ticket Next() => tickets.Find(t => !t.gone && !t.started);

        public bool Begun => served + refused + walked > 0;

        public ShiftState Snapshot() => new()
        {
            mission = mission?.id ?? "", ev = ev?.id ?? "",
            served = served, refused = refused, walked = walked, perfects = perfects, burnt = burnt, scoreSum = scoreSum,
            tipCents = tipCents, salesCents = salesCents, xp = xp, run = run, bestRun = bestRun, seconds = seconds,
            // a pizza half made is made again, and its customer's clock starts over
            tickets = tickets.ConvertAll(t => new TicketState { order = t.order, half = t.order.otherHalf != null, gone = t.gone, waited = t.started && !t.gone ? 0f : t.waited, patience = t.patience })
        };

        public static Shift Restore(SaveData save, ShiftState state, Random rng, Perks perks)
        {
            var shift = new Shift(save, Missions.All.Find(m => m.id == state.mission), rng, perks, Events.Find(state.ev))
            {
                served = state.served, refused = state.refused, walked = state.walked, perfects = state.perfects, burnt = state.burnt, scoreSum = state.scoreSum,
                tipCents = state.tipCents, salesCents = state.salesCents, xp = state.xp, run = state.run, bestRun = state.bestRun, seconds = state.seconds
            };
            shift.tickets.Clear();
            foreach (var t in state.tickets)
            {
                if (!t.half) t.order.otherHalf = null;
                shift.tickets.Add(new Ticket { order = t.order, gone = t.gone, started = t.gone, waited = t.waited, patience = t.patience });
            }
            return shift;
        }

        public class Served { public Score score; public Mood mood; public string line; public int price, tip, xp, extra; public bool redo; }

        /// <summary>Judges one finished pizza and pays it into the save.</summary>
        public Served Serve(SaveData save, Ticket t, Pizza pizza, Forgive forgive, float tipScale)
        {
            var r = new Served { score = Quality.Judge(t.order, pizza, t.waited - t.began, forgive) };
            if (ev != null && ev.strict && r.score.total < 90) { r.score.total = Math.Max(0, r.score.total - 3); r.score.rating = Quality.Grade(r.score.total); }
            // a beginner is not turned away, but is not paid for dough, a raw pie or a cinder either
            bool raw = pizza.bake < 8f, cinder = pizza.bake > 48f;
            bool blank = pizza.pieces.Count == 0 && Quality.Bare(t.order.sauce, pizza.sauce, pizza.radius) && Quality.Bare(t.order.cheese, pizza.cheese, pizza.radius);
            if (beginner && (raw || cinder || blank))
            {
                r.redo = true;
                if (cinder) save.clean = 0;
                r.mood = Mood.Refused;
                r.line = "Let's try that one again. " + (blank ? "It needs sauce and cheese." : raw ? "It's still raw." : "That one burnt.");
                t.started = false; t.waited = t.began = 0f;
                // one clear reason, not a list of everything else
                r.score.total = Math.Min(r.score.total, 40); r.score.rating = Rating.Poor;
                r.score.feedback.Clear(); r.score.feedback.Add(blank ? "Sauce first, then cheese, then the oven." : raw ? "Leave it in until the meter turns green." : "Take it out when the oven says so.");
                return r;
            }
            (r.mood, r.line) = Customers.React(t.order, pizza, r.score, t.Share, beginner, _rng);
            t.gone = true;
            scoreSum += r.score.total;
            if (pizza.bake > 48f) { burnt++; save.burnt++; save.clean = 0; } else save.clean++;
            if (r.mood == Mood.Refused) { refused++; save.refused++; run = 0; save.streak = 0; return r; }
            served++; save.orders++;
            r.price = (int)(t.order.priceCents * (ev?.pay ?? 1f));
            run = r.score.total >= (mission?.Bar ?? 85) ? run + 1 : 0;
            bestRun = Math.Max(bestRun, run);
            save.streak = r.score.total >= 85 ? save.streak + 1 : 0;
            save.bestStreak = Math.Max(save.bestStreak, save.streak);
            int tip = Customers.Tip(r.mood, r.price);
            if (r.score.squished) tip = 0;                  // nobody tips for a squashed pizza
            if (tip > 0) tip += Math.Clamp(save.streak - 1, 0, 5) * 50;
            r.tip = (int)(tip * tipScale * (ev?.tips ?? 1f) * (1f + 0.25f * Restaurant.Skill(save, "cashier")));
            // the sauce cup they asked for, with the ticket on the box, is sometimes worth a little more
            if (r.tip > 0 && t.order.sauceCup && pizza.sauceCup && pizza.ticketOn && !pizza.plated && _rng.Next(2) == 0)
            {
                r.extra = 50 + 25 * _rng.Next(5);
                r.tip += r.extra;
            }
            if (r.score.rating == Rating.Perfect) save.perfects++;
            // a mission that counts great pizzas sets its own bar
            if (r.score.total >= (mission is { goal: Goal.Perfects } ? mission.Bar : 90)) perfects++;
            r.xp = r.score.total + (r.score.rating == Rating.Perfect ? 25 : 0);
            tipCents += r.tip; salesCents += r.price; xp += r.xp;
            save.Earn(r.tip); save.xp += r.xp; save.tipsTotal += r.tip;
            if (t.order.Wants(Topping.Pepperoni)) save.pepperonis++;
            return r;
        }

        public class Receipt
        {
            public int wage, reward, bonus, xp, stars, total;
            public bool passed;
            public Restaurant.Books? books;
            public List<Rank> promotions;
            public List<Achievement> achievements;
        }

        public bool Passed()
        {
            if (mission == null) return served > 0;
            return mission.goal switch
            {
                Goal.Average => served > 0 && Average >= mission.target,
                Goal.Perfects => perfects >= mission.target,
                Goal.Streak => bestRun >= mission.target,
                Goal.Tips => tipCents >= mission.target,
                Goal.Time => served == tickets.Count && seconds <= mission.target,
                Goal.NoRefusals => refused == 0 && walked == 0 && served > 0,
                _ => served >= mission.target
            };
        }

        /// <summary>Clocks out: wage, mission reward, the owner's books, then promotions and achievements.</summary>
        public Receipt ClockOut(SaveData save)
        {
            var r = new Receipt { wage = Career.Ranks[save.rank].wageCents, passed = Passed(), xp = xp };
            save.shifts++;
            if (mission != null && !r.passed) save.fails.Add(mission.id);
            save.discount = ev?.discount ?? 0f;
            if (save.ownsShop)
            {
                r.wage = 0;                                // the owner lives on the profit
                r.books = Restaurant.Day(save, salesCents, Average / 100f);
                save.days++;
                save.lastDayProfit = r.books.Value.Profit;
                save.cents = Math.Max(0, save.cents + save.lastDayProfit);
                if (save.lastDayProfit > 0) save.earnedTotal += save.lastDayProfit;
            }
            save.Earn(r.wage);
            if (ev != null && ev.id is "rush" or "sports" && served > 0) save.rushes++;
            if (ev != null && ev.id == "competition" && Average >= 90) { r.bonus += 15000; save.competitions++; }
            if (mission != null && r.passed)
            {
                r.stars = Average >= 92 ? 3 : Average >= 80 ? 2 : 1;
                bool first = !save.done.Contains(mission.id);
                r.reward = first ? mission.rewardCents : mission.rewardCents / 2;
                r.xp += first ? mission.rewardXp : mission.rewardXp / 4;
                save.xp += first ? mission.rewardXp : mission.rewardXp / 4;
                if (r.stars == 3) r.bonus += mission.rewardCents / 2;
                save.Complete(mission.id, r.stars);
            }
            else if (served >= 3 && Average >= 85) r.bonus += 500;
            save.Earn(r.reward + r.bonus);
            r.promotions = Career.Promote(save);
            r.achievements = Achievements.Check(save);
            r.total = r.wage + r.reward + r.bonus + tipCents;
            return r;
        }
    }
}

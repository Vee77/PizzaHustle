using System;
using System.Collections.Generic;

namespace PizzaHustle
{
    public enum Rating { Poor, Acceptable, Good, Excellent, Perfect }

    public class Score
    {
        public int total;                                  // 0-100
        public Rating rating;
        public readonly List<string> feedback = new();      // what to fix, worst first
        public readonly List<(string part, int percent)> rows = new();
        public bool squished;                              // crammed into too small a box
        public string gripe;                               // what the customer says about the slicing, if it is bad
    }

    /// <summary>What owned equipment forgives.</summary>
    public struct Forgive
    {
        public float bake;          // extra seconds either side of the perfect point
        public float slice;         // extra slack on slice sizes
    }

    /// <summary>Judges a finished pizza against its ticket. Small slips cost little.</summary>
    public static class Quality
    {
        public static Score Judge(Order order, Pizza pizza, float seconds, Forgive forgive = default)
        {
            var parts = new List<(float weight, float value, string fix)>();
            float want = Menu.Radius(order.size), r = pizza.radius;

            parts.Add(Dough(order, pizza));

            parts.Add(Layer(pizza.sauce, order.sauce, r, 12f, "sauce"));
            parts.Add(Layer(pizza.cheese, order.cheese, r, 14f, "cheese"));

            var (toppings, placing) = Toppings(order, pizza);
            float accuracy = toppings.Item2;
            parts.Add(toppings);
            parts.Add(placing);
            parts.Add(Bake(order, pizza, forgive.bake));

            var (cut, made) = Slicing(order, pizza, forgive.slice);
            string gripe = made == order.slices
                ? cut < 0.6f ? "Who cut this? One slice is a meal and the next is a cracker." : null
                : pizza.cuts.Count == 0 ? "You didn't even slice it. Do I gnaw it like a wheel?"
                : made < order.slices ? $"I asked for {order.slices} slices and got {made}. Did your arm get tired?"
                : $"I asked for {order.slices} slices, not {made}. It's confetti.";
            parts.Add((8f, cut, gripe ?? "The slices were uneven."));

            bool takeaway = pizza.boxed && !pizza.plated && !order.dineIn;
            bool squished = takeaway && pizza.box < order.size, loose = takeaway && pizza.box > order.size;
            float box = !pizza.boxed || squished ? 0f : 1f - (pizza.plated != order.dineIn ? 0.8f : 0f) - (!order.dineIn && pizza.box != order.size ? 0.6f : 0f) - (order.sauceCup != pizza.sauceCup ? 0.4f : 0f) - (order.dineIn || pizza.ticketOn ? 0f : 0.2f);
            parts.Add((4f, box, !pizza.boxed ? "It never got boxed." : pizza.plated != order.dineIn ? (order.dineIn ? "I'm eating here. Why the box?" : "I ordered takeout!")
                : squished ? "It didn't fit the box. The pizza got squeezed." : loose ? "The box was too big. It slid all over." : order.sauceCup && !pizza.sauceCup ? "You forgot the sauce cup." : "The packaging was wrong."));
            parts.Add((4f, Near(MathF.Max(0f, seconds - order.parSeconds), 0f, 0f, order.parSeconds), "That took a while."));
            parts.Add((0f, pizza.crust == order.crust ? 1f : 0f, "Wrong crust."));
            bool sauceOk = order.sauce == Amount.None || pizza.sauceKind == order.sauceKind;
            parts.Add((0f, sauceOk ? 1f : 0f, "Wrong sauce."));

            float sum = 0f, weight = 0f;
            foreach (var p in parts) { sum += p.weight * Math.Clamp(p.value, 0f, 1f); weight += p.weight; }
            float total = sum / weight * 100f;

            // a mistake the customer cannot overlook caps the score
            if (pizza.crust != order.crust) total = MathF.Min(total - 8f, 80f);
            if (pizza.bake < 8f || pizza.bake > 48f) total = MathF.Min(total, 40f);
            if (!sauceOk) total = MathF.Min(total - 10f, 65f);
            if (accuracy < 0.75f) total = MathF.Min(total, 69f);

            // bad slicing is noticed: a wrong count more than a crooked one, an uncut pie most
            if (gripe != null) total = made == order.slices ? MathF.Min(total - 4f, 84f) : MathF.Abs(made - order.slices) >= 3 ? MathF.Min(total - 12f, 64f) : MathF.Min(total - 8f, 80f);
            // the box has to fit the pizza
            if (loose) total = MathF.Min(total - 6f, 84f);
            if (squished) total = MathF.Min(total - 15f, 54f);

            // one step ruined cannot be hidden behind the others (time is left out: slow is not careless)
            string ruined = null;
            for (int i = 0; i < 8; i++)
                // a hand-sprinkled layer is never very even, so sauce and cheese get a little more room
                if (MathF.Round(parts[i].value * 100f) < (i is 1 or 2 ? 65f : 70f)) { total = MathF.Min(total, 89f); ruined ??= parts[i].fix; }
            if (pizza.boxed && pizza.plated != order.dineIn) total = MathF.Min(total, 80f);
            if (Bare(order.sauce, pizza.sauce, r) || Bare(order.cheese, pizza.cheese, r)) total = MathF.Min(total, 69f);

            string heaped = null;
            foreach (var (layer, amount, name) in new[] { (pizza.sauce, order.sauce, "sauce"), (pizza.cheese, order.cheese, "cheese") })
            {
                if (amount == Amount.None || Bare(amount, layer, r)) continue;
                layer.Measure(r, out float coverage, out _, out _, out _);
                // only bare dough counts here: an ordinary hand leaves a lumpy layer over about three quarters or more
                float cap = coverage < 0.45f ? 65f : coverage < 0.65f ? 79f : 100f;
                if (cap >= 100f) continue;
                total = MathF.Min(total, cap);
                heaped ??= coverage < 0.45f ? $"The {name} was all in one spot. Spread it out." : $"Big bare patches. Spread the {name} to the edge.";
            }

            var score = new Score { gripe = gripe, squished = squished, total = Math.Clamp((int)MathF.Round(total), 0, 100) };
            score.rating = Grade(score.total);
            string[] names = { "Dough", "Sauce", "Cheese", "Toppings", "Spread", "Bake", "Slices", "Box", "Time" };
            names[1] += LayerWhy(pizza.sauce, order.sauce, r, parts[1].value);
            names[2] += LayerWhy(pizza.cheese, order.cheese, r, parts[2].value);
            string boxWhy = box >= 0.999f ? null : !pizza.boxed ? "never boxed" : pizza.plated != order.dineIn ? "wrong container" : squished || loose ? "wrong size"
                : order.sauceCup && !pizza.sauceCup ? "no sauce cup" : "no ticket";
            if (boxWhy != null) names[7] += $" ({boxWhy})";
            for (int i = 0; i < names.Length; i++)
                if (i != 4 && (i != 3 || order.toppings.Count > 0 || order.otherHalf != null || pizza.pieces.Count > 0))
                {
                    float v = i == 3 ? MathF.Min(parts[3].value, parts[4].value < 0.9f ? parts[4].value : 1f) : parts[i].value;
                    score.rows.Add((names[i], (int)MathF.Round(Math.Clamp(v, 0f, 1f) * 100f)));
                }
            // the zero-weight crust row still has to be able to speak up
            parts.Sort((a, b) => Lost(b).CompareTo(Lost(a)));
            foreach (var p in parts)
                if (Lost(p) >= 2f && score.feedback.Count < 3) score.feedback.Add(p.fix);
            // whatever held the grade down has to be said
            if (ruined != null && !score.feedback.Contains(ruined))
            {
                score.feedback.Insert(0, ruined);
                if (score.feedback.Count > 3) score.feedback.RemoveAt(3);
            }
            if (heaped != null)
            {
                score.feedback.Insert(0, heaped);
                if (score.feedback.Count > 3) score.feedback.RemoveAt(3);
            }
            if (gripe != null)
            {
                score.feedback.Remove(gripe);
                score.feedback.Insert(0, gripe);
                if (score.feedback.Count > 3) score.feedback.RemoveAt(3);
            }
            // a light packaging slip costs too little to make the list by itself, so say it when there is room
            if (boxWhy == "no ticket" && score.feedback.Count < 3) score.feedback.Add("The ticket wasn't on the box.");
            if (squished || loose)
            {
                // say so first, however small a part of the sum it is
                string complaint = squished ? "It didn't fit the box. The pizza got squeezed." : "The box was too big. It slid all over.";
                score.feedback.Remove(complaint);
                score.feedback.Insert(0, complaint);
                if (score.feedback.Count > 3) score.feedback.RemoveAt(3);
            }
            return score;

            static float Lost((float weight, float value, string fix) p) => (p.weight == 0f ? 8f : p.weight) * (1f - Math.Clamp(p.value, 0f, 1f));
        }

        public static Rating Grade(int total) => total >= 90 ? Rating.Perfect : total >= 85 ? Rating.Excellent : total >= 70 ? Rating.Good : total >= 50 ? Rating.Acceptable : Rating.Poor;

        // two words beside a layer's percentage, on the same limits the score uses
        static string LayerWhy(Spread layer, Amount amount, float radius, float value)
        {
            if (value >= 0.92f) return "";
            layer.Measure(radius, out float coverage, out float mean, out _, out float spill);
            if (amount == Amount.None) return " (none wanted)";
            float much = mean / Menu.Depth(amount);
            return mean < 0.05f ? " (none)" : coverage < 0.45f ? " (all in one spot)" : spill > 0.12f ? " (on the crust)" : much < 0.82f ? " (too little)" : much > 1.18f ? " (too much)" : coverage < 0.92f ? " (bare spots)" : " (patchy)";
        }

        /// <summary>Asked for, and simply not there.</summary>
        public static bool Bare(Amount wanted, Spread layer, float radius)
        {
            if (wanted == Amount.None) return false;
            layer.Measure(radius, out _, out float mean, out _, out _);
            return mean < 0.05f;
        }

        /// <summary>Everything up to the oven door, for before there is slicing and boxing.</summary>
        public static (string part, int percent, string fix)[] Prep(Order order, Pizza pizza)
        {
            var dough = Dough(order, pizza);
            if (pizza.crust != order.crust) dough = (dough.Item1, dough.Item2 * 0.5f, order.crust == Crust.Thin ? "I asked for thin crust." : "I asked for hand tossed.");
            var sauce = Layer(pizza.sauce, order.sauce, pizza.radius, 12f, "sauce");
            var cheese = Layer(pizza.cheese, order.cheese, pizza.radius, 14f, "cheese");
            var (kinds, placing) = Toppings(order, pizza);
            var rows = new List<(string, int, string)> { Row("Dough", dough), Row("Sauce", sauce), Row("Cheese", cheese) };
            if (order.toppings.Count > 0 || pizza.pieces.Count > 0)
                rows.Add(Row("Toppings", (kinds.value < 0.92f || placing.value >= 0.92f) ? kinds : placing));
            rows.Add(Row("Bake", Bake(order, pizza, 0f)));
            return rows.ToArray();

            static (string, int, string) Row(string name, (float weight, float value, string fix) p)
            {
                int percent = (int)MathF.Round(Math.Clamp(p.value, 0f, 1f) * 100f);
                return (name, percent, percent >= 92 ? "Just right." : p.fix);
            }
        }

        static (float, float, string) Dough(Order order, Pizza pizza)
        {
            float want = Menu.Radius(order.size), r = pizza.radius;
            float value = Near(r, want, 0.04f, 0.25f) * Near(pizza.roundness, 1f, 0.05f, 0.35f) - 0.25f * pizza.tears;
            return (14f, value, pizza.tears > 0 ? "The dough was torn." : r < want - 0.04f ? "The pizza was too small." : r > want + 0.04f ? "The pizza was too big." : "The dough was lopsided.");
        }

        static ((float weight, float value, string fix), (float weight, float value, string fix)) Toppings(Order order, Pizza pizza)
        {
            // right toppings, in the right number, spread around
            float accuracy = 1f, spread = 1f;
            string wrong = "Topping amounts were off.", bunched = "The toppings were bunched on one side.";
            int asked = 0;
            foreach (Topping t in Enum.GetValues(typeof(Topping)))
                if (order.Wants(t)) asked++;
            foreach (Topping t in Enum.GetValues(typeof(Topping)))
            {
                var mine = pizza.pieces.FindAll(p => p.kind == t);
                if (!order.Wants(t))
                {
                    if (mine.Count > 0) { accuracy -= 0.5f; wrong = $"I didn't order {Name(t)}."; }
                    continue;
                }
                if (mine.Count == 0) { accuracy -= 1f / asked; wrong = $"The {Name(t)} was missing."; continue; }
                accuracy -= (1f - Near((float)mine.Count / order.Need(t), 1f, 0.2f, 0.8f)) / asked;
                if (order.otherHalf == null) spread = MathF.Min(spread, Balance(mine, pizza.radius));
                else if (order.toppings.Contains(t) != order.otherHalf.Contains(t))
                {
                    bool left = order.toppings.Contains(t);
                    int right = mine.FindAll(p => (p.x < 0f) == left).Count;
                    spread = MathF.Min(spread, Math.Clamp(1.15f - 2f * (mine.Count - right) / mine.Count, 0f, 1f));
                    if ((float)right / mine.Count < 0.8f) bunched = $"The {Name(t)} was on the wrong half.";
                }
            }
            return ((18f, accuracy, wrong), (order.otherHalf == null ? 8f : 16f, spread, bunched));
        }

        static (float, float, string) Bake(Order order, Pizza pizza, float forgive)
        {
            float bake = pizza.bake - Menu.BakeSeconds(order.doneness);
            return (18f, Near(bake, 0f, 3f + forgive, 14f + forgive), bake < 0f ? (pizza.bake < 8f ? "It's raw!" : "It needed longer in the oven.") : (pizza.bake > 48f ? "It's burnt." : "It was overcooked."));
        }

        static (float, float, string) Layer(Spread layer, Amount amount, float radius, float weight, string name)
        {
            layer.Measure(radius, out float coverage, out float mean, out float evenness, out float spill);
            if (amount == Amount.None) return (weight, mean < 0.05f ? 1f : 0f, $"I asked for no {name}.");
            float depth = Menu.Depth(amount);
            float cover = Near(coverage, 1f, 0.08f, 0.6f), much = Near(mean / depth, 1f, 0.18f, 0.7f), even = Math.Clamp(evenness / 0.8f, 0f, 1f);
            float value = cover * 0.4f + much * 0.4f + even * 0.2f - MathF.Max(0f, spill - 0.05f) * 2f;
            string fix = mean < 0.05f ? $"There was no {name}." : spill > 0.12f ? $"The {name} ran onto the crust."
                : mean < depth * 0.82f ? $"Not enough {name}." : mean > depth * 1.18f ? $"Too much {name}." : $"The {name} was patchy.";
            return (weight, value, fix);
        }

        /// <summary>1 when each quarter of the pizza holds its share of the pieces.</summary>
        public static float Balance(List<Piece> pieces, float radius)
        {
            var quarter = new int[4];
            int off = 0;
            foreach (var p in pieces)
            {
                if (p.x * p.x + p.y * p.y > radius * radius * 0.85f) off++;
                quarter[(p.x >= 0f ? 1 : 0) + (p.y >= 0f ? 2 : 0)]++;
            }
            float miss = 0f;
            foreach (int q in quarter) miss += MathF.Abs(q - pieces.Count / 4f);
            return Math.Clamp(1.15f - miss / pieces.Count - (float)off / pieces.Count, 0f, 1f);
        }

        /// <summary>How many slices the cuts have made so far.</summary>
        public static int Slices(Pizza pizza)
        {
            var areas = new Dictionary<long, int>();
            int samples = 0;
            for (int j = 0; j < Spread.Size; j++)
                for (int i = 0; i < Spread.Size; i++)
                {
                    float x = Spread.Coord(i), y = Spread.Coord(j);
                    if (x * x + y * y > pizza.radius * pizza.radius) continue;
                    long key = 0;
                    foreach (var c in pizza.cuts) key = key * 2 + (c.nx * x + c.ny * y > c.offset ? 1 : 0);
                    areas.TryGetValue(key, out int n);
                    areas[key] = n + 1;
                    samples++;
                }
            int made = 0;
            foreach (int a in areas.Values)
                if (a > samples * 0.015f) made++;
            return made;
        }

        /// <summary>Finds the pieces the cuts really made by sampling the disc, then compares their sizes.</summary>
        static (float value, int made) Slicing(Order order, Pizza pizza, float slack)
        {
            var areas = new Dictionary<long, int>();
            int samples = 0;
            for (int j = 0; j < Spread.Size; j++)
                for (int i = 0; i < Spread.Size; i++)
                {
                    float x = Spread.Coord(i), y = Spread.Coord(j);
                    if (x * x + y * y > pizza.radius * pizza.radius) continue;
                    long key = 0;
                    foreach (var c in pizza.cuts) key = key * 2 + (c.nx * x + c.ny * y > c.offset ? 1 : 0);
                    areas.TryGetValue(key, out int n);
                    areas[key] = n + 1;
                    samples++;
                }
            int made = 0;
            foreach (int a in areas.Values)
                if (a > samples * 0.015f) made++;                 // slivers don't count as a slice
            float count = made == order.slices ? 1f : MathF.Max(0f, 1f - MathF.Abs(made - order.slices) / 3f);
            if (order.cut == CutStyle.Squares) return (count, made);     // square cuts are uneven by nature
            float share = (float)samples / Math.Max(1, made), miss = 0f;
            foreach (int a in areas.Values)
                if (a > samples * 0.015f) miss += MathF.Abs(a - share) / share;
            return (count * Near(made == 0 ? 1f : miss / made, 0f, 0.1f + slack, 0.6f + slack), made);
        }

        /// <summary>1 within the tolerance of the target, falling to 0 at the far limit.</summary>
        static float Near(float value, float target, float tolerance, float limit)
        {
            float d = MathF.Abs(value - target);
            return d <= tolerance ? 1f : Math.Clamp(1f - (d - tolerance) / (limit - tolerance), 0f, 1f);
        }

        static string Name(Topping t) => Menu.Name(t).ToLowerInvariant();
    }
}

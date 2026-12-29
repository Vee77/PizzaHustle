using System;
using System.Collections.Generic;
using System.Text;

namespace PizzaHustle
{
    /// <summary>What the customer asked for: the printed ticket.</summary>
    [Serializable]
    public class Order
    {
        public int number;
        public string recipe = "cheese", title = "Cheese", customer = "Walk-in";
        public PizzaSize size = PizzaSize.Medium;
        public Crust crust = Crust.HandTossed;
        public SauceKind sauceKind = SauceKind.Tomato;
        public Amount sauce = Amount.Normal, cheese = Amount.Normal, toppingAmount = Amount.Normal;
        public Doneness doneness = Doneness.Regular;
        public CutStyle cut = CutStyle.Wedges;
        public int slices = 8;
        public bool sauceCup, dineIn;
        public List<Topping> toppings = new();
        public List<Topping> otherHalf;            // half-and-half: toppings are the left half, these the right
        public float parSeconds = 150f;
        public int priceCents = 1200;

        public bool Wants(Topping t) => toppings.Contains(t) || (otherHalf != null && otherHalf.Contains(t));

        /// <summary>How many pieces of a topping this ticket calls for.</summary>
        public int Need(Topping t)
        {
            float r = Menu.Radius(size), share = 0f;
            if (otherHalf == null) share = toppings.Contains(t) ? 1f : 0f;
            else share = (toppings.Contains(t) ? 0.5f : 0f) + (otherHalf.Contains(t) ? 0.5f : 0f);
            return share <= 0f ? 0 : Math.Max(1, (int)MathF.Round(Menu.Pieces(t) * r * r * share * Menu.ToppingScale(toppingAmount)));
        }

        static string List(List<Topping> t) => t.Count == 0 ? "cheese" : string.Join(", ", t.ConvertAll(Menu.Name)).ToLowerInvariant();

        public string Ticket()
        {
            var s = new StringBuilder($"ORDER #{number}\n");
            s.Append(customer).Append('\n');
            if (otherHalf != null) s.Append(size).Append(" half & half\nLeft: ").Append(List(toppings)).Append("\nRight: ").Append(List(otherHalf)).Append('\n');
            else
            {
                s.Append(size).Append(' ').Append(title.ToLowerInvariant()).Append('\n');
                if (toppings.Count > 1) s.Append(List(toppings)).Append('\n');
            }
            s.Append(crust == Crust.Thin ? "Thin crust\n" : "Hand tossed\n");
            if (sauceKind != SauceKind.Tomato) s.Append(Menu.Name(sauceKind).ToUpperInvariant()).Append('\n');
            if (sauce != Amount.Normal) s.Append(sauce == Amount.None ? "NO sauce\n" : sauce + " sauce\n");
            if (cheese != Amount.Normal) s.Append(cheese == Amount.None ? "NO cheese\n" : cheese + " cheese\n");
            if (toppingAmount != Amount.Normal) s.Append(toppingAmount).Append(" toppings\n");
            if (doneness == Doneness.WellDone) s.Append("Well done\n");
            s.Append(slices).Append(cut == CutStyle.Squares ? " squares\n" : " slices\n");
            if (sauceCup) s.Append("Side sauce cup\n");
            return s.Append(dineIn ? "Dine in" : "Takeout").ToString();
        }

        static readonly string[] Names = { "Mrs. Alvarez", "Big Dave", "Tammy", "Coach Briggs", "The Nguyens", "Old Walt", "Keisha", "Skater Kyle", "Mr. Patel", "Brenda", "Officer Reyes", "Jimmy", "Aunt Rosa", "Trevor", "Dana", "Luis" };

        /// <summary>
        /// Builds an order from a short spec, so shifts are plain data:
        /// "pepperoni@large,thin,well,xc,lc,nc,xs,ls,ns,xt,lt,sq,6,4,dine,cup" or "half:pepperoni+mushroom" or "*" (any unlocked).
        /// </summary>
        public static Order From(string spec, int number, Random rng, int rank, ICollection<string> offMenu = null)
        {
            var parts = spec.Split('@');
            string id = parts[0];
            bool random = id == "*";
            var o = new Order { number = number, customer = Names[rng.Next(Names.Length)] };
            if (random)
            {
                var open = Recipes.Unlocked(rank);
                if (offMenu != null && open.Exists(r => !offMenu.Contains(r.id))) open.RemoveAll(r => offMenu.Contains(r.id));
                id = open[rng.Next(open.Count)].id;
                o.size = (PizzaSize)rng.Next(3);
                if (rank >= 2 && rng.Next(4) == 0) o.crust = Crust.Thin;
                if (rank >= 2 && rng.Next(5) == 0) o.cheese = Amount.Extra;
                if (rank >= 3 && rng.Next(7) == 0) o.sauce = rng.Next(2) == 0 ? Amount.Light : Amount.Extra;
                if (rank >= 2 && rng.Next(5) == 0) o.doneness = Doneness.WellDone;
                if (rank >= 3 && rng.Next(6) == 0) o.dineIn = true;
                if (rank >= 4 && rng.Next(8) == 0) o.toppingAmount = rng.Next(2) == 0 ? Amount.Light : Amount.Extra;
                o.sauceCup = rank >= 2 && rng.Next(7) == 0;
                o.slices = o.size == PizzaSize.Small ? 6 : 8;
            }
            if (id.StartsWith("half:"))
            {
                var two = id.Substring(5).Split('+');
                Recipe a = Recipes.Find(two[0]), b = Recipes.Find(two[1]);
                o.recipe = "half"; o.title = "Half and half";
                o.toppings.AddRange(a.toppings);
                o.otherHalf = new List<Topping>(b.toppings);
                o.priceCents = (a.extraCents + b.extraCents) / 2 + 100;
            }
            else
            {
                var r = Recipes.Find(id);
                o.recipe = r.id; o.title = r.name;
                o.toppings.AddRange(r.toppings);
                o.sauceKind = r.sauce;
                if (o.cheese == Amount.Normal) o.cheese = r.cheese;
                o.priceCents = r.extraCents;
            }
            if (parts.Length > 1)
                foreach (var m in parts[1].Split(','))
                    switch (m)
                    {
                        case "small": o.size = PizzaSize.Small; o.slices = 6; break;
                        case "medium": o.size = PizzaSize.Medium; break;
                        case "large": o.size = PizzaSize.Large; break;
                        case "thin": o.crust = Crust.Thin; break;
                        case "well": o.doneness = Doneness.WellDone; break;
                        case "xc": o.cheese = Amount.Extra; break;
                        case "lc": o.cheese = Amount.Light; break;
                        case "nc": o.cheese = Amount.None; break;
                        case "xs": o.sauce = Amount.Extra; break;
                        case "ls": o.sauce = Amount.Light; break;
                        case "ns": o.sauce = Amount.None; break;
                        case "xt": o.toppingAmount = Amount.Extra; break;
                        case "lt": o.toppingAmount = Amount.Light; break;
                        case "sq": o.cut = CutStyle.Squares; o.slices = 9; break;
                        case "4": o.slices = 4; break;
                        case "6": o.slices = 6; break;
                        case "8": o.slices = 8; break;
                        case "dine": o.dineIn = true; break;
                        case "cup": o.sauceCup = true; break;
                    }
            if (o.dineIn) o.sauceCup = false;
            o.priceCents += Menu.PriceCents(o.size) + (o.cheese == Amount.Extra ? 150 : 0) + (o.toppingAmount == Amount.Extra ? 150 : 0);
            o.parSeconds = 110f + (o.toppings.Count + (o.otherHalf?.Count ?? 0)) * 18f;
            return o;
        }
    }
}

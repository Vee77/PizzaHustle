using System;
using System.Collections.Generic;
using System.Text;

namespace PizzaHustle
{
    /// <summary>What the customer asked for: the printed ticket.</summary>
    public class Order
    {
        public int number;
        public PizzaSize size = PizzaSize.Medium;
        public Crust crust = Crust.HandTossed;
        public Amount sauce = Amount.Normal, cheese = Amount.Normal;
        public Doneness doneness = Doneness.Regular;
        public CutStyle cut = CutStyle.Wedges;
        public int slices = 8;
        public bool sauceCup;
        public List<Topping> toppings = new();
        public float parSeconds = 150f;

        public string Ticket()
        {
            var s = new StringBuilder($"ORDER #{number}\n");
            s.Append(size).Append(' ').Append(toppings.Count == 0 ? "cheese" : string.Join(" + ", toppings).ToLowerInvariant()).Append(" pizza\n");
            s.Append(crust == Crust.Thin ? "Thin crust\n" : "Hand tossed\n");
            if (sauce != Amount.Normal) s.Append(sauce).Append(" sauce\n");
            if (cheese != Amount.Normal) s.Append(cheese == Amount.None ? "NO cheese\n" : cheese + " cheese\n");
            if (doneness == Doneness.WellDone) s.Append("Well done\n");
            s.Append(slices).Append(cut == CutStyle.Squares ? " squares\n" : " slices\n");
            if (sauceCup) s.Append("Side sauce cup\n");
            return s.Append("Takeout").ToString();
        }

        /// <summary>The first shift: the opening three orders are fixed and gentle, then they widen.</summary>
        public static Order Make(int index, Random rng)
        {
            var o = new Order { number = 101 + index };
            if (index == 0) { o.parSeconds = 240f; return o; }
            if (index == 1) { o.toppings.Add(Topping.Pepperoni); return o; }
            if (index == 2) { o.toppings.Add(Topping.Mushroom); o.size = PizzaSize.Large; return o; }

            o.size = (PizzaSize)rng.Next(3);
            if (rng.Next(3) == 0) o.crust = Crust.Thin;
            int count = rng.Next(index < 6 ? 2 : 4);
            while (o.toppings.Count < count)
            {
                var t = (Topping)rng.Next(5);
                if (!o.toppings.Contains(t)) o.toppings.Add(t);
            }
            if (rng.Next(4) == 0) o.cheese = Amount.Extra;
            if (rng.Next(5) == 0) o.sauce = rng.Next(2) == 0 ? Amount.Light : Amount.Extra;
            if (rng.Next(4) == 0) o.doneness = Doneness.WellDone;
            o.slices = o.size == PizzaSize.Small ? 6 : 8;
            if (rng.Next(6) == 0) o.sauceCup = true;
            return o;
        }
    }
}

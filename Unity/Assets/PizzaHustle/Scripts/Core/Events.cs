using System;

namespace PizzaHustle
{
    public class ShiftEvent
    {
        public string id, name, text;
        public float tips = 1f, patience = 1f, pay = 1f, discount;
        public int extraOrders;
        public bool ovenFault, shortage, noHelp, strict;
    }

    /// <summary>Things that happen on a shift. Missions ask for one by name; open shifts roll their own.</summary>
    public static class Events
    {
        public static readonly ShiftEvent[] All =
        {
            new() { id = "rush", name = "Friday night rush", text = "Customers are less patient, and tip 40% more.", patience = 0.85f, tips = 1.4f, extraOrders = 1 },
            new() { id = "birthday", name = "Birthday party", text = "A bigger order, a happy crowd: tips up 25%.", tips = 1.25f, extraOrders = 1 },
            new() { id = "sports", name = "Game on TV", text = "Everyone ordered at kickoff. Tips up 30%.", tips = 1.3f, patience = 0.9f, extraOrders = 1 },
            new() { id = "office", name = "Office order", text = "A big company order pays 25% over menu price.", pay = 1.25f, extraOrders = 1 },
            new() { id = "critic", name = "Food critic in booth two", text = "Every order counts double toward tips. Don't slip.", tips = 2f, strict = true },
            new() { id = "oven", name = "Oven fault", text = "The thermostat jumps around. Watch the heat dial.", ovenFault = true },
            new() { id = "shortage", name = "Ingredient shortage", text = "The truck was light: green pepper is out, so nobody gets it.", shortage = true },
            new() { id = "absent", name = "Somebody called in sick", text = "No help tonight, and the line is restless.", noHelp = true, patience = 0.9f },
            new() { id = "complaint", name = "A complaint to make right", text = "This table has been let down before.", strict = true, tips = 1.2f },
            new() { id = "sale", name = "Equipment sale", text = "The supplier knocks 20% off equipment until your next shift.", discount = 0.2f },
            new() { id = "supplier", name = "Supplier discount", text = "Cheap flour this week: the till is 10% fuller.", pay = 1.1f },
            new() { id = "competition", name = "Pizza competition", text = "Win with a high average for a cash prize.", tips = 1.5f, strict = true },
        };

        public static ShiftEvent Find(string id) => Array.Find(All, e => e.id == id);

        /// <summary>Open shifts: usually quiet, sometimes not. Never for beginners.</summary>
        public static ShiftEvent Roll(Random rng, int rank)
        {
            if (rank < 2 || rng.Next(2) == 0) return null;
            var pool = new[] { "rush", "birthday", "sports", "office", "critic", "oven", "sale", "supplier" };
            return Find(pool[rng.Next(pool.Length)]);
        }
    }
}

using System.Collections.Generic;

namespace PizzaHustle
{
    public class Upgrade
    {
        public string id, group, name, benefit, needs;
        public int cents, rank;
    }

    /// <summary>What owned equipment does, added up. The kitchen and the scoring read only this.</summary>
    public struct Perks
    {
        public int ovenSlots;
        public float ovenSpeed, bakeForgive, sliceForgive, scoop, cheeseRate, peelSpeed, stretch, patience, tips, foodCost;
        public bool conveyor, noTear, brick, snapCuts;
    }

    public static class Shop
    {
        static Upgrade U(string id, string group, string name, int dollars, int rank, string benefit, string needs = null) =>
            new() { id = id, group = group, name = name, cents = dollars * 100, rank = rank, benefit = benefit, needs = needs };

        public static readonly List<Upgrade> All = new()
        {
            U("oven2", "Ovens", "Single-deck oven, full width", 35, 1, "Bake two pizzas side by side."),
            U("ovenStone", "Ovens", "Improved deck stones", 90, 2, "The perfect window lasts 2 seconds longer.", "oven2"),
            U("ovenDouble", "Ovens", "Double-deck oven", 320, 4, "Bake four pizzas at once.", "oven2"),
            U("ovenPro", "Ovens", "High-capacity commercial elements", 520, 6, "Bakes 20% faster.", "ovenDouble"),
            U("ovenConveyor", "Ovens", "Conveyor drive", 650, 7, "Finished pizzas move to the holding rack by themselves. Nothing burns.", "ovenPro"),
            U("ovenBrick", "Ovens", "Premium brick oven", 1000, 8, "Brick front, +15% tips and a longer perfect window.", "ovenDouble"),

            U("counterBig", "Preparation", "Expanded countertop", 60, 2, "Customers wait 20% longer."),
            U("fridgeStation", "Preparation", "Refrigerated ingredient station", 180, 3, "+10% tips. Ingredients stay fresh.", "counterBig"),
            U("premiumStation", "Preparation", "Premium preparation station", 450, 5, "+15% tips.", "fridgeStation"),

            U("cutterPro", "Tools", "Professional pizza cutter", 25, 1, "More forgiving slice sizes."),
            U("cutterRocker", "Tools", "Rocker cutter", 140, 3, "Cuts snap through the centre.", "cutterPro"),
            U("ladle", "Tools", "Improved sauce ladle", 30, 1, "Each scoop holds 50% more."),
            U("cheeser", "Tools", "Precision cheese dispenser", 75, 2, "Cheese falls faster and more evenly."),
            U("peel", "Tools", "Premium pizza peel", 40, 1, "Loads and unloads twice as fast."),
            U("roller", "Tools", "Dough roller", 55, 2, "Dough stretches 35% faster."),
            U("mixer", "Tools", "Commercial dough mixer", 260, 4, "Well-worked dough that does not tear."),

            U("fridge2", "Storage", "Expanded refrigerator", 70, 2, "Fresher food: +5% tips."),
            U("racks", "Storage", "Ingredient storage racks", 120, 3, "Buy in bulk: 3% cheaper ingredients in your own shop."),
            U("cooler", "Storage", "Commercial cooler", 380, 6, "Deliveries keep: ingredient shortages never happen.", "fridge2"),
        };

        public static Upgrade Find(string id) => All.Find(u => u.id == id);

        /// <summary>Why it cannot be bought yet, or null when it can.</summary>
        public static string Blocked(SaveData s, Upgrade u, float discount = 0f)
        {
            if (s.Has(u.id)) return "Owned";
            if (s.rank < u.rank) return "Needs rank: " + Career.Ranks[u.rank].title;
            if (u.needs != null && !s.Has(u.needs)) return "Needs: " + Find(u.needs).name;
            return s.cents < Price(u, discount) ? "Not enough money" : null;
        }

        public static int Price(Upgrade u, float discount) => (int)(u.cents * (1f - discount));

        public static bool Buy(SaveData s, Upgrade u, float discount = 0f)
        {
            if (u == null || Blocked(s, u, discount) != null) return false;
            s.cents -= Price(u, discount);
            s.upgrades.Add(u.id);
            return true;
        }

        public static Perks PerksOf(SaveData s)
        {
            var p = new Perks { ovenSlots = 1, foodCost = 0.30f, ovenSpeed = 1f, scoop = 1f, cheeseRate = 1f, peelSpeed = 1f, stretch = 1f, patience = 1f, tips = 1f };
            if (s.Has("oven2")) p.ovenSlots = 2;
            if (s.Has("ovenStone")) p.bakeForgive += 2f;
            if (s.Has("ovenDouble")) p.ovenSlots = 4;
            if (s.Has("ovenPro")) p.ovenSpeed *= 1.2f;
            if (s.Has("ovenConveyor")) p.conveyor = true;
            if (s.Has("ovenBrick")) { p.brick = true; p.tips += 0.15f; p.bakeForgive += 1.5f; }
            if (s.Has("counterBig")) p.patience += 0.2f;
            if (s.Has("fridgeStation")) p.tips += 0.1f;
            if (s.Has("premiumStation")) p.tips += 0.15f;
            if (s.Has("cutterPro")) p.sliceForgive = 0.08f;
            if (s.Has("cutterRocker")) p.snapCuts = true;
            if (s.Has("ladle")) p.scoop = 1.5f;
            if (s.Has("cheeser")) p.cheeseRate = 1.5f;
            if (s.Has("peel")) p.peelSpeed = 2f;
            if (s.Has("roller")) p.stretch = 1.35f;
            if (s.Has("mixer")) p.noTear = true;
            if (s.Has("fridge2")) p.tips += 0.05f;
            if (s.Has("racks")) p.foodCost -= 0.03f;
            return p;
        }
    }
}

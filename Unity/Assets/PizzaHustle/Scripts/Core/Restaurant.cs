using System.Collections.Generic;

namespace PizzaHustle
{
    public class Decor
    {
        public string id, group, name;
        public int cents, seats, charm;
        public int color;                    // what the dining room takes on, for walls and floors
    }

    public class Staff
    {
        public string id, role, benefit;
        public int hireCents, wageCents, rank;
    }

    /// <summary>Owning the place: decor, seats, people and the day's books.</summary>
    public static class Restaurant
    {
        public const int PriceCents = 120000, NeedsRank = 7;
        public static readonly string[] Names = { "Nino's Pizza", "Slice of Home", "Sunset Pizza Co.", "The Brick Peel", "Corner Pie", "Mama Vee's", "Night Owl Pizza", "Desert Crust", "Two Boot Alley Pies" };

        static Decor D(string id, string group, string name, int dollars, int seats, int charm, int color = 0) => new() { id = id, group = group, name = name, cents = dollars * 100, seats = seats, charm = charm, color = color };

        public static readonly List<Decor> Catalog = new()
        {
            D("floorChecker", "Flooring", "Checkerboard tile", 80, 0, 2), D("floorWood", "Flooring", "Oak plank floor", 220, 0, 4, 0x6b4526),
            D("wallBrick", "Walls", "Exposed brick", 120, 0, 3, 0x8a3a26), D("wallCream", "Walls", "Cream paint and wainscot", 90, 0, 2, 0xd9c49a),
            D("lampCopper", "Lighting", "Copper pendant lamps", 110, 0, 3), D("neon", "Signs", "Neon window sign", 200, 0, 5),
            D("booths", "Booths", "Red vinyl booths", 300, 12, 4), D("tables", "Tables", "Four more tables", 180, 8, 2),
            D("boxes", "Pizza boxes", "Printed boxes with your name", 90, 0, 3), D("uniforms", "Uniforms", "Matching shirts and caps", 120, 0, 2),
            D("arcade", "Arcade", "Two arcade cabinets", 450, 0, 6), D("hood", "Kitchen", "Copper vent hood", 260, 0, 3),
        };

        static Staff S(string id, string role, int hire, int wage, int rank, string benefit) => new() { id = id, role = role, hireCents = hire * 100, wageCents = wage * 100, rank = rank, benefit = benefit };

        public static readonly List<Staff> People = new()
        {
            S("busboy", "Busboy", 40, 8, 5, "Clears tables: 3 more seats a level, and customers wait 10% longer."),
            S("helper", "Kitchen assistant", 80, 12, 5, "Skill 1 stretches your dough, 2 also sauces it, 3 adds the cheese."),
            S("oven", "Oven hand", 90, 12, 5, "Takes pizzas out for you. A green one leaves some in too long; a fully trained one never does."),
            S("cashier", "Cashier", 100, 6, 6, "+25% tips a level."),
            S("maker", "Pizza maker", 260, 30, 7, "Bakes extra orders that sell while you work."),
            S("driver", "Delivery driver", 200, 22, 7, "Adds delivery sales every day."),
            S("manager", "Shift manager", 150, 6, 8, "Cuts daily running costs by a quarter a level."),
        };

        /// <summary>Skill 1-3 is stored as repeats of the id in the save.</summary>
        public static int Skill(SaveData s, string id) => s.staff.FindAll(x => x == id).Count;
        /// <summary>How often the oven hand leaves a pizza in too long: often when green, never fully trained.</summary>
        public static float OverbakeChance(int skill) => skill == 1 ? 0.25f : skill == 2 ? 0.1f : 0f;
        public static int TrainCents(Staff p, int skill) => p.hireCents * (skill + 1) / 2;

        public static bool Hire(SaveData s, Staff p)
        {
            int skill = Skill(s, p.id);
            int cost = skill == 0 ? p.hireCents : TrainCents(p, skill);
            if (skill >= 3 || s.rank < p.rank || s.cents < cost) return false;
            s.cents -= cost;
            s.staff.Add(p.id);
            return true;
        }

        public static bool BuyShop(SaveData s, string name)
        {
            if (s.ownsShop || s.rank < NeedsRank || s.cents < PriceCents) return false;
            s.cents -= PriceCents;
            s.ownsShop = true;
            s.shopName = name;
            return true;
        }

        public static bool BuyDecor(SaveData s, Decor d)
        {
            if (!s.ownsShop || s.decor.Contains(d.id) || s.cents < d.cents) return false;
            s.cents -= d.cents;
            s.decor.Add(d.id);
            return true;
        }

        public static int Seats(SaveData s) { int n = 8; foreach (var d in Catalog) if (s.decor.Contains(d.id)) n += d.seats; return n + 3 * Skill(s, "busboy"); }
        public static int Charm(SaveData s) { int n = 0; foreach (var d in Catalog) if (s.decor.Contains(d.id)) n += d.charm; return n; }

        public struct Books { public int sales, ingredients, wages, rent, utilities, repairs; public int Profit => sales - ingredients - wages - rent - utilities - repairs; }

        /// <summary>A day's trading, run when the owner finishes a shift. Own sales count, and the shop earns around them.</summary>
        public static Books Day(SaveData s, int ownSales, float quality)
        {
            var b = new Books();
            float draw = 1f + Charm(s) * 0.03f;
            int covers = (int)(Seats(s) * draw * (0.5f + quality));
            b.sales = ownSales + covers * 450 + Skill(s, "maker") * 6000 + Skill(s, "driver") * 4000;
            if (s.rank >= 9) b.sales += 20000;              // franchise fees
            b.ingredients = (int)(b.sales * Shop.PerksOf(s).foodCost);
            foreach (var p in People) b.wages += p.wageCents * Skill(s, p.id);
            b.rent = 4000; b.utilities = 1500;
            b.repairs = s.days % 7 == 6 ? 2500 : 0;
            int kept = 4 - Skill(s, "manager");
            b.rent = b.rent * kept / 4; b.utilities = b.utilities * kept / 4; b.repairs = b.repairs * kept / 4;
            return b;
        }
    }
}

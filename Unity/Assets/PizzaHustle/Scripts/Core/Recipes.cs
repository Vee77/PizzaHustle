using System.Collections.Generic;

namespace PizzaHustle
{
    public class Recipe
    {
        public string id, name;
        public int rank;                       // career level that puts it on the menu
        public Topping[] toppings;
        public SauceKind sauce;
        public Amount cheese = Amount.Normal;
        public int extraCents;                 // added to the size price
    }

    /// <summary>The menu. Add a line here and orders, scoring and the recipe book pick it up.</summary>
    public static class Recipes
    {
        static Recipe R(string id, string name, int rank, int extra, params Topping[] t) => new() { id = id, name = name, rank = rank, extraCents = extra, toppings = t };

        public static readonly List<Recipe> All = new()
        {
            R("cheese", "Cheese", 0, 0),
            R("pepperoni", "Pepperoni", 0, 150, Topping.Pepperoni),
            R("mushroom", "Mushroom", 1, 150, Topping.Mushroom),
            R("sausage", "Sausage", 1, 150, Topping.Sausage),
            R("veggie", "Vegetarian", 2, 250, Topping.Mushroom, Topping.Onion, Topping.GreenPepper, Topping.Olive),
            R("hawaiian", "Hawaiian", 3, 250, Topping.Ham, Topping.Pineapple),
            new() { id = "margherita", name = "Margherita", rank = 3, extraCents = 200, toppings = new[] { Topping.Basil }, cheese = Amount.Light },
            R("supreme", "Supreme", 4, 400, Topping.Pepperoni, Topping.Sausage, Topping.Mushroom, Topping.Onion, Topping.GreenPepper),
            R("meat", "Meat lovers", 4, 450, Topping.Pepperoni, Topping.Sausage, Topping.Ham, Topping.Bacon),
            new() { id = "bbq", name = "BBQ chicken", rank = 5, extraCents = 350, toppings = new[] { Topping.Chicken, Topping.Onion }, sauce = SauceKind.Bbq },
            new() { id = "buffalo", name = "Buffalo chicken", rank = 6, extraCents = 350, toppings = new[] { Topping.Chicken, Topping.Onion }, sauce = SauceKind.Buffalo },
            R("works", "Pizzeria special", 8, 600, Topping.Pepperoni, Topping.Bacon, Topping.Mushroom, Topping.Olive),
        };

        public static Recipe Find(string id) => All.Find(r => r.id == id) ?? All[0];
        public static List<Recipe> Unlocked(int rank) => All.FindAll(r => r.rank <= rank);

        public static bool ToppingUnlocked(Topping t, int rank) => (int)t < 5 || All.Exists(r => r.rank <= rank && System.Array.IndexOf(r.toppings, t) >= 0);
    }
}

namespace PizzaHustle
{
    // new toppings go on the end: the first five match the pans on the counter and old data
    public enum Topping { Pepperoni, Sausage, Mushroom, Onion, GreenPepper, Ham, Pineapple, Bacon, Olive, Chicken, Basil }
    public enum SauceKind { Tomato, Bbq, Buffalo }
    public enum PizzaSize { Small, Medium, Large }
    public enum Crust { Thin, HandTossed }
    public enum Amount { None, Light, Normal, Extra }
    public enum Doneness { Regular, WellDone }
    public enum CutStyle { Wedges, Squares }

    /// <summary>The numbers every station and the scoring agree on.</summary>
    public static class Menu
    {
        public const int Toppings = 11;

        /// <summary>Radius on the board, as a share of a large.</summary>
        public static float Radius(PizzaSize size) => size == PizzaSize.Small ? 0.66f : size == PizzaSize.Medium ? 0.83f : 1f;

        public static int PriceCents(PizzaSize size) => size == PizzaSize.Small ? 900 : size == PizzaSize.Medium ? 1200 : 1500;

        /// <summary>Pieces of a topping on a large at the normal amount.</summary>
        public static int Pieces(Topping t) => t == Topping.Pepperoni ? 28 : t == Topping.Sausage ? 24 : t == Topping.Basil ? 12
            : t == Topping.Bacon || t == Topping.Olive ? 26 : 20;

        public static float ToppingScale(Amount a) => a == Amount.Light ? 0.6f : a == Amount.Extra ? 1.5f : 1f;

        /// <summary>Average depth over the covered pizza, where 1 is what the recipe calls for.</summary>
        public static float Depth(Amount a) => a == Amount.None ? 0f : a == Amount.Light ? 0.6f : a == Amount.Normal ? 1f : 1.5f;

        /// <summary>Oven seconds at normal heat.</summary>
        public static float BakeSeconds(Doneness d) => d == Doneness.Regular ? 25f : 32f;

        public static string Name(Topping t) => t == Topping.GreenPepper ? "Green pepper" : t == Topping.Olive ? "Black olive" : t.ToString();
        public static string Name(SauceKind s) => s == SauceKind.Bbq ? "BBQ sauce" : s == SauceKind.Buffalo ? "Buffalo sauce" : "Tomato sauce";
    }
}

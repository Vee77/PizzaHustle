namespace PizzaHustle
{
    public enum Topping { Pepperoni, Sausage, Mushroom, Onion, GreenPepper }
    public enum PizzaSize { Small, Medium, Large }
    public enum Crust { Thin, HandTossed }
    public enum Amount { None, Light, Normal, Extra }
    public enum Doneness { Regular, WellDone }
    public enum CutStyle { Wedges, Squares }

    /// <summary>The numbers every station and the scoring agree on.</summary>
    public static class Menu
    {
        /// <summary>Radius on the board, as a share of a large.</summary>
        public static float Radius(PizzaSize size) => size == PizzaSize.Small ? 0.66f : size == PizzaSize.Medium ? 0.83f : 1f;

        public static float Price(PizzaSize size) => size == PizzaSize.Small ? 9f : size == PizzaSize.Medium ? 12f : 15f;

        /// <summary>Pieces of a topping on a large at the normal amount.</summary>
        public static int Pieces(Topping t) => t == Topping.Pepperoni ? 28 : t == Topping.Sausage ? 24 : 20;

        /// <summary>Average depth over the covered pizza, where 1 is what the recipe calls for.</summary>
        public static float Depth(Amount a) => a == Amount.None ? 0f : a == Amount.Light ? 0.6f : a == Amount.Normal ? 1f : 1.5f;

        /// <summary>Oven seconds at normal heat.</summary>
        public static float BakeSeconds(Doneness d) => d == Doneness.Regular ? 25f : 32f;
    }
}

using UnityEngine;

namespace PizzaHustle
{
    /// <summary>One order's pizza, wherever it is: on the board, on the peel or in a slot of the oven.</summary>
    public class Pie
    {
        public readonly Order order;
        public readonly Dough dough;
        public readonly Shreds shreds;
        public readonly Toppings toppings;
        public Stage step = Stage.Portion;          // where its preparation got to
        public float cooked, painted;
        public Ticket ticket;
        public bool served;
        public int alert;                            // which oven warnings have sounded

        public Pie(Order order, Transform parent)
        {
            this.order = order;
            dough = new Dough(parent, new Vector3(0f, Kitchen.BoardTop, 0f));
            shreds = new Shreds(dough.body.transform);
            toppings = new Toppings(dough.body.transform, dough.pizza);
            dough.body.SetActive(false);
        }

        public Transform At => dough.body.transform;
        public string Name => $"{order.size} {order.title}".ToUpperInvariant();
        public float Need => Menu.BakeSeconds(order.doneness);

        /// <summary>Brings the look of it up to the time it has had.</summary>
        public void Repaint()
        {
            painted = cooked;
            dough.Cook(cooked);
            shreds.Melt(dough.Melt, dough.Rise * 0.001f);
            toppings.Settle(dough.Melt, dough.Rise * 0.001f);
            toppings.Tint(cooked);
        }

        public void Throw()
        {
            shreds.Dispose();
            toppings.Dispose();
            dough.Dispose();
        }
    }
}

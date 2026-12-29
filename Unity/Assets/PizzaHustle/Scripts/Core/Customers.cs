using System;

namespace PizzaHustle
{
    public enum Mood { Delighted, Satisfied, Disappointed, Angry, Refused }

    /// <summary>How a customer takes what they were handed. Beginners get the benefit of the doubt.</summary>
    public static class Customers
    {
        static readonly string[][] Lines =
        {
            new[] { "That's the best pizza I've had all week!", "Finally, someone who understands cheese.", "I'm telling my whole street about this.", "Look at that crust. Look at it!", "You just made my night.", "Who made this? Give them a raise." },
            new[] { "Yeah, that's good stuff.", "Solid. See you Friday.", "Just how I like it. Mostly.", "Can't complain, and I usually do.", "Good pie, kid." },
            new[] { "It's... food.", "I've had better. I've had worse. Barely.", "My dog's going to love this.", "Did you make this with your eyes open?", "I'll eat it, but I'll be thinking about it." },
            new[] { "Is this supposed to be a pizza?", "Did you even read the ticket?", "I ordered dinner, not a craft project.", "Who's your manager? Is it that guy?", "I waited for THIS?" },
            new[] { "Nope. Take it back.", "I'm going somewhere else.", "I want my money back.", "Absolutely not.", "You eat it." },
        };

        public static (Mood mood, string line) React(Order order, Pizza pizza, Score score, float waitShare, bool beginner, Random rng)
        {
            var mood = score.total >= 92 ? Mood.Delighted : score.total >= 75 ? Mood.Satisfied : score.total >= 55 ? Mood.Disappointed : score.total >= 35 ? Mood.Angry : Mood.Refused;
            if (waitShare > 0.85f && mood < Mood.Angry) mood++;          // a long wait sours it
            if (pizza.bake > 48f || pizza.bake < 8f) mood = Mood.Refused;          // nobody takes it burnt or raw
            if (beginner && mood > Mood.Disappointed) mood = Mood.Disappointed;
            string line = Lines[(int)mood][rng.Next(Lines[(int)mood].Length)];
            if (mood >= Mood.Disappointed && score.feedback.Count > 0)
            {
                if (pizza.bake > 48f) line = "Is this pizza or a charcoal briquette?";
                else if (pizza.bake < 8f) line = "It's still breathing. Cook it!";
                else if (order.toppings.Count == 0 && pizza.pieces.Count > 6) line = "I ordered cheese, not a vegetable garden.";
                else line = score.feedback[0] + " " + line;
            }
            else if (mood == Mood.Delighted && order.cheese == Amount.Extra) line = "Finally, someone who understands extra cheese.";
            // a badly sliced pizza gets a remark even from someone otherwise happy
            if (score.gripe != null && !score.squished && pizza.bake >= 8f && pizza.bake <= 48f) line = score.gripe;
            return (mood, line);
        }

        /// <summary>Tip in cents before equipment and streaks.</summary>
        public static int Tip(Mood m, int priceCents) => m == Mood.Delighted ? priceCents * 30 / 100 : m == Mood.Satisfied ? priceCents * 18 / 100 : m == Mood.Disappointed ? priceCents * 5 / 100 : 0;
    }
}

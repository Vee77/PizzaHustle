using System;
using System.Collections.Generic;

namespace PizzaHustle
{
    public class Achievement
    {
        public string id, name, text;
        public int rewardCents;
        public Func<SaveData, bool> met;
    }

    public static class Achievements
    {
        static Achievement A(string id, string name, string text, int dollars, Func<SaveData, bool> met) => new() { id = id, name = name, text = text, rewardCents = dollars * 100, met = met };

        public static readonly Achievement[] All =
        {
            A("pizza1", "First Pizza", "Serve an order.", 5, s => s.orders >= 1),
            A("perfect1", "First Perfect Order", "Get one perfect.", 5, s => s.perfects >= 1),
            A("perfect5", "Five Perfect Orders", "Five perfects.", 20, s => s.perfects >= 5),
            A("perfect10", "Ten Perfect Orders", "Ten perfects.", 40, s => s.perfects >= 10),
            A("promo", "First Promotion", "Move up from busboy.", 10, s => s.rank >= 1),
            A("noburn", "Nothing Sent Back", "Serve 20 orders with none refused.", 25, s => s.orders >= 20 && s.refused == 0),
            A("rush", "Dinner Rush Survivor", "Finish a rush shift.", 25, s => s.rushes >= 1),
            A("pepperoni", "Master of Pepperoni", "Serve 25 pepperoni pizzas.", 30, s => s.pepperonis >= 25),
            A("slice", "Perfect Slice", "Cut 10 pizzas evenly.", 20, s => s.goodSlices >= 10),
            A("upgrade", "First Equipment Upgrade", "Buy something for the kitchen.", 10, s => s.upgrades.Count >= 1),
            A("owner", "Restaurant Owner", "Open your own place.", 100, s => s.ownsShop),
            A("streak", "On a Roll", "Five great orders in a row.", 25, s => s.bestStreak >= 5),
            A("hundred", "Line Veteran", "Serve 100 orders.", 100, s => s.orders >= 100),
            A("million", "Pizza Millionaire", "Earn $10,000 over your career.", 250, s => s.earnedTotal >= 1000000),
        };

        public static List<Achievement> Check(SaveData s)
        {
            var got = new List<Achievement>();
            foreach (var a in All)
                if (!s.achievements.Contains(a.id) && a.met(s)) { s.achievements.Add(a.id); s.Earn(a.rewardCents); got.Add(a); }
            foreach (var c in Challenges.All)
                while (c.Done(s) >= c.Target(s))
                {
                    var won = new Achievement { id = c.id, name = "Challenge: " + c.Text(s), text = "Done.", rewardCents = c.Reward(s) };
                    s.challengeFrom[c.slot] += c.Target(s);
                    s.challengeLevel[c.slot]++;
                    s.Earn(won.rewardCents);
                    got.Add(won);
                }
            return got;
        }
    }

    /// <summary>Goals that come round again, a little bigger each time.</summary>
    public class Challenge
    {
        public string id;
        public int slot, step, cents;
        public Func<SaveData, int> stat;
        public Func<int, string> words;

        public int Level(SaveData s) => s.challengeLevel[slot];
        public int Target(SaveData s) => step * (Math.Min(Level(s), 4) + 1);
        public int Reward(SaveData s) => cents * (Math.Min(Level(s), 4) + 1);
        public int Done(SaveData s) => stat(s) - s.challengeFrom[slot];
        public string Text(SaveData s) => words(Target(s));
    }

    public static class Challenges
    {
        public static readonly Challenge[] All =
        {
            new() { id = "serve", slot = 0, step = 10, cents = 1500, stat = s => s.orders, words = n => $"Serve {n} pizzas" },
            new() { id = "perfects", slot = 1, step = 3, cents = 2000, stat = s => s.perfects, words = n => $"Make {n} perfect pizzas" },
            new() { id = "tips", slot = 2, step = 2000, cents = 1000, stat = s => s.tipsTotal, words = n => $"Earn {Career.Money(n)} in tips" },
        };
    }
}

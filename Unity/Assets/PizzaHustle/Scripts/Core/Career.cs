using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace PizzaHustle
{
    /// <summary>Everything that persists. New fields only ever get added, so old saves keep loading.</summary>
    [Serializable]
    public class SaveData
    {
        public const int Version = 2;
        public int version = Version;
        // version 1
        public int cents, xp, orders, shifts, perfects, streak;
        // version 2
        public int clean, rank, bestStreak, burnt, refused, walkouts, tipsTotal, earnedTotal, pepperonis, goodSlices, wipes, folds, rushes, competitions, days;
        public List<string> upgrades = new(), done = new(), achievements = new(), decor = new(), staff = new();
        public List<int> stars = new();                 // beside done
        public List<int> openings = new();              // chapters whose opening has been seen
        public ShiftState live = new();                 // a shift set down half way
        public List<string> fails = new();              // one entry each time a mission is not passed
        public bool ownsShop, muted, devSlot;
        public float discount;                         // from a sale, until the next shift ends
        public string shopName = "";
        public float volume = 0.8f;
        public int lastDayProfit;
        public List<int> challengeLevel = new() { 0, 0, 0 }, challengeFrom = new() { 0, 0, 0 };
        public List<string> offMenu = new();             // recipes the owner took off the menu

        /// <summary>Three tries are enough: after that the job can be passed with one star.</summary>
        public bool CanPass(string mission) => !done.Contains(mission) && fails.FindAll(x => x == mission).Count >= 3;

        public bool Has(string upgrade) => upgrades.Contains(upgrade);
        public int StarsFor(string mission) { int i = done.IndexOf(mission); return i < 0 || i >= stars.Count ? 0 : stars[i]; }

        public void Complete(string mission, int earnedStars)
        {
            int i = done.IndexOf(mission);
            if (i < 0) { done.Add(mission); stars.Add(earnedStars); }
            else if (earnedStars > stars[i]) stars[i] = earnedStars;
        }

        public void Earn(int c) { cents += c; if (c > 0) earnedTotal += c; }
    }

    public class Rank
    {
        public string title, perk;
        public int xp, missions, wageCents, bonusCents;
    }

    /// <summary>The ladder from busboy to franchise owner.</summary>
    public static class Career
    {
        static Rank R(string title, int xp, int missions, int wage, int bonus, string perk) => new() { title = title, xp = xp, missions = missions, wageCents = wage * 100, bonusCents = bonus * 100, perk = perk };

        public static readonly Rank[] Ranks =
        {
            R("Busboy", 0, 0, 7, 0, "Cheese and pepperoni on the menu."),
            R("Kitchen assistant", 500, 3, 9, 10, "Mushroom and sausage. The shop sells you a second oven deck space."),
            R("Junior pizza maker", 2000, 8, 12, 20, "Vegetarian, thin crust and special requests."),
            R("Pizza maker", 4500, 13, 15, 30, "Hawaiian and Margherita."),
            R("Senior pizza maker", 8500, 19, 19, 45, "Supreme, meat lovers and half-and-half."),
            R("Shift leader", 13000, 25, 24, 60, "BBQ chicken. You can hire help for a shift."),
            R("Assistant manager", 17000, 30, 30, 80, "Buffalo chicken and commercial equipment."),
            R("Restaurant manager", 21000, 35, 38, 120, "Nino will sell you the shop."),
            R("Pizzeria owner", 27000, 40, 50, 200, "Your own menu, staff and decor."),
            R("Franchise owner", 36000, 48, 70, 500, "New locations pay into your books every day."),
        };

        /// <summary>Moves up as far as experience and missions allow; returns the promotions earned.</summary>
        /// <summary>The ladle grows with you: bigger at the third rank, bigger again at the fifth.</summary>
        public static float LadleSize(int rank) => rank >= 4 ? 1.5f : rank >= 2 ? 1.25f : 1f;

        public static List<Rank> Promote(SaveData s)
        {
            var got = new List<Rank>();
            while (s.rank + 1 < Ranks.Length)
            {
                var next = Ranks[s.rank + 1];
                if (s.xp < next.xp || s.done.Count < next.missions) break;
                if (s.rank + 1 >= 8 && !s.ownsShop) break;
                s.rank++;
                s.Earn(next.bonusCents);
                got.Add(next);
            }
            return got;
        }

        public static string Money(int cents) => cents < 0 ? "-" + Money(-cents) : $"${cents / 100:N0}.{cents % 100:00}";
    }

    /// <summary>Versioned save file, written through a temporary so a crash cannot leave half of it.</summary>
    public static class SaveStore
    {
        public static void Save(SaveData data, string path)
        {
            File.WriteAllText(path + ".tmp", JsonUtility.ToJson(data));
            if (File.Exists(path)) File.Copy(path, path + ".bak", true);
            if (File.Exists(path)) File.Delete(path);
            File.Move(path + ".tmp", path);
        }

        public static SaveData Load(string path)
        {
            // a finished temporary with no main file means the game died between the two steps above
            if (!File.Exists(path) && File.Exists(path + ".tmp")) path += ".tmp";
            if (!File.Exists(path)) return new SaveData();
            try
            {
                var data = JsonUtility.FromJson<SaveData>(File.ReadAllText(path));
                if (data == null || data.version > SaveData.Version) { File.Copy(path, path + ".newer", true); return new SaveData(); }
                data.version = SaveData.Version;
                return data;
            }
            catch (ArgumentException)
            {
                File.Copy(path, path + ".bad", true);     // keep the damaged file rather than lose it
                return File.Exists(path + ".bak") ? Load(path + ".bak") : new SaveData();
            }
        }
    }
}

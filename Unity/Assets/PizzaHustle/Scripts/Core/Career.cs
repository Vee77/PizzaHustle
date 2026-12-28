using System;
using System.IO;
using UnityEngine;

namespace PizzaHustle
{
    [Serializable]
    public class SaveData
    {
        public const int Version = 1;
        public int version = Version;
        public int cents, xp, orders, shifts, perfects, streak;
    }

    /// <summary>One shift's totals, for the closing receipt.</summary>
    public class Shift
    {
        public const int Orders = 3;
        public const int WageCents = 700;
        public int done, scoreSum, tipCents, xp;
        public int Average => done == 0 ? 0 : scoreSum / done;

        static readonly int[] Tips = { 0, 100, 250, 400, 600 };

        /// <summary>Pays one judged order into the save.</summary>
        public int Serve(SaveData save, Score score)
        {
            save.streak = score.rating == Rating.Perfect ? save.streak + 1 : 0;
            int tip = Tips[(int)score.rating] + Math.Clamp(save.streak - 1, 0, 5) * 100;
            int earned = score.total + (score.rating == Rating.Perfect ? 25 : 0);
            done++; scoreSum += score.total; tipCents += tip; xp += earned;
            save.cents += tip; save.xp += earned; save.orders++;
            if (score.rating == Rating.Perfect) save.perfects++;
            return tip;
        }

        /// <summary>Pays the hour's wage once the orders are done.</summary>
        public int ClockOut(SaveData save)
        {
            save.cents += WageCents;
            save.shifts++;
            return WageCents;
        }
    }

    /// <summary>Versioned save file, written through a temporary so a crash cannot leave half of it.</summary>
    public static class SaveStore
    {
        public static void Save(SaveData data, string path)
        {
            File.WriteAllText(path + ".tmp", JsonUtility.ToJson(data));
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
                return data != null && data.version <= SaveData.Version ? data : new SaveData();
            }
            catch (ArgumentException)
            {
                File.Copy(path, path + ".bad", true);     // keep the damaged file rather than lose it
                return new SaveData();
            }
        }
    }
}

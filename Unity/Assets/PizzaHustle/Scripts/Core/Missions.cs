using System.Collections.Generic;

namespace PizzaHustle
{
    public enum Task { Shift, Talk, Wipe, Fold, Stock, Buy, OwnShop }
    public enum Goal { Serve, Average, Perfects, Streak, Tips, Time, NoRefusals }

    public class Mission
    {
        public string id, title, brief, ev;       // ev: the shift event, if any
        public int chapter, rewardCents, rewardXp;
        public Task task;
        public string[] orders = System.Array.Empty<string>();
        public Goal goal;
        public int target;
        public float patience;                    // seconds a waiting customer stays; 0 = no clock

        /// <summary>The score a "perfect" or "in a row" goal asks of each pizza: gentle early, hard at the end.</summary>
        public int Bar => chapter <= 3 ? 80 : chapter <= 7 ? 85 : 90;

        public string GoalText() => task != Task.Shift ? "" : goal switch
        {
            Goal.Average => $"Average score of {target} or better",
            Goal.Perfects => $"Score {Bar} or better on {target} order{(target > 1 ? "s" : "")}",
            Goal.Streak => $"Get {target} orders of {Bar}+ in a row",
            Goal.Tips => $"Earn {Career.Money(target)} in tips",
            Goal.Time => $"Finish in under {target / 60}:{target % 60:00}",
            Goal.NoRefusals => "No refused orders or walkouts",
            _ => $"Serve {target} order{(target > 1 ? "s" : "")}"
        };
    }

    /// <summary>The campaign, as plain data: ten chapters, each line one shift or job.</summary>
    public static class Missions
    {
        public static readonly string[] Chapters = { "First Day", "Learning the Kitchen", "Getting Faster", "Dinner Rush", "Specialty Pizza Maker", "Shift Leader", "Management", "Your Own Shop", "Growing the Business", "Bursting at the Seams" };

        public static readonly List<Mission> All = Build();

        static List<Mission> Build()
        {
            var all = new List<Mission>();
            int chapter = 0, n = 0;
            void Ch(int c) { chapter = c; n = 0; }
            void Job(string title, Task task, string brief, int target = 0) =>
                all.Add(new Mission { id = $"{chapter}-{++n}", chapter = chapter, title = title, task = task, brief = brief, target = target, rewardCents = 1000 + chapter * 300, rewardXp = 40 + chapter * 20 });
            void S(string title, string brief, Goal goal, int target, string orders, float patience = 0f, string ev = null)
            {
                var list = orders.Split(' ');
                all.Add(new Mission
                {
                    id = $"{chapter}-{++n}", chapter = chapter, title = title, brief = brief, task = Task.Shift, goal = goal,
                    target = goal == Goal.Serve && target == 0 ? list.Length : target, orders = list, patience = patience, ev = ev,
                    rewardCents = 1000 + chapter * 700, rewardXp = 80 + chapter * 40
                });
            }

            Ch(1);
            Job("Meet the manager", Task.Talk, "Nino runs the place. Hear him out before you touch anything.");
            Job("Clean a table", Task.Wipe, "Table four is a disaster. Wipe it spotless.");
            Job("Fold pizza boxes", Task.Fold, "Boxes don't fold themselves. Make three.", 3);
            Job("Learn the ingredient station", Task.Stock, "Nino calls it out, you tap it.", 4);
            S("Your first cheese pizza", "One medium cheese. Take your time.", Goal.Serve, 0, "cheese@medium");
            S("First shift", "Two orders, start to finish.", Goal.Serve, 0, "cheese@medium pepperoni@medium");

            Ch(2);
            S("Pepperoni practice", "Three pepperonis. Spread them out.", Goal.Average, 70, "pepperoni@medium pepperoni@large pepperoni@small");
            S("Mushroom orders", "Mushrooms are on the menu now.", Goal.Serve, 0, "mushroom@medium cheese@large mushroom@large");
            S("Size matters", "Small, medium, large. Get each one right.", Goal.Average, 78, "cheese@small pepperoni@large sausage@medium");
            S("Special instructions", "Read the whole ticket.", Goal.Average, 75, "cheese@medium,xc pepperoni@medium,lc sausage@large,6");
            S("Oven timing", "Four bakes. Some want it well done.", Goal.Average, 80, "cheese@medium pepperoni@medium,well mushroom@small sausage@medium");
            S("First performance bonus", "Nino pays extra for one great pie.", Goal.Perfects, 1, "cheese@medium pepperoni@medium cheese@small");

            Ch(3);
            S("Two at once", "Start the next one while the first bakes.", Goal.Serve, 0, "cheese@medium pepperoni@medium mushroom@medium sausage@medium", 260);
            S("Watch the timers", "Keep the line moving while they bake.", Goal.NoRefusals, 0, "pepperoni@large cheese@small sausage@medium,well mushroom@medium", 250);
            S("Extra cheese night", "Everybody wants more.", Goal.Average, 78, "cheese@large,xc pepperoni@medium,xc sausage@medium,xc", 240);
            S("Thin or hand tossed", "The rolling pin makes thin crust.", Goal.Average, 78, "cheese@medium,thin pepperoni@large veggie@medium,thin mushroom@small,thin", 250);
            S("Against the clock", "Three orders, eight minutes.", Goal.Time, 480, "cheese@small pepperoni@small mushroom@small", 230);
            S("Perfect streak", "Three good ones in a row.", Goal.Streak, 3, "cheese@medium pepperoni@medium sausage@medium cheese@large pepperoni@small", 260);

            Ch(4);
            S("Friday night", "The first real rush.", Goal.Serve, 4, "pepperoni@large cheese@medium sausage@large pepperoni@medium mushroom@medium", 230, "rush");
            S("Family order", "Big table, big pies.", Goal.Average, 78, "cheese@large,8,dine pepperoni@large,dine veggie@large,dine", 280);
            S("Ticket pileup", "Five tickets on the rail.", Goal.NoRefusals, 0, "* * * * *", 270);
            S("Well done day", "Well-done orders everywhere.", Goal.Average, 80, "cheese@medium,well pepperoni@medium sausage@medium,well cheese@small", 240);
            S("Out of peppers", "The delivery is short. Work with it.", Goal.Average, 75, "pepperoni@medium sausage@large mushroom@medium cheese@medium", 240, "shortage");
            S("Promotion shift", "Nino is watching every pie.", Goal.Average, 85, "pepperoni@large veggie@medium cheese@medium,xc,sq sausage@medium", 260, "critic");

            Ch(5);
            S("Island night", "Hawaiian, love it or not.", Goal.Average, 80, "hawaiian@medium hawaiian@large margherita@medium", 260);
            S("Half and half", "Left is left. Right is right.", Goal.Average, 75, "half:pepperoni+mushroom@large half:cheese+sausage@medium", 280);
            S("The supreme test", "Five toppings, evenly.", Goal.Average, 80, "supreme@large supreme@medium", 280);
            S("Meat lovers", "Four meats, no skimping.", Goal.Average, 80, "meat@large meat@medium,xt pepperoni@medium,xt", 270);
            S("Picky customers", "Light this, extra that.", Goal.NoRefusals, 0, "margherita@medium,xs veggie@large,lt cheese@medium,nc pepperoni@medium,ls,well", 260);
            S("Advanced bake", "Thin, well done and loaded.", Goal.Perfects, 2, "supreme@medium,thin,well meat@large,well cheese@small,thin pepperoni@medium,well", 270);

            Ch(6);
            S("Running the rail", "Six orders. You're in charge.", Goal.Serve, 5, "* * * * * *", 260);
            S("Smoke break", "The oven thermostat is acting up.", Goal.NoRefusals, 0, "* * * *", 260, "oven");
            S("Comped pie", "Yesterday's complaint is back.", Goal.Average, 85, "bbq@medium pepperoni@large supreme@medium", 250, "complaint");
            S("Short handed", "Somebody called in sick.", Goal.NoRefusals, 0, "* * * * *", 230, "absent");
            S("Reputation night", "No walkouts, no sloppy pies.", Goal.Average, 85, "bbq@large half:meat+veggie@large pepperoni@medium,cup cheese@medium,dine", 260);
            S("Game day", "The whole town is watching the game.", Goal.Tips, 2000, "pepperoni@large meat@large bbq@large supreme@large pepperoni@large,xc", 260, "sports");

            Ch(7);
            Job("Upgrade the kitchen", Task.Buy, "Own five pieces of equipment.", 5);
            S("Stock take", "Run the line while the cooler's low.", Goal.Average, 82, "* * * * *", 240, "shortage");
            S("Office order", "Twelve floors of hungry people.", Goal.Serve, 5, "cheese@large pepperoni@large veggie@large meat@large supreme@large pepperoni@large", 320, "office");
            S("Efficiency", "Five orders before the clock runs out.", Goal.Time, 840, "cheese@medium pepperoni@medium bbq@medium sausage@medium mushroom@medium", 260);
            S("Birthday bash", "Fifteen kids, four pies.", Goal.NoRefusals, 0, "cheese@large,sq pepperoni@large,sq hawaiian@large cheese@large,xc,dine", 300, "birthday");
            S("Manager's exam", "Show Nino you can run his.", Goal.Average, 88, "* * * * *", 260, "critic");

            Ch(8);
            Job("Buy Nino's shop", Task.OwnShop, "Nino will sell. Save up, then buy it in the Restaurant screen.");
            S("Grand reopening", "Same old shop. Your keys now.", Goal.Serve, 4, "* * * * *", 250, "rush");
            Job("Stock your kitchen", Task.Buy, "Own eight pieces of equipment.", 8);
            S("Your menu", "Serve what made you.", Goal.Average, 85, "pepperoni@large supreme@medium margherita@medium buffalo@medium", 250);
            S("First payroll", "A good day covers everyone's wages.", Goal.Tips, 2500, "* * * * * *", 250);

            Ch(9);
            S("Packed house", "Every booth is taken.", Goal.Serve, 6, "* * * * * * *", 240, "rush");
            S("Premium night", "The expensive pies.", Goal.Average, 88, "works@large meat@large supreme@large bbq@large", 260);
            S("Critic returns", "One review can double the business.", Goal.Average, 90, "margherita@medium,thin works@medium half:supreme+meat@large", 280, "critic");
            S("Catering", "A wedding wants eight boxes.", Goal.Serve, 7, "* * * * * * * *", 320, "office");
            S("Spotless service", "Grow without slipping.", Goal.NoRefusals, 0, "* * * * * *", 220);

            Ch(10);
            S("Out of chairs", "More people than the old place can seat.", Goal.Average, 85, "* * * * * *", 240, "rush");
            S("Staff shortage", "Even the best crews have sick days.", Goal.Serve, 5, "* * * * * *", 230, "absent");
            S("Stadium catering", "The biggest order of your life.", Goal.Serve, 8, "* * * * * * * * *", 340, "sports");
            S("County pizza fair", "Judges taste everything.", Goal.Perfects, 3, "margherita@medium,thin supreme@large pepperoni@large half:hawaiian+bbq@large", 320, "competition");
            S("One last rush", "The old shop's biggest night. Earn it.", Goal.Average, 90, "works@large half:meat+veggie@large buffalo@large,well margherita@medium,thin supreme@large,xc", 300, "competition");
            // the first pizza comes before the box folding; ids stay as they were, so saves still match
            var first = all.Find(x => x.id == "1-5");
            all.Remove(first);
            all.Insert(2, first);
            return all;
        }

        /// <summary>Open when everything before it is done.</summary>
        public static bool Open(SaveData s, int index) => index == 0 || s.done.Contains(All[index - 1].id) || s.done.Contains(All[index].id);

        public static Mission Next(SaveData s) => All.Find(m => !s.done.Contains(m.id));

        /// <summary>Jobs that are satisfied by what the player already has.</summary>
        public static bool Satisfied(SaveData s, Mission m) => (m.task == Task.Buy && s.upgrades.Count >= m.target) || (m.task == Task.OwnShop && s.ownsShop);
    }
}

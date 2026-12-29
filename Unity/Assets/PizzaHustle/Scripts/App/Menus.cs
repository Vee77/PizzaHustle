using System;
using System.Collections.Generic;
using UnityEngine;

namespace PizzaHustle
{
    /// <summary>Everything read and chosen between shifts.</summary>
    public partial class App
    {
        int _chapter = 1, _talk;
        string _shopGroup = "Ovens", _placeTab = "Books", _nameDraft = "";
        bool _sure;

        public Screens Menus => _screens;

        partial void DevRow(Page p);

        Page Sheet(string title, string note = "") => new()
        {
            title = title, note = note,
            purse = $"{Career.Money(_save.cents)}\n{Career.Ranks[_save.rank].title}"
        };

        void Show(Page p) => _screens.Show(p);

        /// <summary>Redraws the page without losing the place in the list.</summary>
        void Again(Action page)
        {
            float at = _screens.Scroll;
            page();
            _screens.Page.scroll = at;
            _screens.Show(_screens.Page);
        }

        public void MainMenu()
        {
            var p = new Page
            {
                title = _save.ownsShop ? _save.shopName.ToUpperInvariant() : "PIZZA HUSTLE",
                purse = $"{Career.Ranks[_save.rank].title}  •  {Career.Money(_save.cents)}",
                note = _save.ownsShop ? _save.shopName : _save.shifts == 0 && _save.done.Count == 0 ? "Your first day. The dough is waiting." : $"Shift {_save.shifts + 1}. {_save.orders} pizza{(_save.orders == 1 ? "" : "s")} served so far.",
            };
            var next = Missions.Next(_save);
            void Tile(string title, int icon, Action act, string sub = "", bool enabled = true) => p.tiles.Add(new Tile { title = title, icon = icon, act = act, sub = sub, enabled = enabled });
            Tile("Campaign", Art.Talk, next != null ? () => Begin(next) : EndingDue ? StartEnding : () => ShowMissions(1), next != null ? next.title : "Every mission done", true);
            bool open = _save.done.Count >= 6 || _save.shifts >= 2;
            // a shift set down half way takes this place until it is finished or left
            if (_save.live != null && _save.live.On) Tile("Continue your shift", Art.Clock, ResumeShift, "Pick up where you left off");
            else Tile("Open shift", Art.Clock, () => StartShift(null), open ? "Tickets, tips and wages" : "Opens after six missions", open);
            Tile("Missions", Art.Lease, () => ShowMissions(next?.chapter ?? 1));
            Tile("Career", Art.Card, ShowCareer);
            Tile("Shop", Art.Cart, () => ShowShop(_shopGroup));
            Tile("Restaurant", Art.Storefront, ShowRestaurant);
            Tile("Recipes", Art.Recipes, ShowRecipes);
            Tile("Achievements", Art.Trophy, ShowAwards);
            Tile("Settings", Art.Settings, ShowSettings);
            DevRow(p);
            Show(p);
        }

        string CareerLine()
        {
            if (_save.rank + 1 >= Career.Ranks.Length) return "Top of the ladder.";
            var n = Career.Ranks[_save.rank + 1];
            return $"Next: {n.title}. XP {_save.xp}/{n.xp}, missions {_save.done.Count}/{n.missions}" + (_save.rank + 1 >= 8 && !_save.ownsShop ? ", and Nino's shop" : "");
        }

        public void ShowCareer()
        {
            var p = Sheet("YOUR CAREER", CareerLine());
            var r = Career.Ranks[_save.rank];
            p.Add($"{r.title}", $"Wage {Career.Money(r.wageCents)} a shift. {r.perk}" + (Career.LadleSize(Array.IndexOf(Career.Ranks, r)) > Career.LadleSize(Array.IndexOf(Career.Ranks, r) - 1) ? " You get a bigger sauce ladle." : ""), null, null, true, true).picture = null;
            p.rows[0].icon = Art.Badge(_save.rank); p.rows[0].tint = Color.white;
            p.Add("Record", $"{_save.orders} served · {_save.perfects} perfect · {_save.refused} refused\n{_save.shifts} shifts · best streak {_save.bestStreak} · tips {Career.Money(_save.tipsTotal)} · earned {Career.Money(_save.earnedTotal)}");
            for (int i = 0; i < Career.Ranks.Length; i++)
            {
                var k = Career.Ranks[i];
                string need = i == 0 ? "Where everyone starts." : $"{k.xp} XP and {k.missions} missions. Bonus {Career.Money(k.bonusCents)}, wage {Career.Money(k.wageCents)}.";
                var row = p.Add($"{(i <= _save.rank ? "✓ " : "")}{k.title}", $"{need} {k.perk}", null, null, i <= _save.rank + 1);
                row.icon = Art.Badge(i); row.tint = Color.white;
            }
            p.foot.Add(("Back", MainMenu));
            Show(p);
        }

        public void ShowMissions(int chapter)
        {
            _chapter = chapter;
            var p = Sheet($"CHAPTER {chapter}: {Missions.Chapters[chapter - 1].ToUpperInvariant()}", $"{_save.done.Count} of {Missions.All.Count} missions done");
            for (int c = 1; c <= Missions.Chapters.Length; c++) { int k = c; p.tabs.Add(($"Ch {c}", c == chapter, () => ShowMissions(k))); }
            var next = Missions.Next(_save);
            for (int i = 0; i < Missions.All.Count; i++)
            {
                var m = Missions.All[i];
                if (m.chapter != chapter) continue;
                bool open = Missions.Open(_save, i);
                int stars = _save.StarsFor(m.id);
                string goal = m.GoalText();
                var row = p.Add(m.title, $"{m.brief}{(goal.Length > 0 ? " " + goal + "." : "")}  Pays {Career.Money(m.rewardCents)}.",
                    !open ? "Locked" : stars > 0 ? "Replay" : "Start", () => Begin(m), open, m == next);
                row.stars = stars;
                row.icon = Art.Icon(m.task switch { Task.Talk => Art.Talk, Task.Wipe => Art.Wipe, Task.Fold => Art.Fold, Task.Stock => Art.Station, Task.Buy => Art.Buy, Task.OwnShop => Art.Lease, _ => Art.Shift });
            }
            p.foot.Add(("Back", MainMenu));
            Show(p);
        }

        /// <summary>Sends the player where a mission happens.</summary>
        public void Begin(Mission m)
        {
            if (Unopened(m)) { _talk = 0; Opening(m); return; }
            switch (m.task)
            {
                case Task.Shift: StartShift(m); break;
                case Task.Talk: _talk = 0; Opening(m); break;
                case Task.Buy:
                case Task.OwnShop:
                    if (Missions.Satisfied(_save, m)) CompleteJob(m);
                    else if (m.task == Task.Buy) { _hud.Hint(""); ShowShop(_shopGroup, m.brief + $" ({_save.upgrades.Count}/{m.target})"); }
                    else ShowRestaurant();
                    break;
                default: StartChore(m); break;
            }
        }

        /// <summary>The notice before a shift. The clocks start when the player does.</summary>
        void Briefing(Action go)
        {
            var m = _shift.mission;
            var p = Sheet(m != null ? m.title.ToUpperInvariant() : "OPEN SHIFT", m != null ? m.brief : "Take the tickets as they come.");
            if (m != null) p.Add("Goal", m.GoalText(), null, null, true, true);
            if (_shift.ev != null) p.Add(_shift.ev.name, _shift.ev.text);
            p.Add($"{_shift.tickets.Count} ticket{(_shift.tickets.Count > 1 ? "s" : "")} tonight",
                _shift.tickets[0].patience <= 0f || _shift.beginner ? "No one is in a hurry. Take your time." : "Customers who wait too long walk out. Keep the oven working.");
            if (_shift.tickets.Count > 1 && _perks.ovenSlots == 1) p.Add("One oven space", "The second space is in the equipment shop.");
            p.foot.Add(("Not yet", Door));
            p.foot.Add(("Start", () => { _screens.Close(); go(); }));
            Show(p);
        }

        public void CompleteJob(Mission m)
        {
            if (_place) { FrontView(); Bare(); }
            bool first = !_save.done.Contains(m.id);
            _save.Complete(m.id, 3);
            int pay = first ? m.rewardCents : 0, xp = first ? m.rewardXp : 0;
            _save.Earn(pay); _save.xp += xp;
            var promos = Career.Promote(_save);
            var awards = Achievements.Check(_save);
            Keep();
            _sound.Play(promos.Count > 0 ? Sfx.Fanfare : Sfx.Register);
            var p = Sheet("JOB DONE", m.title);
            p.Add($"Pay {Career.Money(pay)}   +{xp} XP", first ? "" : "Already paid for this one.", null, null, true, true);
            News(p, promos, awards);
            After(p);
            Show(p);
        }

        void News(Page p, List<Rank> promos, List<Achievement> awards)
        {
            foreach (var r in promos) p.Add($"PROMOTED: {r.title}", $"Bonus {Career.Money(r.bonusCents)}. Wage now {Career.Money(r.wageCents)} a shift. {r.perk}", null, null, true, true);
            foreach (var a in awards) p.Add($"★ {a.name}", $"{a.text} +{Career.Money(a.rewardCents)}", null, null, true, true);
        }

        void After(Page p)
        {
            var next = Missions.Next(_save);
            if (EndingDue) { p.foot.Add(("Nino wants a word", StartEnding)); return; }
            p.foot.Add(("Main menu", Door));
            if (next != null) p.foot.Add(("Next mission", () => Begin(next)));
        }

        /// <summary>Ends the shift and hands over the receipt.</summary>
        public void ClockOut()
        {
            if (_shift == null) { Door(); return; }
            var shift = _shift;
            var r = shift.ClockOut(_save);
            Keep();
            _shift = null;
            _save.live = new ShiftState();
            Keep();
            ClearKitchen();
            Stage = Stage.Door;
            FrontView();
            Bare();
            _sound.Play(r.promotions.Count > 0 ? Sfx.Fanfare : r.passed ? Sfx.Register : Sfx.Bad);
            var m = shift.mission;
            var p = Sheet(m == null ? "CLOSING TIME" : r.passed ? "MISSION COMPLETE" : "NOT THIS TIME",
                m == null ? "" : r.passed ? $"Chapter {m.chapter}: {m.title}  {new string('★', r.stars)}" : $"{m.title}: {m.GoalText()}. You keep your pay and tips.");
            p.Add("Next", NextGoal(m, shift, r.passed), null, null, true, true);
            p.Add("The shift", $"Served {shift.served} · {(m != null && m.goal == Goal.Perfects ? m.Bar + "+ orders" : "perfect")} {shift.perfects} · refused {shift.refused} · walked out {shift.walked}\nAverage score {shift.Average}{(BackToBacks > 0 ? $" · back to back {BackToBacks}" : "")} · time {(int)shift.seconds / 60}:{(int)shift.seconds % 60:00}");
            p.Add($"Take home {Career.Money(r.total)}", $"Wage {Career.Money(r.wage)} · tips {Career.Money(shift.tipCents)} · mission {Career.Money(r.reward)} · bonus {Career.Money(r.bonus)}\n+{r.xp} XP", null, null, true, true);
            if (r.books is Restaurant.Books b)
                p.Add($"{_save.shopName}: profit {Career.Money(b.Profit)}", $"Sales {Career.Money(b.sales)} · food {Career.Money(b.ingredients)} · wages {Career.Money(b.wages)}\nRent {Career.Money(b.rent)} · utilities {Career.Money(b.utilities)} · repairs {Career.Money(b.repairs)}");
            News(p, r.promotions, r.achievements);
            if (shift.ev != null && shift.ev.discount > 0f) p.Add("Equipment sale", "20% off in the shop until your next shift ends.");
            if (m != null && !r.passed && _save.CanPass(m.id))
                p.Add("Nino: \"Good enough. Move on.\"", "Take 1 star and the experience. No mission pay.", "Pass it", () => PassAnyway(m), true, true);
            if (m != null && !r.passed) { p.foot.Add(("Main menu", Door)); p.foot.Add(("Try again", () => StartShift(m))); }
            else After(p);
            Show(p);
        }

        // one reason to play on: how close a miss was, or what is nearly in reach
        string NextGoal(Mission m, Shift shift, bool passed)
        {
            if (m != null && !passed)
                return m.goal switch
                {
                    Goal.Average => $"You averaged {shift.Average}. {m.target} passes it.",
                    Goal.Perfects => $"{shift.perfects} of {m.target} orders at {m.Bar}+. Once more?",
                    Goal.Streak => $"Best run {shift.bestRun} of {m.target} at {m.Bar}+. Once more?",
                    Goal.Tips => $"{Career.Money(shift.tipCents)} in tips. {Career.Money(Math.Max(0, m.target - shift.tipCents))} more passes it.",
                    _ => "Close. Try it again."
                };
            Upgrade next = null;
            foreach (var u in Shop.All)
            {
                string why = Shop.Blocked(_save, u, _save.discount);
                if ((why == null || why == "Not enough money") && (next == null || u.cents < next.cents)) next = u;
            }
            if (next != null)
            {
                int gap = Shop.Price(next, _save.discount) - _save.cents;
                return gap <= 0 ? $"You can afford the {next.name}. It is in the equipment shop." : $"{Career.Money(gap)} more buys the {next.name}.";
            }
            if (_save.rank + 1 < Career.Ranks.Length)
            {
                var rank = Career.Ranks[_save.rank + 1];
                int jobs = Math.Max(0, rank.missions - _save.done.Count), xp = Math.Max(0, rank.xp - _save.xp);
                return jobs > 0 ? $"{jobs} more job{(jobs > 1 ? "s" : "")} to {rank.title}." : $"{xp} more XP to {rank.title}.";
            }
            var job = Missions.Next(_save);
            return job != null ? $"Next job: {job.title}." : "Go back for any star you missed.";
        }

        public void ResumeShift()
        {
            if (_save.live == null || !_save.live.On) return;
            var state = _save.live;
            ClearKitchen();
            _perks = Shop.PerksOf(_save);
            _shift = Shift.Restore(_save, state, _rng, _perks);
            _greens = 0; BackToBacks = 0;
            Stage = Stage.Door;
            FrontView();
            Bare();
            Briefing(NewOrder);
        }

        void PassAnyway(Mission m)
        {
            if (!_save.CanPass(m.id)) return;
            _save.Complete(m.id, 1);
            _save.xp += m.rewardXp;
            var promos = Career.Promote(_save);
            var awards = Achievements.Check(_save);
            Keep();
            _sound.Play(promos.Count > 0 ? Sfx.Fanfare : Sfx.Register);
            var p = Sheet("MOVING ON", m.title);
            p.Add($"+{m.rewardXp} XP", "You can come back for more stars whenever you like.", null, null, true, true);
            News(p, promos, awards);
            After(p);
            Show(p);
        }

        void PauseMenu()
        {
            var p = Sheet("PAUSED", "Clocks and ovens are stopped.");
            p.overKitchen = true;
            p.Add("Sound", _save.muted ? "Muted" : "On", _save.muted ? "Unmute" : "Mute", () => { _save.muted = !_save.muted; ApplyVolume(); Keep(); PauseMenu(); });
            p.foot.Add(("Leave the shift", () => { _shift = null; _save.live = new ShiftState(); Keep(); Door(); }));
            p.foot.Add(("Back to work", _screens.Close));
            Show(p);
        }

        public void ShowShop(string group) => ShowShop(group, null);

        public void ShowShop(string group, string note)
        {
            _shopGroup = group;
            var p = Sheet("EQUIPMENT SHOP", note ?? (_save.discount > 0f ? "SALE: 20% off everything today." : "Equipment stays yours and changes the kitchen."));
            foreach (var g in new[] { "Ovens", "Preparation", "Tools", "Storage" }) { var k = g; p.tabs.Add((g, g == group, () => ShowShop(k, note))); }
            foreach (var u in Shop.All)
            {
                if (u.group != group) continue;
                var item = u;
                string why = Shop.Blocked(_save, u, _save.discount);
                bool owned = why == "Owned", locked = why != null && !owned && why != "Not enough money";
                string lacking = why == null || owned ? "" : $"  {why}.";
                var row = p.Add(u.name, u.benefit + lacking, owned ? "Owned" : locked ? "Locked" : "Buy", () => Buy(item.id), why == null, false);
                row.picture = Art.Get("shop_" + u.id);
                row.price = Career.Money(Shop.Price(u, _save.discount));
            }
            p.foot.Add(("Back", () => { var m = Missions.Next(_save); if (m != null && m.task == Task.Buy && Missions.Satisfied(_save, m)) CompleteJob(m); else MainMenu(); }));
            Show(p);
        }

        public bool Buy(string id)
        {
            if (!Shop.Buy(_save, Shop.Find(id), _save.discount)) return false;
            var awards = Achievements.Check(_save);
            ApplyPerks();
            FrontView();
            Keep();
            _sound.Play(Sfx.Register);
            var group = _shopGroup;
            if (_screens.Open) Again(() => ShowShop(group, awards.Count > 0 ? $"★ {awards[0].name}  +{Career.Money(awards[0].rewardCents)}" : "Installed."));
            return true;
        }

        public void ShowRestaurant()
        {
            if (!_save.ownsShop) { ShowLease(); return; }
            var p = Sheet(_save.shopName.ToUpperInvariant(), $"{Restaurant.Seats(_save)} seats · charm {Restaurant.Charm(_save)} · last day's profit {Career.Money(_save.lastDayProfit)}");
            foreach (var tab in new[] { "Books", "Decor", "Staff", "Menu" }) { var k = tab; p.tabs.Add((tab, tab == _placeTab, () => { _placeTab = k; ShowRestaurant(); })); }
            if (_placeTab == "Books")
            {
                var b = Restaurant.Day(_save, 0, 0.8f);
                p.Add("A typical day, before your own sales", $"Sales {Career.Money(b.sales)} · food {Career.Money(b.ingredients)} · wages {Career.Money(b.wages)} · rent {Career.Money(b.rent)} · utilities {Career.Money(b.utilities)}\nAbout {Career.Money(b.Profit)} a day. It is booked each time you clock out.", null, null, true, true);
                p.Add("How to grow it", "Seats and charm bring customers. Staff add sales but draw wages. Your own cooking sets the reputation.");
                p.Add("Step outside", "See the front of your shop from across the street.", "Storefront", () => Visit(false));
                p.Add("Look around", "The dining room, with everything you have bought for it.", "Dining room", () => Visit(true));
                p.Add("Name", _save.shopName, "Rename", () => { _placeTab = "Name"; ShowRestaurant(); });
            }
            else if (_placeTab == "Name")
            {
                p.field = _save.shopName;
                p.typed = v => { if (v.Trim().Length > 0) _save.shopName = v.Trim(); };
                p.Add("Type a new name above, then save it.", "", "Save", () => { _placeTab = "Books"; Keep(); Dress(); ShowRestaurant(); });
            }
            else if (_placeTab == "Decor")
                foreach (var d in Restaurant.Catalog)
                {
                    var item = d;
                    bool owned = _save.decor.Contains(d.id);
                    p.Add(d.name, $"{d.group}. Charm +{d.charm}" + (d.seats > 0 ? $", seats +{d.seats}" : ""), owned ? "Installed" : "Buy " + Career.Money(d.cents),
                        () => { if (!Restaurant.BuyDecor(_save, item)) return; Keep(); Dress(); _sound.Play(Sfx.Register); Again(ShowRestaurant); }, !owned && _save.cents >= d.cents, owned);
                }
            else if (_placeTab == "Staff") StaffRows(p);
            else
            {
                p.Add("Your menu decides what open shifts order.", "Missions keep their own tickets.");
                foreach (var recipe in Recipes.Unlocked(_save.rank))
                {
                    var id = recipe.id;
                    bool off = _save.offMenu.Contains(id);
                    p.Add(recipe.name, off ? "Off the menu" : "On the menu", off ? "Put back" : "Take off",
                        () => { if (off) _save.offMenu.Remove(id); else _save.offMenu.Add(id); Keep(); Again(ShowRestaurant); }, true, !off);
                }
            }
            p.foot.Add(("Back", MainMenu));
            Show(p);
        }

        void StaffRows(Page p)
        {
            foreach (var person in Restaurant.People)
            {
                var who = person;
                int skill = Restaurant.Skill(_save, person.id);
                int cost = skill == 0 ? person.hireCents : Restaurant.TrainCents(person, skill);
                bool can = skill < 3 && _save.rank >= person.rank && _save.cents >= cost;
                string state = skill == 0 ? (_save.rank < person.rank ? $"Needs rank: {Career.Ranks[person.rank].title}." : "Not hired.") : $"Skill {skill} of 3.";
                p.Add(person.role, $"{person.benefit} Wage {Career.Money(person.wageCents)} a day per skill level. {state}",
                    skill >= 3 ? "Fully trained" : (skill == 0 ? "Hire " : "Train ") + Career.Money(cost),
                    () => { if (!Restaurant.Hire(_save, who)) return; Keep(); _sound.Play(Sfx.Register); Again(ShowRestaurant); }, can, skill > 0);
            }
        }

        void ShowLease()
        {
            if (_nameDraft.Length == 0) _nameDraft = Restaurant.Names[0];
            bool rank = _save.rank >= Restaurant.NeedsRank, money = _save.cents >= Restaurant.PriceCents;
            var p = Sheet("NINO'S SHOP", "Nino will sell: the sign, the oven and the keys.");
            p.Add("Nino's Pizza", "Where you learned the trade.", "Look around", () => Visit(false));
            p.field = _nameDraft;
            p.typed = v => _nameDraft = v;
            p.Add(Career.Money(Restaurant.PriceCents) + " to buy it", !rank ? $"The bank wants a {Career.Ranks[Restaurant.NeedsRank].title} at least." : !money ? $"You have {Career.Money(_save.cents)}." : "Keep his name or pick your own.",
                "Buy the shop", () => BuyShop(_nameDraft), rank && money, rank && money);
            foreach (var n in Restaurant.Names) { var name = n; p.Add(n, "", "Use this name", () => { _nameDraft = name; Again(ShowRestaurant); }, true, n == _nameDraft); }
            // hired hands can be taken on for shifts before owning
            if (_save.rank >= 5) StaffRows(p);
            p.foot.Add(("Back", MainMenu));
            Show(p);
        }

        public bool BuyShop(string name)
        {
            name = name.Trim().Length == 0 ? Restaurant.Names[0] : name.Trim();
            if (!Restaurant.BuyShop(_save, name)) return false;
            var next = Missions.Next(_save);
            var awards = Achievements.Check(_save);
            var promos = Career.Promote(_save);
            Keep();
            Dress();
            _sound.Play(Sfx.Fanfare);
            if (next != null && next.task == Task.OwnShop) { CompleteJob(next); return true; }
            var p = Sheet(name.ToUpperInvariant(), "The keys are yours.");
            News(p, promos, awards);
            p.foot.Add(("Main menu", Door));
            Show(p);
            return true;
        }

        public void ShowRecipes()
        {
            var p = Sheet("RECIPE BOOK", "What goes on each pizza. More open with promotions.");
            foreach (var r in Recipes.All)
            {
                string what = r.toppings.Length == 0 ? "Sauce and mozzarella." : string.Join(", ", Array.ConvertAll(r.toppings, Menu.Name)) + ".";
                if (r.sauce != SauceKind.Tomato) what = Menu.Name(r.sauce) + ". " + what;
                if (r.cheese == Amount.Light) what += " Light cheese.";
                bool open = r.rank <= _save.rank;
                p.Add(r.name, open ? $"{what} From {Career.Money(Menu.PriceCents(PizzaSize.Small) + r.extraCents)}." : $"Opens at {Career.Ranks[r.rank].title}.", null, null, open);
            }
            p.foot.Add(("Back", MainMenu));
            Show(p);
        }

        public void ShowAwards()
        {
            var p = Sheet("ACHIEVEMENTS", $"{_save.achievements.Count} of {Achievements.All.Length}");
            foreach (var c in Challenges.All)
                p.Add($"Challenge: {c.Text(_save)}", $"{(c.stat == null ? "" : c.id == "tips" ? Career.Money(c.Done(_save)) : c.Done(_save).ToString())} so far. Reward {Career.Money(c.Reward(_save))}, then a bigger one.", null, null, true, true);
            foreach (var a in Achievements.All)
            {
                bool got = _save.achievements.Contains(a.id);
                p.Add($"{(got ? "★ " : "")}{a.name}", $"{a.text} Reward {Career.Money(a.rewardCents)}.", null, null, got, got);
            }
            p.foot.Add(("Back", MainMenu));
            Show(p);
        }

        public void ShowSettings()
        {
            var p = Sheet("SETTINGS");
            p.Add("Sound", _save.muted ? "Muted" : "On", _save.muted ? "Unmute" : "Mute", () => { _save.muted = !_save.muted; ApplyVolume(); Keep(); ShowSettings(); });
            p.Add("Volume", $"{Mathf.RoundToInt(_save.volume * 100)}%", "Change", () => { _save.volume = _save.volume >= 0.99f ? 0.2f : Mathf.Min(1f, _save.volume + 0.2f); ApplyVolume(); Keep(); ShowSettings(); });
            p.Add("Start a new career", _sure ? "This erases your progress. The old save is kept as a backup file." : "Back to busboy.", _sure ? "Yes, erase" : "Reset", () =>
            {
                if (!_sure) { _sure = true; ShowSettings(); return; }
                _sure = false;
                NewCareer();
            });
            p.Add("Privacy", "Your career is saved on this device. The game collects nothing.", "Read policy", () => Application.OpenURL(PrivacyUrl));
            p.foot.Add(("Back", () => { _sure = false; MainMenu(); }));
            Show(p);
        }

        public const string PrivacyUrl = "https://vicbuiltthis.com/pizza-hustle/privacy/";

        public void NewCareer()
        {
            if (System.IO.File.Exists(_savePath)) System.IO.File.Copy(_savePath, _savePath + $".{DateTime.Now:yyyyMMdd-HHmmss}.old", true);
            _save = new SaveData();
            Keep();
            ApplyVolume();
            ApplyPerks();
            Door();
        }

        // ---- looking at your own place ----
        Transform _place;

        /// <summary>The storefront or the dining room, with nothing over it but the way back.</summary>
        /// <summary>Your own place once you have one; until then, Nino's where you work.</summary>
        public void Visit(bool inside)
        {
            _screens.Close();
            StandIn(inside);
            Bare();
            bool own = _save.ownsShop;
            _hud.Stage(own ? (inside ? "Your dining room" : _save.shopName) : "Nino's Pizza", "");
            System.Action back = () => { FrontView(); Bare(); ShowRestaurant(); };
            if (own && inside)
            {
                _hud.Stage("", "");
                _hud.Buttons();
                PictureRoom(() => Visit(false), back);
            }
            else _hud.Buttons((inside ? "Outside" : "Inside", () => Visit(!inside)), ("Back", back));
        }

        // your dining room is a painted picture; the signs in it are the buttons
        GameObject _room;

        void PictureRoom(System.Action outside, System.Action back)
        {
            var art = Resources.Load<Texture2D>("UI/Openings/dining_room");
            if (!art) { Debug.LogError("PHART missing dining_room"); return; }
            _room = new GameObject("room picture");
            var canvas = _room.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 5;
            _room.AddComponent<UnityEngine.UI.GraphicRaycaster>();
            var dark = Art.Flat(_room.transform, new Color(0.07f, 0.045f, 0.035f, 1f)).In();
            dark.GetComponent<UnityEngine.UI.Image>().raycastTarget = true;
            var picture = Art.Node("picture", _room.transform).gameObject.AddComponent<UnityEngine.UI.RawImage>();
            picture.texture = art;
            var fit = picture.gameObject.AddComponent<UnityEngine.UI.AspectRatioFitter>();
            fit.aspectMode = UnityEngine.UI.AspectRatioFitter.AspectMode.FitInParent;
            fit.aspectRatio = (float)art.width / art.height;

            // places are given in the picture's own pixels, measured from its top left
            RectTransform Spot(string name, float x0, float y0, float x1, float y1)
            {
                var r = Art.Node(name, picture.transform);
                r.anchorMin = new Vector2(x0 / 1844f, 1f - y1 / 853f);
                r.anchorMax = new Vector2(x1 / 1844f, 1f - y0 / 853f);
                r.offsetMin = r.offsetMax = Vector2.zero;
                return r;
            }
            void Sign(string name, float x0, float y0, float x1, float y1, System.Action act)
            {
                var hit = Spot(name, x0, y0, x1, y1).gameObject.AddComponent<UnityEngine.UI.Image>();
                hit.color = Color.clear;
                hit.gameObject.AddComponent<UnityEngine.UI.Button>().onClick.AddListener(() => act());
            }
            Sign("Back", 20, 5, 230, 90, back);
            Sign("Outside", 1575, 5, 1820, 90, outside);

            // the board over the kitchen says Nino's; a renamed shop has its own name painted over it
            if (_save.shopName == "Nino's Pizza") return;
            var board = Spot("board", 768, 128, 1296, 197);
            board.gameObject.AddComponent<UnityEngine.UI.Image>().color = new Color(0.87f, 0.81f, 0.68f);
            var words = Art.Words(board, Art.Sign, 60, new Color(0.55f, 0.07f, 0.05f), TextAnchor.MiddleCenter, _save.shopName.ToUpperInvariant());
            words.rectTransform.In();
            // one line, as tall as the board and shrunk until a long name fits across it
            words.resizeTextForBestFit = false;
            words.horizontalOverflow = HorizontalWrapMode.Overflow;
            words.verticalOverflow = VerticalWrapMode.Overflow;
            Canvas.ForceUpdateCanvases();
            var size = board.rect.size;
            words.fontSize = Mathf.Max(8, Mathf.RoundToInt(size.y * 0.68f));
            if (words.preferredWidth > size.x * 0.92f) words.fontSize = Mathf.RoundToInt(words.fontSize * size.x * 0.92f / words.preferredWidth);
        }

        // builds the place and points the camera at it
        void StandIn(bool inside)
        {
            LeavePlace();
            bool own = _save.ownsShop;
            _place = own ? (inside ? Places.Dining(transform, _save) : Places.Storefront(transform, _save, _save.shopName))
                : (inside ? Places.SalsInside(transform) : Places.SalsFront(transform));
            _work = false;
            Kitchen.splash.gameObject.SetActive(false);
            var o = Places.Origin;
            if (inside) Look_(o + new Vector3(0.15f, 1.5f, -0.9f), o + new Vector3(-0.1f, 1.22f, 3.2f), own ? 41f : 39f, true);
            else if (own) Look_(o + new Vector3(0.6f, 1.75f, -7.3f), o + new Vector3(-0.15f, 1.9f, 0f), 34f, true);
            else Look_(o + new Vector3(-0.1f, 1.7f, -7.0f), o + new Vector3(-0.1f, 1.8f, 0f), 32f, true);
        }

        public bool Visiting => _place;

        void LeavePlace()
        {
            if (_room) { _room.SetActive(false); Destroy(_room); _room = null; }
            if (!_place) return;
            _place.gameObject.SetActive(false);
            Destroy(_place.gameObject);
            _place = null;
        }

        // ---- what ownership and equipment look like ----
        Transform _dress;

        void Dress()
        {
            if (_dress) { _dress.gameObject.SetActive(false); Destroy(_dress.gameObject); }
            _dress = new GameObject("dressing").transform;
            _dress.SetParent(transform, false);
            if (_save.Has("mixer"))
            {
                var enamel = Look.Plain(0x9a1c14, 0.75f, 0.2f);
                var steel = Look.Plain(0xc4c7cc, 0.75f, 0.9f);
                var at = new Vector3(0.70f, 0f, 0.20f);
                Shapes.Box(_dress, enamel, at + new Vector3(0, 0.02f, 0), new Vector3(0.14f, 0.04f, 0.18f), 0.018f);
                Shapes.Box(_dress, enamel, at + new Vector3(0, 0.11f, 0.055f), new Vector3(0.07f, 0.16f, 0.06f), 0.025f);
                Shapes.Box(_dress, enamel, at + new Vector3(0, 0.20f, 0.01f), new Vector3(0.09f, 0.07f, 0.18f), 0.032f);
                Shapes.Spawn("bowl", Shapes.Lathe(new[] { new Vector2(0.025f, 0f), new Vector2(0.05f, 0.03f), new Vector2(0.056f, 0.08f), new Vector2(0.052f, 0.082f), new Vector2(0.0001f, 0.02f) }, 32), steel, _dress, at + new Vector3(0, 0.042f, -0.035f));
            }
            if (!_save.ownsShop) return;
            // the sign over the pass, to the right of the box stack
            var board = Look.Plain(0x2a140c, 0.4f);
            var mid = new Vector3(0.50f, 0.47f, 0.70f);
            Shapes.Box(_dress, board, mid, new Vector3(0.56f, 0.13f, 0.02f), 0.008f);
            var letters = new GameObject("name").transform;
            letters.SetParent(_dress, false);
            letters.localPosition = mid + Vector3.back * 0.014f;
            Props.Print(letters, _save.shopName.ToUpperInvariant(), Vector3.zero, Mathf.Min(0.0145f, 0.16f / Mathf.Max(10, _save.shopName.Length)), new Color(0.98f, 0.82f, 0.45f));
            if (_save.decor.Contains("neon"))
            {
                var tube = Look.Emit(new Color(1f, 0.16f, 0.12f), 2.6f);
                foreach (int k in new[] { -1, 1 })
                {
                    Shapes.Box(_dress, tube, mid + new Vector3(0, k * 0.075f, -0.012f), new Vector3(0.59f, 0.008f, 0.008f), 0.003f);
                    Shapes.Box(_dress, tube, mid + new Vector3(k * 0.29f, 0, -0.012f), new Vector3(0.008f, 0.158f, 0.008f), 0.003f);
                }
            }
            if (_save.decor.Contains("wallCream") || _save.decor.Contains("wallBrick"))
            {
                bool cream = _save.decor.Contains("wallCream") && !_save.decor.Contains("wallBrick");
                var wall = cream ? Look.Plain(0xd9c49a, 0.3f) : Look.Photograph("brick", 0.1f, new Vector2(1.8f, 1.8f)) ?? Look.Painted(512, (u, v) =>
                {
                    float row = v * 16f; int r = (int)row; float col = u * 8f + (r % 2) * 0.5f; int c = (int)col;
                    if (row - r < 0.12f || col - c < 0.05f) return Look.Hex(0x9a8a72);
                    return Color.Lerp(Look.Hex(0x6a2414), Look.Hex(0x9c4426), Look.Hash(c, r)) * (0.85f + Look.Fbm(u * 40f, v * 40f) * 0.3f);
                }, (u, v) => Look.Fbm(u * 50f, v * 50f), 1.5f, 0.1f, 0f, new Vector2(0.9f, 1.2f));
                foreach (float x in new[] { -1.12f, 1.16f }) Shapes.Box(_dress, wall, new Vector3(x, 0.55f, 1.118f), new Vector3(1.1f, 1.2f, 0.01f), 0.002f);
            }
        }
    }
}

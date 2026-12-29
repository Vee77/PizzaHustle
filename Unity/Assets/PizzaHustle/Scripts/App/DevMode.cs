#if UNITY_EDITOR || DEVELOPMENT_BUILD || PH_SHOTS
using System.IO;
using UnityEngine;

namespace PizzaHustle
{
    /// <summary>Developer shortcuts. This whole file is left out of production builds, and it only ever touches its own save.</summary>
    public partial class App
    {
        bool InDev => _savePath.EndsWith("career-dev.json");

        partial void DevRow(Page p) => p.Add("Developer test mode", InDev ? "DEVELOPER SAVE in use. Your real career is untouched." : "Jump to later stages with a separate save.", "Open", ShowDev);

        public void ShowDev()
        {
            var p = Sheet("DEVELOPER TEST MODE", InDev ? "Developer save. The real career is safe." : "Switch to the developer save first.");
            if (!InDev)
                p.Add("Use the developer save", "Kept apart from the real career.", "Switch", () => { Keep(); UseSave("career-dev.json"); ShowDev(); });
            else
            {
                p.Add("Back to the real career", "", "Switch", () => { Keep(); UseSave("career.json"); MainMenu(); });
                p.Add("Money +$1,000", "", "Add", () => { _save.Earn(100000); Keep(); ShowDev(); });
                p.Add("Rank up", $"Now: {Career.Ranks[_save.rank].title}", "Promote", () =>
                {
                    if (_save.rank + 1 < Career.Ranks.Length) { _save.rank++; _save.xp = Mathf.Max(_save.xp, Career.Ranks[_save.rank].xp); }
                    Keep(); ShowDev();
                });
                p.Add("Finish missions up to a chapter", "Unlocks everything before it.", "Next chapter", () =>
                {
                    var next = Missions.Next(_save);
                    if (next != null) foreach (var m in Missions.All) if (m.chapter == next.chapter) _save.Complete(m.id, 2);
                    Keep(); ShowDev();
                });
                p.Add("All equipment", "", "Install", () => { foreach (var u in Shop.All) if (!_save.Has(u.id)) _save.upgrades.Add(u.id); Keep(); ApplyPerks(); FrontView(); ShowDev(); });
                p.Add("Own a restaurant", "", "Grant", () => { _save.ownsShop = true; _save.shopName = "Dev Slice"; _save.rank = Mathf.Max(_save.rank, 8); Keep(); Dress(); ShowDev(); });
                p.Add("Erase the developer save", "", "Erase", () => { NewCareer(); ShowDev(); });
            }
            p.foot.Add(("Back", MainMenu));
            Show(p);
        }

        public void UseSave(string file)
        {
            _savePath = Path.Combine(AutoFolder ?? Application.persistentDataPath, file);
            _save = SaveStore.Load(_savePath);
            ApplyVolume();
            ApplyPerks();
            FrontView();
        }
    }
}
#endif

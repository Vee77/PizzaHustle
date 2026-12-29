namespace PizzaHustle
{
    /// <summary>The illustrated openings: Nino starts each chapter, over a picture, before the first job.</summary>
    public partial class App
    {
        static readonly string[][] Lines =
        {
            new[]
            {
                "You're the new busboy? Good. I'm Nino. Welcome to Nino's Pizza.",
                "Rule one. Watch their face when they open the box. You'll know how you did.",
                "Rule two. Clean as you go. A sticky table costs me a regular.",
                "Keep your head down and your dough round. One day you might run this place. Now grab a rag.",
            },
            new[]
            {
                "See that bare spot? That's somebody's whole slice.",
                "Picture the cuts before you lay down the pepperoni. Give every slice its share.",
                "Your turn. Three pepperoni pies. Medium, large, then small.",
            },
            new[]
            {
                "You waiting for that cheese pie to tell you a story?",
                "While it bakes, get the next dough on the board.",
                "Hear the ding? Pull it. That pie won't wait, and neither will the folks at the counter.",
            },
            new[]
            {
                "Hear that bell over the door? On Fridays it never stops.",
                "Lady in denim gets two boxes. She walks 'em over to the night shift.",
                "Take a breath. Read the first ticket. Then the next.",
            },
            new[]
            {
                "Carmine swore he'd never put pineapple on a pizza.",
                "Then he tried a slice. I had to hide the rest.",
                "Two Hawaiians, then a Margherita. Leave a little room between the chunks.",
            },
            new[]
            {
                "Six tickets. I'm taking my coffee out front.",
                "If somebody asks who's running the kitchen, what are you gonna tell 'em?",
                "That's right. You are.",
            },
            new[]
            {
                "See the coffee ring? That's how long I've been looking at this oven.",
                "Think back to Friday. Where did the orders pile up?",
                "That's where you spend your money first.",
            },
            new[]
            {
                "Sit down a minute. My knees are done with twelve-hour days.",
                "I could sell to a stranger. I don't want a stranger in my kitchen.",
                "Keys are on the table. Pay me what's fair and she's yours.",
            },
            new[]
            {
                "I came in for a slice. Your guy told me there's a wait.",
                "Good. I've wanted to hear that since you got the keys.",
                "Save me the seat by the window when it opens up.",
            },
            new[]
            {
                "Remember this picture? Carmine and me, opening day.",
                "He called this morning. Asked which one of us taught you to make a pie.",
                "I told him to come across the river and ask you himself.",
            },
        };

        // after the last job, once: the shop has been outgrown, which is where the next game starts
        static readonly string[] Farewell =
        {
            "Look at that line. It goes clear past the bus stop.",
            "Thirty years this room was big enough. Then you came along.",
            "Don't look at me. It's your shop. But we need more room, kid.",
        };
        const int Ended = 11;                              // kept with the chapter openings already seen

        bool EndingDue => Missions.Next(_save) == null && !_save.openings.Contains(Ended);

        public void StartEnding() { _talk = 0; Ending(); }

        void Ending()
        {
            bool last = _talk >= Farewell.Length;
            var p = new Page
            {
                title = "THE END",
                story = "UI/Openings/chapter10",
                heading = "MORE ROOM",
                speaker = last ? "" : "NINO",
                note = last ? "To be continued." : Farewell[_talk],
                purse = $"{_talk + 1} / {Farewell.Length + 1}",
            };
            void Done()
            {
                _save.openings.Add(Ended);
                Keep();
                Door();
            }
            p.foot.Add((last ? "Main menu" : "Next", () => { if (last) Done(); else { _talk++; Ending(); } }));
            if (!last) p.foot.Add(("Skip", Done));
            Show(p);
        }

        /// <summary>A chapter's first job, the first time round. Meeting the manager is its own opening.</summary>
        bool Unopened(Mission m) =>
            m.chapter > 1 && m.id.EndsWith("-1") && !_save.done.Contains(m.id) && !_save.openings.Contains(m.chapter);

        public void Opening(Mission m)
        {
            var lines = Lines[m.chapter - 1];
            bool goal = m.chapter > 1;                          // a last page that says what the job is
            int pages = lines.Length + (goal ? 1 : 0);
            bool asking = _talk >= lines.Length, last = _talk + 1 >= pages;
            string target = m.GoalText();
            var p = new Page
            {
                title = m.chapter == 1 ? "NINO, THE MANAGER" : $"CHAPTER {m.chapter}",
                story = $"UI/Openings/chapter{m.chapter:00}",
                heading = Missions.Chapters[m.chapter - 1].ToUpperInvariant(),
                speaker = asking ? "YOUR JOB" : "NINO",
                note = asking ? m.brief + (target.Length > 0 ? " " + target + "." : "") : lines[_talk],
                purse = $"{_talk + 1} / {pages}",
            };
            void Done()
            {
                if (m.task == Task.Talk) { CompleteJob(m); return; }
                _save.openings.Add(m.chapter);
                Keep();
                _screens.Close();
                Begin(m);
            }
            p.foot.Add((!last ? "Next" : m.chapter == 1 ? "Yes, boss" : "Let's go", () =>
            {
                if (++_talk < pages) Opening(m);
                else Done();
            }));
            if (!last) p.foot.Add(("Skip", Done));
            Show(p);
        }
    }
}

using System.Collections.Generic;

namespace HamVillageStories {
    internal enum Activity { None, Census, Moved, Level, Fishing, Eating, Music, Farming, Crafting, Animals, Cleaning, Meditation, Mining, Gathering }

    internal sealed class Resident {
        internal int Id, X, Z, Level;
        internal string Name;
        internal Activity Doing;
    }

    internal sealed class Story {
        public Activity Kind;
        public string Date, Village, Name, HeadlineKey;
        public int Number;
    }

    internal sealed class Gazette {
        public List<Story> Stories = new List<Story>();
        public string Day;
        public HashSet<string> Headlines = new HashSet<string>();
        int previousVillage;
        Dictionary<int, Resident> previous;

        // Keep the day's published headlines across visits, but compare positions only between
        // consecutive observations of the same resident in the same village.
        internal void Leave() { previous = null; }

        internal bool Observe(string date, int zone, string village, List<Resident> present) {
            if (date != Day) {
                Day = date;
                Headlines.Clear();
                // A reload can return to any retained day. Older files lack per-story keys.
                foreach (var story in Stories)
                    if (story.Date == date && story.HeadlineKey != null) Headlines.Add(story.HeadlineKey);
            }
            bool changed = false;
            void Report(Activity kind, Resident who = null, int number = 0) {
                if (kind == Activity.None) return;
                // One passing resident makes the movement column. Each other activity gets a line per resident.
                int subject = who == null || kind == Activity.Moved ? 0 : who.Id;
                string key = zone + "/" + subject + "/" + kind;
                if (!Headlines.Add(key)) return;
                Stories.Add(new Story { Date = date, Village = village, Name = who?.Name,
                    Kind = kind, Number = number, HeadlineKey = key });
                changed = true;
            }

            var now = new Dictionary<int, Resident>();
            if (present.Count > 0) Report(Activity.Census, number: present.Count);
            foreach (var c in present) {
                now[c.Id] = c;
                if (previous != null && previousVillage == zone && previous.TryGetValue(c.Id, out var old)) {
                    if (old.X != c.X || old.Z != c.Z) Report(Activity.Moved, c);
                    if (old.Level < c.Level) Report(Activity.Level, c, c.Level);
                }
                Report(c.Doing, c);
            }
            previous = now;
            previousVillage = zone;
            if (Stories.Count > 200) Stories.RemoveRange(0, Stories.Count - 200);
            return changed;
        }
    }
}

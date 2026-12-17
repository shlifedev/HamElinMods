using System;
using System.Collections.Generic;

namespace HamDiary {
    internal sealed class Reading {
        internal int Turn, Zone, Level, Fame, Karma;
        internal string Date, Place;
        internal readonly Dictionary<int, int> Skills = new Dictionary<int, int>();
        internal readonly HashSet<string> Completed = new HashSet<string>();
    }

    internal enum EventKind { Start, Arrival, Level, Skill, Fame, Karma, Quest }

    internal sealed class Entry {
        public EventKind Kind;
        public int Turn, Before, After;
        public string Date, Place, Subject;
    }

    internal sealed class Diary {
        public List<Entry> Entries = new List<Entry>();
        Reading previous;

        // The first reading after loading a save is a baseline. A rollback is not a loss of progress.
        internal bool Observe(Reading now, Func<int, string> skillName, Func<string, string> questName) {
            var old = previous;
            var events = new List<Entry>();
            void Add(EventKind kind, int before = 0, int after = 0, string subject = null) {
                events.Add(new Entry { Kind = kind, Date = now.Date, Turn = now.Turn, Place = now.Place,
                    Subject = subject, Before = before, After = after });
            }
            if (old == null || now.Turn < old.Turn) {
                Add(EventKind.Start, after: now.Level);
            } else {
                if (now.Zone != old.Zone) Add(EventKind.Arrival);
                if (now.Level != old.Level) Add(EventKind.Level, old.Level, now.Level);
                if (now.Fame != old.Fame) Add(EventKind.Fame, old.Fame, now.Fame);
                if (now.Karma != old.Karma) Add(EventKind.Karma, old.Karma, now.Karma);
                foreach (var skill in now.Skills) {
                    old.Skills.TryGetValue(skill.Key, out int before);
                    if (skill.Value > before) Add(EventKind.Skill, before, skill.Value, skillName(skill.Key));
                }
                foreach (var id in now.Completed)
                    if (!old.Completed.Contains(id)) Add(EventKind.Quest, subject: questName(id));
            }
            previous = now;
            if (events.Count == 0) return false;
            Entries.AddRange(events);
            if (Entries.Count > 500) Entries.RemoveRange(0, Entries.Count - 500);
            return true;
        }
    }
}

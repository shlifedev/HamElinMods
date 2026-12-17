using System;
using System.Collections.Generic;

namespace HamAlternateLife {
    internal sealed class Snapshot {
        public int Character, Zone, X, Z, Turn, Level, Money, Fame, Karma;
        public string Date, Place, Choice;
        public HashSet<string> Quests = new HashSet<string>();

        internal bool Matches(Snapshot other) {
            return Character == other.Character && Zone == other.Zone && X == other.X && Z == other.Z
                && Date == other.Date && Turn == other.Turn && Level == other.Level && Money == other.Money
                && Fame == other.Fame && Karma == other.Karma && Quests.SetEquals(other.Quests);
        }
    }

    internal enum Stage { Start, Reload, Ready, Playing, Complete }

    internal sealed class Comparison {
        public Snapshot Start, A, B;

        // Only the checkpoint and finished runs survive a load. Never finish an interrupted
        // run in a different game session, even if the slot is the same.
        bool playing, needsReload;

        internal Stage Status(Snapshot now) {
            if (Start == null) return Stage.Start;
            if (B != null) return Stage.Complete;
            if (playing) return Stage.Playing;
            return needsReload || !Start.Matches(now) ? Stage.Reload : Stage.Ready;
        }

        internal bool Begin(Snapshot now) {
            var stage = Status(now);
            if (stage != Stage.Start && stage != Stage.Ready) return false;
            if (Start == null) Start = now;
            playing = true;
            return true;
        }

        internal bool CanFinish(Snapshot now) {
            return playing && now.Character == Start.Character && now.Turn >= Start.Turn && !Start.Matches(now);
        }

        internal bool Finish(Snapshot now) {
            if (!CanFinish(now)) return false;
            if (A == null) A = now;
            else B = now;
            playing = false;
            needsReload = true;
            return true;
        }

        internal string Changes(Func<Snapshot, int> value) {
            string Delta(Snapshot end, Snapshot from) => ((long)value(end) - value(from)).ToString("+0;-0;0");
            string line = value(Start) + "    A " + Delta(A, Start);
            return B == null ? line : line + "    B " + Delta(B, Start) + "    B−A " + Delta(B, A);
        }
    }
}

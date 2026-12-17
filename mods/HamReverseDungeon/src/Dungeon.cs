using System;
using System.Globalization;

namespace HamReverseDungeon {
    // The layout never contains a player's position or inventory. Restart rebuilds a run from it.
    internal sealed class Dungeon {
        internal const int Size = 8, Exit = Size * Size - 1, Limit = 64;
        internal const string Tools = ".XKD!T";
        internal const string FirstMap = "...X...T" + ".X.D.XX." + ".TKX..X." + "XXXX!.X."
            + "......X." + ".X.X!.X." + ".X..T.X." + "...XX...";
        internal string Layout { get; private set; }
        internal int Position { get; private set; }
        internal int Hearts { get; private set; }
        internal int Remaining { get; private set; }
        internal bool Key { get; private set; }
        internal int Moves => route.Length;
        internal bool Won => Position == Exit;
        internal bool Lost => !Won && (Hearts == 0 || Moves == Limit);
        internal bool CanStart => Layout.IndexOf('T') >= 0;
        readonly char[] floor = new char[Exit + 1];
        string route;

        Dungeon(string layout) {
            Layout = layout;
            Restart();
        }

        internal static Dungeon Create(string layout) {
            if (layout == null || layout.Length != Exit + 1 || layout[0] != '.' || layout[Exit] != '.') return null;
            foreach (char c in layout) if (Tools.IndexOf(c) < 0) return null;
            return new Dungeon(layout);
        }

        internal void Restart() {
            route = "";
            Position = Remaining = 0;
            Hearts = 3;
            Key = false;
            Layout.CopyTo(0, floor, 0, floor.Length);
            foreach (char tile in floor) if (tile == 'T') Remaining++;
        }

        internal char Tile(int i) { return floor[i]; }

        internal bool Paint(int i, char tile) {
            if (Moves != 0 || i <= 0 || i >= Exit || Tools.IndexOf(tile) < 0 || tile == floor[i]) return false;
            floor[i] = tile;
            Layout = new string(floor);
            Restart();
            return true;
        }

        internal bool Move(int i) {
            if (!CanStart || Lost || Won || i < 0 || i > Exit || (i == Exit && Remaining > 0)) return false;
            int step = i - Position;
            if (Math.Abs(step) == 1) {
                if (i / Size != Position / Size) return false;
            } else if (Math.Abs(step) != Size) return false;
            char tile = floor[i];
            if (tile == 'X' || (tile == 'D' && !Key)) return false;
            if (tile == 'T') Remaining--;
            if (tile == 'K') Key = true;
            if (tile == '!') Hearts--;
            if (tile == 'K' || tile == 'T') floor[i] = '.';
            route += step == -Size ? 'U' : step == Size ? 'D' : step == -1 ? 'L' : 'R';
            Position = i;
            return true;
        }

        static string Checksum(string text) {
            uint hash = 2166136261;
            foreach (char c in text) hash = unchecked((hash ^ c) * 16777619);
            return hash.ToString("X8", CultureInfo.InvariantCulture);
        }

        // Each winning route has even length: both corners are the same checkerboard color.
        // Pack two moves per letter so the clipboard text does not spell out the solution.
        internal string Share() {
            if (!Won) return null;
            string data = "HD1" + Layout;
            for (int i = 0; i < Moves; i += 2)
                data += (char)('A' + "UDLR".IndexOf(route[i]) * 4 + "UDLR".IndexOf(route[i + 1]));
            return data + Checksum(data);
        }

        // Replaying the entire proof also checks every step, the resource budget and the goal.
        internal static Dungeon Read(string code) {
            const int path = 3 + Exit + 1;
            if (code == null || code.Length < path + Size - 1 + 8 || code.Length > path + Limit / 2 + 8
                || !code.StartsWith("HD1", StringComparison.Ordinal)) return null;
            int end = code.Length - 8;
            if (Checksum(code.Substring(0, end)) != code.Substring(end)) return null;
            var run = Create(code.Substring(3, Exit + 1));
            if (run == null || !run.CanStart) return null;
            for (int i = path; i < end; i++) {
                int pair = code[i] - 'A';
                if (pair < 0 || pair > 15 || !run.Walk(pair / 4) || !run.Walk(pair % 4)) return null;
            }
            return run.Won ? run : null;
        }

        bool Walk(int direction) {
            return Move(Position + (direction == 0 ? -Size : direction == 1 ? Size : direction == 2 ? -1 : 1));
        }
    }
}

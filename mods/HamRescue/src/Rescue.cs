using System;
using System.Globalization;

namespace HamRescue {
    // A request describes only this square and a health percentage. Results carry the actual
    // route, so a recipient can replay it without trusting a reported score.
    internal sealed class Rescue {
        internal const int Size = 7, Cells = Size * Size, Victim = Cells / 2;
        const int RequestLength = 6 + Cells + 8;
        const string Directions = "UDLR";
        internal readonly string Field, Code;
        internal readonly int Health, Start, Exit, Limit;
        internal int Position { get; private set; }
        internal int Turns { get; private set; }
        internal bool Escort { get; private set; }
        internal bool Won => Escort && Position == Exit && Turns <= Limit;
        internal bool Lost => !Won && Turns >= Limit;
        internal string Result => Won ? Code + ":" + route : null;
        string route;

        static int Distance(int a, int b) {
            return Math.Abs(a % Size - b % Size) + Math.Abs(a / Size - b / Size);
        }

        static int Cost(char tile) { return tile == '!' ? 4 : tile == 'F' ? 3 : 1; }

        // All links are bidirectional and the three checkpoints cost one. The shortest cost
        // from the victim to the start is therefore also the cost of the inbound trip.
        static int[] Distances(string field) {
            var costs = new int[Cells];
            var done = new bool[Cells];
            for (int i = 0; i < Cells; i++) costs[i] = int.MaxValue;
            costs[Victim] = 0;
            while (true) {
                int at = -1;
                for (int i = 0; i < Cells; i++)
                    if (!done[i] && costs[i] < int.MaxValue && (at < 0 || costs[i] < costs[at])) at = i;
                if (at < 0) return costs;
                done[at] = true;
                for (int i = 0; i < Cells; i++)
                    if (field[i] != 'X' && Distance(at, i) == 1) costs[i] = Math.Min(costs[i], costs[at] + Cost(field[i]));
            }
        }

        static string Checksum(string text) {
            uint hash = 2166136261;
            foreach (char c in text) hash = unchecked((hash ^ c) * 16777619);
            return hash.ToString("X8", CultureInfo.InvariantCulture);
        }

        Rescue(string field, int health, int start, int exit, int limit) {
            Field = field;
            Health = health;
            Start = start;
            Exit = exit;
            Limit = limit;
            string data = "HR1" + health.ToString("D3", CultureInfo.InvariantCulture) + field;
            Code = data + Checksum(data);
            Restart();
        }

        internal static Rescue Create(string field, int health) {
            if (health < 0 || health > 100 || field == null || field.Length != Cells || field[Victim] != '.') return null;
            foreach (char c in field) if (".XF!".IndexOf(c) < 0) return null;
            var costs = Distances(field);
            int start = -1, exit = -1;
            for (int i = 0; i < Cells; i++) {
                if (field[i] != '.' || i == Victim || costs[i] == int.MaxValue) continue;
                if (start < 0 || costs[i] > costs[start]) start = i;
            }
            if (start < 0) return null;
            for (int i = 0; i < Cells; i++) {
                if (field[i] != '.' || i == Victim || i == start || costs[i] == int.MaxValue) continue;
                if (exit < 0 || Distance(i, start) > Distance(exit, start)) exit = i;
            }
            if (exit < 0) return null;
            return new Rescue(field, health, start, exit, costs[start] + costs[exit] + health / 20);
        }

        internal static Rescue Read(string code) {
            if (code == null || code.Length != RequestLength || !code.StartsWith("HR1", StringComparison.Ordinal)) return null;
            if (!int.TryParse(code.Substring(3, 3), NumberStyles.None, CultureInfo.InvariantCulture, out int hp)) return null;
            var game = Create(code.Substring(6, Cells), hp);
            return game != null && game.Code == code ? game : null;
        }

        internal void Restart() {
            Position = Start;
            Turns = 0;
            Escort = false;
            route = "";
        }

        internal bool Move(int target) {
            if (Won || Lost || target < 0 || target >= Cells || Distance(Position, target) != 1 || Field[target] == 'X') return false;
            int step = target - Position;
            route += step == -Size ? 'U' : step == Size ? 'D' : step == -1 ? 'L' : 'R';
            Position = target;
            Turns += Cost(Field[target]);
            if (target == Victim) Escort = true;
            return true;
        }

        // A valid move always costs at least one turn. Reject malformed or overlong text before replay.
        internal int Verify(string result) {
            if (result == null || result.Length <= RequestLength + 1 || result.Length > RequestLength + 1 + Limit
                || !result.StartsWith(Code + ":", StringComparison.Ordinal)) return -1;
            var replay = Read(Code);
            for (int i = RequestLength + 1; i < result.Length; i++) {
                int d = Directions.IndexOf(result[i]);
                if (d < 0 || !replay.Move(replay.Position + (d == 0 ? -Size : d == 1 ? Size : d == 2 ? -1 : 1))) return -1;
            }
            return replay.Won ? replay.Turns : -1;
        }
    }
}

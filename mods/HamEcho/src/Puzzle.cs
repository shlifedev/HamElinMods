using System;
using System.Collections.Generic;

namespace HamEcho {
    // A recorded route can rely on earlier echoes, never on echoes made later.
    // Its positions therefore stay valid when another echo joins the board.
    internal sealed class Puzzle {
        static readonly string[] Rooms = {
            "#########" +
            "#...#...#" +
            "#.a.#...#" +
            "##.##.#.#" +
            "#.S..A.X#" +
            "#...#.#.#" +
            "#.#.#...#" +
            "#...#...#" +
            "#########",

            "#########" +
            "#a.#.b#.#" +
            "#.###.#.#" +
            "#..##.#.#" +
            "#S.A..BX#" +
            "#..#..#.#" +
            "#.##.##.#" +
            "#..#..#.#" +
            "#########",

            "#########" +
            "#a#...#.#" +
            "#.#.###.#" +
            "#.#.#c#.#" +
            "#SA.B.CX#" +
            "#.#.#.#.#" +
            "#.#.#.#.#" +
            "#.#b#.#.#" +
            "#########",

            "#########" +
            "#S..#..b#" +
            "###.#.###" +
            "#.c.#...#" +
            "#C#####.#" +
            "#..a#...#" +
            "##.##.###" +
            "#...A.BX#" +
            "#########"
        };

        internal const int Side = 9, Limit = 32, Slots = 3;
        internal static int Count { get { return Rooms.Length; } }
        internal readonly int Room;
        internal string Tiles { get { return Rooms[Room]; } }
        readonly int start;
        readonly List<string> recordings = new List<string>();
        readonly List<int[]> echoes = new List<int[]>();
        readonly int[] steps = new int[Limit + 1];

        internal Puzzle(int room) {
            Room = room;
            start = Tiles.IndexOf('S');
            steps[0] = start;
            Path = "";
        }

        internal string Path { get; private set; }
        internal int Player { get { return steps[Path.Length]; } }
        internal int Echoes { get { return echoes.Count; } }
        internal int Ghost(int i) { return echoes[i][Math.Min(Path.Length, recordings[i].Length)]; }
        internal bool CanRecord { get { return Path.Length > 0 && Echoes < Slots && !Won; } }

        internal int Score {
            get {
                int turns = Path.Length;
                foreach (string route in recordings) turns += route.Length;
                return turns;
            }
        }

        internal int ImprovedBest(int best) {
            return Won && (best <= 0 || Score < best) ? Score : best;
        }

        internal bool Open(char gate) {
            int plate = Tiles.IndexOf(char.ToLowerInvariant(gate));
            for (int i = 0; i < Echoes; i++)
                if (Ghost(i) == plate) return true;
            return false;
        }

        internal bool Won {
            get {
                if (Tiles[Player] != 'X') return false;
                for (char gate = 'A'; gate <= 'C'; gate++)
                    if (Tiles.IndexOf(gate) >= 0 && !Open(gate)) return false;
                return true;
            }
        }

        // The solid outer ring prevents wrapping to another row.
        internal bool Step(char move) {
            if (Path.Length == Limit || Won) return false;
            int next = Player;
            switch (move) {
                case 'U': next -= Side; break;
                case 'D': next += Side; break;
                case 'L': next--; break;
                case 'R': next++; break;
                case '.': break;
                default: return false;
            }
            char tile = Tiles[next];
            if (tile == '#' || (next != Player && tile >= 'A' && tile <= 'C' && !Open(tile))) return false;
            Path += move;
            steps[Path.Length] = next;
            return true;
        }

        internal void Undo() {
            if (Path.Length != 0) Path = Path.Substring(0, Path.Length - 1);
        }

        internal void Rewind() { Path = ""; }

        internal bool Record() {
            if (!CanRecord) return false;
            recordings.Add(Path);
            echoes.Add((int[])steps.Clone());
            Rewind();
            return true;
        }

        // Share only the routes already turned into echoes. No names or world data.
        internal string Code() {
            return Echoes == 0 ? "" : Prefix + string.Join("/", recordings.ToArray());
        }

        string Prefix { get { return "HE1-" + (Room + 1) + "-"; } }

        internal Puzzle Import(string code) {
            if (code == null || code.Length > 112) return null;
            code = code.Trim();
            if (!code.StartsWith(Prefix, StringComparison.Ordinal)) return null;
            string[] routes = code.Substring(Prefix.Length).Split('/');
            if (routes.Length > Slots) return null;
            var candidate = new Puzzle(Room);
            foreach (string route in routes) {
                foreach (char move in route)
                    if (!candidate.Step(move)) return null;
                if (!candidate.Record()) return null;
            }
            return candidate;
        }
    }
}

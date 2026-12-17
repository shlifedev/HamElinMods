# Compile the shipped rules and the tests together, without Elin or Unity.
$ErrorActionPreference = 'Stop'
$logic = Get-Content -Raw -LiteralPath "$PSScriptRoot/../src/Puzzle.cs"
Add-Type -TypeDefinition ($logic + @'

namespace HamEcho {
    public static class Rules {
        static void Check(bool ok, string message) {
            if (!ok) throw new Exception(message);
        }

        static void Walk(Puzzle puzzle, string route) {
            foreach (char c in route)
                Check(puzzle.Step(c), "Blocked in room " + (puzzle.Room + 1) + " after " + puzzle.Path + " at " + c);
        }

        static void Solve(int room, string finish, params string[] routes) {
            var p = new Puzzle(room);
            Check(p.Tiles.Length == 81 && p.Code() == "" && !p.Record(), "initial state");
            for (int i = 0; i < 81; i++)
                if (i < 9 || i > 71 || i % 9 == 0 || i % 9 == 8)
                    Check(p.Tiles[i] == '#', "missing perimeter");
            int cost = finish.Length;
            foreach (string route in routes) {
                Walk(p, route);
                Check(p.Record() && p.Path == "", "record");
                cost += route.Length;
            }
            string code = p.Code();
            var friend = new Puzzle(room).Import(code);
            Check(friend != null && friend.Code() == code, "import");
            foreach (var board in new[] { p, friend }) {
                Walk(board, finish);
                Check(board.Won && board.Score == cost && !board.Step('.') && !board.Record(), "victory");
                Check(board.ImprovedBest(0) == cost && board.ImprovedBest(cost - 1) == cost - 1, "best");
                board.Undo();
                Check(!board.Won && board.ImprovedBest(0) == 0, "undo victory");
                board.Rewind();
                Check(board.Score == cost - finish.Length, "rewind");
            }
        }

        public static void Run() {
            Check(Puzzle.Count == 4, "add a solution for each room");
            Solve(0, "RRRRR", "UU");
            Solve(1, ".....RRRRRR", "UUU", "..RRRRUUU");
            Solve(2, ".......RRRRRR", "UUU", "...RRDDD", "......RRRRU");
            Solve(3, "............RRDDLLDDRDDRRRRR", "RRDDL", "RRDDLLDDRR", "RRDDLLDDRDDRRRUURRUULLUURR");
            var p = new Puzzle(0);
            Walk(p, "RR");
            Check(!p.Step('R') && p.Path == "RR", "closed gate");
            p.Rewind();
            Walk(p, "UU.D");
            Check(p.Record(), "timed echo");
            Walk(p, "RRR");
            Check(p.Open('A'), "hold plate");
            Walk(p, "RR");
            Check(!p.Open('A') && !p.Won, "plate released before exit");
            p.Undo();
            p.Undo();
            Check(p.Open('A'), "undo restores ghost");
            string before = p.Code();
            foreach (string bad in new[] { null, "", "HE1-1-", "HE1-2-U", "HE1-1-U/", "HE1-1-X",
                "HE1-1-.../././.", "HE1-1-RRR", "HE1-1-UU/RRRRR", "HE1-1-" + new string('.', 33), new string('x', 100000) })
                Check(p.Import(bad) == null && p.Code() == before && p.Path == "RRR", "bad code");
            p.Rewind();
            Walk(p, new string('.', Puzzle.Limit));
            Check(!p.Step('.') && p.Record(), "turn limit");
            Walk(p, ".");
            Check(p.Record() && !p.CanRecord, "last echo");
            Walk(p, ".");
            Check(!p.Record(), "echo limit");
        }
    }
}
'@)
[HamEcho.Rules]::Run()
Write-Output 'Ham Echo: all rooms solved locally and from friend codes. Replay and input checks passed.'

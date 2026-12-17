# Run the shipped board and code format without game assemblies.
$ErrorActionPreference = 'Stop'
$logic = Get-Content -Raw -LiteralPath "$PSScriptRoot/../src/Ruin.cs"
Add-Type -TypeDefinition ($logic + @'

namespace HamRuins {
    public static class Rules {
        static void Check(bool ok, string message) {
            if (!ok) throw new Exception(message);
        }

        static void Restore(Ruin design) {
            string code = design.Code();
            var friend = Ruin.Import(code);
            Check(friend != null && friend.Mode == Phase.Repair && !friend.Finish(), "new challenge");
            Check(design.Begin() && !design.Begin() && design.Code() == "", "local challenge");
            int blanks = 0, taken = 0;
            for (int i = 0; i < Ruin.Size; i++) {
                Check(friend.Original(i) == design.Original(i), "changed original");
                Check(friend.Damaged(i) == design.Damaged(i), "different gaps");
                var target = friend.Original(i);
                if (!friend.Damaged(i)) {
                    Check(!friend.Place(i, Piece.Wall) && friend.Tile(i) == target, "surviving tile");
                } else if (target == Piece.Empty) {
                    blanks++;
                } else {
                    taken++;
                    int row = friend.Clue(target, i / 9, false);
                    int col = friend.Clue(target, i % 9, true);
                    Check(row > 0 && col > 0, "missing clue");
                    Check(friend.Place(i, target) && friend.Place(i, target), "place and take back");
                    Check(friend.Tile(i) == Piece.Empty && friend.Place(i, target), "restore");
                    Check(friend.Clue(target, i / 9, false) == row - 1 && friend.Clue(target, i % 9, true) == col - 1, "clues");
                }
            }
            Check(taken == friend.Lost && taken >= 2 && taken <= 27 && blanks <= (taken + 1) / 2, "damage budget");
            Check(friend.Finish() && friend.Correct == taken && !friend.Finish(), "perfect score");
            Check(!friend.Place(0, Piece.Wall), "locked comparison");
            friend.Extend();
            Check(friend.CanShare && friend.Code() != code && friend.Lost == 0 && friend.Correct == 0, "next generation");
            Check(Ruin.Import(friend.Code()) != null, "playable next generation");
        }

        public static void Run() {
            var board = new Ruin();
            for (int i = 0; i < 5; i++) board.Place(i, Piece.Wall);
            Check(!board.Begin() && board.Code() == "", "too small");
            board.Place(5, Piece.Wall);
            string code = board.Code();
            Check(code == "HR1-AFUFAAAAAAAAAAAAAAAAAAAAAAAAAK+5", "HR1 compatibility");
            foreach (string bad in new[] { null, "", "HR1-#", "HR1-" + new string('!', 32), new string('a', 100000),
                code.Replace("HR1", "HR2"), code.Substring(0, 35) + (code[35] == 'a' ? 'b' : 'a') })
                Check(Ruin.Import(bad) == null && board.Code() == code, "corrupt input");
            var wrong = Ruin.Import(" " + code + "\n");
            int skipped = -1;
            for (int i = 0; i < 81; i++) {
                if (!wrong.Damaged(i)) continue;
                if (i < 6 && skipped < 0) { skipped = i; continue; }
                Check(wrong.Place(i, Piece.Wall), "intentional misplaced tile");
                Check(!wrong.Place(i, Piece.Fixture) && wrong.Tile(i) == Piece.Wall, "failed swap");
            }
            Check(wrong.Remaining(Piece.Wall) == 0 && !wrong.Place(skipped, Piece.Wall), "budget");
            Check(wrong.Finish() && wrong.Correct == 1, "partial score");
            wrong.Extend();
            Check(wrong.Place(80, Piece.Fixture), "expand");
            var next = Ruin.Import(wrong.Code());
            Check(next.Original(80) == Piece.Fixture && next.Original(skipped) == Piece.Empty, "passed along");
            Restore(board);
            for (int count = 6; count <= 81; count++) {
                var layout = new Ruin();
                for (int i = 0; i < count; i++) layout.Place(i * 17 % 81, (Piece)(1 + i % 3));
                Restore(layout);
            }
        }
    }
}
'@)
[HamRuins.Rules]::Run()
Write-Output 'Ham Ruins: reconstruction, sharing and scoring passed for 6 to 81 built tiles.'

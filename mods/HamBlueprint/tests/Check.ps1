$ErrorActionPreference = 'Stop'
$source = Get-Content "$PSScriptRoot/../src/Courtyard.cs" -Raw
Add-Type -TypeDefinition ($source + @'
namespace HamBlueprint {
    public static class Checks {
        static void Expect(bool ok, string test) {
            if (!ok) throw new System.Exception(test);
        }

        public static void Run() {
            var run = new Courtyard();
            int[] tiles = new int[25];
            for (int i = 0; i < 25; i++) {
                bool wall = i != 22 && (i < 5 || i >= 20 || i % 5 == 0 || i % 5 == 4);
                Expect(run.Mark(i) == (wall ? '#' : '.'), "plan at " + i);
                if (wall) tiles[i] = 2;
            }
            tiles[22] = 2;
            Expect(run.Check(tiles, 1) == Courtyard.Result.Building && run.Mark(22) == 'X', "blocked entrance");
            Expect(run.Check(tiles, 2) == Courtyard.Result.Building && run.Used == 16, "same snapshot");
            tiles[22] = 0;
            tiles[0] = 0;
            Expect(run.Check(tiles, 3) == Courtyard.Result.Building && run.Used == 16, "no refund");
            tiles[0] = 2;
            Expect(run.Check(tiles, 179.9f) == Courtyard.Result.Complete && run.Used == 17, "last placement");
            Expect(new Courtyard().Check(tiles, 180) == Courtyard.Result.Timeout, "deadline");
            tiles[0] = 3;
            Expect(new Courtyard().Check(tiles, 5) == Courtyard.Result.Mixed, "different material");
            tiles[0] = -1;
            Expect(new Courtyard().Check(tiles, 4) == Courtyard.Result.Building, "non-wall");
            tiles[6] = tiles[7] = 2;
            Expect(new Courtyard().Check(tiles, 1) == Courtyard.Result.OverBudget, "impossible with remaining units");
        }
    }
}
'@)
[HamBlueprint.Checks]::Run()
'PASS Ham Blueprint'

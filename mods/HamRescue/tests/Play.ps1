$ErrorActionPreference = 'Stop'
$source = Get-Content -LiteralPath "$PSScriptRoot/../src/Rescue.cs" -Raw
Add-Type -TypeDefinition ($source + @'
namespace HamRescue {
    public static class Play {
        static void Check(bool value, string message) { if (!value) throw new Exception(message); }
        public static void Run() {
            var field = new string('.', 49);
            var open = Rescue.Create(field, 0);
            Check(open.Start == 0 && open.Exit == 48 && open.Limit == 12, "checkpoints");
            Check(Rescue.Read(open.Code).Code == open.Code, "request");
            Check(!open.Move(7 * 7) && !open.Move(-1) && !open.Move(6) && open.Turns == 0, "bounds");
            foreach (int tile in new[] { 1,2,3,10,17,24,31,38,45,46,47,48 }) Check(open.Move(tile), "move");
            Check(open.Won && !open.Move(47) && open.Verify(open.Result) == 12, "on deadline");
            Check(open.Verify(open.Result + "L") == -1 && open.Verify(open.Code + ":RRRRRRDDDDDD") == -1, "invalid replay");
            Check(open.Verify(null) == -1 && open.Verify(open.Code + ":X") == -1, "bad result");
            var healthy = Rescue.Create(field, 100);
            Check(healthy.Limit == 17 && healthy.Verify(open.Result) == -1, "foreign request");
            Check(healthy.Verify(healthy.Code + ":RLRRRDDDDDDRRR") == 14, "detour");
            open.Restart();
            Check(open.Result == null && !open.Escort && !open.Lost && open.Position == open.Start, "restart");
            for (int i = 0; i < 6; i++) { open.Move(1); open.Move(0); }
            Check(open.Lost && !open.Move(1) && !open.Won, "timeout");
            var lane = Rescue.Create(new string('X', 21) + ".F...!." + new string('X', 21), 19);
            Check(lane.Start == 27 && lane.Exit == 21 && lane.Limit == 11, "weighted route");
            Check(!lane.Move(28) && !lane.Move(20), "row wrap and wall");
            Check(lane.Verify(lane.Code + ":LLLLLL") == 11 && lane.Verify(lane.Code + ":LRLLLLLL") == -1, "danger costs");
            Check(Rescue.Create(field, 101) == null && Rescue.Create(field, -1) == null, "health");
            Check(Rescue.Create(new string('X',24) + ".." + new string('X',23), 50) == null, "no safe exit");
            foreach (string code in new[] { null, "", open.Code + " ", open.Code.Substring(1), open.Result, new string('X', 100000) })
                Check(Rescue.Read(code) == null, "bad input");
            for (int i = 0; i < open.Code.Length; i++) {
                var copy = open.Code.ToCharArray();
                copy[i] = copy[i] == 'F' ? '0' : 'F';
                Check(Rescue.Read(new string(copy)) == null, "corrupt request " + i);
            }
        }
    }
}
'@)
[HamRescue.Play]::Run()
'Rescue requests, movement, deadlines and result replays passed.'

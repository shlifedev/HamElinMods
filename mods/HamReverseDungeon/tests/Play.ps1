$ErrorActionPreference = 'Stop'
$source = Get-Content -LiteralPath "$PSScriptRoot/../src/Dungeon.cs" -Raw
Add-Type -TypeDefinition ($source + @'
namespace HamReverseDungeon {
    public static class Play {
        static void Check(bool ok, string name) { if (!ok) throw new Exception(name); }
        static string Code(string text) {
            uint hash = 2166136261;
            foreach (char c in text) hash = unchecked((hash ^ c) * 16777619);
            return text + hash.ToString("X8");
        }
        static void Finish(Dungeon d) {
            for (int i = 1; i <= 7; i++) Check(d.Move(i), "move right");
            for (int i = 15; i <= 63; i += 8) Check(d.Move(i), "move down");
            Check(d.Won && !d.Lost && !d.Move(62), "exit");
        }
        public static void Run() {
            var map = Dungeon.Create(Dungeon.FirstMap);
            Check(map.CanStart && map.Remaining == 3 && map.Share() == null, "initial");
            Check(map.Move(1) && map.Move(2) && map.Move(10) && !map.Move(11), "door needs a key");
            map.Restart();
            foreach (int tile in new[] {8,16,17,18,10,11,12,4,5,6,7,6,5,4,12,20,28,36,37,45,53,52,53,61,62,63})
                Check(map.Move(tile), "starter map step " + tile);
            Check(map.Won && map.Key && map.Hearts == 2 && map.Remaining == 0, "starter solved");
            string code = map.Share();
            var challenge = Dungeon.Read(code);
            Check(challenge.Share() == code && challenge.Moves == 26, "proof round trip");
            challenge.Restart();
            Check(challenge.Position == 0 && challenge.Remaining == 3 && !challenge.Key && challenge.Hearts == 3, "guest restart");
            for (int i = 0; i < code.Length; i++) {
                var chars = code.ToCharArray();
                chars[i] = chars[i] == 'F' ? '0' : 'F';
                Check(Dungeon.Read(new string(chars)) == null, "corrupt code " + i);
            }
            Check(Dungeon.Read(null) == null && Dungeon.Read("") == null && Dungeon.Read(new string('X', 100000)) == null, "input length");
            string body = code.Substring(0, code.Length - 8);
            Check(Dungeon.Read(Code(body + "A")) == null, "trailing moves after win");
            Check(Dungeon.Read(Code(body.Substring(0, body.Length - 1))) == null, "incomplete proof");
            Check(Dungeon.Read(Code(body.Substring(0, 67) + "A" + body.Substring(68))) == null, "move through border");
            Check(Dungeon.Read(Code(body.Substring(0, 67) + "Z" + body.Substring(68))) == null, "bad direction");
            Check(Dungeon.Read(Code(body.Replace('!', '?'))) == null, "bad tile");
            var draft = Dungeon.Create(new string('.', 64));
            Check(!draft.CanStart && !draft.Move(1) && !draft.Paint(0,'T') && !draft.Paint(63,'!') && !draft.Paint(9,'?'), "editor bounds");
            Check(draft.Paint(1,'T') && draft.Paint(8,'X') && !draft.Move(8) && draft.Move(1), "wall and treasure");
            Check(!draft.Paint(8,'.') && draft.Move(0) && draft.Move(1) && draft.Remaining == 0, "one pickup only");
            draft.Restart();
            Check(draft.Paint(8,'!') && draft.Move(8) && !draft.Move(7) && draft.Move(0) && draft.Move(8) && draft.Move(0) && draft.Move(8), "trap");
            Check(draft.Lost && !draft.Move(0) && draft.Share() == null, "death");
            draft.Restart();
            for (int i = 0; i < 25; i++) { draft.Move(1); draft.Move(0); }
            Finish(draft);
            Check(draft.Moves == 64 && Dungeon.Read(draft.Share()).Moves == 64, "last turn");
            draft.Restart();
            for (int i = 0; i < 32; i++) { draft.Move(1); draft.Move(0); }
            Check(draft.Lost && !draft.Move(1) && draft.Share() == null, "timeout");
            draft.Restart();
            Check(draft.Paint(62,'T') && draft.Paint(62,'.') && draft.Paint(61,'T'), "erase and paint");
            for (int i = 1; i <= 7; i++) draft.Move(i);
            for (int i = 15; i <= 55; i += 8) draft.Move(i);
            Check(!draft.Move(63) && !draft.Won, "all treasure required");
        }
    }
}
'@)
[HamReverseDungeon.Play]::Run()
'Dungeon editing, movement, traps, resource gates and challenge round trips passed.'

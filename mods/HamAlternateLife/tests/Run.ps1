$ErrorActionPreference = 'Stop'
$src = Join-Path $PSScriptRoot '../src'
$references = @((Get-ChildItem "$PSHOME/ref/*.dll").FullName) + "$PSHOME/Newtonsoft.Json.dll"
$cases = @'
using HamAlternateLife;

public static class ComparisonTests {
    static void Check(bool ok, string test) {
        if (!ok) throw new System.Exception(test);
    }

    static Snapshot AtStart() {
        var now = new Snapshot {
            Character = 6, Zone = 2, X = 8, Z = 7, Turn = 10, Date = "1/1/1 10:00", Place = "Town",
            Level = 2, Money = 300, Fame = 10, Karma = -1
        };
        now.Quests.Add("intro");
        return now;
    }

    public static void Run(string root) {
        string path = RecordFile.PathFor(root, "slot", false);
        var trial = RecordFile.Read(path);
        var start = AtStart();
        Check(!trial.Finish(start) && trial.Begin(start) && !trial.Begin(start), "start once");
        Check(!trial.Finish(AtStart()), "no instant finish");
        RecordFile.Write(path, trial);
        var a = AtStart();
        a.Money -= 100;
        a.Turn += 2;
        a.Choice = "Buy";
        trial = RecordFile.Read(path);
        Check(!trial.Finish(a) && !trial.Begin(a), "interrupted A must restart at checkpoint");
        Check(trial.Begin(AtStart()), "restart A");
        var invalid = AtStart();
        invalid.Turn--;
        Check(!trial.Finish(invalid), "earlier turn");
        invalid = AtStart();
        invalid.Character++;
        Check(!trial.Finish(invalid), "wrong character");
        Check(trial.Finish(a) && !trial.Finish(a), "first result");
        Check(!trial.Begin(AtStart()) && trial.Status(start) == Stage.Reload, "manual reload required");
        RecordFile.Write(path, trial);
        trial = RecordFile.Read(path);
        invalid = AtStart();
        invalid.X++;
        Check(!trial.Begin(invalid), "tile mismatch");
        invalid = AtStart();
        invalid.Quests.Clear();
        invalid.Quests.Add("different");
        Check(!trial.Begin(invalid), "same count, different quests");
        Check(trial.Begin(AtStart()), "start B");
        RecordFile.Write(path, trial);
        trial = RecordFile.Read(path);
        Check(trial.Status(start) == Stage.Ready && trial.Begin(AtStart()), "retry interrupted B");
        var b = AtStart();
        b.Money += 100;
        b.Turn++;
        b.Choice = "Sell";
        Check(trial.Finish(b), "second result");
        RecordFile.Write(path, trial);
        trial = RecordFile.Read(path);
        Check(trial.Status(start) == Stage.Complete && !trial.Begin(start), "keep results after reload");
        Check(trial.A.Choice == "Buy" && trial.B.Choice == "Sell", "named results");
        Check(trial.Changes(s => s.Money) == "300    A -100    B +100    B−A +200", "opposite changes");
        Check(trial.Changes(s => s.Turn).EndsWith("B−A -1") && trial.Changes(s => s.Level).EndsWith("B−A 0"), "less and equal");
        Check(RecordFile.Read(RecordFile.PathFor(root, "slot", true)).Start == null, "cloud isolation");
        Check(RecordFile.Read(RecordFile.PathFor(root, "other", false)).Start == null, "slot isolation");
    }
}
'@
$folder = New-Item -ItemType Directory -Path (Join-Path ([IO.Path]::GetTempPath()) ([guid]::NewGuid().ToString('N')))
try {
    $file = Join-Path $folder 'Cases.cs'
    Set-Content -LiteralPath $file -Value $cases -Encoding utf8
    Add-Type -Path @("$src/Comparison.cs", "$src/RecordFile.cs", $file) -ReferencedAssemblies $references -CompilerOptions "/nowarn:1701"
    [ComparisonTests]::Run($folder.FullName)
    'PASS Ham Alternate Life'
} finally {
    Remove-Item -LiteralPath $folder -Recurse
}

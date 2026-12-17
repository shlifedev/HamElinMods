$ErrorActionPreference = 'Stop'
$src = Join-Path $PSScriptRoot '../src'
$references = @((Get-ChildItem "$PSHOME/ref/*.dll").FullName) + "$PSHOME/Newtonsoft.Json.dll"
$cases = @'
public static class DiaryTests {
    static void Check(bool ok, string test) {
        if (!ok) throw new System.Exception(test);
    }

    public static void Run(string root) {
        var first = HamDiary.RecordFile.PathFor(root, "a/b", false);
        var other = HamDiary.RecordFile.PathFor(root, "a:b", false);
        var book = HamDiary.RecordFile.Read(first);
        var a = new HamDiary.Reading { Turn = 8, Date = "1/1/2", Zone = 1, Place = "Town", Level = 2 };
        a.Skills[3] = 4;
        a.Completed.Add("old");
        Check(book.Observe(a, null, null) && book.Entries.Count == 1, "baseline");
        Check(!book.Observe(a, null, null), "idle");
        var b = new HamDiary.Reading { Turn = 9, Zone = 2, Place = "Hill", Level = 3, Fame = 2, Karma = -1 };
        b.Skills[3] = 5;
        b.Completed.Add("old");
        b.Completed.Add("new");
        Check(book.Observe(b, id => "Cooking", id => id), "transitions");
        Check(book.Entries.Count == 7 && book.Entries[1].Kind == HamDiary.EventKind.Arrival, "arrived");
        Check(book.Entries[5].Before == 4 && book.Entries[5].After == 5 && book.Entries[5].Subject == "Cooking", "growth");
        Check(book.Entries[6].Subject == "new", "quest added once");
        HamDiary.RecordFile.Write(first, book);
        Check(book.Observe(a, null, null) && book.Entries.Count == 8, "rollback starts a new observation");
        HamDiary.RecordFile.Write(first, book);
        Check(HamDiary.RecordFile.Read(first).Entries.Count == 8, "persist");
        Check(HamDiary.RecordFile.Read(other).Entries.Count == 0, "save isolation");
        Check(HamDiary.RecordFile.Read(HamDiary.RecordFile.PathFor(root, "a/b", true)).Entries.Count == 0, "cloud isolation");
        for (int i = 0; i < 510; i++) book.Observe(new HamDiary.Reading { Turn = 10 + i, Zone = i }, null, null);
        Check(book.Entries.Count == 500 && book.Entries[499].Turn == 519, "keep newest");
    }
}
'@
$folder = New-Item -ItemType Directory -Path (Join-Path ([IO.Path]::GetTempPath()) ([guid]::NewGuid().ToString('N')))
try {
    $file = Join-Path $folder 'Cases.cs'
    Set-Content -LiteralPath $file -Value $cases -Encoding utf8
    Add-Type -Path @("$src/Diary.cs", "$src/RecordFile.cs", $file) -ReferencedAssemblies $references -CompilerOptions "/nowarn:1701"
    [DiaryTests]::Run($folder.FullName)
    'PASS Ham Diary'
} finally {
    Remove-Item -LiteralPath $folder -Recurse
}

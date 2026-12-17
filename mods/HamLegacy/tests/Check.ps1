# Run without Elin. Compile the shipped archive and exercise its on-disk and clipboard formats.
$ErrorActionPreference = 'Stop'
$source = Get-Content -Raw -LiteralPath "$PSScriptRoot/../src/Archive.cs"
$refs = @(Get-ChildItem "$PSHOME/ref/*.dll" | ForEach-Object FullName) + "$PSHOME/Newtonsoft.Json.dll"
# PowerShell ships Newtonsoft.Json for an older System.Runtime than its own reference assemblies.
Add-Type -CompilerOptions '/nowarn:1701' -ReferencedAssemblies $refs -TypeDefinition ($source + @'
public static class LegacyCheck {
    static void Check(bool success, string message) {
        if (!success) throw new Exception(message);
    }
    static void Reject(string code) {
        try { HamLegacy.Life.FromCode(code); }
        catch (InvalidDataException) { return; }
        catch (FormatException) { return; }
        catch (JsonException) { return; }
        throw new Exception("Unexpected import");
    }
    public static void Run(string path) {
        Check(HamLegacy.Life.Label("🌙") == "🌙", "preserve a surrogate pair");
        Check(HamLegacy.Life.Label(new string('x',47)+"🌙").Length==47, "truncate without splitting a pair");
        Check(HamLegacy.Life.Label("<>") == "—", "empty label fallback");
        var book = HamLegacy.Archive.Read(path);
        var origin = book.Observe("private-slot", new Dictionary<int,int> { [8]=70, [4]=1 });
        origin.Memento = "oak";
        var life = new HamLegacy.Life {
            Name="Ivy", Race="human", Job="artist", Place="Home", Memento=origin.Memento,
            Picture=Convert.ToBase64String(new byte[HamLegacy.Life.Pixels])
        };
        origin.Describe(life, new Dictionary<int,int> { [8]=71, [4]=6, [3]=4 });
        Check(life.Skill==4 && life.Gain==5 && life.Rank==6, "highest gain, including new skills");
        Check(HamLegacy.Life.Role("craft")=="merchant_fruit" && HamLegacy.Life.Role("combat")=="trainer", "role");
        Check(book.Remember(life) && !book.Remember(life), "one entry per life");
        book.Write(path);
        book = HamLegacy.Archive.Read(path);
        Check(book.Observe("private-slot", new Dictionary<int,int>()).Initial[8]==70, "baseline on reload");
        Check(book.Origins.Single().Recorded, "first death remembered");
        var encoded = book.Lives.Single().Code();
        Check(!Encoding.UTF8.GetString(Convert.FromBase64String(encoded.Substring(4))).Contains("private-slot"), "private slot");
        var friend = HamLegacy.Life.FromCode(encoded);
        Check(friend.Flag==life.Flag && friend.Picture==life.Picture && friend.Memento=="oak", "share roundtrip");
        Reject(null);
        Reject("HL1." + new string('x', 12000));
        Reject("HL1.%%%");
        friend.Picture="AAAA";
        Reject(friend.Code());
        friend.Picture="";
        friend.Name="<size=100>name";
        Reject(friend.Code());
        friend.Name="guest";
        friend.Gain=100;
        Reject(friend.Code());
        for (int i=0; i<40; i++) {
            var visitor=HamLegacy.Life.FromCode(encoded);
            visitor.Id=book.Observe("world"+i,new Dictionary<int,int>()).Id;
            visitor.Name="guest"+i;
            Check(book.Remember(visitor),"new visitor");
        }
        book.Write(path);
        var saved=HamLegacy.Archive.Read(path);
        Check(saved.Lives.Count==8 && saved.Lives[0].Name=="guest39" && saved.Lives.Last().Name=="guest32", "recent lives");
        Check(saved.Origins.Count==32, "bounded baselines");
    }
}
'@)
$dir = Join-Path ([IO.Path]::GetTempPath()) ("ham-legacy-" + [guid]::NewGuid().ToString('N'))
$path = Join-Path $dir 'archive.json'
try {
    [LegacyCheck]::Run($path)
    Write-Output 'Ham Legacy archive and sharing checks passed.'
} finally {
    if (Test-Path -LiteralPath $path) { Remove-Item -LiteralPath $path }
    if (Test-Path -LiteralPath $dir) { [IO.Directory]::Delete($dir) }
}

# Exercise the shipped journal and its real disk writes without an Elin installation.
$ErrorActionPreference = 'Stop'
$source = Get-Content -Raw -LiteralPath "$PSScriptRoot/../src/Journal.cs"
$refs = @(Get-ChildItem "$PSHOME/ref/*.dll" | ForEach-Object FullName) + "$PSHOME/Newtonsoft.Json.dll"
# PowerShell ships Newtonsoft.Json for an older System.Runtime than its own reference assemblies.
Add-Type -CompilerOptions '/nowarn:1701' -ReferencedAssemblies $refs -TypeDefinition ($source + @'
namespace HamInheritance {
    public static class InheritanceCheck {
        static void Check(bool ok, string reason) {
            if (!ok) throw new Exception(reason);
        }

        static void Reject<T>(Action action) where T : Exception {
            try { action(); } catch (T) { return; }
            throw new Exception("Expected " + typeof(T).Name);
        }

        public static void Run(string folder) {
            int seal = 0;
            Journal.Edit(folder, b => {
                Check(!b.CanSend("A", 1), "existing sender flag");
                Reject<InvalidDataException>(() => b.Reserve("A", 0, "bag", "oak", "bag"));
                b.Reserve("A", 0, "log", "oak", "plain");
                Check(!b.CanSend("B", 0), "one parcel");
                Check(!b.Cancel("B", b.Pending.Seal) && !b.Cancel("A", -1), "do not cancel another reservation");
                Check(b.Cancel("A", b.Pending.Seal) && b.CanSend("A", 0), "unchanged bag allows immediate retry");
                b.Reserve("A", 0, "log", "oak", "plain");
                return true;
            });
            Journal.Edit(folder, b => {
                Check(!b.CanInvite("B", 0), "unsaved");
                Check(!b.Confirm("A", 0, 0, 0, false), "no receipt");
                Check(b.Confirm("A", 0, 0, 0, true) && b.Pending == null, "reload without withdrawal");
                b.Reserve("A", 0, "ingot", "iron", "plain");
                seal = b.Pending.Seal;
                return true;
            });
            Journal.Edit(folder, b => {
                Check(!b.Confirm("C", seal, 0, 0, false), "wrong sender");
                Check(!b.Confirm("A", -1, 0, 0, false), "wrong receipt");
                Check(b.Confirm("A", seal, 0, 0, true), "successful save recovered on reload");
                Check(!b.Cancel("A", seal), "cannot cancel a saved withdrawal");
                Check(!b.CanInvite("A", 0) && b.CanInvite("B", 0), "no self transfer");
                Check(!b.Confirm("C", 0, 0, 0, true), "existing character");
                Check(!b.CanReceive("B", seal, 0), "must save new character first");
                return true;
            });
            Journal.Edit(folder, b => b.Confirm("B", 0, seal, 0, false));
            Journal.Edit(folder, b => {
                Check(!b.CanInvite("C", 0) && !b.CanReceive("C", seal, 0), "only first saved heir");
                Check(!b.CanReceive("B", 0, 0) && !b.CanReceive("B", seal, seal), "missing invitation or already claimed");
                Reject<InvalidOperationException>(() => b.Claim("B", seal, 0, -1));
                b.Claim("B", seal, 0, seal);
                Reject<InvalidOperationException>(() => b.Claim("B", seal, 0, seal));
                return true;
            });
            Journal.Edit(folder, b => {
                Check(!b.Confirm("B", 0, seal, 0, false), "no retry in same session");
                Check(!b.Confirm("C", 0, seal, 0, true), "wrong retry slot");
                Check(b.Confirm("B", 0, seal, 0, true), "load unclaimed save");
                b.Claim("B", seal, 0, seal);
                return true;
            });
            Journal.Edit(folder, b => b.Confirm("B", 0, seal, seal, false));
            Journal.Edit(folder, b => {
                Check(b.Pending == null && b.Received.Contains("B"), "final receipt");
                Check(!b.CanReceive("B", seal, 0) && !b.CanSend("A", 0), "old save cannot replay either side");
                b.Reserve("B", 0, "log", "oak", "plain");
                Check(b.Confirm("B", b.Pending.Seal, seal, seal, false), "heir can send to next generation");
                Check(!b.CanInvite("A", 0), "past donor cannot inherit");
                return true;
            });
            using (File.Open(Path.Combine(folder, "transfer.lock"), FileMode.Open, FileAccess.Write, FileShare.None))
                Reject<IOException>(() => Journal.Edit(folder, b => true));
            string path = Path.Combine(folder, "transfer.json");
            File.WriteAllText(path, "{}");
            Reject<JsonException>(() => Journal.Edit(folder, b => true));
            Check(File.ReadAllText(path) == "{}", "do not replace a damaged journal");
            File.WriteAllText(path, JsonConvert.SerializeObject(new Journal { Pending = new Parcel() }));
            Reject<InvalidDataException>(() => Journal.Edit(folder, b => true));
        }
    }
}
'@)
$folder = Join-Path ([IO.Path]::GetTempPath()) ("ham-inheritance-" + [guid]::NewGuid().ToString('N'))
try {
    [HamInheritance.InheritanceCheck]::Run($folder)
    Write-Output 'Ham Inheritance transfer and recovery checks passed.'
} finally {
    foreach ($name in 'transfer.json', 'transfer.lock') {
        $path = Join-Path $folder $name
        if (Test-Path -LiteralPath $path) { Remove-Item -LiteralPath $path }
    }
    if (Test-Path -LiteralPath $folder) { [IO.Directory]::Delete($folder) }
}

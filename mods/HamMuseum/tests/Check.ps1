$ErrorActionPreference = 'Stop'
$source = Get-Content "$PSScriptRoot/../src/Collection.cs" -Raw
$refs = @('System.Linq', 'System.Collections', "$PSHOME/Newtonsoft.Json.dll")
# PowerShell bundles a Newtonsoft.Json built for an earlier System.Runtime.
Add-Type -CompilerOptions "/nowarn:1701" -ReferencedAssemblies $refs -TypeDefinition ($source + @'
namespace HamMuseum {
    public static class Checks {
        static void Expect(bool ok, string test) {
            if (!ok) throw new Exception(test);
        }
        public static void Run(string folder) {
            var book = new Collection(folder, "a/b", false);
            book.Record(false, "hat", "Hat", "Town", 2);
            book.Record(false, "hat", "Another hat", "Base", 3);
            book.Record(true, "hat", "Hat creature", "Lake", 4);
            Expect(book.Count == 2 && book.Browse(false).Single().Zone == "Town", "first encounter and type");
            for (int i = 0; i < 5; i++) book.Record(true, "fox" + i, "Fox " + i, "Lake", 5 + i);
            var animals = book.Browse(true);
            Expect(animals.Length == 6 && animals[0].Turn == 9, "recent first");
            for (int i = 0; i < 5; i++) Expect(book.Toggle(animals[i]), "exhibit");
            Expect(!book.Toggle(animals[5]), "full");
            book.Save();
            Expect(book.Toggle(animals[0]) && book.Toggle(animals[5]), "change display");
            book.Save();
            var loaded = new Collection(folder, "a/b", false);
            Expect(loaded.Browse(null).Length == 5 && loaded.Browse(null).Last().Turn == 4, "persisted display");
            Expect(new Collection(folder, "a_b", false).Count == 0, "distinct slots");
            Expect(new Collection(folder, "a/b", true).Count == 0, "distinct clouds");
            string file = Directory.GetFiles(folder).Single();
            File.WriteAllText(file, "null");
            try { new Collection(folder, "a/b", false); throw new Exception("invalid collection accepted"); }
            catch (InvalidDataException) { Expect(File.ReadAllText(file) == "null", "corrupt file untouched"); }
        }
    }
}
'@)
$folder = Join-Path ([IO.Path]::GetTempPath()) ([guid]::NewGuid().ToString('N'))
try { [HamMuseum.Checks]::Run($folder) }
finally { if (Test-Path -LiteralPath $folder) { Remove-Item -LiteralPath $folder -Recurse -Force } }
'PASS Ham Museum'

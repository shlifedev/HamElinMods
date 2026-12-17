$ErrorActionPreference = 'Stop'
$src = Join-Path $PSScriptRoot '../src'
$references = @((Get-ChildItem "$PSHOME/ref/*.dll").FullName) + "$PSHOME/Newtonsoft.Json.dll"
$cases = @'
using System.Collections.Generic;
using HamVillageStories;

// The only members of the Elin action tree read by ResidentActivity.
public class AIAct { public bool IsRunning = true; public AIAct child; }
public class AIWork : AIAct { }
public class AI_Fish : AIAct { }
public class AI_Eat : AIAct { }
public class AI_PlayMusic : AIAct { }
public class AI_UseCrafter : AIAct { }
public class AI_Shear : AIAct { }
public class AI_TendAnimal : AIAct { }
public class AI_Meditate : AIAct { }
public class TaskWater : AIAct { }
public class TaskPlow : AIAct { }
public class TaskClean : AIAct { }
public class TaskMine : AIAct { }
public class TaskHarvest : AIAct { }

public static class NewsTests {
    static void Check(bool ok, string test) {
        if (!ok) throw new System.Exception(test);
    }

    public static void Run(string root) {
        var fishing = new AI_Fish { child = new AIAct() };
        var work = new AIWork { child = fishing };
        Check(ResidentActivity.Current(null) == Activity.None, "no action");
        Check(ResidentActivity.Current(fishing) == Activity.Fishing, "direct activity");
        Check(ResidentActivity.Current(work) == Activity.Fishing, "work delegates to fishing");
        Check(ResidentActivity.Current(new AIAct { child = work }) == Activity.Fishing, "nested work");
        fishing.IsRunning = false;
        Check(ResidentActivity.Current(work) == Activity.None, "finished child");
        fishing.IsRunning = true;
        work.IsRunning = false;
        Check(ResidentActivity.Current(new AIAct { child = work }) == Activity.None, "stopped parent");

        var file = RecordFile.PathFor(root, "slot", false);
        var book = RecordFile.Read(file);
        var present = new List<Resident>();
        Check(!book.Observe("1", 1, "Town", present), "no residents");
        present.Add(new Resident { Id = 7, Name = "A", X = 2, Z = 2, Level = 3 });
        Check(book.Observe("1", 1, "Town", present) && book.Stories.Count == 1, "first count");
        present[0] = new Resident { Id = 7, Name = "A", X = 3, Z = 2, Level = 4, Doing = Activity.Music };
        Check(book.Observe("1", 1, "Town", present) && book.Stories.Count == 4, "movement, growth and music");
        Check(book.Stories[2].Number == 4 && book.Stories[3].Name == "A", "reported details");
        Check(!book.Observe("1", 1, "Town", present), "no repeats");
        present.Add(new Resident { Id = 8, Name = "B", Doing = Activity.Music });
        Check(book.Observe("1", 1, "Town", present) && book.Stories[4].Name == "B", "another musician");
        RecordFile.Write(file, book);
        book = RecordFile.Read(file);
        Check(!book.Observe("1", 1, "Town", present), "no duplicate after reload");
        Check(book.Observe("1", 2, "Camp", present) && book.Stories.Count == 8, "another base");
        book.Leave();
        present[1] = new Resident { Id = 8, Name = "B", Level = 5, X = 10 };
        Check(!book.Observe("1", 2, "Camp", present), "no inferred activity while away");
        Check(book.Observe("2", 2, "Camp", present) && book.Stories.Count == 10, "next day");
        Check(RecordFile.Read(RecordFile.PathFor(root, "slot", true)).Stories.Count == 0, "cloud separation");
        RecordFile.Write(file, book);
        book = RecordFile.Read(file);
        for (int i = 0; i < 100; i++) {
            Check(!book.Observe("1", 2, "Camp", present), "rollback must not repeat the census or music");
            Check(!book.Observe("2", 2, "Camp", present), "replaying the next day must not repeat reports");
        }
        Check(book.Stories.Count == 10, "keep distinct reports through repeated rollbacks");
        Check(!book.Observe("1", 1, "Renamed town", present), "deduplicate by village ID");
        present[0] = new Resident { Id = 9, Name = "A", Doing = Activity.Music };
        Check(book.Observe("1", 1, "Town", present) && book.Stories.Count == 11, "different resident with the same name");
        RecordFile.Write(file, book);
        book = RecordFile.Read(file);
        Check(!book.Observe("1", 1, "Town", present), "new activity on a replayed day survives reload");

        for (int d = 3; d < 210; d++) book.Observe(d.ToString(), 2, "Camp", present);
        RecordFile.Write(file, book);
        book = RecordFile.Read(file);
        Check(book.Stories.Count == 200 && book.Stories[199].Date == "209", "keep newest");
        Check(!book.Observe("110", 2, "Camp", present), "oldest retained day");
        Check(book.Observe("109", 2, "Camp", present) && book.Stories.Count == 200, "evicted day can be reported again");
        Check(book.Stories[0].Date == "111" && book.Headlines.Count == 2, "retain only the current day's index");
        RecordFile.Write(file, book);
        book = RecordFile.Read(file);
        Check(!book.Observe("209", 2, "Camp", present) && !book.Observe("109", 2, "Camp", present), "reload after eviction");

        var idle = new List<Resident> { present[1] };
        Check(book.Observe("210", 2, "Camp", idle) && book.Stories[0].Kind == Activity.Music, "evict only the census");
        RecordFile.Write(file, book);
        book = RecordFile.Read(file);
        Check(book.Observe("111", 2, "Camp", present) && book.Stories[199].Kind == Activity.Census
            && book.Stories[198].Date == "210", "replay only the missing report on a partially retained day");

        var old = RecordFile.PathFor(root, "legacy", false);
        System.IO.File.WriteAllText(old, @"{""Day"":""1"",""Headlines"":[""2/0/Census""],
            ""Stories"":[{""Date"":""1"",""Village"":""Camp"",""Kind"":1,""Number"":1}]}");
        book = RecordFile.Read(old);
        Check(!book.Observe("1", 2, "Camp", idle), "use an older file's current day index");
        Check(book.Observe("2", 2, "Camp", idle) && book.Stories[0].Village == "Camp", "preserve earlier reports");
    }
}
'@
$folder = New-Item -ItemType Directory -Path (Join-Path ([IO.Path]::GetTempPath()) ([guid]::NewGuid().ToString('N')))
try {
    $file = Join-Path $folder 'Cases.cs'
    Set-Content -LiteralPath $file -Value $cases -Encoding utf8
    Add-Type -Path @("$src/Gazette.cs", "$src/ResidentActivity.cs", "$src/RecordFile.cs", $file) -ReferencedAssemblies $references -CompilerOptions "/nowarn:1701"
    [NewsTests]::Run($folder.FullName)
    'PASS Ham Village Stories'
} finally {
    Remove-Item -LiteralPath $folder -Recurse
}

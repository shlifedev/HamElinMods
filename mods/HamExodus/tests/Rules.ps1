$ErrorActionPreference = 'Stop'
$rules = Get-Content -Raw -LiteralPath "$PSScriptRoot/../src/Evacuation.cs"
Add-Type -TypeDefinition ($rules + @'
namespace HamExodus {
    public static class Tests {
        static void Check(bool ok, string name) {
            if (!ok) throw new System.Exception(name);
        }

        static Evacuation Start() => new Evacuation { Home = 1, Name = "A", Deadline = 7 };

        public static void Run() {
            Check(Evacuation.Day(2, 1, 1) - Evacuation.Day(1, 12, 30) == 1, "new year");
            var run = Start();
            var full = new Wagon { Weight = 100000, People = 3 };
            Check(!run.Depart(2, full), "wrong base");
            Check(!run.Depart(1, new Wagon { Weight = 100001 }), "weight");
            Check(!run.Depart(1, new Wagon { People = 4 }), "seats");
            Check(run.Depart(1, full) && !run.Depart(1, full), "one departure");
            Check(!run.Observe(3, 1, "A", true, false, full), "packing at home");
            run.Observe(5, 9, "Tent", false, false, full);
            Check(run.State == Stage.Travelling && run.Closed[1] == "A", "tent");
            run.Observe(6, 2, "B", true, false, full);
            Check(run.State == Stage.Settled && !run.Depart(2, full), "wait for next wave");
            run.Observe(7, 2, "B", true, false, full);
            Check(run.Week == 2 && run.Deadline == 14 && !run.Depart(2, full), "new limits");
            Check(!run.Depart(2, new Wagon { Logs = 3 }), "bridge");
            full = new Wagon { Weight = 80000, Logs = 4, People = 2 };
            Check(run.Depart(2, full), "second departure");
            run.Observe(13, 3, "C", true, false, full);
            Check(run.Closed.Count == 2 && run.Home == 3 && run.State == Stage.Settled, "direct travel");
            run.Observe(14, 3, "C", true, false, full);
            Check(run.Week == 3 && !run.Depart(3, new Wagon { Logs = 7 }), "fuel");
            full = new Wagon { Weight = 60000, Logs = 8, People = 1 };
            Check(run.Depart(3, full), "third departure");
            run.Observe(20, 4, "D", true, false, full);
            Check(run.State == Stage.Won && !run.Observe(21, 1, "A", true, true, full), "win is final");

            run = Start();
            run.Depart(1, full);
            run.Observe(1, 2, "B", true, false, full);
            run.Observe(7, 1, "A", false, false, full);
            Check(run.State == Stage.Returned, "retired base even if ownership changes");
            run = Start();
            run.Depart(1, full);
            run.Observe(7, 2, "B", true, false, full);
            Check(run.State == Stage.Late, "arrival at deadline");
            run = Start();
            run.Depart(1, full);
            run.Observe(1, 2, "B", true, false, full);
            run.Observe(14, 2, "B", true, false, full);
            Check(run.State == Stage.Late, "skipped week");
            run = Start();
            run.Depart(1, full);
            run.Observe(1, 2, "B", true, false, new Wagon { People = 4 });
            Check(run.State == Stage.LostCargo, "overloaded on arrival");
            run = Start();
            run.Observe(1, 1, "A", true, true, full);
            Check(run.State == Stage.Died, "death");
        }
    }
}
'@)
[HamExodus.Tests]::Run()
'PASS Ham Exodus rules'

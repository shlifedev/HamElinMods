# Run without a game installation with pwsh mods/HamChaos/tests/Laws.ps1
$ErrorActionPreference = 'Stop'
Add-Type -TypeDefinition ((Get-Content -Raw "$PSScriptRoot/../src/Laws.cs") + @'
namespace HamChaos {
    public static class CheckLaws {
        static void Check(bool ok, string label) {
            if (!ok) throw new Exception(label);
        }

        public static void Run() {
            var deck = new Laws(42);
            Check(String.Join(",", deck.Order) == "Pollen,Burden,Magic,Hunger,Wealth,Diet,Sleep", "shareable seed");
            Check(String.Join(",", deck.Order) != String.Join(",", new Laws(43).Order), "different seeds");
            for (int day = 1; day <= 30; day++) {
                int count = 0;
                foreach (Law law in Enum.GetValues(typeof(Law))) count += deck.Rank(law, day);
                Check(count == day, "one law per day");
                Check(deck.Rank(deck.Order[(day - 1) % 7], day) == (day - 1) / 7 + 1, "deck cycle");
            }
            Check(Laws.CalendarDay(3, 2, 1) - Laws.CalendarDay(3, 1, 30) == 1, "month boundary");
            Check(Laws.CalendarDay(4, 1, 1) - Laws.CalendarDay(3, 12, 30) == 1, "year boundary");
            Check(Laws.CalendarDay(4, 2, 7) - Laws.CalendarDay(3, 11, 28) == 69, "multi-month jump");
            Check(Laws.Pulses(8, 13, 4) == 0 && Laws.Pulses(13, 14, 4) == 1, "first pulse");
            Check(Laws.Pulses(14, 38, 4) == 2 && Laws.Pulses(38, 38, 4) == 0, "skipped turns and reload");
            Check(Laws.Increase(11, 30, 2) == 13 && Laws.Increase(29, 30, 7000000000L) == 30, "cap");
            Check(Laws.Increase(32, 30, 2) == 32, "preserve above cap");
            Check(Laws.Drain(30, 5) == 25 && Laws.Drain(3, 7000000000L) == 1, "floor");
            Check(Laws.Drain(0, 1) == 0 && Laws.Drain(-3, 1) == -3, "never refill");
            Check(Laws.Diet(60, 20, 0) == 20 && Laws.Diet(60, 20, 1) == 30, "diet");
            Check(Laws.Diet(60, 20, 2) == 36 && Laws.Diet(20, 30, 1) == 30, "diet stacks only on eating");
        }
    }
}
'@)
[HamChaos.CheckLaws]::Run()
'PASS Ham Chaos laws'

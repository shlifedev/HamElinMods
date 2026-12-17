$ErrorActionPreference = 'Stop'
$source = Get-Content "$PSScriptRoot/../src/Trial.cs" -Raw
Add-Type -TypeDefinition ($source + @'
class TraitAbility { }
class Thing {
    public object trait;
    public bool isDestroyed, isEquipped;
    public int invY;
}
namespace HamIronman {
    public static class Checks {
        static void Expect(bool ok, string test) {
            if (!ok) throw new Exception(test);
        }
        static void CheckHotbar() {
            var trial = new Trial(0);
            var bag = new List<Thing> {
                null, new Thing { isDestroyed = true }, new Thing { isEquipped = true },
                new Thing { trait = new TraitAbility(), invY = 1 }
            };
            for (int i = 0; i < 12; i++) bag.Add(new Thing());
            Expect(bag.FindAll(Trial.CountsAsStack).Count == 12, "ability on the hotbar");
            bag.Add(new Thing { trait = new TraitAbility(), invY = 0 });
            trial.Observe(1, 1, bag.FindAll(Trial.CountsAsStack).Count, false, false, false);
            Expect(trial.Result == Outcome.Active && trial.Slots == 12, "ability in the bag");
            bag.Add(new Thing { invY = 1 });
            trial.Observe(2, 1, bag.FindAll(Trial.CountsAsStack).Count, false, false, false);
            Expect(trial.Result == Outcome.TooMany && trial.Slots == 13, "physical item on the hotbar");
        }
        public static void Run() {
            CheckHotbar();
            var trial = new Trial(900);
            trial.Observe(900, null, 12, false, false, false);
            trial.Observe(901, 1, 12, false, false, false);
            trial.Observe(1200, 1, 12, false, false, false);
            Expect(trial.Turns == 300 && trial.Areas == 1 && trial.Result == Outcome.Active, "distinct local areas");
            trial.Observe(1200, 2, 11, false, false, false);
            trial.Observe(1201, 3, 12, false, false, false);
            trial.Abandon();
            Expect(trial.Result == Outcome.Completed && trial.Turns == 301, "complete after turn goal");
            foreach (var fail in new[] {Outcome.Dead, Outcome.Crafted, Outcome.Home, Outcome.TooMany, Outcome.Abandoned, Outcome.Completed}) {
                trial = new Trial(100);
                for (int i = 1; i <= 3; i++) trial.Observe(396 + i, i, 12, false, false, false);
                Expect(trial.Result == Outcome.Active && trial.Turns == 299, "areas before turn goal");
                if (fail == Outcome.Abandoned) trial.Abandon();
                trial.Observe(400, 3, fail == Outcome.TooMany ? 13 : 12, fail == Outcome.Home, fail == Outcome.Crafted, fail == Outcome.Dead);
                trial.Observe(410, 4, 0, false, false, false);
                Expect(trial.Result == fail && trial.Areas == 3, "terminal state " + fail);
            }
        }
    }
}
'@)
[HamIronman.Checks]::Run()
'PASS Ham Ironman'

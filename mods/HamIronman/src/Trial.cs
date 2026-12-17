using System;
using System.Collections.Generic;

namespace HamIronman {
    internal enum Outcome { Active, Completed, TooMany, Home, Crafted, Dead, Abandoned }

    internal sealed class Trial {
        internal const int Limit = 12, Goal = 300, Places = 3;
        readonly HashSet<int> visits = new HashSet<int>();
        readonly int start;
        internal int Turns { get; private set; }
        internal int Areas => visits.Count;
        internal int Slots { get; private set; }
        internal Outcome Result { get; private set; }

        internal Trial(int turn) { start = turn; }

        internal static bool CountsAsStack(Thing item) =>
            item != null && !item.isDestroyed && !item.isEquipped && !(item.trait is TraitAbility);

        internal void Observe(int turn, int? area, int slots, bool home, bool crafting, bool dead) {
            if (Result != Outcome.Active) return;
            Turns = Math.Max(0, turn - start);
            Slots = slots;
            if (dead) Result = Outcome.Dead;
            else if (crafting) Result = Outcome.Crafted;
            else if (home) Result = Outcome.Home;
            else if (slots > Limit) Result = Outcome.TooMany;
            else {
                if (area.HasValue) visits.Add(area.Value);
                if (Turns >= Goal && Areas >= Places) Result = Outcome.Completed;
            }
        }

        internal void Abandon() {
            if (Result == Outcome.Active) Result = Outcome.Abandoned;
        }
    }
}

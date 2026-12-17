namespace HamOneChest {
    internal enum Result { Active, ChestLost, OtherStorage, OnFloor, Full, Midnight, Died, Abandoned }

    // Samples cover the loaded map and party. A trip away keeps the last known chest usage.
    internal sealed class Inventory {
        internal bool AtHome;
        internal bool Found;
        internal int Used;
        internal int Capacity;
        internal int Carried;
        internal string Other;
        internal string Dropped;
    }

    internal sealed class Challenge {
        public int Home;
        public int Chest;
        public string Name;
        public int Started;
        public int LastDay;
        public int Used;
        public int Capacity;
        public Result State;
        public string Problem;

        internal int Days => LastDay - Started;

        internal bool Check(int today, bool dead, Inventory items) {
            if (State != Result.Active) return false;
            bool changed = false;
            if (items.Found && items.AtHome) {
                changed = Used != items.Used || Capacity != items.Capacity;
                Used = items.Used;
                Capacity = items.Capacity;
            }
            if (dead) State = Result.Died;
            else if (items.AtHome && !items.Found) State = Result.ChestLost;
            else if (items.Other != null) { State = Result.OtherStorage; Problem = items.Other; }
            else if (items.Dropped != null) { State = Result.OnFloor; Problem = items.Dropped; }
            else if (items.Carried + Used > Capacity) State = Result.Full;
            else if (today > LastDay && items.Carried != 0) State = Result.Midnight;
            else if (today > LastDay) {
                LastDay = today;
                changed = true;
            }
            return changed || State != Result.Active;
        }
    }
}

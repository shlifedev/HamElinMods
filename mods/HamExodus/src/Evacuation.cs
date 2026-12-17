using System.Collections.Generic;

namespace HamExodus {
    internal enum Stage { Packing, Ready, Travelling, Settled, Won, Late, Returned, LostCargo, Died, Abandoned }

    internal struct Wagon {
        internal long Weight;
        internal int People;
        internal int Logs;
    }

    // The evacuation record lives outside the game save. Only changes of stage need a write.
    internal sealed class Evacuation {
        public int Deadline;
        public int Home;
        public string Name;
        public Dictionary<int, string> Closed = new Dictionary<int, string>();
        public int Week = 1;
        public Stage State;

        internal bool Active => State <= Stage.Settled;
        internal bool InTransit => State == Stage.Ready || State == Stage.Travelling;
        internal int WeightLimit => 120 - 20 * Week;
        internal int Seats => 4 - Week;
        internal int Fuel => (Week - 1) * 4;

        internal static int Day(int year, int month, int day) => (year * 12 + month) * 30 + day;

        internal bool Fits(Wagon wagon) => wagon.Weight <= WeightLimit * 1000 && wagon.People <= Seats && wagon.Logs >= Fuel;

        internal bool Depart(int zone, Wagon wagon) {
            if (State != Stage.Packing || zone != Home || !Fits(wagon)) return false;
            State = Stage.Ready;
            return true;
        }

        internal bool Observe(int today, int zone, string name, bool permanentBase, bool dead, Wagon wagon) {
            if (!Active) return false;
            var previous = State;
            if (dead) State = Stage.Died;
            else if (Closed.ContainsKey(zone)) State = Stage.Returned;
            else if (today >= Deadline) {
                // A jump of another full week also missed the next departure.
                if (State != Stage.Settled || today >= Deadline + 7) State = Stage.Late;
                else {
                    State = Stage.Packing;
                    Week++;
                    Deadline += 7;
                }
            } else if (InTransit) {
                if (!Fits(wagon)) State = Stage.LostCargo;
                else if (zone != Home) {
                    if (State == Stage.Ready) {
                        Closed.Add(Home, Name);
                        State = Stage.Travelling;
                    }
                    // A direct trip between two bases can leave and arrive in a single frame.
                    if (permanentBase) {
                        Home = zone;
                        Name = name;
                        State = Week == 3 ? Stage.Won : Stage.Settled;
                    }
                }
            }
            return previous != State;
        }
    }
}
